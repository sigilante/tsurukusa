/* l0: a reference machine for L0, the Forth subset of tsurukusa, that runs L0 source directly.
 *
 * It shares no code with the IVM, Vine or tsk.fs. Its job is to show which of tsurukusa's results belong to the
 * language and which to the net it is compiled to: every L0 tool run here must write what it writes when compiled by
 * tsk and run on the IVM (l0/check.sh). SPEC.md is the semantics it implements. The parser follows tsk.fs's rules,
 * reading the source as tsk.fs reads it, character by character through the IVM's UTF-8 reader.
 *
 *   l0 [-s] PROGRAM.fs < input      run MAIN of PROGRAM.fs, reading input. If the file has the token RUN, the
 *                                   program ends there, and the rest of the file comes before stdin as its input
 *   l0 [-s] < source                the program from stdin up to the token RUN, as tsk.fs's interpreter reads it;
 *                                   the rest of stdin is the program's input
 *
 * L0_PAIRS=n, L0_DEPTH=n and L0_OUT=n, if set, stop a run with more than n pairs alive, a stack or nesting of calls
 * deeper than n, or more than n characters written (for running programs that may grow without end).
 * -s prints counts to stderr: operations, calls, pairs made, pair copies, the most pairs alive, and how often UNPAIR
 * met a number (which gives the number twice, as on the IVM; SPEC.md).
 * Errors go to stderr as "l0: ..." and exit 1; output already written stays written. */
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

typedef uint64_t V;                    /* a number n is 2n+1; a pair is a pointer (even) */
typedef struct P { V a, b; uint64_t rc; } P;
#define NUM(n) (((V)(uint32_t)(n) << 1) | 1)
#define ISNUM(v) ((v) & 1)
#define N(v) ((uint32_t)((v) >> 1))
#define PP(v) ((P *)(uintptr_t)(v))
#define EOFC 0xFFFFFFFFu               /* what KEY gives at the end of the input */

static unsigned long long nops, ncalls, nmade, ncopies, nlive, npeak, nsplit;
static unsigned long long maxlive = ~0ull, maxdepth = ~0ull, maxout = ~0ull, nout;

/* A string of characters (code points), as tsk.fs holds a token. */
typedef struct { uint32_t *c; int n, cap; } S;
static void sadd(S *s, uint32_t c) {
  if (s->n == s->cap) { s->cap = s->cap ? 2 * s->cap : 64; s->c = realloc(s->c, s->cap * sizeof *s->c); }
  s->c[s->n++] = c;
}
static int seq(const S *s, const char *a) {
  int n = (int)strlen(a);
  if (s->n != n) return 0;
  for (int i = 0; i < n; i++) if (s->c[i] != (unsigned char)a[i]) return 0;
  return 1;
}
static int seqs(const S *a, const S *b) { return a->n == b->n && !memcmp(a->c, b->c, a->n * sizeof *a->c); }

static void trace(void);
static void die(const char *m, const S *w) {
  fflush(stdout);
  fprintf(stderr, "l0: %s", m);
  if (w) {
    fputs(" `", stderr);
    for (int i = 0; i < w->n; i++) fputc(w->c[i] < 0x80 ? (int)w->c[i] : '?', stderr);
    fputc('`', stderr);
  }
  fputc('\n', stderr);
  trace();
  exit(1);
}
static void dies(const char *m, const char *w) {
  S s = { 0 };
  for (const char *p = w; p && *p; p++) sadd(&s, (unsigned char)*p);
  die(m, w ? &s : 0);
}

/* ---- characters: the IVM's read_char (ivm/src/host/ext/common.rs) ----
 * One byte; for a lead byte of 2, 3 or 4 leading ones, that many bytes less one more. A lead byte at the end of the
 * input is the end of the input. Fewer bytes than that, a byte of 1 or 5 or more leading ones, or bytes that are not
 * valid UTF-8 (overlong, a surrogate, above U+10FFFF) give U+FFFD. */
