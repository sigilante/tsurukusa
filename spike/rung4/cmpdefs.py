#!/usr/bin/env python3
"""cmpdefs.py A.fs B.fs: whether two residual programs have the same definitions, with the same
numbers, once each residual word (NAME-n or Xn) is called Xn; the definitions' order and the
spacing are not compared. Exit 0 if so. A file with no definitions, with anything outside them,
or with two words of one number is an error."""
import re
import sys


def defs(f):
    """DEFER NAME ( effect ) and : NAME ... ; as lists of tokens, wherever the lines break."""
    toks, out = open(f).read().split(), []
    while toks:
        end = {':': ';', 'DEFER': ')'}.get(toks[0])
        if end not in toks:
            sys.exit(f'cmpdefs: {f}: not a definition: {" ".join(toks[:8])}')
        n = toks.index(end) + 1
        out.append(toks[:n])
        toks = toks[n:]
    if not out:
        sys.exit(f'cmpdefs: {f}: no definitions')
    new = {}
    for d in out:
        m = re.fullmatch(r'(?:X|.*-)(\d+)', d[1])
        new[d[1]] = 'X' + m[1] if m else d[1]
    if len(set(new.values())) < len(new):
        sys.exit(f'cmpdefs: {f}: two words have the same number')
    return sorted(' '.join(new.get(t, t) for t in d) for d in out)


a, b = map(defs, sys.argv[1:3])
d = [x for x in a if x not in set(b)]
print(f'{len(a)} and {len(b)} definitions and DEFERs; ' + ('the same' if a == b else f'{len(d)} of the first not in the second'))
for x in d[:2]:
    print('  ', x[:300])
sys.exit(a != b)
