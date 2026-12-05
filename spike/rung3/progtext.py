"""Write a toy program as text for toyr.fs: the PROG body spike/rung2/quote.py wrote into
spike/rung2/out/CASE-toy.fs, with NIL CONS PAIR as N C P, then GO's entry id, then ;."""
import re, sys
src = open(sys.argv[1]).read()
body = re.search(r'^: PROG \( -- defs \) (.*) ;$', src, re.M).group(1)
entry = re.search(r'^: GO \( n -- \) .* PROG SWAP (\d+) RUN DROP ;$', src, re.M).group(1)
print(' '.join({'NIL': 'N', 'CONS': 'C', 'PAIR': 'P'}.get(t, t) for t in body.split()) + f' {entry} ;')
