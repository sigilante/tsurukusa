/* l0: a reference machine for L0, the Forth subset of tsurukusa, that runs L0 source directly.
 *
 * It shares no code with the IVM, Vine or tsk.fs. Its job is to show which of tsurukusa's results
 * belong to the language and which to the net it is compiled to: every L0 tool run here must
 * write what it writes when compiled by tsk and run on the IVM (l0/check.sh). SPEC.md is the
 * semantics it implements; the parser follows tsk.fs's token rules exactly.
 *
 *   l0 [-s] PROGRAM.fs < input      run MAIN of PROGRAM.fs, reading input
 *   l0 [-s] < source                read the program from stdin up to the token RUN, as tsk.fs's
 *                                   interpreter does; the rest of stdin is the program's input
 *
 * -s prints counts to stderr: operations, calls, pairs made, pair copies, the most pairs alive, and how often
 * UNPAIR met a number (which gives the number twice, as on the IVM; SPEC.md).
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

static FILE *src;                      /* where tokens come from */
static FILE *in;                       /* where KEY reads */
static unsigned long long nops, ncalls, nmade, ncopies, nlive, npeak, nsplit;

static void trace(void);
static void die(const char *m, const char *w) {
  fflush(stdout);
  if (w) fprintf(stderr, "l0: %s `%s`\n", m, w); else fprintf(stderr, "l0: %s\n", m);
  trace();
  exit(1);
}

/* ---- pairs, reference-counted (values are immutable and built bottom-up, so no cycles) ---- */
static P *freel;
static P *cell(void) {
  if (!freel) {
    P *b = malloc(sizeof(P) * 65536); if (!b) die("out of memory", 0);
    for (int i = 0; i < 65536; i++) { b[i].a = (V)(uintptr_t)freel; freel = &b[i]; }
  }
  P *p = freel; freel = (P *)(uintptr_t)p->a;
  if (++nlive > npeak) npeak = nlive;
  nmade++; return p;
}
static void rel(V v) {
  while (!ISNUM(v)) {
    P *p = PP(v);
    if (--p->rc) return;
    V a = p->a, b = p->b;
    p->a = (V)(uintptr_t)freel; freel = p; nlive--;
    rel(a); v = b;                     /* lists nest to the right: loop there, recurse on the left */
  }
}
static V copy(V v) { if (!ISNUM(v)) { PP(v)->rc++; ncopies++; } return v; }

/* ---- the program: tokens, words, code ---- */
enum { LIT = 1, CALL, JZ, JMP, RET, STR,
       P_DUP, P_DROP, P_SWAP, P_OVER, P_ROT, P_ADD, P_SUB, P_MUL, P_DIVMOD, P_EQ, P_LT,
       P_PAIR, P_UNPAIR, P_KEY, P_EMIT };
static const char *prims[] = { "DUP", "DROP", "SWAP", "OVER", "ROT", "+", "-", "*", "/MOD", "=", "<",
                               "PAIR", "UNPAIR", "KEY", "EMIT" };

typedef struct { char *name; int ins, outs, body; } W;   /* body: code index, or -1 if not yet defined */
static W *words; static int nwords, capw;
static int64_t *code; static int ncode, capc;
static char *strs; static int nstrs, caps;

static void emit(int64_t x) {
  if (ncode == capc) { capc = capc ? 2 * capc : 4096; code = realloc(code, capc * sizeof *code); }
  code[ncode++] = x;
}
static int find(const char *s) { for (int i = 0; i < nwords; i++) if (!strcmp(words[i].name, s)) return i; return -1; }
static int prim(const char *s) { for (int i = 0; i < 15; i++) if (!strcmp(prims[i], s)) return P_DUP + i; return 0; }

/* A token is a run of characters other than space, tab, CR and LF (tsk.fs's WS?). tok_end is
 * the character that ended it, already read, as tsk.fs's TOKEN leaves it. */
static char tok[4096]; static int tok_end;
static int next_raw(void) {
  int c, n = 0;
  do c = getc(src); while (c == ' ' || c == '\n' || c == '\t' || c == '\r');
  while (c != EOF && c != ' ' && c != '\n' && c != '\t' && c != '\r') {
    if (n < (int)sizeof tok - 1) tok[n++] = c; else die("token too long", 0);
    c = getc(src);
  }
  tok[n] = 0; tok_end = c; return n;
}
/* tsk.fs's NEXT: a "\" token skips the rest of its line, unless a newline ended it. */
static int next(void) {
  for (;;) {
    int n = next_raw();
    if (n == 1 && tok[0] == '\\') {
      if (tok_end != '\n') { int c; do c = getc(src); while (c != '\n' && c != EOF); }
      continue;
    }
    return n;
  }
}
static int number(const char *s, uint32_t *v) {
  if (!*s) return 0;
  uint32_t n = 0;
  for (const char *p = s; *p; p++) { if (*p < '0' || *p > '9') return 0; n = n * 10 + (uint32_t)(*p - '0'); }
  *v = n; return 1;                    /* wrapped modulo 2^32, as tsk.fs's NUMACC */
}

