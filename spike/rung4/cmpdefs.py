#!/usr/bin/env python3
"""cmpdefs.py A.fs B.fs: whether two residual programs have the same definitions, with the same
numbers, once each residual word (NAME-n or Xn) is called Xn; the definitions' order and the
spacing are not compared. Exit 0 if so."""
import re
import sys


def defs(f):
    lines = [l.split() for l in open(f) if l.startswith((': ', 'DEFER '))]
    names = {l[1] for l in lines}

    def ren(t):
        m = re.fullmatch(r'(?:X|.*-)(\d+)', t)
        return 'X' + m[1] if t in names and m else t
    return sorted(' '.join(map(ren, l)) for l in lines)


a, b = map(defs, sys.argv[1:3])
d = [x for x in a if x not in set(b)]
print(f'{len(a)} and {len(b)} lines; ' + ('the same definitions' if a == b else f'{len(d)} of the first not in the second'))
for x in d[:2]:
    print('  ', x[:300])
sys.exit(a != b)
