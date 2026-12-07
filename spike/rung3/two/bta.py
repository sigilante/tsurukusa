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

annotate() returns the annotated, cloned program, which tlmix.py follows:
  variants: {vname: (word, sig, outsig, items, memo)}
  items:
    ('lit', n)
    ('shuf', p, idx, bts)        DUP DROP SWAP OVER ROT; idx maps outputs to inputs
    ('op', p, bts, res, nout)    res 'S': run it; 'D': emit it, lifting S operands
    ('skey',)  ('key',)  ('emit', bt)  ('dotq', s)
    ('call', vname, memo)
    ('if', flag, then, else, tsig, esig, msig)   frame signatures at the arms' ends, joined
"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'rung2'))
from mix import parse  # noqa: E402  (the L0 parser of rung 2's mix.py)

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
        self.ann = None      # set while annotating: vname -> annotated items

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
                out.append(('if', 'S' if f is None else f, ta, tb, tuple(a), tuple(b), tuple(m)))
                st[:] = m
            elif k == 'prim':
                p = it[1]
                if p in SHUF:
                    n, idx = SHUF[p]
                    ins = st[len(st) - n:]
                    del st[len(st) - n:]
                    st.extend(ins[i] for i in idx)
                    out.append(('shuf', p, idx, tuple(ins)))
                elif p in OPS:
                    n, m = OPS[p]
                    ins = st[len(st) - n:]
                    del st[len(st) - n:]
                    r = opres(ins)
                    st.extend([r] * m)
                    out.append(('op', p, tuple(ins), 'S' if r is None else r, m))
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
        res, todo = {}, [(self.entry, ())]
        while todo:
            key = todo.pop()
            n = vname(*key)
            if n in res:
                continue
            st, out = self.body(key)
            memo = key[0] in self.memo or key[0] == self.entry
            res[n] = (key[0], key[1], tuple('S' if b is None else b for b in self.out[key]),
                      out, memo)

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
    for n, (w, sig, outs, items, m) in sorted(analyze(open(prog).read(), memo).items()):
        print(f"{n}: {''.join(sig) or '-'} -> {''.join(outs) or '-'}{' memo' if m else ''}")
        print('   ', items)


if __name__ == '__main__':
    main()