typedef struct { FILE *f; FILE *next; } R;   /* read f, then next */
static int rbyte(R *r) {
  for (;;) {
    int c = getc(r->f);
    if (c != EOF || !r->next) return c;
    r->f = r->next; r->next = 0;
  }
}
static uint32_t rchar(R *r) {
  int c = rbyte(r);
  if (c == EOF) return EOFC;
  int n = c < 0x80 ? 0 : (c & 0xE0) == 0xC0 ? 1 : (c & 0xF0) == 0xE0 ? 2 : (c & 0xF8) == 0xF0 ? 3 : -1;
  if (n == 0) return (uint32_t)c;
  if (n < 0) return 0xFFFD;
  int b[3], k = 0;
  while (k < n && (b[k] = rbyte(r)) != EOF) k++;
  if (k == 0) return EOFC;
  if (k < n) return 0xFFFD;
  uint32_t v = (uint32_t)(c & (0x3F >> n));
  for (int i = 0; i < n; i++) { if ((b[i] & 0xC0) != 0x80) return 0xFFFD; v = v << 6 | (uint32_t)(b[i] & 0x3F); }
  if ((n == 1 && v < 0x80) || (n == 2 && v < 0x800) || (n == 3 && v < 0x10000) || v > 0x10FFFF ||
      (v >= 0xD800 && v < 0xE000))
    return 0xFFFD;
  return v;
}
static R src, in;

/* ---- pairs, reference-counted (values are immutable and built bottom-up, so no cycles) ---- */
static P *freel;
static P *cell(void) {
  if (!freel) {
    P *b = malloc(sizeof(P) * 65536); if (!b) dies("out of memory", 0);
    for (int i = 0; i < 65536; i++) { b[i].a = (V)(uintptr_t)freel; freel = &b[i]; }
  }
  P *p = freel; freel = (P *)(uintptr_t)p->a;
  if (++nlive > npeak) { npeak = nlive; if (npeak > maxlive) dies("more pairs alive than L0_PAIRS allows", 0); }
  nmade++; return p;
}
static V *work; static long nwork, capwork;
static void rel(V v) {                 /* without recursion: a value may nest a million deep on either side */
  nwork = 0;
  for (;;) {
    if (!ISNUM(v) && !--PP(v)->rc) {
      P *p = PP(v); V a = p->a, b = p->b;
      p->a = (V)(uintptr_t)freel; freel = p; nlive--;
      if (nwork == capwork) { capwork = capwork ? 2 * capwork : 1024; work = realloc(work, capwork * sizeof *work); }
      work[nwork++] = a; v = b; continue;
    }
    if (!nwork) return;
    v = work[--nwork];
  }
}
static V copy(V v) { if (!ISNUM(v)) { PP(v)->rc++; ncopies++; } return v; }

/* ---- the program: tokens, words, code ---- */
enum { LIT = 1, CALL, JZ, JMP, RET, STR,
       P_DUP, P_DROP, P_SWAP, P_OVER, P_ROT, P_ADD, P_SUB, P_MUL, P_DIVMOD, P_EQ, P_LT,
       P_PAIR, P_UNPAIR, P_KEY, P_EMIT };
static const int oplen[] = { 0, 2, 2, 2, 2, 1, 3, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };
static const char *prims[] = { "DUP", "DROP", "SWAP", "OVER", "ROT", "+", "-", "*", "/MOD", "=", "<",
                               "PAIR", "UNPAIR", "KEY", "EMIT" };

typedef struct { S name; int ins, outs, body, end; } W;   /* code body..end, or body -1 if not yet defined */
static W *words; static int nwords, capw;
static int64_t *code; static int ncode, capc;
static S text;                         /* the characters of every ." */

static void emit(int64_t x) {
  if (ncode == capc) { capc = capc ? 2 * capc : 4096; code = realloc(code, capc * sizeof *code); }
  code[ncode++] = x;
}
static int find(const S *s) { for (int i = 0; i < nwords; i++) if (seqs(&words[i].name, s)) return i; return -1; }
static int prim(const S *s) { for (int i = 0; i < 15; i++) if (seq(s, prims[i])) return P_DUP + i; return 0; }

/* tsk.fs's TOKEN: a run of characters other than space, tab, CR and LF (WS?), ended by one of those or the end. The
 * character that ended it is read, and kept in tok_end. */
