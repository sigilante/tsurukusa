#!/usr/bin/env python3
"""Rung 3, step 6 (OFFLINE.md): a two-level specializer for L0 that follows bta.py's
annotations and nothing else.

    tlmix.py PROGRAM.fs MEMO,WORDS STATIC_INPUT > residual.fs

The first projection of PROGRAM's MAIN, with STATIC_INPUT read by SKEY (past its end SKEY
gives 4294967295) and KEY residual. The residual program is printed as mix.py prints one:
DEFER lines, then one word per memo key; MAIN is the entry.

The abstract stack holds ('S', value) or ('D',); a static value is a number or ('P', a, b).
The residual stack holds exactly the D entries, in order. A shuffle emits the residual
shuffle of its D entries; a D primitive brings its operands to the top, lifting S ones; a
dynamic IF specializes both arms, whose static values must agree at THEN; a memo call emits
a call to the residual word for (variant, static inputs), specialized once, from a pending
list. Every binding time comes from the annotations.
"""
import sys
from collections import deque

import bta

M32 = 0xFFFFFFFF
EOF = 4294967295
D = ('D',)


class Refuse(Exception):
    pass


# ---------------------------------------------------------------- residual shuffles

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
            _route[key] = seen[s]
            return seen[s]
        if len(seen[s]) >= 10:
            continue
        for op in ('SWAP', 'ROT', 'DUP', 'OVER', 'DROP'):
            t = _apply(op, s)
            if t is not None and len(t) <= 7 and t not in seen:
                seen[t] = seen[s] + [op]
                q.append(t)
    raise Refuse(f'no shuffle from {start} to {goal}')


def lift(v, code):
    if isinstance(v, tuple):
        lift(v[1], code)
        lift(v[2], code)
        code.append('PAIR')
    else:
        code.append(str(v))


def materialize(seg, want, code):
    """seg: the top entries of the stack; want: for each, whether it must be D afterwards.
    S entries to be made D are lifted and the residual top reordered. Returns the new seg."""
    labels = tuple(i for i, e in enumerate(seg) if e == D)
    lits = [i for i, e in enumerate(seg) if e != D and want[i]]
    for i in lits:
        lift(seg[i][1], code)
    goal = tuple(i for i, e in enumerate(seg) if e == D or want[i])
    code.extend(route(labels + tuple(lits), goal))
    return [D if (e == D or want[i]) else e for i, e in enumerate(seg)]


# ---------------------------------------------------------------- static primitives

