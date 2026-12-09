#!/usr/bin/env python3
"""Rung 3, step 6 (OFFLINE.md): a two-level specializer for L0 that follows bta.py's
annotations and nothing else.

    tlmix.py PROGRAM.fs MEMO,WORDS STATIC_INPUT_FILE > residual.fs

The first projection of PROGRAM's MAIN, with the contents of STATIC_INPUT_FILE read by SKEY
(past its end SKEY gives 4294967295) and KEY residual. The residual program is printed as
mix.py prints one: DEFER lines, then one word per memo key; MAIN is the entry.

The abstract stack holds ('S', value) or ('D',); a static value is a number or ('P', a, b).
The residual stack holds exactly the D entries, in order. A shuffle emits the residual
shuffle bta.py planned for it; a D primitive applies its plan (lift the S operands, then a
fixed shuffle) and is emitted; a dynamic IF specializes both arms, whose static values must
agree at THEN; a memo call emits a call to the residual word for (variant, static inputs),
specialized once, from a pending list taken last in, first out (as tl.fs does, so that the
two number residual words alike). Every binding time comes from the annotations.

Refusals (exit with "tlmix: ..."): a residual word reads static input; the arms of a dynamic
IF read different static input or disagree on a static value; an annotation contradicted
by a value (static flag dynamic, or the reverse); UNPAIR of a static number; arithmetic on a
static pair; a static /MOD by zero.

It runs in a thread with a 512 MB stack and a recursion limit of 200000: the toy's reader
recurses once per token of the program text, and the specializer follows it.
"""
import sys
import bta

M32 = 0xFFFFFFFF
EOF = 4294967295
D = ('D',)


class Refuse(Exception):
    pass


# ---------------------------------------------------------------- lifting

def lift(v, code):
    if isinstance(v, tuple):
        lift(v[1], code)
        lift(v[2], code)
        code.append('PAIR')
    else:
        code.append(str(v))


