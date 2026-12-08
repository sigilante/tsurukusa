#!/usr/bin/env python3
"""Rung 2 spike, prototype: an online specializer (mix) for L0, written in Python.

Scaffolding, like the Vine seed: it settles the algorithm before mix is written in L0.

    mix.py PROGRAM.fs ENTRY NDYN [INPUT_FILE] > residual.fs

specializes word ENTRY of PROGRAM with all of its NDYN inputs dynamic (unknown until run
time; NDYN must equal ENTRY's input count). If INPUT_FILE is given, its contents are the
first, static, part of the program's input: KEY returns those characters at specialization
time, and is residual once they are used up. `mix.py tsk.fs MAIN 0 STATIC`, with STATIC a
program's source followed by a line RUN, is the first Futamura projection on the rung-1
interpreter.

Output: one residual word per memo key, named WORD-k; the entry is always ENTRY-0. Each is
declared first by a DEFER line, since they may call each other in any order. Effects are
written with placeholder names (`x x -- x`). The output has no MAIN; the caller adds one.
A program whose control is all static is evaluated at specialization time, which can take
as long as running it (or longer).

Abstract values: ('S', n) a static number; ('C', n) a static number computed inside a
dynamic IF (a candidate counter); ('P', a, b) a static pair of abstract values;
('V', v) a dynamic value, held in residual stack slot v.

Policy:
- Every call is unfolded, unless the same (word, static skeleton of its inputs, input
  position) is already being unfolded: then that key becomes a residual word ("memo"), and
  the run restarts. Residual words' output shapes are found by iterating to a fixpoint.
- Generalization: recursion under static control is unfolded; it ends by itself. A call
  reached through a dynamic IF (the ancestor was entered outside that IF) from an ancestor
  call of the same word whose static data has the same structure is generalized if every
  number in which the two keys differ is a counter on at least one side ('C', computed inside
  a dynamic IF): those numbers become dynamic, the generalized key becomes a residual word.
  The innermost such ancestor is used. A 'C' tag stays with the number wherever it is
  copied; keys compare numbers by value, ignoring the tag. Numbers from the program
  (literals, and whatever static code computed outside dynamic IFs, such as a parser's
  output) differ only as 'S' against 'S', so the interpreted program's text stays static.
  That argument assumes the interpreter walks its program representation without computing
  on it under dynamic control, as tsk.fs and toyi.fs do. An interpreter that indexes its
  program with a program counter incremented inside a dynamic IF would have the counter
  generalized and its dispatch left in the residual (the Witchhunter's pc.fs).
- Structure that grows is not generalized. If one word has more than GROWTH (1000) nested
  unfoldings under dynamic control, mix stops with "static data grows in structure". (A
  homeomorphic-embedding test was tried first: as a trigger for refusal rather than for
  generalization it fired on every case, since a small key embeds in almost any larger one.)
- An IF on a dynamic flag becomes a residual IF. Each arm is specialized together with the
  rest of the current word's body, and the two are joined at the word's end: static values
  that differ are lifted to dynamic ones. So code size doubles with each dynamic IF that
  follows another in the same word body.
- The residual stack is tracked as a list of slots. Operands are brought to the top just
  before use: by SWAP/ROT (free in a net) or, from deeper than the third slot, by a roll
  built from PAIR/UNPAIR (one annihilation per level). A slot still referenced elsewhere is
  copied (DUP/OVER, or a pick through PAIR/UNPAIR) rather than moved; a slot no longer
  referenced is dropped. Operands already in order on top stay put; two or three are fetched
  in the cheapest order and then reordered by SWAP/ROT; a first operand copied from depth 2
  is moved up and copied there (ROT DUP).
  That is the default; MIX_LAYOUT (below) arranges whole stacks at once, and at 4 does not
  pass a residual word the slots it only hands back.

Each new memo key restarts the run from scratch, so time grows roughly quadratically with
the number of residual words (the Witchhunter measured 24 s for 10 independent recursive
words, 184 s for 20). A static /MOD by zero is left to run time, as the direct compile does.

Refusals (exit 1 with a message): "static data grows in structure"; "unfolding too deep"
(20000 nested unfoldings: also plain non-terminating static recursion); "no fixpoint" (100
completed passes with output shapes, or MIX_LAYOUT=4's frames, still changing; restarts are not counted); "a residual word reads static input"; "the arms of a dynamic IF read different
amounts of static input".
"""
import sys
import itertools

PRIMS = {'DUP', 'DROP', 'SWAP', 'OVER', 'ROT', '+', '-', '*', '=', '<', '/MOD',
         'PAIR', 'UNPAIR', 'KEY', 'EMIT'}
M32 = 0xFFFFFFFF
NUM = ('S', 'C')
GROWTH = 1000   # nested unfoldings of one word under dynamic control before refusing
# Generalizing structure instead (rung 3's self-application; off unless MIX_GEN_STRUCT is
# set): after this many nested unfoldings (MIX_GEN_STRUCT=1 means 200).
_gs = __import__('os').environ.get('MIX_GEN_STRUCT', '')
GEN_STRUCT = 0 if not _gs else 200 if _gs == '1' else int(_gs)
# Join the arms of a dynamic IF at its THEN, when they agree on everything static, and
# specialize the rest of the body once, instead of each arm with the rest (off unless
# MIX_JOIN_THEN=1). Sequences of such IFs then cost code in proportion to their number, not
# 2 to its power. (Joining at every THEN lost the first projection on tsk.fs, whose IF-N
# picks the arm's static items inside the IF and runs them after THEN.)
JOIN_THEN = bool(__import__('os').environ.get('MIX_JOIN_THEN'))
# MIX_CPS=M (rung 3, step 5): bounded continuation copying. A dynamic IF whose arms end a
# word in states that differ in something static is not joined at that word's end: the caller
# runs the rest of its body once per arm (a Fork), so a callee's static result survives the
# return ("the Trick" in the subject then holds). Forks with more than M leaves, and every
# fork at the end of a residual word, are joined as before. 0 (default): join at the end of
# the word, as before.
CPS = int(__import__('os').environ.get('MIX_CPS', 0))
# MIX_STATIC_EOF=1: the static input is the whole input; KEY past its end is EOF, statically.
STATIC_EOF = bool(__import__('os').environ.get('MIX_STATIC_EOF'))
# MIX_DYN_LEN=L (rung 3): the dynamic input is exactly L characters, then MIX_DYN_TAIL
# (static), then EOF (static). KEY within the L is residual, and its value is known to be a
# character in MIX_DYN_CHARS=lo,hi (default 0,255): = and < against a static number outside
# that range decide statically. For the second projection, with the program's length known.
_dl = __import__('os').environ.get('MIX_DYN_LEN')
DYN_LEN = int(_dl) if _dl else None
DYN_LO, DYN_HI = map(int, __import__('os').environ.get('MIX_DYN_CHARS', '0,255').split(','))
DYN_TAIL = __import__('os').environ.get('MIX_DYN_TAIL', '')
# MIX_LAYOUT=1 (rung 3, step 9): arrange many slots at once (perm_code) where that is cheaper. 2: also let a join keep
# the order its slots already have in one of the arms. 3: also leave a slot both arms return
# unchanged where it is. 4: also the frame rule: a residual word is not passed a slot it
# only hands back, or never looks at; the caller keeps it (Mix.frame). The entry is passed all. 0 (the default): each
# slot not already in place is rolled up in turn. Above 4 is as 4.
LAYOUT = int(__import__('os').environ.get('MIX_LAYOUT') or 0)
# MIX_JOIN_SHARE=1 (rung 3): at a join, positions that hold the same pair of values (this
# in one arm, that in the other) become one value, as in anti-unification: an inner mix's
# slot number, kept both on its stack and in its list of slots, stays one number.
JOIN_SHARE = bool(__import__('os').environ.get('MIX_JOIN_SHARE'))
# MIX_DIV (rung 3, step 4): a division of the subject, as an offline outer mix would have it.
# "WORD:i" names argument i of WORD (0 = the deepest), "WORD:i.f" field f of that argument
# (a record ( f0 . ( f1 . ... ) )), "WORD:i.f.g" field g of that field, and so on. At a call of WORD under dynamic control those parts are
# dynamic in the key, and the call becomes a residual word, as offline.py forces its points.
DIV = {}
for _d in filter(None, __import__('os').environ.get('MIX_DIV', '').split(',')):
    _w, _, _p = _d.partition(':')
    _i, *_f = _p.split('.')
    DIV.setdefault(_w, []).append((int(_i), tuple(int(x) for x in _f)))
