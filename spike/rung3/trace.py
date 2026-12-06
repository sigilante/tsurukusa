"""Record the binding-time decisions that rung 2's online mix makes, and join them.

Usage: python3 trace.py ENTRY NDYN RUN ...
Each RUN is SUBJECT.fs or SUBJECT.fs::STATIC-INPUT. Runs spike/rung2/mix.py on each and
records, in each run's final pass, what mix decided at each program point of the subject.
The runs' subjects should share the words being studied (tsk.fs with different sources as
static input; or the toy interpreter with different programs appended):

  call   unfold, or a residual word, with the binding times of its arguments (for a
         residual word, of the arguments the residual word was made for, generalization
         included)
  if     a static or a dynamic flag
  op     arithmetic, UNPAIR, EMIT or KEY computed now, or left in the residual

A binding time is S (fully static), D (dynamic) or (a . b) for a pair with dynamic parts.
A program point is WORD:path, where the path is the item's index in the body and, inside an
IF, t or e and the index in that arm.

The report lists, for each point, the distinct decisions over all runs and all the contexts
in which mix reached it. With DECISIONS_ONLY=1 in the environment, decisions are compared without the argument
binding times. A point with one decision could be annotated once, offline (it is
monovariant). A point with several needs either polyvariant annotations or a join (S and D
join to D), which may cost residual quality; the report does not measure that cost.
"""
import os
import sys
import threading
from collections import defaultdict

sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'rung2'))
import mix as M  # noqa: E402

ARITH = {'+', '-', '*', '=', '<', '/MOD'}
ARITY = {'UNPAIR': 1, 'EMIT': 1, 'KEY': 0, **{p: 2 for p in ARITH}}


def bt(v):
    if v[0] in M.NUM:
        return 'S'
    if v[0] == 'V':
        return 'D'
    a, b = bt(v[1]), bt(v[2])
    return 'S' if a == b == 'S' else f'({a} . {b})'


def label_items(words):
    labels = {}

    def walk(items, prefix):
        for i, it in enumerate(items):
            p = f'{prefix}{i}'
            labels[id(it)] = p
            if it[0] == 'if':
                walk(it[1], p + 't')
                walk(it[2], p + 'e')
    for name, w in words.items():
        walk(w.body, name + ':')
    return labels


class Recorder(M.Mix):
    def __init__(self, words, inp, labels):
        self._pass = 0
        self.log = []
        self.labels = labels
        super().__init__(words, inp)

    # run() starts each pass with `self.defs = {}`: count passes there
    @property
    def defs(self):
        return self._defs

    @defs.setter
    def defs(self, d):
        self._defs = d
        self._pass += 1

    def note(self, it, st):
        kind = it[0]
        a = st.ast
        if kind == 'call':
            w = self.words[it[1]]
            args = a[len(a) - w.ins:]
            key = (it[1], tuple(M.skel(x) for x in args), st.inp)
            g = self.find_memo(key)
            if g is None:
                d = 'unfold ' + ' '.join(bt(x) for x in args)
            else:
                d = 'residual ' + ' '.join(bt(sk) for sk in g[1])
        elif kind == 'if':
            d = 'if ' + bt(a[-1])
        elif kind == 'prim' and it[1] in ARITY:
            ops = a[len(a) - ARITY[it[1]]:] if ARITY[it[1]] else []
            if it[1] == 'KEY':
                now = st.inp < len(self.input)
            elif it[1] == 'UNPAIR':
                now = ops[0][0] == 'P'
            elif it[1] == 'EMIT':
                now = False
            else:
                now = all(x[0] in M.NUM for x in ops)
            d = f'{it[1]} ' + ('now' if now else 'residual') + \
                (' ' + ' '.join(bt(x) for x in ops) if ops else '')
        else:
            return
        self.log.append((self._pass, self.labels[id(it)], d))


def one(src, entry, ndyn, inp):
    words = M.parse(src)
    r = Recorder(words, inp, label_items(words))
    r.run(entry, ndyn)
    return [(p, d) for (k, p, d) in r.log if k == r._pass]


def main():
    entry, ndyn = sys.argv[1], int(sys.argv[2])
    seen = defaultdict(lambda: defaultdict(set))   # point -> decision -> runs
    reached = set()
    allpts = set()
    for run in sys.argv[3:]:
        subject, _, f = run.partition('::')
        src = open(subject).read()
        allpts |= set(label_items(M.parse(src)).values())
        inp = open(f).read() if f else ''
        name = os.path.basename(f or subject)
        try:
            log = one(src, entry, ndyn, inp)
        except SystemExit as e:
            print(f'# {name}: refused: {e.code}')
            continue
        for p, d in log:
            seen[p][d].add(name)
            reached.add(p)
        print(f'# {name}: {len(log)} decisions at {len(set(p for p, _ in log))} points')
    if os.environ.get('DECISIONS_ONLY'):
        # only the decision (unfold/residual, now/residual, if S/D), not argument types
        flat = defaultdict(lambda: defaultdict(set))
        for p in seen:
            for d, runs in seen[p].items():
                w = d.split()
                if w[0] in ('unfold', 'residual'):
                    key = w[0]
                elif w[0] == 'if':
                    key = 'if ' + ('S' if w[1] == 'S' else 'D')
                else:
                    key = ' '.join(w[:2])
                flat[p][key] |= runs
        seen = flat
    mono = [p for p in seen if len(seen[p]) == 1]
    poly = sorted(p for p in seen if len(seen[p]) > 1)
    print(f'\npoints with a decision: {len(seen)}; one decision: {len(mono)}; '
          f'several: {len(poly)}; items never reached: {len(allpts - reached)} of {len(allpts)}')
    kinds = defaultdict(lambda: [0, 0])
    for p in seen:
        k = next(iter(seen[p])).split()[0]
        k = 'call' if k in ('unfold', 'residual') else k
        kinds[k][len(seen[p]) > 1] += 1
    print('by kind (one / several):', ', '.join(f'{k} {a}/{b}' for k, (a, b) in sorted(kinds.items())))
    print('\nPoints with several decisions:')
    for p in poly:
        print(f'  {p}')
        for d, runs in sorted(seen[p].items(), key=lambda x: -len(x[1])):
            dd = d if len(d) < 110 else d[:107] + '...'
            print(f'      {len(runs):3d} runs  {dd}')


if __name__ == '__main__':
    sys.setrecursionlimit(1000000)
    threading.stack_size(1 << 29)
    t = threading.Thread(target=main)
    t.start()
    t.join()
