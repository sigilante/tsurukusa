#!/usr/bin/env python3
"""Rung 3, steps 6 and 7 (OFFLINE.md): a binding-time analysis for L0, polyvariant by cloning.

    bta.py PROGRAM.fs SPEC > annotated.txt      (a readable dump, for checking)
    bta.py PROGRAM.fs SPEC --enc > ann.txt      (the annotations for tl.fs)

SPEC is a list, separated by spaces if it has any (a word's name may have a comma in it), else by commas:
  WORD             a memo point: WORD becomes a residual word wherever it is called
  CALLER>WORD      a memo point at that call site only (WORD is unfolded elsewhere)
  WORD:i:j         a memo point that takes a row; its static arguments i and j (0 = the
                   deepest) are the row's declared inputs and outputs, for the header
  ROW=a/b/c/d      the subject's words that open a row ( -- R ), push ( R v -- R ), pop
                   ( R -- R v ) and close an empty one ( R -- )
  PAIRS=k          keep pairs apart to depth k (default 0: a pair with a dynamic part is D)

Binding times: S static; D dynamic, one residual stack slot; R the row, the subject's object
stack, which IS the residual stack below every D slot; ('P', a, b) a pair whose parts are known
apart. Each (word, input signature) reached from MAIN is a variant. A fixpoint gives each
variant's outputs. A memo point's outputs are D, or R. SKEY (a subject word, defined as KEY)
reads static input, so it gives S; KEY gives D. At THEN the arms' signatures are joined (S
with D is D). Control dependence is ignored: a static value set under a dynamic IF stays
static, and the specializer checks that both arms agree on it.

The row. Items pushed on it become dynamic. Its width is never known: pop exposes the slot just
above what stays in the row, push gives the lowest slot to it, and both are only residual
shuffles. So: one row at a time (it is not copied, dropped, or joined with anything else); a
word that works on it is also cloned by h, the number of D slots its callers hold (they lie
between the row and its own); and a residual call that takes the row may leave no D slot
behind. The declared widths are trusted here; tsk checks the residual's effects.

analyze(src, spec) returns the annotated, cloned program, which tlmix.py follows; encode()
writes it as text for tl.fs (its docstring gives the format). An entry of the specializer's
stack is one leaf of a binding time, S or not (D and R look alike to it), so pairs are gone
from the annotations: PAIR and UNPAIR of a ('P', a, b) are nothing, and a shuffle moves leaves.
Every residual stack shuffle is worked out here, by breadth-first search over DUP DROP SWAP OVER
ROT, to 10 steps on stacks of at most 7, and with PAIR and UNPAIR too if that fails or a pair
must be built.
  variants: {vname: Variant}
  a plan (k, lifts, code): over the top k entries, lift those at positions lifts (0 = the
    deepest of the k), in that order, then emit code; the lifted ones are dynamic after.
  items:
    ('lit', n)                   ." is a lit and an emit for each character
    ('shuf', p, idx, code)       DUP DROP SWAP OVER ROT on single entries; code is the
                                 residual shuffle
    ('perm', k, idx, code)       the top k entries become those at positions idx (0 = the
                                 deepest of the k); code is the residual shuffle
    ('op', p, n, res, nout, plan)  res 'S': run it; 'D': apply plan (all n operands D), emit p
    ('emitn', plan, k, code, nout)  apply plan, take k entries off, emit code, put nout
                                 dynamic entries on
    ('skey',)  ('key',)  ('emit', bt)
    ('call', vname, memo)
    ('if', flag, then, else, tplan, eplan)   each arm's plan makes its end agree with the join

Refusals (exit with "bta: ..."): a SPEC that names an undefined word, or the
entry as a memo point; an entry that is not ( -- ), a SKEY that is not ( -- c ); ROW= words with other effects than
those above; the row used as a value; IF arms that leave different depths, or of which only one has
the row; a word that leaves more or fewer items than its effect declares; a word that never
returns, or a call of one; a call of a word with no definition; a stack underflow; misuse of the row; more than 4 slots held over the row (a growing h); an unknown
primitive or item; a shuffle the search does not find; a loop of unfolded calls that no static IF can end (endless()).
"""
import os
import sys
from collections import deque, namedtuple

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'rung2'))
from mix import parse  # noqa: E402  (the L0 parser of rung 2's mix.py)