def apply_plan(st, pl, code):
    """bta.py's plan: lift the listed entries among the top k, emit the shuffle; D after."""
    if pl is None:
        return
    k, lifts, shuffle = pl
    seg = st[len(st) - k:]
    for i in lifts:
        if seg[i] == D:
            raise Refuse('plan lifts a dynamic entry')
        lift(seg[i][1], code)
        seg[i] = D
    code.extend(shuffle)
    st[len(st) - k:] = seg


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
                _, p, idx, shuffle = it
                n = {'DUP': 1, 'DROP': 1, 'SWAP': 2, 'OVER': 2, 'ROT': 3}[p]
                ins = st[len(st) - n:]
                del st[len(st) - n:]
                code.extend(shuffle)
                st.extend(ins[i] for i in idx)
            elif k == 'op':
                _, p, n, res, nout, pl = it
                if res == 'S':
                    ins = st[len(st) - n:]
                    del st[len(st) - n:]
                    if D in ins:
                        raise Refuse(f'annotation says static, {p} has a dynamic operand')
                    st.extend(('S', x) for x in sop(p, [e[1] for e in ins]))
                else:
                    apply_plan(st, pl, code)
                    del st[len(st) - n:]
                    code.append(p)
                    st.extend([D] * nout)
            elif k == 'emitn':
                _, pl, n, toks, nout = it
                apply_plan(st, pl, code)
                if any(e != D for e in st[len(st) - n:]):
                    raise Refuse('emitn takes off a static entry')
                del st[len(st) - n:]
                code.extend(toks)
                st.extend([D] * nout)
            elif k == 'perm':
                _, n, idx, shuffle = it
                ins = st[len(st) - n:]
                del st[len(st) - n:]
                code.extend(shuffle)
                st.extend(ins[i] for i in idx)
            elif k == 'call':
                _, vn, memo = it
                v = self.v[vn]
                n = len(v.sig)
                if not memo:
                    self.run(v.items, st, code)
                    continue
                ins = st[len(st) - n:]
                del st[len(st) - n:]
                key = (vn, tuple(e[1] for e in ins if e != D))
                if key not in self.memo:
                    self.memo[key] = f'{v.word}-{len(self.memo)}'
                    self.pending.append(key)
                code.append(self.memo[key])
                st.extend([D] * v.nout)
            elif k == 'if':
                _, flag, th, el, tplan, eplan = it
                f = st.pop()
                if flag == 'S':
                    if f == D:
                        raise Refuse('annotation says static, flag is dynamic')
                    if f[1]:
                        self.run(th, st, code)
                        apply_plan(st, tplan, code)
                    else:
                        self.run(el, st, code)
                        apply_plan(st, eplan, code)
                    continue
                if f != D:
                    raise Refuse('annotation says dynamic, flag is static')
                p0 = self.pos
                a, ca = st[:], []
                self.run(th, a, ca)
                apply_plan(a, tplan, ca)
                pa = self.pos
                self.pos = p0
                b, cb = st[:], []
                self.run(el, b, cb)
                apply_plan(b, eplan, cb)
                if self.pos != pa:
                    raise Refuse('the arms of a dynamic IF read different static input')
                for x, y in zip(a, b):
                    if (x == D) != (y == D) or (x != D and x != y):
                        raise Refuse(f'the arms of a dynamic IF disagree on a static value: {x} {y}')
                code.extend(['IF'] + ca + ['ELSE'] + cb + ['THEN'])
                st[:] = a
            else:
                raise Refuse(f'unknown item {it}')

    def residual_word(self, key):
        vn, svals = key
        v = self.v[vn]
        it = iter(svals)
        st = [('S', next(it)) if b == 'S' else D for b in v.sig]
        code = []
        self.run(v.items, st, code)
        apply_plan(st, v.endplan, code)
        wi, wo = (0 if i is None else svals[i] for i in (v.wi, v.wo))
        return self.memo[key], v.nind + wi, v.hout + wo, code

    def specialize(self, entry='MAIN'):
        self.in_residual = False
        self.memo[(entry, ())] = entry
        st, code = [], []
        self.run(self.v[entry].items, st, code)
        self.defs.append((entry, 0, 0, code))
        self.in_residual = True
        while self.pending:
            self.defs.append(self.residual_word(self.pending.pop()))
        return self.defs


def render(defs):
    def eff(i, o):
        return '( ' + 'x ' * i + '-- ' + 'x ' * o + ')'
    out = [f'DEFER {n} {eff(i, o)}' for n, i, o, _ in defs[1:]]
    out += [f'DEFER {defs[0][0]} ( -- )']
    for n, i, o, code in defs[1:] + defs[:1]:
        out.append(f': {n} {eff(i, o)} ' + ' '.join(code + [';']))
    return '\n'.join(out) + '\n'


def main(out):
    """Run the specialization; out collects the refusal, if any (the thread cannot exit)."""
    try:
        prog, memo, inp = sys.argv[1], bta.points(sys.argv[2]), open(sys.argv[3]).read()
        v = bta.analyze(open(prog).read(), memo)
        sys.stdout.write(render(TLMix(v, inp).specialize()))
    except Refuse as e:
        out.append(f'tlmix: {e}')
    except BaseException as e:      # bta.py's SystemExit, a RecursionError, ...
        out.append(f'tlmix: {type(e).__name__}: {e}')


if __name__ == '__main__':
    # The reader's static recursion is one level per token of the program text: deep. A
    # SystemExit raised in a thread is ignored, so the refusal is passed back and the main
    # thread exits with it (status 1, the message on stderr).
    import threading
    sys.setrecursionlimit(200000)
    threading.stack_size(512 * 1024 * 1024)
    err = []
    t = threading.Thread(target=main, args=(err,))
    t.start()
    t.join()
    if err:
        sys.exit(err[0])