static S tok; static uint32_t tok_end;
static int ws(uint32_t c) { return c == ' ' || c == '\n' || c == '\t' || c == '\r'; }
static int next_raw(void) {
  uint32_t c;
  tok.n = 0;
  do c = rchar(&src); while (ws(c));
  while (c != EOFC && !ws(c)) { sadd(&tok, c); c = rchar(&src); }
  tok_end = c; return tok.n;
}
/* tsk.fs's NEXT: a "\" token skips the rest of its line (SKIPLINE), unless a line feed ended it. */
static int next(void) {
  for (;;) {
    int n = next_raw();
    if (seq(&tok, "\\")) {
      if (tok_end != '\n') { uint32_t c; do c = rchar(&src); while (c != '\n' && c != EOFC); }
      continue;
    }
    return n;
  }
}
static int number(const S *s, uint32_t *v) {
  if (!s->n) return 0;
  uint32_t n = 0;
  for (int i = 0; i < s->n; i++) { if (s->c[i] < '0' || s->c[i] > '9') return 0; n = n * 10 + (s->c[i] - '0'); }
  *v = n; return 1;                    /* wrapped modulo 2^32, as tsk.fs's NUMACC */
}

/* tsk.fs's PSEQ: items up to ; ELSE or THEN, or the end of the input; returns which ended it. In an IF, an arm
 * ended by ELSE is followed by a second arm, ended by any of the three; an arm ended otherwise has no second arm
 * (P-IF). So `IF x ;` is an IF with no ELSE, and the body goes on after it. */
enum { T_END, T_ELSE, T_THEN };
static int body(void) {
  for (;;) {
    if (!next() || seq(&tok, ";")) return T_END;
    if (seq(&tok, "ELSE")) return T_ELSE;
    if (seq(&tok, "THEN")) return T_THEN;
    uint32_t v; int p, w;
    if (seq(&tok, "IF")) {
      emit(JZ); int jz = ncode; emit(0);
      if (body() == T_ELSE) {
        emit(JMP); int j = ncode; emit(0);
        code[jz] = ncode; body(); code[j] = ncode;
      } else code[jz] = ncode;
    } else if (seq(&tok, "(")) {       /* SKIPC: tokens up to ) */
      while (next() && !seq(&tok, ")")) ;
    } else if (seq(&tok, ".\"")) {     /* DOTQ-TEXT: characters, after the one that ended the token, up to " */
      int start = text.n; uint32_t c;
      while ((c = rchar(&src)) != '"' && c != EOFC) sadd(&text, c);
      emit(STR); emit(start); emit(text.n - start);
    } else if ((p = prim(&tok))) emit(p);   /* a word named like a primitive is never called */
    else if (number(&tok, &v)) { emit(LIT); emit(v); }
    else if ((w = find(&tok)) >= 0) { emit(CALL); emit(w); }
    else die("unknown word", &tok);
  }
}
/* tsk.fs's HEAD: the name, one token taken as "(", then names up to ")", "--" between the sides. */
static int head(void) {
  next();
  int w = find(&tok);
  if (w < 0) {
    if (nwords == capw) { capw = capw ? 2 * capw : 256; words = realloc(words, capw * sizeof *words); }
    w = nwords++; memset(&words[w], 0, sizeof words[w]);
    for (int i = 0; i < tok.n; i++) sadd(&words[w].name, tok.c[i]);
    words[w].body = -1; words[w].ins = -1;
  }
  next();
  int ins = 0, outs = 0, side = 0;
  while (next() && !seq(&tok, ")")) {
    if (seq(&tok, "--")) side = 1; else if (side) outs++; else ins++;
  }
  if (words[w].ins >= 0 && (words[w].ins != ins || words[w].outs != outs))
    die("defined again with another effect:", &words[w].name);
  words[w].ins = ins; words[w].outs = outs;
  return w;
}
/* tsk.fs's PTOP. Returns 1 if RUN ended the program. */
static int parse(void) {
  while (next()) {
    if (seq(&tok, ":")) {
      int w = head(), start = ncode;
      body(); emit(RET);
      words[w].body = start; words[w].end = ncode;   /* a later definition replaces the body for every caller */
    } else if (seq(&tok, "DEFER")) head();
    else if (seq(&tok, "RUN")) return 1;
    else die("outside a definition:", &tok);
  }
  return 0;
}
/* The IVM loads the whole program before it runs, and a call to a word with no body names a net that is not there. */
static void load(void) {
  for (int w = 0; w < nwords; w++)
    for (int pc = words[w].body; words[w].body >= 0 && pc < words[w].end; pc += oplen[code[pc]])
      if (code[pc] == CALL && words[code[pc + 1]].body < 0)
        die("a call to a word declared but never defined:", &words[code[pc + 1]].name);
}