Variant = namedtuple('Variant', 'word sig nout items memo endplan nind hout wi wo')


def refuse(msg):
    raise SystemExit('bta: ' + msg)


# ---------------------------------------------------------------- residual shuffles

def _apply(op, s):
    n = len(s)
    if op == 'DUP' and n:
        return s + (s[-1],)
    if op == 'DROP' and n:
        return s[:-1]
    if op == 'SWAP' and n >= 2:
        return s[:-2] + (s[-1], s[-2])
    if op == 'OVER' and n >= 2:
        return s + (s[-2],)
    if op == 'ROT' and n >= 3:
        return s[:-3] + (s[-2], s[-1], s[-3])
    if op == 'PAIR' and n >= 2:
        return s[:-2] + ((s[-2], s[-1]),)
    if op == 'UNPAIR' and n and isinstance(s[-1], tuple):
        return s[:-1] + s[-1]
    return None


_route = {}
PLAIN = ('SWAP', 'ROT', 'DUP', 'OVER', 'DROP')


def search(start, goal, ops, steps):
    seen, q = {start: ()}, deque([start])
    while q:
        s = q.popleft()
        if s == goal:
            return seen[s]
        if len(seen[s]) >= steps:
            continue
        for op in ops:
            t = _apply(op, s)
            if t is not None and len(t) <= 7 and t not in seen:
                seen[t] = seen[s] + (op,)
                q.append(t)
    return None


def route(start, goal):
    """The shortest code taking the labels start (bottom first) to goal. A label in goal may be
    a pair of labels: that pair is built."""
    # what both have at the bottom need not be touched
    while start and goal and start[0] == goal[0] and start.count(start[0]) == goal.count(goal[0]) == 1:
        start, goal = start[1:], goal[1:]
    key = (start, goal)
    if key not in _route:
        r = None
        if not any(isinstance(g, tuple) for g in goal):
            r = search(start, goal, PLAIN, 10)
        if r is None:
            r = search(start, goal, PLAIN[:2] + ('PAIR', 'UNPAIR') + PLAIN[2:], 12)
        if r is None:
            refuse(f'no shuffle from {start} to {goal}')
        _route[key] = r
    return _route[key]


def plan(bts, want):
    """bts: single binding times of the top entries; want: whether each must be D afterwards.
    The plan over the shortest top segment that holds every entry to lift."""
    lift = [i for i, (b, w) in enumerate(zip(bts, want)) if w and b not in ('D', 'R')]
    if not lift:
        return None
    j = lift[0]
    bts, want = bts[j:], want[j:]
    lifts = tuple(i - j for i in lift)
    labels = tuple(i for i, b in enumerate(bts) if b == 'D')
    goal = tuple(i for i, (b, w) in enumerate(zip(bts, want)) if b == 'D' or (w and b != 'R'))
    return (len(bts), lifts, route(labels + lifts, goal))


# ---------------------------------------------------------------- binding times

SHUF = {'DUP': (1, (0, 0)), 'DROP': (1, ()), 'SWAP': (2, (1, 0)),
        'OVER': (2, (0, 1, 0)), 'ROT': (3, (1, 2, 0))}
OPS = {'+': (2, 1), '-': (2, 1), '*': (2, 1), '=': (2, 1), '<': (2, 1), '/MOD': (2, 2),
       'PAIR': (2, 1), 'UNPAIR': (1, 2)}


def isp(b):
    return isinstance(b, tuple)


def flat(b):
    return flat(b[1]) + flat(b[2]) if isp(b) else (b,)


def flats(bs):
    return tuple(x for b in bs for x in flat(b))


def depth(b):
    return 1 + max(depth(b[1]), depth(b[2])) if isp(b) else 0


def join(a, b):
    if a == b:
        return a
    if isp(a) and isp(b):
        return ('P', join(a[1], b[1]), join(a[2], b[2]))
    if 'R' in flat(a) + flat(b):
        refuse('the row is joined with something else')
    return 'D'


def show(b):
    return '(' + show(b[1]) + show(b[2]) + ')' if isp(b) else b


def nslots(bs):
    return flats(bs).count('D')


