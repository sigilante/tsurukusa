#!/usr/bin/env python3
"""mirror.py: what does the fixpoint see? For each mutant of mix.fs (each IF forced to each side, as mutate.py makes
them), bta.fs annotates the mutant and, starting from cog1.fs, each generator is run on those annotations until one
writes itself, as build.sh seed does (up to 5 steps). A mutant passes if some generator writes itself: then the
fixpoint cogen(mix) = cogen holds for the wrong mix. The mutants that pass are then run on mutate.py's 23 cases (the
inputs in out/s-*.all, from check.sh small), to see which of them are wrong in a way the cases can show.

Runs on l0 (../../l0), which writes what the IVM writes at every step of the ladder (l0/check.sh), and is faster.
Needs cc and check.sh small's outputs. Four runs at a time, each held to 15M pairs and 50M characters of output; about 10 minutes."""
import glob, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

os.chdir(os.path.dirname(os.path.abspath(__file__)))
os.makedirs('out/mirror', exist_ok=True)
L0 = 'out/mirror/l0'
subprocess.run(['cc', '-O2', '-o', L0, '../../l0/l0.c'], check=True)
ENV = {**os.environ, 'L0_PAIRS': '15000000', 'L0_DEPTH': '20000000', 'L0_OUT': '50000000'}
src = open('mix.fs').read()
spec = re.search(r'^SPEC=(\S+)', open('points.sh').read(), re.M).group(1).replace(',', ' ') + ' ;\n'
cog1 = open('cog1.fs', 'rb').read()
cases = [(open(f, 'rb').read(), open(f[:-4] + '.mix', 'rb').read()) for f in sorted(glob.glob('out/s-*.all'))]
if len(cases) != 23:
    sys.exit('mirror: run check.sh small first')


def l0(prog, data, cap=120):
    try:
        p = subprocess.run([L0, prog], input=data, capture_output=True, timeout=cap, env=ENV)
        return p.returncode, p.stdout
    except subprocess.TimeoutExpired:
        return 'stopped', b''


def mutant(p, side):
    return src if p is None else src[:p] + f'DROP {side} ' + src[p:]


def fixpoint(m):
    """The step at which a generator writes itself, or why none does."""
    p, side = m
    tag = f'out/mirror/{p}-{side}'
    rc, ann = l0('bta.fs', (spec + mutant(p, side)).encode())
    if rc or not ann or ann.startswith(b'//'):
        return 'the analysis fails'
    gen = cog1
    for k in range(5):
        open(tag + '.fs', 'wb').write(gen)
        rc, nxt = l0(tag + '.fs', ann)
        os.remove(tag + '.fs')
        if rc or not nxt:
            return f'generator {k} fails'
        if nxt == gen:
            return k
        gen = nxt
    return 'no fixpoint in 5 steps'


def cases_see(m):
    p, side = m
    f = f'out/mirror/{p}-{side}-mix.fs'
    open(f, 'w').write(mutant(p, side))
    hit = any(l0(f, d, 60) != (0, w) for d, w in cases)
    os.remove(f)
    return hit


if fixpoint((None, 0)) != 0 or cases_see((None, 0)):
    sys.exit('mirror: mix.fs itself does not give cog1.fs, or differs on the cases: run check.sh small')
at, pos = [], 0
for line in src.splitlines(True):
    if not line.startswith('\\'):
        at += [pos + m.start() for m in re.finditer(r'(?<!\S)IF(?!\S)', line)]
    pos += len(line)
muts = [(p, s) for p in at for s in (0, 1)]
with ThreadPoolExecutor(4) as ex:
    fx = list(ex.map(fixpoint, muts))
    passed = [m for m, r in zip(muts, fx) if isinstance(r, int)]
    seen = list(ex.map(cases_see, passed))
for m, hit in zip(passed, seen):
    n = src.count('\n', 0, m[0])
    print(f'passes the fixpoint; {"the cases see it" if hit else "nothing sees it"}: line {n + 1}, always the '
          f'{"IF" if m[1] else "ELSE"} side: ' + src.splitlines()[n].strip()[:60])
fails = len(muts) - len(passed)
print(f'{len(muts)} mutants: {fails} have no self-writing generator; {len(passed)} pass the fixpoint, '
      f'of which the cases see {sum(seen)} and nothing sees {len(passed) - sum(seen)}')
