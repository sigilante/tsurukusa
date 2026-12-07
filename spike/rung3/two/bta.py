#!/usr/bin/env python3
"""Rung 3, step 6 (OFFLINE.md): a binding-time analysis for L0, polyvariant by cloning.

    bta.py PROGRAM.fs MEMO,WORDS > annotated.txt      (a readable dump, for checking)

Values are S (static) or D (dynamic); there is no partially static structure. Each (word,
input signature) reached from MAIN is a variant. A fixpoint gives each variant's output
signature. Words named as memo points become residual words: their outputs are all D. SKEY
(a subject word, defined as KEY) reads static input, so it gives S; KEY gives D. A primitive
with a D operand is D. At THEN the arms' signatures are joined (S with D is D). Control
dependence is ignored: a static value set under a dynamic IF stays static, and the
specializer checks that both arms agree on it.

annotate() returns the annotated, cloned program, which tlmix.py follows. Every residual
stack shuffle is worked out here, since binding times are known at every point; the
specializer only lifts static values and emits fixed tokens.
  variants: {vname: (word, sig, outsig, items, memo, endplan)}
  a plan (k, lifts, code): over the top k entries, lift those at positions lifts (0 = the
    deepest of the k), in that order, then emit code (a residual shuffle); they are D after.
  items:
    ('lit', n)
    ('shuf', p, idx, code)       DUP DROP SWAP OVER ROT; idx maps outputs to inputs; code is
                                 the residual shuffle of the D entries
    ('op', p, n, res, nout, plan)  res 'S': run it; 'D': apply plan (all n operands D), emit p
    ('skey',)  ('key',)  ('emit', bt)  ('dotq', s)
    ('call', vname, memo)
    ('if', flag, then, else, tplan, eplan)   each arm's plan makes its end agree with the join
  endplan: for a residual word, the plan that makes all its outputs D.
"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'rung2'))
from mix import parse  # noqa: E402  (the L0 parser of rung 2's mix.py)
from collections import deque  # noqa: E402


def _apply(op, s):
    if op == 'DUP' and s:
        return s + (s[-1],)
    if op == 'DROP' and s:
        return s[:-1]
    if op == 'SWAP' and len(s) >= 2:
        return s[:-2] + (s[-1], s[-2])
    if op == 'OVER' and len(s) >= 2:
        return s + (s[-2],)
    if op == 'ROT' and len(s) >= 3:
        return s[:-3] + (s[-2], s[-1], s[-3])
    return None


_route = {}


def route(start, goal):
    """The shortest sequence of DUP DROP SWAP OVER ROT taking the labels start (bottom
    first) to goal."""
    key = (start, goal)
    if key in _route:
        return _route[key]
    seen, q = {start: []}, deque([start])
    while q:
        s = q.popleft()
        if s == goal:
            _route[key] = tuple(seen[s])
            return _route[key]
        if len(seen[s]) >= 10:
            continue
        for op in ('SWAP', 'ROT', 'DUP', 'OVER', 'DROP'):
            t = _apply(op, s)
            if t is not None and len(t) <= 7 and t not in seen:
                seen[t] = seen[s] + [op]
                q.append(t)
    raise SystemExit(f'bta: no shuffle from {start} to {goal}')


def plan(bts, want):
    """bts: binding times of the top entries; want: whether each must be D afterwards. The
    plan over the shortest top segment that holds every entry to lift."""
    lift = [i for i, (b, w) in enumerate(zip(bts, want)) if w and b != 'D']
    if not lift:
        return None
    j = lift[0]
    bts, want = bts[j:], want[j:]
    lifts = tuple(i - j for i in lift)
    labels = tuple(i for i, b in enumerate(bts) if b == 'D')
    goal = tuple(i for i, (b, w) in enumerate(zip(bts, want)) if b == 'D' or w)
    return (len(bts), lifts, route(labels + lifts, goal))

SHUF = {'DUP': (1, (0, 0)), 'DROP': (1, ()), 'SWAP': (2, (1, 0)),
        'OVER': (2, (0, 1, 0)), 'ROT': (3, (1, 2, 0))}
OPS = {'+': (2, 1), '-': (2, 1), '*': (2, 1), '=': (2, 1), '<': (2, 1), '/MOD': (2, 2),
       'PAIR': (2, 1), 'UNPAIR': (1, 2)}


def join(a, b):
    if a is None:
        return b
    if b is None:
        return a
    return 'D' if 'D' in (a, b) else 'S'


def opres(bts):
    if 'D' in bts:
        return 'D'
    if None in bts:
        return None
    return 'S'


def vname(w, sig):
    return w + '~' + ''.join(sig) if sig else w


class BTA:
    def __init__(self, words, memo, entry='MAIN'):
        self.words, self.memo, self.entry = words, set(memo), entry
        self.out = {}        # (word, sig) -> output signature (None: not known yet)
        self.final = False   # set while annotating: plans are worked out then

    def variant(self, w, sig):
        sig = tuple('S' if b is None else b for b in sig)
        key = (w, sig)
        if key not in self.out:
            W = self.words[w]
            self.out[key] = ('D',) * W.outs if w in self.memo else (None,) * W.outs
            self.changed = True
        return key

    def items(self, items, st, out):
        for it in items:
            k = it[0]
            if k == 'lit':
                st.append('S')
                out.append(it)
            elif k == 'dotq':
                out.append(it)
            elif k == 'if':
                f = st.pop()
                a, b = st[:], st[:]
                ta, tb = [], []
                self.items(it[1], a, ta)
                self.items(it[2], b, tb)
                if len(a) != len(b):
                    raise SystemExit('bta: IF arms leave different depths')
                m = [join(x, y) for x, y in zip(a, b)]
                want = [x == 'D' for x in m]
                fin = self.final
                out.append(('if', 'S' if f is None else f, ta, tb,
                            plan(a, want) if fin else None, plan(b, want) if fin else None))
                st[:] = m
            elif k == 'prim':
                p = it[1]
                if p in SHUF:
                    n, idx = SHUF[p]
                    ins = st[len(st) - n:]
                    del st[len(st) - n:]
                    st.extend(ins[i] for i in idx)
                    labels = tuple(i for i, b in enumerate(ins) if b == 'D')
                    goal = tuple(idx[j] for j, b in enumerate(st[len(st) - len(idx):]) if b == 'D') if idx else ()
                    out.append(('shuf', p, idx, route(labels, goal) if self.final else ()))
                elif p in OPS:
                    n, m = OPS[p]
                    ins = st[len(st) - n:]
                    del st[len(st) - n:]
                    r = opres(ins)
                    st.extend([r] * m)
                    r = 'S' if r is None else r
                    pl = plan(ins, [True] * n) if r == 'D' and self.final else None
                    out.append(('op', p, n, r, m, pl))
                elif p == 'KEY':
                    st.append('D')
                    out.append(('key',))
                elif p == 'EMIT':
                    out.append(('emit', st.pop()))
                else:
                    raise SystemExit(f'bta: unknown primitive {p}')
            elif k == 'call':
                w = it[1]
                if w == 'SKEY':
                    st.append('S')
                    out.append(('skey',))
                    continue
                W = self.words[w]
                args = tuple(st[len(st) - W.ins:]) if W.ins else ()
                del st[len(st) - W.ins:]
                key = self.variant(w, args)
                st.extend(self.out[key])
                out.append(('call', vname(*key), w in self.memo))
            else:
                raise SystemExit(f'bta: unknown item {it}')

    def body(self, key):
        w, sig = key
        st = list(sig)
        out = []
        self.items(self.words[w].body, st, out)
        if len(st) != self.words[w].outs:
            raise SystemExit(f'bta: {w} leaves {len(st)} items, declares {self.words[w].outs}')
        return st, out

    def run(self):
        self.variant(self.entry, ())
        while True:
            self.changed = False
            for key in list(self.out):
                st, _ = self.body(key)
                if key[0] in self.memo or key[0] == self.entry:
                    continue
                new = tuple(join(o, r) for o, r in zip(self.out[key], st))
                if new != self.out[key]:
                    self.out[key] = new
                    self.changed = True
            if not self.changed:
                return

    def annotate(self):
        """The variants reached from the entry, after run(): {vname: (word, sig, outsig,
        items, memo)}."""
        self.run()
        self.final = True
        res, todo = {}, [(self.entry, ())]
        while todo:
            key = todo.pop()
            n = vname(*key)
            if n in res:
                continue
            st, out = self.body(key)
            memo = key[0] in self.memo or key[0] == self.entry
            endst = ['S' if b is None else b for b in st]
            endplan = plan(endst, [True] * len(endst)) if memo else None
            res[n] = (key[0], key[1], tuple('S' if b is None else b for b in self.out[key]),
                      out, memo, endplan)

            def calls(items):
                for it in items:
                    if it[0] == 'call':
                        w, _, s = it[1].partition('~')
                        todo.append((w, tuple(s)))
                    elif it[0] == 'if':
                        calls(it[2])
                        calls(it[3])
            calls(out)
        return res


def analyze(src, memo, entry='MAIN'):
    return BTA(parse(src), memo, entry).annotate()


def main():
    prog, memo = sys.argv[1], sys.argv[2].split(',') if len(sys.argv) > 2 else []
    for n, (w, sig, outs, items, m, _) in sorted(analyze(open(prog).read(), memo).items()):
        print(f"{n}: {''.join(sig) or '-'} -> {''.join(outs) or '-'}{' memo' if m else ''}")
        print('   ', items)


if __name__ == '__main__':
    main()