class BTA:
    def __init__(self, words, spec, entry='MAIN'):
        self.words, self.entry = words, entry
        self.memo, self.pairs, self.width, self.row, self.maxp = set(), set(), {}, {}, 0
        for m in filter(None, spec):
            if m.startswith('ROW='):
                names = m[4:].split('/')
                self.row = dict(zip(names, ('open', 'push', 'pop', 'close')))
                if len(names) != 4:
                    refuse('ROW= is not four words ( -- R ) ( R v -- R ) ( R -- R v ) ( R -- )')
            elif m.startswith('PAIRS='):
                self.maxp = int(m[6:])
            elif '>' in m:
                self.pairs.add(tuple(m.split('>')))
            else:
                w, *ij = m.split(':')
                self.memo.add(w)
                if ij:
                    self.width[w] = (int(ij[0]), int(ij[1]))
        for w in [*self.memo, *self.row, *(w for p in self.pairs for w in p)]:
            if w not in words:
                refuse(f'SPEC names {w}, which the program does not define')
        if entry not in words or words[entry].ins or words[entry].outs:
            refuse(f'there is no {entry} ( -- )')
        if 'SKEY' in words and (words['SKEY'].ins, words['SKEY'].outs) != (0, 1):
            refuse('SKEY is not ( -- c )')
        effs = [(words[w].ins, words[w].outs) for w in self.row]
        if self.row and effs != [(0, 1), (2, 1), (1, 2), (1, 0)]:
            refuse('ROW= is not four words ( -- R ) ( R v -- R ) ( R -- R v ) ( R -- )')
        if entry in self.memo or any(w == entry for _, w in self.pairs):
            refuse(f'{entry} cannot be a memo point')
        self.rowwords = self.reach_row()
        self.out = {}        # (word, sig, memo, h) -> output signature (None: not known yet)
        self.keyof = {}
        self.final = False   # set while annotating: shuffles are worked out then

    def reach_row(self):
        """The words that use a row word, directly or through a call."""
        def calls(items):
            for it in items:
                if it[0] == 'call':
                    yield it[1]
                elif it[0] == 'if':
                    yield from calls(it[1])
                    yield from calls(it[2])
        callers, todo, res = {}, list(self.row), set()
        for n, w in self.words.items():
            for c in calls(w.body):
                callers.setdefault(c, set()).add(n)
        while todo:
            w = todo.pop()
            for c in callers.get(w, ()):
                if c not in res:
                    res.add(c)
                    todo.append(c)
        return res

    def name(self, key):
        w, sig, memo, h = key
        if w == self.entry and not memo:     # the entry itself has the bare name
            w += '~'
        return w + ('!' if memo else '') + ('~' + ''.join(map(show, sig)) if sig else '') + (f'^{h}' if h else '')

    def route(self, start, goal):
        return route(tuple(start), tuple(goal)) if self.final else ()

    def plan(self, bts, want):
        return plan(list(bts), list(want)) if self.final else None

    def need(self, st, n, what):
        if len(st) < n:
            refuse(f'stack underflow at {what} in {self.cur}')

    # -- moving leaves

    def shuffle(self, p, st, out):
        n, idx = SHUF[p]
        self.need(st, n, p)
        ins = st[len(st) - n:]
        del st[len(st) - n:]
        st.extend(ins[i] for i in idx)
        for i, b in enumerate(ins):
            if 'R' in flat(b) and idx.count(i) != 1:
                refuse(f'{p} of the row in {self.cur}')
        if any(isp(b) for b in ins):
            pos, k = [], 0
            for b in ins:
                m = len(flat(b))
                pos.append(range(k, k + m))
                k += m
            lv = flats(ins)
            sel = [j for i in idx for j in pos[i]]
            out.append(('perm', k, tuple(sel), self.route(
                (j for j in range(k) if lv[j] == 'D'), (j for j in sel if lv[j] == 'D'))))
        else:
            out.append(('shuf', p, idx, self.route(
                (i for i, b in enumerate(ins) if b == 'D'), (i for i in idx if ins[i] == 'D'))))

    def solid(self, ins):
        """Make each of the binding times ins one D slot, on top in order: (plan, code), where
        plan lifts the static leaves and code then builds the pairs."""
        lv = flats(ins)
        if 'R' in lv:
            refuse(f'the row is used as a value in {self.cur}')
        pl = self.plan(lv, [True] * len(lv))
        n = iter(range(len(lv)))

        def lab(b):
            if isp(b):
                x = lab(b[1])
                return (x, lab(b[2]))
            return next(n)
        goal = [lab(b) for b in ins]
        return pl, self.route(range(len(lv)), goal)

    def dynamic(self, ins, p, nout, out):
        """Emit primitive p on the operands ins (already off st)."""
        if 'R' in flats(ins):
            refuse(f'the row is used as a value in {self.cur}')
        if any(isp(b) for b in ins):
            pl, code = self.solid(ins)
            out.append(('emitn', pl, len(flats(ins)), code + (p,), nout))
        elif p == 'EMIT':
            out.append(('emit', ins[0]))
        else:
            out.append(('op', p, len(ins), 'D', nout, self.plan(ins, [True] * len(ins))))

    def settle(self, have, want, out):
        """At the end of an arm (or a residual word): the frame, of binding times have, made
        want. Static leaves are lifted by the returned plan; pairs that must be one slot are
        built first, by an item."""
        if not self.final:
            return None
        if any(isp(a) and not isp(b) for a, b in zip(have, want)):
            lv, goal, sel, lifts, k = [], [], [], [], 0
            for a, b in zip(have, want):
                la = flat(a)
                ids = list(range(k, k + len(la)))
                k += len(la)
                lv += la
                if isp(a) and not isp(b):
                    if b != 'D' or 'R' in la:
                        refuse(f'a pair becomes {show(b)} in {self.cur}')
                    it = iter(ids)

                    def lab(x):
                        if isp(x):
                            y = lab(x[1])
                            return (y, lab(x[2]))
                        return next(it)
                    goal.append(lab(a))
                    lifts += [i for i in ids if lv[i] == 'S']
                    sel.append(ids[0])
                else:
                    goal += [i for i in ids if lv[i] == 'D']
                    sel += ids
            start = [i for i, b in enumerate(lv) if b == 'D'] + lifts
            out.append(('emitn', (k, tuple(lifts), self.route(start, goal)), 0, (), 0))
            out.append(('perm', k, tuple(sel), ()))
            have = [b if isp(a) and not isp(b) else a for a, b in zip(have, want)]
        h, w = flats(have), flats(want)
        return self.plan(h, [y == 'D' for y in w])

    # -- the walk: returns False if the path does not return (yet)

    def items(self, items, st, out):
        for it in items:
            k = it[0]
            if k == 'lit':
                st.append('S')
                out.append(it)
            elif k == 'dotq':         # its characters, one by one
                for c in it[1]:
                    out += [('lit', ord(c)), ('emit', 'S')]
            elif k == 'if':
                self.need(st, 1, 'IF')
                f = st.pop()
                if isp(f) or f == 'R':
                    refuse(f'IF on a pair or the row in {self.cur}')
                a, b, ta, tb = st[:], st[:], [], []
                ra, rb = self.items(it[1], a, ta), self.items(it[2], b, tb)
                if not (ra or rb):
                    return False
                if ra and rb and len(a) != len(b):
                    refuse(f'IF arms leave different depths in {self.cur}')
                m = [join(x, y) for x, y in zip(a, b)] if ra and rb else a if ra else b
                out.append(('if', f, ta, tb, self.settle(a, m, ta), self.settle(b, m, tb)))
                st[:] = m
            elif k == 'prim':
                self.prim(it[1], st, out)
            elif k == 'call':
                if not self.call(it[1], st, out):
                    return False
            else:
                refuse(f'unknown item {it}')
        return True

    def prim(self, p, st, out):
        if p in SHUF:
            return self.shuffle(p, st, out)
        if p == 'KEY':
            st.append('D')
            out.append(('key',))
            return
        if p == 'EMIT':
            self.need(st, 1, p)
            return self.dynamic([st.pop()], p, 0, out)
        if p not in OPS:
            refuse(f'unknown primitive {p}')
        n, m = OPS[p]
        self.need(st, n, p)
        ins = st[len(st) - n:]
        del st[len(st) - n:]
        if p == 'UNPAIR' and isp(ins[0]):
            st.extend(ins[0][1:])
        elif all(b == 'S' for b in ins):
            st.extend('S' * m)
            out.append(('op', p, n, 'S', m, None))
        elif p == 'PAIR' and depth(('P', *ins)) <= self.maxp:
            st.append(('P', *ins))
        else:
            st.extend('D' * m)
            self.dynamic(ins, p, m, out)

    def call(self, w, st, out):
        if w == 'SKEY':
            st.append('S')
            out.append(('skey',))
            return True
        if w in self.row:
            self.rowop(self.row[w], st, out)
            return True
        if w not in self.words:
            refuse(f'{self.cur} calls {w}, which is not defined')
        W = self.words[w]
        self.need(st, W.ins, w)
        args = tuple(st[len(st) - W.ins:])
        del st[len(st) - W.ins:]
        memo = w in self.memo or (self.cur, w) in self.pairs
        h = self.h + nslots(st) if w in self.rowwords else 0
        if w in self.rowwords and 'R' in flats(st):
            refuse(f'{self.cur} keeps the row from {w}, which works on one')
        if memo and w in self.rowwords and h:
            refuse(f'{self.cur} holds {h} slots over the row at its residual call of {w}')
        if h > 4:
            refuse(f'{self.cur} holds {h} slots over the row at its call of {w}')
        key = (w, args, memo, h)
        if key not in self.out:
            self.out[key] = None
            self.changed = True
        self.keyof[self.name(key)] = key
        if self.out[key] is None:
            if self.final:       # the rest of the path, this call with it, would be lost
                refuse(f'{self.cur} calls {w}, which never returns')
            return False
        st.extend(self.out[key])
        out.append(('call', self.name(key), memo))
        return True

    def rowop(self, op, st, out):
        """held: the slots over the row, the callers' (h) then this frame's."""
        if op == 'open':
            if 'R' in flats(st) or self.seen_row:
                refuse(f'a second row is opened in {self.cur}')
            st.append('R')
            out.append(('emitn', None, 0, (), 1))
        elif op == 'close':
            if st.pop() != 'R':
                refuse(f'close of something else in {self.cur}')
            out.append(('emitn', None, 1, (), 0))
        elif op == 'push':
            v = st.pop()
            if not st or st[-1] != 'R':
                refuse(f'push on something else in {self.cur}')
            pl, code = self.solid([v])
            held = [f'h{i}' for i in range(self.h + nslots(st))]
            out.append(('emitn', pl, len(flat(v)), code + self.route(held + ['v'], ['v'] + held), 0))
        else:
            if not st or st[-1] != 'R':
                refuse(f'pop of something else in {self.cur}')
            held = [f'h{i}' for i in range(self.h + nslots(st))]
            st.append('D')
            out.append(('emitn', None, 0, self.route(['v'] + held, held + ['v']), 1))

    def body(self, key):
        w, sig, memo, self.h = key
        self.cur, self.seen_row = w, 'R' in flats(sig)
        st, out = list(sig), []
        if not self.items(self.words[w].body, st, out):
            return None, out, None
        if len(st) != self.words[w].outs:
            refuse(f'{w} leaves {len(st)} items, declares {self.words[w].outs}')
        res = st
        if memo:
            res = ['R' if b == 'R' else 'D' for b in st]
        if memo:
            return res, out, self.settle(st, res, out)
        if self.final and tuple(st) != self.out[key]:
            # S in an early round and a pair in a later one join to D, but the body leaves the pair
            pl = self.settle(st, self.out[key], out)
            if pl:
                out.append(('emitn', pl, 0, (), 0))
        return res, out, None

    def run(self):
        self.out[(self.entry, (), True, 0)] = None
        while True:
            self.changed = False
            for key in list(self.out):
                st = self.body(key)[0]
                old = self.out[key]
                new = old if st is None else tuple(st) if old is None else tuple(map(join, old, st))
                if new != old:
                    self.out[key] = new
                    self.changed = True
            if not self.changed:
                return

    def annotate(self):
        """The variants reached from the entry, after run()."""
        self.run()
        self.final = True
        res, todo = {}, [(self.entry, (), True, 0)]
        while todo:
            key = todo.pop()
            w, sig, memo, h = key
            n = self.entry if key == (self.entry, (), True, 0) else self.name(key)
            if n in res:
                continue
            st, out, endplan = self.body(key)
            if st is None:
                refuse(f'{n} never returns')
            wi = wo = None
            if memo and 'R' in flats(sig):
                if w not in self.width:
                    refuse(f'{w} takes the row: say which arguments are its widths (WORD:i:j)')
                if any(i >= len(sig) or sig[i] != 'S' for i in self.width[w]):
                    refuse(f'the widths of {n} are not static')
                wi, wo = (flats(sig[:i]).count('S') for i in self.width[w])
            res[n] = Variant(w, flats(sig), len(flats(self.out[key])), out, memo, endplan,
                             nslots(sig), nslots(self.out[key]), wi, wo)

            def calls(items):
                for it in items:
                    if it[0] == 'call':
                        todo.append(self.keyof[it[1]])
                    elif it[0] == 'if':
                        calls(it[2])
                        calls(it[3])
            calls(out)
        return res