/* A body, up to ; ELSE or THEN (or the end of input): returns which ended it. */
enum { T_SEMI, T_ELSE, T_THEN };
static int body(void) {
  for (;;) {
    if (!next() || !strcmp(tok, ";")) return T_SEMI;
    if (!strcmp(tok, "ELSE")) return T_ELSE;
    if (!strcmp(tok, "THEN")) return T_THEN;
    uint32_t v; int p, w;
    if (!strcmp(tok, "IF")) {
      emit(JZ); int jz = ncode; emit(0);
      int t = body();
      if (t == T_ELSE) {
        emit(JMP); int j = ncode; emit(0);
        code[jz] = ncode;
        if (body() != T_THEN) die("an ELSE arm that does not end with THEN", 0);
        code[j] = ncode;
      } else if (t == T_THEN) code[jz] = ncode;
      else die("an IF that does not end with THEN", 0);
    } else if (!strcmp(tok, "(")) {
      while (next() && strcmp(tok, ")")) ;
    } else if (!strcmp(tok, ".\"")) {  /* the text runs from after the space that ended ." to the next " */
      int start = nstrs, c;
      if (tok_end != EOF)
        while ((c = getc(src)) != '"' && c != EOF) {
          if (nstrs == caps) { caps = caps ? 2 * caps : 4096; strs = realloc(strs, caps); }
          strs[nstrs++] = (char)c;
        }
      emit(STR); emit(start); emit(nstrs - start);
    } else if ((p = prim(tok))) emit(p);   /* a word named like a primitive is never called */
    else if (number(tok, &v)) { emit(LIT); emit(v); }
    else if ((w = find(tok)) >= 0) { emit(CALL); emit(w); }
    else die("unknown word", tok);
  }
}
/* tsk.fs's HEAD: the name, one token taken as "(", then names up to ")", "--" between sides. */
static int head(void) {
  if (!next()) die("a definition with no name", 0);
  int w = find(tok);
  if (w < 0) {
    if (nwords == capw) { capw = capw ? 2 * capw : 256; words = realloc(words, capw * sizeof *words); }
    w = nwords++; words[w].name = strdup(tok); words[w].body = -1; words[w].ins = -1;
  }
  next();
  int ins = 0, outs = 0, side = 0;
  while (next() && strcmp(tok, ")")) {
    if (!strcmp(tok, "--")) side = 1; else if (side) outs++; else ins++;
  }
  if (words[w].ins >= 0 && (words[w].ins != ins || words[w].outs != outs))
    die("defined again with another effect:", words[w].name);
  words[w].ins = ins; words[w].outs = outs;
  return w;
}
static void parse(int until_run) {
  while (next()) {
    if (!strcmp(tok, ":")) {
      int w = head(), start = ncode;
      if (body() != T_SEMI) die("a definition that ends with ELSE or THEN:", words[w].name);
      emit(RET);
      words[w].body = start;           /* a later definition replaces the body for every caller */
    } else if (!strcmp(tok, "DEFER")) head();
    else if (until_run && !strcmp(tok, "RUN")) return;
    else die("outside a definition:", tok);
  }
}

/* ---- I/O: characters are Unicode code points in UTF-8, as the IVM's read_char/print_char ---- */
static uint32_t key(void) {
  int c = getc(in);
  if (c == EOF) return 0xFFFFFFFFu;
  int n = c < 0x80 ? 0 : (c & 0xE0) == 0xC0 ? 1 : (c & 0xF0) == 0xE0 ? 2 : (c & 0xF8) == 0xF0 ? 3 : -1;
  if (n < 0) return 0xFFFD;
  uint32_t v = n ? (uint32_t)(c & (0x3F >> n)) : (uint32_t)c;
  while (n--) { c = getc(in); if (c == EOF || (c & 0xC0) != 0x80) return 0xFFFD; v = v << 6 | (c & 0x3F); }
  return v;
}
static void put(uint32_t c) {
  if (c > 0x10FFFF || (c >= 0xD800 && c < 0xE000)) die("EMIT of a value that is not a character", 0);
  if (c < 0x80) putchar((int)c);
  else if (c < 0x800) { putchar(0xC0 | c >> 6); putchar(0x80 | (c & 0x3F)); }
  else if (c < 0x10000) { putchar(0xE0 | c >> 12); putchar(0x80 | (c >> 6 & 0x3F)); putchar(0x80 | (c & 0x3F)); }
  else { putchar(0xF0 | c >> 18); putchar(0x80 | (c >> 12 & 0x3F)); putchar(0x80 | (c >> 6 & 0x3F)); putchar(0x80 | (c & 0x3F)); }
}