# MIX_DEEP: nested unfoldings before refusing (default 20,000; a static reader recurses once per token).
DEEP = int(__import__('os').environ.get('MIX_DEEP', 20000))
# MIX_DIV_GO_ON=1 (any value but the empty one; rung 3, step 7): a key the division forces is entered and the pass goes on,
# instead of starting again. The call is residual because of what it is, not because of an
# open unfolding that should have been, so nothing done so far in the pass is wrong by more than
# another pass mends (one always follows). A restart per key costs time quadratic in the keys.
DIV_GO_ON = bool(__import__('os').environ.get('MIX_DIV_GO_ON'))
TRACE = bool(__import__('os').environ.get('MIX_TRACE'))   # progress lines on stderr
T0 = __import__('time').time()


# ---------------------------------------------------------------- parsing

def tokenize(src):
    toks, i, n = [], 0, len(src)
    while i < n:
        if src[i].isspace():
            i += 1
            continue
        j = i
        while j < n and not src[j].isspace():
            j += 1
        t = src[i:j]
        if t == '\\':
            while j < n and src[j] != '\n':
                j += 1
        elif t == '(':
            k = src.index(')', j)
            toks.append(('effect', src[j:k].split()))
            j = k + 1
        elif t == '."':
            k = src.index('"', j + 1)
            toks.append(('dotq', src[j + 1:k]))
            j = k + 1
        else:
            toks.append(('tok', t))
        i = j
    return toks


class Word:
    def __init__(self, name, ins, outs, body):
        self.name, self.ins, self.outs, self.body = name, ins, outs, body


def effect_counts(e):
    k = e.index('--')
    return k, len(e) - k - 1


def parse(src):
    toks = tokenize(src)
    words, pos = {}, 0

    def body(stop):
        nonlocal pos
        items = []
        while True:
            kind, t = toks[pos]
            pos += 1
            if kind == 'effect':
                continue
            if kind == 'dotq':
                items.append(('dotq', t))
            elif t in stop:
                return items, t
            elif t == 'IF':
                th, end = body(('ELSE', 'THEN'))
                el = []
                if end == 'ELSE':
                    el, _ = body(('THEN',))
                items.append(('if', th, el))
            elif t.isdigit():
                items.append(('lit', int(t) & M32))
            elif t in PRIMS:
                items.append(('prim', t))
            else:
                items.append(('call', t))

    while pos < len(toks):
        kind, t = toks[pos]
        pos += 1
        if t == 'DEFER':
            pos += 2
        elif t == ':':
            name = toks[pos][1]
            ins, outs = effect_counts(toks[pos + 1][1])
            pos += 2
            b, _ = body((';',))
            words[name] = Word(name, ins, outs, b)
        else:
            raise SystemExit(f'unexpected {t}')
    return words


# ---------------------------------------------------------------- abstract values

_skel = {}
_shape = {}
# The three identity caches (_skel, _norm, _shape) keep every value they have seen alive, so
# a long run (rung 3's toy self-application) grew past 4 GB on them alone. Each is cleared when
# it reaches CACHE_MAX entries; they are pure memo tables, so clearing changes no result.
CACHE_MAX = int(__import__('os').environ.get('MIX_CACHE_MAX', 200000))


def _put(cache, k, v):
    if len(cache) >= CACHE_MAX:
        cache.clear()
    cache[k] = v


def skel(v):
    """v with its dynamic leaves forgotten. A fully static value is returned as itself, so
    keys share structure and compare by identity where they can."""
    if v[0] in NUM:
        return v
    if v[0] == 'V':
        return VSK
    hit = _skel.get(id(v))
    if hit is not None and hit[0] is v:
        return hit[1]
    a, b = skel(v[1]), skel(v[2])
    r = v if (a is v[1] and b is v[2]) else ('P', a, b)
    _put(_skel, id(v), (v, r))
    return r


VSK = ('V',)


def gen_path(sk, path):
    """sk with the part at path made dynamic (MIX_DIV): () is sk itself, (f, ...) is the
    part at path[1:] of field f of the record sk describes. Where sk has no such field (it is
    not a pair that far), sk is returned unchanged."""
    if not path:
        return VSK
    f, rest = path[0], path[1:]
    if sk[0] != 'P':
        return VSK if f == 0 and not rest else sk
    if f == 0:
        return ('P', gen_path(sk[1], rest), sk[2])
    return ('P', sk[1], gen_path(sk[2], (f - 1,) + rest))


def leaves(v, out):
    """The dynamic leaves of v, in canonical order: right to left, so that a list cell
    (1 . (head . tail)) lays out its tail first and its head on top. The interpreter's
    object stack, a list with its top first, then keeps its order on the residual stack.
    (Left to right put the object stack upside down, and every access to its top needed a
    roll: the Witchhunter's four.fs.) Every traversal that lays out slots uses this order."""
    if v[0] == 'V':
        out.append(v[1])
    elif v[0] == 'P' and skel(v) is not v:     # a fully static pair has no leaves
        leaves(v[2], out)
        leaves(v[1], out)
    return out


def instantiate(sk, fresh):
    if sk[0] in NUM:
        return sk
    if sk[0] == 'P':
        return ('P', instantiate(sk[1], fresh), instantiate(sk[2], fresh))
    return ('V', next(fresh))


def join_skel(a, b):
    if a == b:
        return a
    if a[0] == 'P' and b[0] == 'P':
        return ('P', join_skel(a[1], b[1]), join_skel(a[2], b[2]))
    return ('V',)


_norm = {}


def norm(sk):
    """A skeleton's identity: static numbers compared by value, whatever their origin."""
    if sk[0] == 'C':
        return ('S', sk[1])
    if sk[0] != 'P':
        return sk
    hit = _norm.get(id(sk))
    if hit is not None and hit[0] is sk:
        return hit[1]
    a, b = norm(sk[1]), norm(sk[2])
    r = sk if (a is sk[1] and b is sk[2]) else ('P', a, b)
    _put(_norm, id(sk), (sk, r))
    return r


def norm_key(key):
    return (key[0], tuple(norm(s) for s in key[1]), key[2])


def shape_of(sk):
    if sk[0] in NUM:
        return '#'
    if sk[0] == 'V':
        return 'V'
    hit = _shape.get(id(sk))
    if hit is not None and hit[0] is sk:
        return hit[1]
    r = ('P', shape_of(sk[1]), shape_of(sk[2]))
    _put(_shape, id(sk), (sk, r))
    return r