/* ---- output: the IVM's print_char, a Unicode character in UTF-8 ---- */
static void put(uint32_t c) {
  if (++nout > maxout) dies("more characters written than L0_OUT allows", 0);
  if (c > 0x10FFFF || (c >= 0xD800 && c < 0xE000)) dies("EMIT of a value that is not a character", 0);
  if (c < 0x80) putchar((int)c);
  else if (c < 0x800) { putchar(0xC0 | c >> 6); putchar(0x80 | (c & 0x3F)); }
  else if (c < 0x10000) { putchar(0xE0 | c >> 12); putchar(0x80 | (c >> 6 & 0x3F)); putchar(0x80 | (c & 0x3F)); }
  else { putchar(0xF0 | c >> 18); putchar(0x80 | (c >> 12 & 0x3F)); putchar(0x80 | (c >> 6 & 0x3F)); putchar(0x80 | (c & 0x3F)); }
}

/* ---- running ---- */
static V *st; static long sp, caps_;
typedef struct { long pc, depth; int w; } F;   /* return address, depth on entry less the inputs, the word */
static F *rs; static long rp, capr;
static void trace(void) {              /* the innermost calls, innermost first */
  for (long i = rp - 1, k = 0; i >= 0 && k < 12; i--, k++) {
    S *s = &words[rs[i].w].name;
    fputs("  in ", stderr);
    for (int j = 0; j < s->n; j++) fputc(s->c[j] < 0x80 ? (int)s->c[j] : '?', stderr);
    fputc('\n', stderr);
  }
}
static void push(V v) {
  if ((unsigned long long)sp >= maxdepth) dies("a stack deeper than L0_DEPTH allows", 0);
  if (sp == caps_) { caps_ = caps_ ? 2 * caps_ : 4096; st = realloc(st, caps_ * sizeof *st); }
  st[sp++] = v;
}
static uint32_t num(V v, const char *op) { if (!ISNUM(v)) dies("a pair where a number is needed, at", op); return N(v); }

static void call(int w, long ret) {
  if (sp < words[w].ins) die("stack underflow on entering", &words[w].name);
  if ((unsigned long long)rp >= maxdepth) dies("calls nested deeper than L0_DEPTH allows", 0);
  if (rp == capr) { capr = capr ? 2 * capr : 4096; rs = realloc(rs, capr * sizeof *rs); }
  rs[rp++] = (F){ ret, sp - words[w].ins, w };
  ncalls++;
}
/* A call whose next step, past any jumps, is the caller's return reuses the caller's frame, so a loop written as
 * recursion runs in constant space, as it does on the IVM. The caller's effect is checked then: what the callee will
 * leave must be what the caller must leave. */