/* ---- running ---- */
static V *st; static long sp, caps_;
typedef struct { long pc, depth; int w; } F;
static F *rs; static long rp, capr;
static void trace(void) {          /* the innermost calls, innermost first */
  for (long i = rp - 1, k = 0; i >= 0 && k < 12; i--, k++) fprintf(stderr, "  in %s\n", words[rs[i].w].name);
}
static void push(V v) { if (sp == caps_) { caps_ = caps_ ? 2 * caps_ : 4096; st = realloc(st, caps_ * sizeof *st); } st[sp++] = v; }
static uint32_t num(V v, const char *op) { if (!ISNUM(v)) die("a pair where a number is needed, at", op); return N(v); }

static void call(int w, long ret) {
  if (words[w].body < 0) die("a word declared but never defined:", words[w].name);
  if (sp < words[w].ins) die("stack underflow on entering", words[w].name);
  if (rp == capr) { capr = capr ? 2 * capr : 4096; rs = realloc(rs, capr * sizeof *rs); }
  rs[rp++] = (F){ ret, sp - words[w].ins, w };
  ncalls++;
}
static void run(int mainw) {
  long pc;
  call(mainw, -1); pc = words[mainw].body;
  for (;;) {
    int64_t op = code[pc++]; nops++;
    V a, b, c;
    switch (op) {
    case LIT: push(NUM(code[pc])); pc++; break;
    case CALL: { int w = (int)code[pc]; call(w, pc + 1); pc = words[w].body; break; }
    case JZ: if (sp < 1) goto under; a = st[--sp]; pc = num(a, "IF") ? pc + 1 : code[pc]; break;
    case JMP: pc = code[pc]; break;
    case RET: {
      F f = rs[--rp];
      if (sp != f.depth + words[f.w].outs) die("a word left a depth other than its effect's:", words[f.w].name);
      if (f.pc < 0) return;
      pc = f.pc; break;
    }
    case STR: { long s = code[pc], n = code[pc + 1]; fwrite(strs + s, 1, n, stdout); pc += 2; break; }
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
      if (!y) die("division by zero", 0);
      st[sp - 2] = NUM(x % y); st[sp - 1] = NUM(x / y); break;
    }
    case P_PAIR: { if (sp < 2) goto under; P *p = cell(); p->a = st[sp - 2]; p->b = st[sp - 1]; p->rc = 1; sp--; st[sp - 1] = (V)(uintptr_t)p; break; }
    case P_UNPAIR: {
      if (sp < 1) goto under;
      c = st[sp - 1];
      if (ISNUM(c)) { nsplit++; push(c); break; }   /* the IVM's rule: a number meeting a pair node is copied into both halves */
      P *p = PP(c); a = p->a; b = p->b;
      if (p->rc == 1) { p->a = (V)(uintptr_t)freel; freel = p; nlive--; }   /* the last holder takes the halves */
      else { p->rc--; copy(a); copy(b); }
      st[sp - 1] = a; push(b); break;
    }
    case P_KEY: push(NUM(key())); break;
    case P_EMIT: if (sp < 1) goto under; put(num(st[--sp], "EMIT")); break;
    default: die("bad code", 0);
    }
    continue;
  under:
    die("stack underflow in", rp ? words[rs[rp - 1].w].name : "MAIN");
  }
}

int main(int argc, char **argv) {
  int stats = 0, ai = 1;
  if (ai < argc && !strcmp(argv[ai], "-s")) { stats = 1; ai++; }
  if (ai < argc) {
    if (!(src = fopen(argv[ai], "r"))) die("cannot open", argv[ai]);
    in = stdin; parse(0); fclose(src);
  } else { src = in = stdin; parse(1); }
  int m = find("MAIN");
  if (m < 0 || words[m].body < 0) die("no MAIN", 0);
  run(m);
  fflush(stdout);
  if (stats)
    fprintf(stderr, "l0: %llu operations, %llu calls, %llu pairs made, %llu pair copies, %llu pairs alive at most, %llu numbers unpaired\n",
            nops, ncalls, nmade, ncopies, npeak, nsplit);
  return 0;
}