def msg(a, k):
    """Generalize k against its ancestor a (same shape): numbers that differ become dynamic
    if they are counters ('C'). None if a number from the program differs."""
    if a[0] in NUM:
        if a[1] == k[1]:
            return ('S', k[1])
        return VSK if 'C' in (a[0], k[0]) else None
    if a[0] == 'P':
        l, r = msg(a[1], k[1]), msg(a[2], k[2])
        return None if l is None or r is None else ('P', l, r)
    return VSK


def gen_struct_n(a, k, strict=True):
    """The common skeleton of a and k, and how many dynamic leaves it introduced: equal parts
    kept, counters ('C') that differ and parts whose structure differs made dynamic. Strict:
    None if a number from the program differs (as msg), when k did not grow out of a; not
    strict, that number is made dynamic too (L0 data tags its structure with numbers: a list
    that grew differs from its ancestor in a tag, NIL's 0 against a cell's 1)."""
    if a is k or a == k:
        return k, 0
    if a[0] in NUM and k[0] in NUM:
        if a[1] == k[1]:
            return ('S', k[1]), 0
        return ((VSK, 1) if 'C' in (a[0], k[0]) or not strict else None)
    if a[0] == 'P' and k[0] == 'P':
        l, r = gen_struct_n(a[1], k[1], strict), gen_struct_n(a[2], k[2], strict)
        if l is None or r is None:
            return None
        return ('P', l[0], r[0]), l[1] + r[1]
    return VSK, 1


def matches(g, k):
    """Does memo skeleton g cover call skeleton k (g's dynamic parts may be static in k)?"""
    if g[0] == 'V':
        return True
    if g[0] in NUM:
        return k[0] in NUM and k[1] == g[1]
    return k[0] == 'P' and matches(g[1], k[1]) and matches(g[2], k[2])


def call_reqs(v, g, out):
    """The residual arguments for value v passed as memo skeleton g."""
    if g[0] == 'V':
        out.append(('lit', v[1]) if v[0] in NUM else ('var', v[1]) if v[0] == 'V' else ('build', v))
    elif g[0] == 'P':
        call_reqs(v[2], g[2], out)
        call_reqs(v[1], g[1], out)
    return out


def call_vals(v, g, out):
    """The values that call_reqs asks for, in its order."""
    if g[0] == 'V':
        out.append(v)
    elif g[0] == 'P':
        call_vals(v[2], g[2], out)
        call_vals(v[1], g[1], out)


class Restart(Exception):
    pass


class Bottom(Exception):
    pass


class Touched(Exception):
    """A residual word uses slots it was thought only to hand back (MIX_LAYOUT=4)."""


# ---------------------------------------------------------------- residual code

def roll(d):
    """Bring the slot at depth d (0 = top) to the top."""
    if d == 0:
        return []
    if d == 1:
        return ['SWAP']
    if d == 2:
        return ['ROT']
    return ['PAIR'] + roll(d - 1) + ['SWAP', 'UNPAIR', 'ROT']


def unroll(d):
    """Move the top slot down to depth d."""
    if d == 0:
        return []
    if d == 1:
        return ['SWAP']
    if d == 2:
        return ['ROT', 'ROT']
    return ['ROT', 'ROT', 'PAIR', 'SWAP'] + unroll(d - 1) + ['UNPAIR']


def pick(d):
    """Copy the slot at depth d to the top."""
    if d == 0:
        return ['DUP']
    if d == 1:
        return ['OVER']
    # PAIR the top two, so the slot is one shallower; copy it; put the pair back under it.
    return ['PAIR'] + pick(d - 1) + ['SWAP', 'UNPAIR', 'ROT']


def reorder(n, perm):
    """Free shuffles (SWAP, ROT) turning the top n slots, holding items perm[0..n-1] bottom
    first, into items 0..n-1 bottom first. n <= 3."""
    start, goal = tuple(perm), tuple(range(n))
    ops = {'SWAP': lambda t: t[:-2] + (t[-1], t[-2]),
           'ROT': lambda t: (t[1], t[2], t[0]) if len(t) == 3 else None}
    seen, frontier = {start: []}, [start]
    while frontier and goal not in seen:
        nxt = []
        for t in frontier:
            for name, f in ops.items():
                u = f(t)
                if u is not None and u not in seen:
                    seen[u] = seen[t] + [name]
                    nxt.append(u)
        frontier = nxt
    return seen[goal]


def move(d, e):
    """Move the slot at depth d to depth e; the others keep their order."""
    if d == e:
        return []
    if d >= 2 and e >= 2:
        return ['PAIR'] + move(d - 1, e - 1) + ['UNPAIR']
    if e < 2:
        return roll(d) + ['SWAP'] * e
    return ['SWAP'] * d + unroll(e)


def weight(code):
    """What a shuffle costs, for comparing two: each PAIR (it meets an UNPAIR), DUP and OVER
    counts 10, so that its length (text only: SWAP and ROT are free in a net) breaks ties."""
    return 10 * sum(t in ('PAIR', 'DUP', 'OVER') for t in code) + len(code)


def tidy(code):
    """Cancel neighbours that undo each other."""
    out = []
    for t in code:
        out.append(t)
        while True:
            if out[-2:] in (['UNPAIR', 'PAIR'], ['PAIR', 'UNPAIR'], ['SWAP', 'SWAP']):
                del out[-2:]
            elif out[-3:] == ['ROT', 'ROT', 'ROT']:
                del out[-3:]
            else:
                break
    return out


_perm = {}


def perm_code(perm):
    """Shuffles after which slot i (0 = bottom) holds what slot perm[i] held. Slots at the
    bottom already in place are left out. Of the rest, up to three are reordered by SWAP and
    ROT; of more, a longest increasing subsequence stays and the others move one by one, in the
    cheapest of four orders. Cached in _perm."""
    k = 0
    while k < len(perm) and perm[k] == k:
        k += 1
    perm = tuple(p - k for p in perm[k:])
    n = len(perm)
    if n <= 1:
        return []
    if perm in _perm:
        return _perm[perm]
    if n <= 3:
        start = [perm.index(j) for j in range(n)]
        _perm[perm] = reorder(n, start)
        return _perm[perm]
    # cur: the slots by their place in the goal, bottom first; sort it
    cur0 = [perm.index(j) for j in range(n)]
    best = [[x] for x in cur0]
    for i in range(n):
        for j in range(i):
            if cur0[j] < cur0[i] and len(best[j]) + 1 > len(best[i]):
                best[i] = best[j] + [cur0[i]]
    stay = set(max(best, key=len))
    movers = [x for x in cur0 if x not in stay]
    codes = []
    for order in (movers, movers[::-1], sorted(movers), sorted(movers, reverse=True)):
        cur, fixed, code = list(cur0), set(stay), []
        for x in order:
            i = cur.index(x)
            rest = cur[:i] + cur[i + 1:]
            # right above the largest fixed slot that belongs below x, as high as allowed
            lo = max([q + 1 for q, y in enumerate(rest) if y in fixed and y < x], default=0)
            hi = min([q for q, y in enumerate(rest) if y in fixed and y > x], default=len(rest))
            q = min(range(lo, hi + 1), key=lambda q: (weight(move(n - 1 - i, n - 1 - q)), -q))
            code += move(n - 1 - i, n - 1 - q)
            cur = rest[:q] + [x] + rest[q:]
            fixed.add(x)
        assert cur == sorted(cur)
        codes.append(tidy(code))
    _perm[perm] = min(codes, key=weight)
    return _perm[perm]


class Fork:
    """The result of a dynamic IF not yet joined (MIX_CPS): st is the state at the IF (its
    flag consumed), a and b the arms' results (State, Fork, or None for bottom)."""
    __slots__ = ('st', 'a', 'b')

    def __init__(self, st, a, b):
        self.st, self.a, self.b = st, a, b