PCODE = {'DUP': 6, 'DROP': 7, 'SWAP': 8, 'OVER': 9, 'ROT': 10, '+': 11, '-': 12, '*': 13,
         '=': 14, '<': 15, '/MOD': 16, 'PAIR': 17, 'UNPAIR': 18, 'KEY': 19, 'EMIT': 20}


def numbered(variants, entry='MAIN'):
    """The names of the variants, as they are met, variant by variant."""
    names = [entry]

    def meet(items):
        for it in items:
            if it[0] == 'call' and it[1] not in names:
                names.append(it[1])
            elif it[0] == 'if':
                meet(it[2])
                meet(it[3])
    for n in names:
        meet(variants[n].items)
    return names


def endless(variants, entry='MAIN'):
    """A word that is unfolded for ever once it is reached, or None. The specializer ends a body if it ends
    each item; a memo point's call at once; an IF on a dynamic flag if it ends both arms, on a static one if
    it can end either. The variants that are not in the least such set have a call that keeps them out;
    from one to the next, these calls lead into a loop, and the word is on it. (A loop that a static
    IF might end is not found.)"""
    ends, names = set(), numbered(variants, entry)

    def block(items):      # the call that keeps items from ending (the last such), or None
        for it in reversed(items):
            b = None
            if it[0] == 'call' and not it[2] and it[1] not in ends:
                b = it[1]
            elif it[0] == 'if':
                x, y = block(it[2]), block(it[3])
                b = (x and y) if it[1] == 'S' else (y or x)
            if b:
                return b
        return None
    size = -1
    while size != len(ends):
        size = len(ends)
        ends |= {n for n in names if n not in ends and not block(variants[n].items)}
    left = [n for n in names if n not in ends]
    if not left:
        return None
    n = left[0]
    for _ in left:
        n = block(variants[n].items)
    return variants[n].word


