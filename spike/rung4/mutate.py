#!/usr/bin/env python3
"""mutate.py [mix|bta]: can check.sh's small subjects see a wrong mix.fs, or a wrong bta.fs? Forces each IF (of
bta.fs, each after its parser, which is tsk.fs's) to each side in turn and runs the result on the subjects until an
output differs from the right one: for mix.fs, cases/; for bta.fs, the cases without PAIRS=2 and refused/. If none does,
on a large one: the row toy's fib (rung 3's out/s7, as check.sh first), or, for bta.fs, mix.fs. Prints the mutants that
only the large one sees, and those nothing sees. Run check.sh small (or bta) first. Needs IVM; three ivm at a time,
256 MB each; about 90 seconds for mix.fs, 20 minutes for bta.fs. bta.fs's analysis starts at its banner "The analysis"."""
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


WHAT = (sys.argv[1:] or ['mix'])[0]
src, at, pos = open(WHAT + '.fs').read(), [], 0
first = src.index('= The analysis =') if WHAT == 'bta' else 0
for line in src.splitlines(True):
    if pos > first and not line.startswith('\\'):
        at += [pos + m.start() for m in re.finditer(r'(?<!\S)IF(?!\S)', line)]
    pos += len(line)
if WHAT == 'mix':
    names = [os.path.basename(f)[:-3] for f in sorted(glob.glob('cases/*.fs'))]
    cases = [(read(f'out/s-{c}.all'), (0, read(f'out/s-{c}.mix'))) for c in names]
    toy, LARGE = (read(TOY + 'ann.txt') + read(TOY + 'fib.txt'), (0, read(TOY + 'l-fib.fs'))), 'the toy only'
else:       # the right outputs are bta.fs's own, which check.sh bta has compared
    cases, LARGE = [], 'mix.fs only'
    for f in sorted(glob.glob('refused/*.fs') + glob.glob('cases/*.fs')):
        spec = ''.join(re.findall(r'^\\ spec: (.*)', open(f).read(), re.M))
        if 'PAIRS=2' not in spec:
            data = (spec.replace(',', ' ') + ' ;\n').encode() + read(f)
            cases.append((data, run('out/bta.iv', data, 60)))
    spec = re.search(r'^SPEC=(\S+)', open('points.sh').read(), re.M).group(1)
    toy = ((spec.replace(',', ' ') + ' ;\n').encode() + read('mix.fs'), (0, read('out/bta-mix.txt')))
for data, want in cases + [toy]:
    if run(f'out/{WHAT}.iv', data, 60) != want:
        sys.exit(f'mutate: {WHAT}.fs itself differs: run check.sh')


def seen(m):
    p, side = m
    net = f'out/mut-{p}-{side}.iv'
    rc, out = run('../../boot/tsk.iv', (src[:p] + f'DROP {side} ' + src[p:]).encode(), 60)
    if rc or not out or out.startswith(b'//'):
        sys.exit(f'mutate: the mutant at {p} does not compile')
    open(net, 'wb').write(out)
    by = 'cases' if any(run(net, d) != w for d, w in cases) else LARGE if run(net, toy[0], 60) != toy[1] else 'nothing'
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