def fork_leaves(r, out):
    if isinstance(r, Fork):
        fork_leaves(r.a, out)
        fork_leaves(r.b, out)
    elif r is not None:
        out.append(r)
    return out


class State:
    """The abstract host stack, the residual stack (slot names, bottom first), and code."""

    def __init__(self, ast, res, code, inp):
        self.ast, self.res, self.code, self.inp = ast, res, code, inp

    def copy(self):
        return State(list(self.ast), list(self.res), list(self.code), self.inp)

    def refs(self, extra=()):
        c = {}
        for v in self.ast:
            for x in leaves(v, []):
                c[x] = c.get(x, 0) + 1
        for x in extra:
            c[x] = c.get(x, 0) + 1
        return c

    def emit(self, *toks):
        self.code.extend(toks)

    def gc(self):
        live = self.refs()
        while True:
            dead = [i for i, s in enumerate(self.res) if s not in live]
            if not dead:
                return
            i = dead[-1]
            d = len(self.res) - 1 - i
            self.emit(*roll(d), 'DROP')
            self.res.pop(i)

    def place(self, reqs, fresh, keep=()):
        """Bring reqs to the top, in order (see place1), emitting the code; returns how many.
        With MIX_LAYOUT, the cheaper (weight) of place1's way and place2's."""
        if not LAYOUT:
            return self.place1(reqs, fresh, keep)
        one = State(self.ast, list(self.res), [], self.inp)
        all_ = State(self.ast, list(self.res), [], self.inp)
        n = one.place1(reqs, fresh, keep)
        assert all_.place2(reqs, keep) == n
        best = min(one, all_, key=lambda s: weight(s.code))
        self.res = best.res
        self.code.extend(best.code)
        return n

    def place2(self, reqs, keep=()):
        """As place1: first the operands that must be made (pairs built, slots copied,
        literals) on top, then one permutation of the whole stack."""
        flat = []
        for r in reqs:
            flat += leaves(r[1], []) if r[0] == 'build' else [r[1]] if r[0] == 'var' else []
        left = self.refs(flat + list(keep))
        item = [None] * len(reqs)

        def fetch(v, tag):
            d = len(self.res) - 1 - self.res.index(v)
            left[v] -= 1
            if left[v]:
                self.emit(*pick(d))
            else:
                self.emit(*roll(d))
                self.res.remove(v)
            self.res.append(tag)

        def build(p, tag):
            if p[0] in NUM:
                self.emit(str(p[1]))
                self.res.append(tag)
            elif p[0] == 'V':
                fetch(p[1], tag)
            else:
                build(p[1], tag + (0,))
                build(p[2], tag + (1,))
                self.emit('PAIR')
                self.res[-2:] = [tag]
        for j, r in enumerate(reqs):
            if r[0] == 'build':
                item[j] = ('new', j)
                build(r[1], item[j])
        for j, r in enumerate(reqs):
            if r[0] == 'var':
                if left[r[1]] > 1:
                    item[j] = ('new', j)
                    fetch(r[1], item[j])
                else:
                    left[r[1]] -= 1
                    item[j] = r[1]
        for j, r in enumerate(reqs):
            if r[0] == 'lit':
                item[j] = ('new', j)
                self.emit(str(r[1]))
                self.res.append(item[j])
        moved = set(item)
        goal = [x for x in self.res if x not in moved] + item
        at = {x: i for i, x in enumerate(self.res)}
        assert len(at) == len(self.res) == len(goal)
        self.emit(*perm_code(tuple(at[x] for x in goal)))
        self.res = goal[:len(goal) - len(reqs)] + [q[1] if q[0] == 'var' else x
                                                   for q, x in zip(reqs, item)]
        return len(reqs)

    def place1(self, reqs, fresh, keep=()):
        """Bring reqs (('var', v) | ('lit', n) | ('build', P)) to the top, in order.
        A var still wanted afterwards (in ast, in later reqs, or in keep) is copied."""
        flat = []

        def flatten(r):
            if r[0] == 'build':
                for x in leaves(r[1], []):
                    flat.append(x)
            elif r[0] == 'var':
                flat.append(r[1])
        for r in reqs:
            flatten(r)
        remaining = self.refs(list(flat) + list(keep))
        # Operands already in order, right above every slot that stays, are left where they
        # are: only the rest are moved, by rolls, on top of them. (Without this, a word with
        # four or more live dynamic values paid PAIR/UNPAIR rolls on every call: the
        # Witchhunter's four.fs, 531 interactions against 305 compiled directly.)
        rem = dict(remaining)
        moves = []
        for r in reqs:
            if r[0] == 'var':
                rem[r[1]] -= 1
                moves.append(rem[r[1]] == 0)
            else:
                moves.append(False)
        moved = {r[1] for r, m in zip(reqs, moves) if m}
        stay = [x for x in self.res if x not in moved]
        fixed = 0
        if self.res[:len(stay)] == stay:
            above = self.res[len(stay):]
            while (fixed < len(reqs) and fixed < len(above) and moves[fixed]
                   and above[fixed] == reqs[fixed][1]):
                fixed += 1
        for r in reqs[:fixed]:
            remaining[r[1]] -= 1
        placed = 0

        def one(r):
            nonlocal placed
            if r[0] == 'lit':
                self.emit(str(r[1]))
                self.res.append(('lit', next(fresh)))
                placed += 1
            elif r[0] == 'var':
                v = r[1]
                region = len(self.res) - placed
                i = max(k for k in range(region) if self.res[k] == v)
                d = len(self.res) - 1 - i
                remaining[v] -= 1
                if remaining[v] > 0 and d >= 2 and placed == 0 and fixed == 0 and v not in keep:
                    # Nothing placed yet, and no operand already in place on top: move the
                    # slot up (free for depth 2) and copy it there, as `ROT DUP`, rather than
                    # copy it from below with PAIR/UNPAIR. (With an operand in place on top,
                    # the move put the slot above it, and the operation took the slot twice:
                    # `ROT DUP =` in rung 3's self-application compared a value with itself.)
                    # Never a slot of keep: settle needs keep in place at the bottom, and a
                    # join builds its state on that layout (below MIX_LAYOUT=2; rung 3, step 4b: a kept slot moved
                    # above two others, and the compiler read the wrong slots after the join).
                    self.emit(*roll(d), 'DUP')
                    self.res.append(self.res.pop(i))
                    self.res.append(v)
                elif remaining[v] > 0:
                    self.emit(*pick(d))
                    self.res.append(v)
                else:
                    self.emit(*roll(d))
                    self.res.append(self.res.pop(i))
                placed += 1
            else:
                build(r[1])

        def build(p):
            nonlocal placed
            if p[0] in NUM:
                one(('lit', p[1]))
            elif p[0] == 'V':
                one(('var', p[1]))
            else:
                build(p[1])
                build(p[2])
                self.emit('PAIR')
                self.res.pop()
                placed -= 1
        # Two or three plain operands may be cheaper to fetch in another order (a copy from
        # depth 0 or 1 is a DUP or OVER; deeper ones pay PAIR/UNPAIR): fetch them in the
        # cheapest order, then reorder them with SWAP and ROT, which cost nothing in nets.
        # The direct order wins ties. (counter.fs's `OVER OVER SWAP <`: fetched in the
        # order `<` wants, the second copy came from depth 2.)
        seg = reqs[fixed:]
        perm = tuple(range(len(seg)))
        if 2 <= len(seg) <= 3 and all(r[0] in ('var', 'lit') for r in seg):
            def cost(order):
                res, rem, c, k = list(self.res), dict(remaining), 0, 0
                for j in order:
                    r = seg[j]
                    if r[0] == 'lit':
                        res.append(None)
                    else:
                        i = max(x for x in range(len(res) - k) if res[x] == r[1])
                        d = len(res) - 1 - i
                        rem[r[1]] -= 1
                        if rem[r[1]] > 0 and d >= 2 and k == 0 and fixed == 0 and r[1] not in keep:
                            c += roll(d).count('PAIR') + 1
                            res.append(res.pop(i))
                            res.append(r[1])
                        elif rem[r[1]] > 0:
                            c += sum(t in ('PAIR', 'DUP', 'OVER') for t in pick(d))
                            res.append(r[1])
                        else:
                            c += roll(d).count('PAIR')
                            res.append(res.pop(i))
                    k += 1
                return c
            perm = min(itertools.permutations(range(len(seg))), key=cost)
        for j in perm:
            one(seg[j])
        if list(perm) != sorted(perm):
            n = len(seg)
            self.emit(*reorder(n, perm))
            top = self.res[-n:]
            self.res[-n:] = [top[perm.index(j)] for j in range(n)]
        return fixed + placed

    def consume(self, n):
        del self.res[len(self.res) - n:]