def sop(p, xs):
    if p == 'PAIR':
        return [('P', xs[0], xs[1])]
    if p == 'UNPAIR':
        v = xs[0]
        if not isinstance(v, tuple):
            raise Refuse('UNPAIR of a static number')
        return [v[1], v[2]]
    u, v = xs
    if isinstance(u, tuple) or isinstance(v, tuple):
        raise Refuse(f'{p} on a static pair')
    if p == '/MOD':
        if v == 0:
            raise Refuse('static /MOD by zero')
        return [u % v, u // v]
    return [{'+': u + v, '-': u - v, '*': u * v, '=': int(u == v), '<': int(u < v)}[p] & M32]


# ---------------------------------------------------------------- the specializer

class TLMix:
    def __init__(self, variants, static_input):
        self.v, self.inp = variants, static_input
        self.memo, self.pending, self.defs = {}, [], []
        self.pos = 0

    def run(self, items, st, code):
        for it in items:
            k = it[0]
            if k == 'lit':
                st.append(('S', it[1]))
            elif k == 'dotq':
                code.append(f'." {it[1]}"')
            elif k == 'skey':
                if self.in_residual:
                    raise Refuse('a residual word reads static input')
                c = ord(self.inp[self.pos]) if self.pos < len(self.inp) else EOF
                self.pos += 1
                st.append(('S', c))
            elif k == 'key':
                code.append('KEY')
                st.append(D)
            elif k == 'emit':
                e = st.pop()
                if e != D:
                    lift(e[1], code)
                code.append('EMIT')
            elif k == 'shuf':
                _, p, idx, _bts = it
                n = len(idx) and max(idx) + 1
                n = {'DUP': 1, 'DROP': 1, 'SWAP': 2, 'OVER': 2, 'ROT': 3}[p]
                ins = st[len(st) - n:]
                del st[len(st) - n:]
                outs = [ins[i] for i in idx]
                labels = tuple(i for i, e in enumerate(ins) if e == D)
                goal = tuple(idx[j] for j, e in enumerate(outs) if e == D)
                code.extend(route(labels, goal))
                st.extend(outs)
            elif k == 'op':
                _, p, bts, res, nout = it
                n = len(bts)
                ins = st[len(st) - n:]
                del st[len(st) - n:]
                if res == 'S':
                    st.extend(('S', x) for x in sop(p, [e[1] for e in ins]))
                else:
                    materialize(ins, [True] * n, code)
                    code.append(p)
                    st.extend([D] * nout)
            elif k == 'call':
                _, vn, memo = it
                word, sig, outsig, body, _ = self.v[vn]
                n = len(sig)
                if not memo:
                    self.run(body, st, code)
                    continue
                ins = st[len(st) - n:]
                del st[len(st) - n:]
                key = (vn, tuple(e[1] for e in ins if e != D))
                if key not in self.memo:
                    self.memo[key] = f'{word}-{len(self.memo)}'
                    self.pending.append(key)
                code.append(self.memo[key])
                st.extend([D] * len(outsig))
            elif k == 'if':
                _, flag, th, el, tsig, esig, msig = it
                f = st.pop()
                if flag == 'S':
                    if f == D:
                        raise Refuse('annotation says static, flag is dynamic')
                    self.run(th if f[1] else el, st, code)
                    self.settle(st, msig, code)
                    continue
                if f != D:
                    raise Refuse('annotation says dynamic, flag is static')
                p0 = self.pos
                a, ca = st[:], []
                self.run(th, a, ca)
                self.settle(a, msig, ca)
                pa = self.pos
                self.pos = p0
                b, cb = st[:], []
                self.run(el, b, cb)
                self.settle(b, msig, cb)
                if self.pos != pa:
                    raise Refuse('the arms of a dynamic IF read different static input')
                for x, y in zip(a, b):
                    if (x == D) != (y == D) or (x != D and x != y):
                        raise Refuse(f'the arms of a dynamic IF disagree on a static value: {x} {y}')
                code.extend(['IF'] + ca + ['ELSE'] + cb + ['THEN'])
                st[:] = a
            else:
                raise Refuse(f'unknown item {it}')

    def settle(self, st, sig, code):
        """At THEN: the frame's top len(sig) entries made D where sig says D."""
        n = len(sig)
        top = st[len(st) - n:] if n else []
        want = [b == 'D' for b in sig]
        if any(w and e != D for w, e in zip(want, top)):
            # lift from the lowest such entry up
            j = min(i for i, (w, e) in enumerate(zip(want, top)) if w and e != D)
            seg = top[j:]
            new = materialize(seg, want[j:], code)
            st[len(st) - n + j:] = new

    def residual_word(self, key):
        vn, svals = key
        word, sig, outsig, body, _ = self.v[vn]
        it = iter(svals)
        st = [D if b == 'D' else ('S', next(it)) for b in sig]
        code = []
        self.run(body, st, code)
        if st:
            st = materialize(st, [True] * len(st), code)
        nin = sum(b == 'D' for b in sig)
        return self.memo[key], nin, len(outsig), code

    def specialize(self, entry='MAIN'):
        self.in_residual = False
        self.memo[(entry, ())] = entry
        st, code = [], []
        self.run(self.v[entry][3], st, code)
        self.defs.append((entry, 0, 0, code))
        self.in_residual = True
        while self.pending:
            self.defs.append(self.residual_word(self.pending.pop(0)))
        return self.defs


def render(defs):
    def eff(i, o):
        return '( ' + 'x ' * i + '-- ' + 'x ' * o + ')'
    out = [f'DEFER {n} {eff(i, o)}' for n, i, o, _ in defs[1:]]
    out += [f'DEFER {defs[0][0]} ( -- )']
    for n, i, o, code in defs[1:] + defs[:1]:
        out.append(f': {n} {eff(i, o)} ' + ' '.join(code) + ' ;')
    return '\n'.join(out) + '\n'


def main():
    prog, memo, inp = sys.argv[1], sys.argv[2].split(','), open(sys.argv[3]).read()
    v = bta.analyze(open(prog).read(), memo)
    try:
        sys.stdout.write(render(TLMix(v, inp).specialize()))
    except Refuse as e:
        sys.exit(f'tlmix: {e}')


if __name__ == '__main__':
    # The reader's static recursion is one level per token of the program text: deep.
    import threading
    sys.setrecursionlimit(200000)
    threading.stack_size(512 * 1024 * 1024)
    t = threading.Thread(target=main)
    t.start()
    t.join()
