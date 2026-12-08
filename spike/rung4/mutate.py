#!/usr/bin/env python3
"""mutate.py: can check.sh's small subjects see a wrong mix.fs? Forces each IF of mix.fs to each side in turn
and runs the result on cases/ until an output differs from mix.fs's own; then, if none does, on the row toy's
fib (rung 3's out/s7, as check.sh first). Prints the mutants that only the toy sees, and those nothing sees.
Run check.sh small first. Needs IVM; three ivm at a time, 256 MB each; about 90 seconds."""
import glob
import os
import re
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

os.chdir(os.path.dirname(os.path.abspath(__file__)))
IVM, TOY = os.environ.get('IVM', 'ivm'), '../rung3/two/out/s7/'


def read(f):
    return open(f, 'rb').read()


def run(net, data, cap=5):
    try:
        p = subprocess.run([IVM, 'run', '--no-stats', '-H', '256M', net], input=data, capture_output=True, timeout=cap)
        return p.returncode, p.stdout
    except subprocess.TimeoutExpired:
        return 'stopped', b''


src, at, pos = open('mix.fs').read(), [], 0
for line in src.splitlines(True):
    if not line.startswith('\\'):
        at += [pos + m.start() for m in re.finditer(r'(?<!\S)IF(?!\S)', line)]
    pos += len(line)
names = [os.path.basename(f)[:-3] for f in sorted(glob.glob('cases/*.fs'))]
cases = [(read(f'out/s-{c}.all'), (0, read(f'out/s-{c}.mix'))) for c in names]
toy = read(TOY + 'ann.txt') + read(TOY + 'fib.txt'), (0, read(TOY + 'l-fib.fs'))
for data, want in cases + [toy]:
    if run('out/mix.iv', data, 60) != want:
        sys.exit('mutate: mix.fs itself differs: run check.sh small')


def seen(m):
    p, side = m
    net = f'out/mut-{p}-{side}.iv'
    rc, out = run('../../boot/tsk.iv', (src[:p] + f'DROP {side} ' + src[p:]).encode(), 60)
    if rc or not out or out.startswith(b'//'):
        sys.exit(f'mutate: the mutant at {p} does not compile')
    open(net, 'wb').write(out)
    by = 'cases' if any(run(net, d) != w for d, w in cases) else 'the toy only' if run(net, toy[0], 60) != toy[1] else 'nothing'
    os.remove(net)
    return by


muts, count = [(p, side) for p in at for side in (0, 1)], {}
with ThreadPoolExecutor(3) as ex:
    for (p, side), by in zip(muts, ex.map(seen, muts)):
        count[by] = count.get(by, 0) + 1
        if by != 'cases':
            n = src.count('\n', 0, p)
            print(f'{by}: line {n + 1}, column {p - src.rfind(chr(10), 0, p)}, always the {"IF" if side else "ELSE"} side: ' + src.splitlines()[n].strip()[:70])
print(f'{len(muts)} mutants; seen by: ' + ', '.join(f'{k} {v}' for k, v in count.items()))