static int tail(long pc) { while (code[pc] == JMP) pc = code[pc + 1]; return code[pc] == RET; }
static void run(int mainw) {
  long pc;
  call(mainw, -1); pc = words[mainw].body;
  for (;;) {
    int64_t op = code[pc++]; nops++;
    V a, b, c;
    switch (op) {
    case LIT: push(NUM(code[pc])); pc++; break;
    case CALL: {
      int w = (int)code[pc];
      if (tail(pc + 1)) {
        F *f = &rs[rp - 1];
        if (sp < words[w].ins) die("stack underflow on entering", &words[w].name);
        if (sp - words[w].ins + words[w].outs != f->depth + words[f->w].outs)
          die("a word left a depth other than its effect's:", &words[f->w].name);
        f->depth = sp - words[w].ins; f->w = w; ncalls++;
      } else call(w, pc + 1);
      pc = words[w].body; break;
    }
    case JZ: if (sp < 1) goto under; a = st[--sp]; pc = num(a, "IF") ? pc + 1 : code[pc]; break;
    case JMP: pc = code[pc]; break;
    case RET: {
      F f = rs[--rp];
      if (sp != f.depth + words[f.w].outs) die("a word left a depth other than its effect's:", &words[f.w].name);
      if (f.pc < 0) return;
      pc = f.pc; break;
    }
    case STR: { long s = code[pc], n = code[pc + 1]; for (long i = 0; i < n; i++) put(text.c[s + i]); pc += 2; break; }
    case P_DUP: if (sp < 1) goto under; push(copy(st[sp - 1])); break;
    case P_DROP: if (sp < 1) goto under; rel(st[--sp]); break;
    case P_SWAP: if (sp < 2) goto under; a = st[sp - 1]; st[sp - 1] = st[sp - 2]; st[sp - 2] = a; break;
    case P_OVER: if (sp < 2) goto under; push(copy(st[sp - 2])); break;
    case P_ROT: if (sp < 3) goto under; a = st[sp - 3]; st[sp - 3] = st[sp - 2]; st[sp - 2] = st[sp - 1]; st[sp - 1] = a; break;
    case P_ADD: case P_SUB: case P_MUL: case P_EQ: case P_LT: {
      if (sp < 2) goto under;
      uint32_t y = num(st[--sp], prims[op - P_DUP]), x = num(st[sp - 1], prims[op - P_DUP]), r;
      r = op == P_ADD ? x + y : op == P_SUB ? x - y : op == P_MUL ? x * y : op == P_EQ ? x == y : x < y;
      st[sp - 1] = NUM(r); break;
    }
    case P_DIVMOD: {
      if (sp < 2) goto under;
      uint32_t y = num(st[sp - 1], "/MOD"), x = num(st[sp - 2], "/MOD");
      if (!y) dies("division by zero", 0);
      st[sp - 2] = NUM(x % y); st[sp - 1] = NUM(x / y); break;
    }
    case P_PAIR: { if (sp < 2) goto under; P *p = cell(); p->a = st[sp - 2]; p->b = st[sp - 1]; p->rc = 1; sp--; st[sp - 1] = (V)(uintptr_t)p; break; }
    case P_UNPAIR: {
      if (sp < 1) goto under;
      c = st[sp - 1];
      if (ISNUM(c)) { nsplit++; push(c); break; }   /* the IVM's rule: a number meeting a pair node is copied to both halves */
      P *p = PP(c); a = p->a; b = p->b;
      if (p->rc == 1) { p->a = (V)(uintptr_t)freel; freel = p; nlive--; }   /* the last holder takes the halves */
      else { p->rc--; copy(a); copy(b); }
      st[sp - 1] = a; push(b); break;
    }
    case P_KEY: push(NUM(rchar(&in))); break;
    case P_EMIT: if (sp < 1) goto under; put(num(st[--sp], "EMIT")); break;
    default: dies("bad code", 0);
    }
    continue;
  under:
    if (rp) die("stack underflow in", &words[rs[rp - 1].w].name); else dies("stack underflow", 0);
  }
}

int main(int argc, char **argv) {
  int stats = 0, ai = 1;
  if (getenv("L0_PAIRS")) maxlive = strtoull(getenv("L0_PAIRS"), 0, 10);
  if (getenv("L0_DEPTH")) maxdepth = strtoull(getenv("L0_DEPTH"), 0, 10);
  if (getenv("L0_OUT")) maxout = strtoull(getenv("L0_OUT"), 0, 10);
  if (ai < argc && !strcmp(argv[ai], "-s")) { stats = 1; ai++; }
  if (ai < argc) {
    FILE *f = fopen(argv[ai], "r");
    if (!f) dies("cannot open", argv[ai]);
    src = (R){ f, 0 };
    if (parse()) in = (R){ f, stdin };   /* after RUN, the rest of the file, then stdin */
    else in = (R){ stdin, 0 };
  } else { src = (R){ stdin, 0 }; parse(); in = src; }
  S m = { 0 };
  for (const char *p = "MAIN"; *p; p++) sadd(&m, (unsigned char)*p);
  int w = find(&m);
  if (w < 0 || words[w].body < 0) dies("no MAIN", 0);
  load();
  run(w);
  fflush(stdout);
  if (stats)
    fprintf(stderr, "l0: %llu operations, %llu calls, %llu pairs made, %llu pair copies, %llu pairs alive at most, %llu numbers unpaired\n",
            nops, ncalls, nmade, ncopies, npeak, nsplit);
  return 0;
}