def encode(variants, entry='MAIN'):
    """The annotations as text for tl.fs: numbers, N (nil), C (cons) and P (pair), postfix,
    ending with ;. The program is ( variants . memos ): the list of variants, the entry
    first, and the list of ( vid . variant ) for the memo variants (the driver's Trick runs
    over it). A call's vid is the callee's place in the list. A variant is the record ( nin . ( sig . ( nout . ( memo . ( body . ( endplan .
    ( nind . ( hout . ( wi . ( wo . 0 ) ) ) ) ) ) ) ) ) ): nin entries in, sig their binding
    times bottom first (0 S, 1 D or R), nout entries out; for a residual word's header, nind
    and hout, the D slots in and out, and, if it takes the row, wi and wo, 1 + the positions of
    the row's widths among its static inputs (else 0). A plan is ( 0 . 0 ) for none, else
    ( 1 . ( js . codes ) ): js the entries to lift, counted from the top (0 = top), in order,
    then the residual shuffle as primitive codes. Items:
      ( 0 . n ) literal            ( 1 . ( p . codes ) ) shuffle
      ( 2 . ( p . ( res . plan ) ) ) primitive, res 0 static, 1 dynamic
      ( 3 . 0 ) SKEY   ( 4 . 0 ) KEY   ( 5 . bt ) EMIT
      ( 6 . ( vid . memo ) ) call
      ( 7 . ( flag . ( ( then . else ) . ( tplan . eplan ) ) ) ) IF
      ( 8 . ( ( plan . codes ) . ( k . nout ) ) ) plan, k entries off, codes, nout dynamic ones on
      ( 9 . ( ( k . js ) . codes ) ) the top k entries become those js from the top, deepest first"""
    names = numbered(variants, entry)
    vid = {n: i for i, n in enumerate(names)}
    out = []

    def num(n):
        out.append(str(n))

    def pair(f, g):
        f()
        g()
        out.append('P')

    def lst(xs, f):
        for x in xs:
            f(x)
        out.append('N')
        out.extend(['C'] * len(xs))

    def bt(b):
        num(0 if b == 'S' else 1)

    def plan(pl):
        if pl is None:
            return pair(lambda: num(0), lambda: num(0))
        k, lifts, code = pl
        pair(lambda: num(1), lambda: pair(lambda: lst([k - 1 - i for i in lifts], num),
                                          lambda: lst([PCODE[c] for c in code], num)))

    def item(it):
        k = it[0]
        if k == 'lit':
            pair(lambda: num(0), lambda: num(it[1]))
        elif k == 'shuf':
            pair(lambda: num(1), lambda: pair(lambda: num(PCODE[it[1]]),
                                              lambda: lst([PCODE[c] for c in it[3]], num)))
        elif k == 'op':
            _, p, n, res, nout, pl = it
            pair(lambda: num(2), lambda: pair(lambda: num(PCODE[p]),
                                              lambda: pair(lambda: bt(res), lambda: plan(pl))))
        elif k == 'skey':
            pair(lambda: num(3), lambda: num(0))
        elif k == 'key':
            pair(lambda: num(4), lambda: num(0))
        elif k == 'emit':
            pair(lambda: num(5), lambda: bt(it[1]))
        elif k == 'call':
            pair(lambda: num(6), lambda: pair(lambda: num(vid[it[1]]), lambda: num(int(it[2]))))
        elif k == 'if':
            _, flag, th, el, tp, ep = it
            pair(lambda: num(7), lambda: pair(
                lambda: bt(flag),
                lambda: pair(lambda: pair(lambda: lst(th, item), lambda: lst(el, item)),
                             lambda: pair(lambda: plan(tp), lambda: plan(ep)))))
        elif k == 'emitn':
            _, pl, n, code, nout = it
            pair(lambda: num(8), lambda: pair(
                lambda: pair(lambda: plan(pl), lambda: lst([PCODE[c] for c in code], num)),
                lambda: pair(lambda: num(n), lambda: num(nout))))
        elif k == 'perm':
            _, n, idx, code = it
            pair(lambda: num(9), lambda: pair(
                lambda: pair(lambda: num(n), lambda: lst([n - 1 - i for i in idx], num)),
                lambda: lst([PCODE[c] for c in code], num)))
        else:
            raise SystemExit(f'bta: cannot encode {it}')

    def variant(n):
        v = variants[n]
        fields = [lambda: num(len(v.sig)), lambda: lst(v.sig, bt), lambda: num(v.nout),
                  lambda: num(int(v.memo)), lambda: lst(v.items, item), lambda: plan(v.endplan),
                  lambda: num(v.nind), lambda: num(v.hout),
                  lambda: num(0 if v.wi is None else v.wi + 1),
                  lambda: num(0 if v.wo is None else v.wo + 1)]

        def rec(i):
            if i == len(fields):
                return num(0)
            pair(fields[i], lambda: rec(i + 1))
        rec(0)

    memos = [n for n in names if n != entry and variants[n].memo]
    pair(lambda: lst(names, variant),
         lambda: lst(memos, lambda n: pair(lambda: num(vid[n]), lambda: variant(n))))
    return ' '.join(out) + ' ;'


def analyze(src, memo, entry='MAIN'):
    variants = BTA(parse(src), memo, entry).annotate()
    w = endless(variants, entry)
    if w:
        refuse(f'{w} would be unfolded for ever: no static IF ends the loop, and no word on it is a memo point')
    return variants


def points(s):
    return s.split() if ' ' in s else s.split(',')


def main():
    prog, memo = sys.argv[1], points(sys.argv[2]) if len(sys.argv) > 2 else []
    if len(sys.argv) > 3 and sys.argv[3] == '--enc':
        print(encode(analyze(open(prog).read(), memo)))
        return
    for n, v in sorted(analyze(open(prog).read(), memo).items()):
        print(f"{n}: {''.join(v.sig) or '-'} -> {v.nout}{' memo' if v.memo else ''}")
        print('   ', v.items)


if __name__ == '__main__':
    main()