def req_of(v):
    return ('lit', v[1]) if v[0] in NUM else ('var', v[1]) if v[0] == 'V' else ('build', v)


# ---------------------------------------------------------------- the specializer

class Mix:
    def __init__(self, words, inp=''):
        self.words = words
        self.input = inp
        self.dyn = 0           # how many dynamic IFs we are inside
        self.memo = set()      # keys that become residual words
        self.shapes = {}       # key -> out skeleton (list), learned by iteration
        # MIX_LAYOUT=4: key -> (held, thru). held: the parameters (by place among the leaves)
        # the word neither uses nor changes, so is not passed; it only shrinks. thru: for each
        # dynamic leaf of the outputs, the held parameter it is, or None for a real result.
        self.frame = {}
        self.held = {}         # key -> held as known so far, kept when a Bottom or Restart
                               # ends the word's specialization before its frame is made
        self.watch = None      # in a watching run (spec_def), the slots used so far
        self.names = {}        # key -> residual word name
        self.defs = {}         # name -> (ins, outs, code)
        self.fresh = itertools.count()
        self.chars = set()
        self.unfolding = []
        self.unf_by = {}       # (name, inp) -> its entries of unfolding, in order (for call)
        self.saw_bottom = False
        self.generalized = 0

    def note(self, item, st):
        """Called before each item is specialized; a no-op here. spike/rung3/trace.py
        overrides it to record the decisions mix makes at each program point."""

    def _push(self, key, nk):
        self.unf_by.setdefault((key[0], key[2]), []).append((key, self.dyn, nk))

    def _pop(self, key):
        self.unf_by[(key[0], key[2])].pop()

    def name_of(self, key):
        if key not in self.names:
            self.names[key] = f'{key[0]}-{len(self.names)}'.replace('?', 'Q')
        return self.names[key]

    # -- one word specialized as a residual definition
    def spec_def(self, key):
        w = self.words[key[0]]
        args = [instantiate(sk, self.fresh) for sk in key[1]]
        params = [x for a in args for x in leaves(a, [])]
        if LAYOUT < 4 or key == self.root:      # the entry's caller passes all its inputs
            return self.spec_body(key, w, args, params, frozenset())
        while True:
            held = self.held.get(key, frozenset(range(len(params))))
            try:
                return self.spec_body(key, w, args, params, held)
            except Touched as e:
                # The word uses a slot it was not passed. Run it once more, passed everything
                # and only watching, to find all such slots at once: a run per slot took the
                # tsk compiler past two hours. The watching run's code is thrown away
                # (keys and wanted words it meets are kept: the real run meets them too).
                self.watch = set(e.args[0])
                try:
                    self.spec_body(key, w, args, params, frozenset())
                finally:
                    used, self.watch = self.watch, None
                    self.held[key] = frozenset(i for i in held if params[i] not in used)
                    assert self.held[key] < held        # so this loop ends
                    self.changed = True

    def use(self, st, reqs):
        """MIX_LAYOUT=4: reqs are about to be used. Refuse (Touched) a slot this word is not
        passed; in a watching run, note the slots instead."""
        if LAYOUT < 4:
            return
        need = {x for q in reqs if q[0] != 'lit'
                for x in (leaves(q[1], []) if q[0] == 'build' else [q[1]])}
        if self.watch is not None:
            self.watch |= need
        elif not need <= set(st.res):
            raise Touched(need - set(st.res))

    def spec_body(self, key, w, args, params, held):
        params_in = [x for i, x in enumerate(params) if i not in held]
        st = State(list(args), list(params_in), [], key[2])
        self.unfolding.append((key, self.dyn))
        self._push(key, norm_key(key))
        try:
            st = self.join_tree(self.seq(w.body, st, 0, w.outs), 0, w.outs)
        finally:
            self.unfolding.pop()
            self._pop(key)
        if key != self.root and st.inp != key[2]:
            raise SystemExit(f'{key[0]}: a residual word reads static input')
        outs = st.ast
        shape = [skel(o) for o in outs]
        old = self.shapes.get(key)
        if old is not None:
            shape = [join_skel(a, b) for a, b in zip(old, shape)]
        reqs = self.lift_reqs(outs, shape)
        if self.watch is not None:
            # a parameter handed back whole is not used
            mine = set(params)
            self.use(st, [q for q in reqs if not (q[0] == 'var' and q[1] in mine)])
            return
        if LAYOUT > 3:
            at = {params[i]: i for i in held}
            thru = [at.get(q[1]) if q[0] == 'var' else None for q in reqs]
            reqs = [q for q, i in zip(reqs, thru) if i is None]
            self.use(st, reqs)
        if old != shape:        # after use: a word with a shape has a frame (call needs both)
            self.shapes[key] = shape
            self.changed = True
        n = self.settle(st, [], reqs)
        if LAYOUT > 3 and self.frame.get(key) != (held, thru):
            self.frame[key] = (held, thru)
            self.changed = True
        self.defs[self.name_of(key)] = (len(params_in), n, st.code)

    def settle(self, st, keep, reqs):
        """End a body: leave exactly keep (slots, in order, at the bottom) and then reqs."""
        st.ast = []
        want = set(keep)
        for r in reqs:
            if r[0] == 'var':
                want.add(r[1])
            elif r[0] == 'build':
                want |= set(leaves(r[1], []))
        while True:
            dead = [i for i, s in enumerate(st.res) if s not in want]
            if not dead:
                break
            i = dead[-1]
            st.emit(*roll(len(st.res) - 1 - i), 'DROP')
            st.res.pop(i)
        if st.res[:len(keep)] == list(keep):
            n = st.place(reqs, self.fresh, keep=keep)
            assert len(st.res) == len(keep) + n and st.res[:len(keep)] == list(keep), (st.res, keep, n)
        else:
            n = st.place([('var', s) for s in keep] + reqs, self.fresh) - len(keep)
            assert len(st.res) == len(keep) + n and st.res[:len(keep)] == list(keep), (st.res, keep, n)
        return n

    def lift_reqs(self, outs, shape, other=None):
        # other: the other arm's values; with JOIN_SHARE a pair of values seen before is
        # not lifted again, and with MIX_LAYOUT=3 a slot that is the same in both is not lifted.
        reqs, seen = [], set()

        def go(v, sk, w):
            if sk[0] in NUM:
                return
            if sk[0] == 'P' and v[0] == 'P':
                go(v[2], sk[2], w[2] if w is not None else None)
                go(v[1], sk[1], w[1] if w is not None else None)
                return
            if w is not None:
                if LAYOUT > 2 and v == w and v[0] == 'V' or JOIN_SHARE and (v, w) in seen:
                    return
                seen.add((v, w))
            reqs.append(req_of(v))
        for i, (v, sk) in enumerate(zip(outs, shape)):
            go(v, sk, other[i] if other is not None else None)
        return reqs

    # -- a sequence of items: the rest of a word's body. base: the depth of ast below the
    # word's inputs; outs: how many values the word leaves.
    def seq(self, items, st, base, outs):
        for idx, it in enumerate(items):
            self.note(it, st)
            kind = it[0]
            if kind == 'lit':
                st.ast.append(('S', it[1]))
            elif kind == 'dotq':
                st.emit(f'." {it[1]}"')
            elif kind == 'prim':
                self.prim(it[1], st)
            elif kind == 'call':
                r = self.call(it[1], st)
                if r is not None:
                    return self.cont(r, items[idx + 1:], base, outs)
            elif kind == 'if':
                f = st.ast.pop()
                rest = items[idx + 1:]
                if f[0] in NUM:
                    return self.seq((it[1] if f[1] else it[2]) + rest, st, base, outs)
                self.use(st, [req_of(f)])
                n = st.place([req_of(f)], self.fresh)
                st.consume(n)
                st.gc()
                if JOIN_THEN:
                    # Join at THEN when the arms agree on everything static, so the rest is
                    # specialized once and loses nothing; else each arm takes the rest.
                    st2 = self.dyn_if(it[1], it[2], st.copy(), None, outs, then_join=True)
                    if st2 is not None:
                        return self.seq(rest, st2, base, outs)
                return self.dyn_if(it[1] + rest, it[2] + rest, st, base, outs)
            else:
                raise SystemExit(f'bad item {it}')
        return st

    def dyn_if(self, then, els, st, base, outs, then_join=False):
        arms = []
        self.dyn += 1
        try:
            for arm in (then, els):
                try:
                    arms.append(self.seq(arm, st.copy(), base, outs))
                except Bottom:
                    arms.append(None)
                    self.saw_bottom = True
        finally:
            self.dyn -= 1
        a, b = arms
        if then_join and (isinstance(a, Fork) or isinstance(b, Fork)):
            return None
        if CPS and not then_join:
            if a is None and b is None:
                raise Bottom()
            return self.bound(Fork(st, a, b) if a is not None and b is not None else a or b,
                              base, outs)
        return self.join2(st, a, b, base, outs, then_join)

    def join2(self, st, a, b, base, outs, then_join=False):
        """Join the arms a and b of a dynamic IF taken in state st (the end of dyn_if)."""
        if a is not None and b is not None and a.inp != b.inp:
            raise SystemExit('the arms of a dynamic IF read different amounts of static input')
        if a is None and b is None:
            raise Bottom()
        if a is None or b is None:
            return a or b
        if then_join and ([norm(skel(x)) for x in a.ast] != [norm(skel(x)) for x in b.ast]
                          or a.inp != b.inp):
            return None
        if base is None:
            # Joining at THEN: the part of the stack identical in both arms stays as it is.
            base = 0
            while base < min(len(a.ast), len(b.ast)) and a.ast[base] == b.ast[base]:
                base += 1
            beneath = a.ast[:base]
        else:
            beneath = st.ast[:base]
            assert a.ast[:base] == beneath and b.ast[:base] == beneath
        oa, ob = a.ast[base:], b.ast[base:]
        shape = [join_skel(skel(x), skel(y)) for x, y in zip(oa, ob)]
        under = set(x for v in beneath for x in leaves(v, []))
        if LAYOUT > 2:
            def same(sk, x, y):
                if sk[0] == 'P':
                    same(sk[1], x[1], y[1])
                    same(sk[2], x[2], y[2])
                elif sk[0] == 'V' and x == y and x[0] == 'V':
                    under.add(x[1])
            for q in zip(shape, oa, ob):
                same(*q)
        keep = [s for s in st.res if s in under]
        ra, rb = (self.lift_reqs(outv, shape, oth if JOIN_SHARE or LAYOUT > 2 else None)
                  for outv, oth in ((oa, ob), (ob, oa)))
        order = None
        if LAYOUT > 1:
            order = self.join_order(a, b, [('var', x) for x in keep], ra, rb)
        else:
            self.settle(a, keep, ra)
            self.settle(b, keep, rb)
        assert len(a.res) == len(b.res)
        jv = [next(self.fresh) for _ in range(len(a.res) - len(keep))]
        res = keep + jv
        if order:
            res = [res[i] for i in order]
        it = iter(jv)

        def inst(sk, x, y):
            if sk[0] in NUM:
                return sk
            if sk[0] == 'P':
                r = inst(sk[2], x[2], y[2])
                return ('P', inst(sk[1], x[1], y[1]), r)
            if LAYOUT > 2 and x == y and x[0] == 'V':
                return x
            if JOIN_SHARE:
                if (x, y) in shared:
                    return ('V', shared[(x, y)])
                v = shared[(x, y)] = next(it)
            else:
                v = next(it)
            # MIX_DYN_LEN: a character joined with a character is a character
            if x[0] == 'V' and y[0] == 'V' and x[1] in self.chars and y[1] in self.chars:
                self.chars.add(v)
            return ('V', v)
        shared = {}
        outv = [inst(sk, x, y) for sk, x, y in zip(shape, oa, ob)]
        k = len(st.code)
        code = st.code + ['IF'] + a.code[k:] + ['ELSE'] + b.code[k:] + ['THEN']
        return State(list(beneath) + outv, res, code, a.inp)

    def join_order(self, a, b, keep, ra, rb):
        """Settle both arms on one order of their slots (keep, then the results), and return it.
        Any order will do: the cheapest of the plain one and the one each arm already has.
        The arms are changed in place: their code ends settled, their ast empty."""
        self.use(a, ra)
        self.use(b, rb)
        ra, rb = keep + ra, keep + rb
        orders = [list(range(len(ra)))]
        for arm, reqs in ((a, ra), (b, rb)):
            at, first = {x: i for i, x in enumerate(arm.res)}, {}
            for i, q in enumerate(reqs):
                if q[0] == 'var':
                    first.setdefault(q[1], i)
            orders.append(sorted(range(len(reqs)), key=lambda i: (
                at[reqs[i][1]] if reqs[i][0] == 'var' and first[reqs[i][1]] == i else len(at), i)))
        best = None
        for o in orders:
            t = [State([], list(arm.res), [], arm.inp) for arm in (a, b)]
            for arm, reqs in zip(t, (ra, rb)):
                self.settle(arm, [], [reqs[i] for i in o])
            w = sum(weight(x.code) for x in t)
            if best is None or w < best[0]:
                best = (w, o, t)
        for arm, t in zip((a, b), best[2]):
            arm.ast, arm.res = [], t.res
            arm.code.extend(t.code)
        return best[1]

    def prim(self, p, st):
        a = st.ast
        if p == 'DUP':
            a.append(a[-1])
        elif p == 'DROP':
            a.pop()
            st.gc()
        elif p == 'SWAP':
            a[-1], a[-2] = a[-2], a[-1]
        elif p == 'OVER':
            a.append(a[-2])
        elif p == 'ROT':
            a.append(a.pop(-3))
        elif p == 'PAIR':
            y = a.pop()
            x = a.pop()
            a.append(('P', x, y))
        elif p == 'UNPAIR':
            x = a.pop()
            if x[0] == 'P':
                a.extend([x[1], x[2]])
            else:
                self.residual(st, [x], 'UNPAIR', 2)
        elif p in ('+', '-', '*', '=', '<', '/MOD'):
            y = a.pop()
            x = a.pop()
            if DYN_LEN is not None and p in ('=', '<') and self._char_cmp(x, y, p, a):
                pass
            elif JOIN_SHARE and x[0] == 'V' and x == y and p in ('=', '<', '-'):
                # one slot against itself (MIX_JOIN_SHARE keeps slots shared)
                a.append(('C' if self.dyn else 'S', {'=': 1, '<': 0, '-': 0}[p]))
                st.gc()
            elif x[0] in NUM and y[0] in NUM and not (p == '/MOD' and y[1] == 0):
                u, v = x[1], y[1]
                if p == '/MOD':
                    t = 'C' if self.dyn else 'S'
                    a.extend([(t, u % v), (t, u // v)])
                else:
                    r = {'+': u + v, '-': u - v, '*': u * v, '=': int(u == v), '<': int(u < v)}[p]
                    a.append(('C' if self.dyn else 'S', r & M32))
            else:
                self.residual(st, [x, y], p, 2 if p == '/MOD' else 1)
        elif p == 'EMIT':
            self.residual(st, [a.pop()], 'EMIT', 0)
        elif p == 'KEY':
            if st.inp < len(self.input):
                a.append(('S', ord(self.input[st.inp])))
                st.inp += 1
            elif DYN_LEN is not None and st.inp < len(self.input) + DYN_LEN:
                st.inp += 1
                self.residual(st, [], 'KEY', 1)
                self.chars.add(st.ast[-1][1])
            elif DYN_LEN is not None and st.inp < len(self.input) + DYN_LEN + len(DYN_TAIL):
                a.append(('S', ord(DYN_TAIL[st.inp - len(self.input) - DYN_LEN])))
                st.inp += 1
            elif STATIC_EOF or DYN_LEN is not None:
                a.append(('S', 4294967295))
            else:
                self.residual(st, [], 'KEY', 1)

    def _char_cmp(self, x, y, p, a):
        # a character (DYN_LO..DYN_HI) against a static number outside that range: static
        ch = self.chars
        t = 'C' if self.dyn else 'S'
        if x[0] == 'V' and x[1] in ch and y[0] in NUM and not DYN_LO <= y[1] <= DYN_HI:
            r = 0 if p == '=' else int(DYN_HI < y[1])          # c = s ; c < s
        elif y[0] == 'V' and y[1] in ch and x[0] in NUM and not DYN_LO <= x[1] <= DYN_HI:
            r = 0 if p == '=' else int(x[1] < DYN_LO)          # s = c ; s < c
        else:
            return False
        a.append((t, r))
        return True

    def residual(self, st, operands, tok, nout):
        self.use(st, [req_of(x) for x in operands])
        n = st.place([req_of(x) for x in operands], self.fresh)
        st.emit(tok)
        st.consume(n)
        for _ in range(nout):
            v = next(self.fresh)
            st.res.append(v)
            st.ast.append(('V', v))
        st.gc()

    def find_memo(self, key):
        if len(self.memo) != getattr(self, '_mnlen', -1):
            self._mnames, self._mnlen = {g[0] for g in self.memo}, len(self.memo)
        if key[0] not in self._mnames:
            return None
        n = norm_key(key)
        if n in self.memo:
            return n
        if self.dyn == 0:
            # Under static control a generalization is never reused: it would make static data
            # dynamic where nothing forced it (rung 3: the parser's REV of its last token,
            # matched against the REVONTO generalized for READ-ALL's dynamic input).
            return None
        cands = [g for g in self.memo if g[0] == key[0] and g[2] == key[2]
                 and len(g[1]) == len(key[1])
                 and all(matches(a, b) for a, b in zip(g[1], key[1]))]
        return min(cands, key=repr) if cands else None   # deterministic

    def call(self, name, st):
        w = self.words[name]
        args = st.ast[len(st.ast) - w.ins:]
        key = (name, tuple(skel(x) for x in args), st.inp)
        if name in DIV and self.dyn:
            sk = list(key[1])
            for i, f in DIV[name]:
                sk[i] = gen_path(sk[i], f)
            gk = norm_key((name, tuple(sk), key[2]))
            if gk not in self.memo:
                self.memo.add(gk)
                self.why = 'div'
                if not DIV_GO_ON:
                    raise Restart()
                self.changed = True
        g = self.find_memo(key)
        if g is not None:
            self.wanted[g] = None
            if g not in self.shapes:
                raise Bottom()
            del st.ast[len(st.ast) - w.ins:]
            reqs = []
            for a, sk in zip(args, g[1]):
                call_reqs(a, sk, reqs)
            back = None
            if LAYOUT > 3:
                held, thru = self.frame[g]
                vals = []
                for a, sk in zip(args, g[1]):
                    call_vals(a, sk, vals)
                reqs = [q for i, q in enumerate(reqs) if i not in held]
                back = iter([None if i is None else vals[i] for i in thru])
                # what comes back is still wanted while the arguments are placed
                low = len(st.ast)
                st.ast.extend(vals[i] for i in thru if i is not None)
            self.use(st, reqs)
            n = st.place(reqs, self.fresh)
            if LAYOUT > 3:
                del st.ast[low:]
            st.emit(self.name_of(g))
            st.consume(n)
            for sk in self.shapes[g]:
                st.ast.append(self.inst_out(sk, st, back))
            st.gc()
            return
        nk = norm_key(key)
        # The open unfoldings of name at this input position. Along the stack dyn never
        # decreases, so under static control (dyn 0) none was entered under a dynamic IF
        # from here, and the checks below that look only at those can be skipped.
        open_ = self.unf_by.get((name, key[2]), ())
        same = [(u, d) for u, d, _ in open_] if self.dyn else []
        # Rung 3 (MIX_GEN_STRUCT=1): after GEN_STRUCT nested unfoldings of one word under
        # dynamic control, generalize instead of refusing: arguments whose shape differs from
        # the nearest such unfolding's become wholly dynamic, and the call is memoized.
        under = [u for u, d in same if d < self.dyn]
        if GEN_STRUCT and len(under) > GEN_STRUCT:
            # Only against an ancestor this call grew out of (no number from the program
            # differs: gen_struct_n), and of those the nearest in content (fewest new dynamic
            # leaves): a word that nests for many reasons (mix.fs's SEQ, once per item of
            # every body it specializes) is generalized only where it repeats, and only in
            # what grows.
            best = None
            # Past 4 times as deep with no such ancestor, any ancestor will do.
            for strict in ((True, False) if len(under) > 4 * GEN_STRUCT else (True,)):
                for u in under:
                    pairs = [gen_struct_n(a, b, strict) for a, b in zip(u[1], key[1])]
                    if any(x is None for x in pairs):
                        continue
                    n = sum(c for _, c in pairs)
                    if best is None or n < best[0]:
                        best = (n, tuple(g for g, _ in pairs))
                if best:
                    break
            gen = best[1] if best else None
            g = (name, gen, key[2])
            if gen is not None and g not in self.memo:
                self.memo.add(g)
                self.why = 'gen_struct'
                self.generalized += 1
                raise Restart()
        if len(same) > GROWTH and sum(1 for _, d in same if d < self.dyn) > GROWTH:
            raise SystemExit(f'{name}: more than {GROWTH} nested unfoldings under dynamic '
                             'control: static data grows in structure, and generalizing '
                             'structure is not implemented')
        if any(n == nk for _, _, n in open_):
            self.memo.add(nk)
            self.why = 'repeat'
            raise Restart()
        ks = None
        for u, d in reversed(same):
            if d >= self.dyn:      # not reached through a dynamic IF from u: static control
                continue
            ks = ks or tuple(map(shape_of, key[1]))
            if tuple(map(shape_of, u[1])) != ks:
                continue
            gen = [msg(a, b) for a, b in zip(u[1], key[1])]
            if all(x is not None for x in gen):
                self.memo.add((name, tuple(gen), key[2]))
                self.why = 'msg'
                self.generalized += 1
                raise Restart()
        if len(self.unfolding) > DEEP:
            raise SystemExit('unfolding too deep: generalization needed')
        self.unfolding.append((key, self.dyn))
        self._push(key, nk)
        try:
            base = len(st.ast) - w.ins
            st2 = self.seq(w.body, st, base, w.outs)
        finally:
            self.unfolding.pop()
            self._pop(key)
        if isinstance(st2, Fork):
            # A fork whose leaves agree on everything static loses nothing by joining here.
            ls = fork_leaves(st2, [])
            k0 = ([norm(skel(x)) for x in ls[0].ast], ls[0].inp)
            if all(([norm(skel(x)) for x in l.ast], l.inp) == k0 for l in ls[1:]):
                st2 = self.join_tree(st2, base, w.outs)
            else:
                return st2
        st.ast, st.res, st.code = st2.ast, st2.res, st2.code
        return None

    # -- MIX_CPS: forks
    def join_tree(self, r, base, outs):
        if not isinstance(r, Fork):
            return r
        a = self.join_tree(r.a, base, outs)
        b = self.join_tree(r.b, base, outs)
        if a is None and b is None:
            raise Bottom()
        return self.join2(r.st, a, b, base, outs)

    def bound(self, r, base, outs):
        if isinstance(r, Fork) and len(fork_leaves(r, [])) > CPS:
            return self.join_tree(r, base, outs)
        return r

    def cont(self, r, rest, base, outs):
        """Run rest once per leaf of the fork r (each under the dynamic IFs above it)."""
        def go(r):
            if r is None:
                return None
            if not isinstance(r, Fork):
                return self.seq(rest, r, base, outs)
            self.dyn += 1
            try:
                a, b = safe(r.a), safe(r.b)
            finally:
                self.dyn -= 1
            if a is None and b is None:
                raise Bottom()
            return Fork(r.st, a, b) if a is not None and b is not None else a or b

        def safe(x):
            try:
                return go(x)
            except Bottom:
                self.saw_bottom = True
                return None
        return self.bound(go(r), base, outs)

    def inst_out(self, sk, st, back=None):
        # back: for each dynamic leaf, the caller's own value if the word was not passed it
        if sk[0] in NUM:
            return sk
        if sk[0] == 'P':
            r = self.inst_out(sk[2], st, back)
            return ('P', self.inst_out(sk[1], st, back), r)
        x = next(back) if back is not None else None
        if x is not None:
            return x
        v = next(self.fresh)
        st.res.append(v)
        return ('V', v)

    # -- the driver: iterate until no new memo keys, no shape changes, no bottoms
    def run(self, entry, ndyn):
        w = self.words[entry]
        assert ndyn == w.ins, 'spike: all of ENTRY\'s inputs are dynamic'
        root = (entry, tuple(('V',) for _ in range(ndyn)), 0)
        self.root = root
        self.name_of(root)
        self.memo.add(root)
        passes = 0          # completed passes; restarts (each adds a memo key) are not counted
        restarts = 0
        while passes < 100:
            self.changed = False
            self.saw_bottom = False
            self.defs = {}
            self.wanted = {root: None}      # a dict, not a set: name_of numbers new words in
                                            # its order, and a set's changes with the hash seed
            try:
                done = set()
                while True:
                    todo = sorted((k for k in self.wanted if k not in done), key=self.name_of)
                    if not todo:
                        break
                    for k in todo:
                        done.add(k)
                        try:
                            self.spec_def(k)
                        except Bottom:
                            self.saw_bottom = True
            except Restart:
                restarts += 1
                if TRACE:
                    for k in self.memo - getattr(self, '_seen', set()):
                        print(f'trace:   new key ({getattr(self, "why", "?")}) {k[0]} inp {k[2]} args {repr(k[1])}',
                              file=sys.stderr, flush=True)
                    self._seen = set(self.memo)
                    print(f'trace: restart {restarts} pass {passes} memo {len(self.memo)} '
                          f'defs {len(self.defs)} t {__import__("time").time()-T0:.0f}s',
                          file=sys.stderr, flush=True)
                continue
            passes += 1
            if TRACE:
                print(f'trace: pass {passes} memo {len(self.memo)} defs {len(self.defs)} '
                      f'changed {self.changed} bottom {self.saw_bottom}', file=sys.stderr, flush=True)
            if not self.changed and not self.saw_bottom:
                self.restarts = restarts
                return root, passes - 1
        raise SystemExit('no fixpoint after 100 passes (output shapes, or MIX_LAYOUT=4\'s frames, still changing)')


def render(mix, root):
    lines = []
    order = sorted(mix.defs, key=lambda n: (n != mix.name_of(root), n))
    for name in reversed(order):
        ins, outs, code = mix.defs[name]
        eff = ' '.join(['x'] * ins) + ' -- ' + ' '.join(['x'] * outs)
        lines.append(f': {name} ( {eff.strip()} ) ' + ' '.join(code) + ' ;')
    return lines


def main():
    src = open(sys.argv[1]).read()
    entry, ndyn = sys.argv[2], int(sys.argv[3])
    inp = open(sys.argv[4]).read() if len(sys.argv) > 4 else ''
    mix = Mix(parse(src), inp)
    if TRACE:      # every 60 s: the unfolding stack, run-length compressed
        import threading, time
        def dump():
            while True:
                time.sleep(60)
                st, rl = [(k[0], d) for k, d in list(mix.unfolding)], []
                for w in st:
                    if rl and rl[-1][0] == w:
                        rl[-1][1] += 1
                    else:
                        rl.append([w, 1])
                print(f'trace: t {time.time()-T0:.0f}s depth {len(st)} dyn {mix.dyn} '
                      f'memo {len(mix.memo)} stack ' +
                      ' '.join(f'{w}/{d}' + (f'*{n}' if n > 1 else '') for (w, d), n in rl),
                      file=sys.stderr, flush=True)
        threading.Thread(target=dump, daemon=True).start()
    root, iters = mix.run(entry, ndyn)
    # residual words may call each other in any order: declare them first
    for name in mix.defs:
        ins, outs, _ = mix.defs[name]
        eff = (' '.join(['x'] * ins) + ' -- ' + ' '.join(['x'] * outs)).strip()
        print(f'DEFER {name} ( {eff} )')
    for line in render(mix, root):
        print(line)
    print(f'\\ mix: {iters + 1} passes, {mix.restarts} restarts, {len(mix.memo)} memo keys, '
          f'{mix.generalized} generalizations', file=sys.stderr)


if __name__ == '__main__':
    import threading
    sys.setrecursionlimit(1000000)
    threading.stack_size(1 << 29)
    status = []

    def run():
        try:
            main()
            status.append(0)
        except SystemExit as e:          # a refusal: in a thread it would be silent
            if e.code not in (None, 0):
                print(f'mix: {e.code}', file=sys.stderr)
            status.append(1 if e.code not in (None, 0) else 0)
    t = threading.Thread(target=run)
    t.start()
    t.join()
    sys.exit(status[0] if status else 1)
