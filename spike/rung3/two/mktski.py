#!/usr/bin/env python3
"""Build tski.fs from ../../../tsk.fs (OFFLINE.md, step 7): tsk.fs's interpreter as a subject for
the offline mix. Its reader, parser, checker and number-domain evaluator are tsk.fs's text; what is
changed, each edit matching once:

- the reader's KEYs are SKEY (the source is static input; what follows RUN is the program's);
- the object stack has its own words: ONIL OPUSH OPOP OEND (bta.py's row), used by N-POP, N-PUSH
  and RUN-MAIN only;
- a call runs the callee on the whole stack (the checker has seen that it keeps to its
  inputs), through the memo point CALLEE; N-SPLIT and N-JOIN go;
- IF-N runs the arm inside the IF, then the rest after THEN (tsk.fs picks the arm's items inside
  and runs them after);
- EVAL is the number domain's only, and without RUN nothing is compiled (so this is tsk.fs the
  interpreter, not tsk.fs the compiler).

Words MAIN does not reach are left out. Usage: python3 mktski.py (writes tski.fs here)."""
import os
import re
import sys
os.chdir(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, '../../rung2')
from mix import parse  # noqa: E402
src = open('../../../tsk.fs').read()


def text(old, new, n=1):
    global src
    if src.count(old) != n:
        sys.exit(f'matches {src.count(old)} times: {old[:60]!r}')
    src = src.replace(old, new)


def defn(name):
    m = re.findall(r'^: ' + re.escape(name) + r' \(.*? ;$\n', src, re.M | re.S)
    if len(m) != 1:
        sys.exit(f'{name} is defined {len(m)} times')
    return m[0]


def word(name, new):
    text(defn(name), new)


for w, n in (('SKIPWS', 1), ('ACC', 1), ('SKIPLINE', 1), ('DQ', 1)):
    d = defn(w)
    if d.count(' KEY ') != n:
        sys.exit(f'{w} has {d.count(" KEY ")} KEYs')
    text(d, d.replace(' KEY ', ' SKEY '))
text(': SKIPWS (', '\\ The source is static input (bta.py).\n: SKEY ( -- c ) KEY ;\n: SKIPWS (')
word('N-POP', """\\ The object stack (bta.py's row): open, push, pop, close an empty one.
: ONIL ( -- S ) NIL ;
: OPUSH ( S v -- S ) SWAP CONS ;
: OPOP ( S -- S v ) UNCONS SWAP ;
: OEND ( S -- ) DROP ;
: N-POP ( N -- N v ) UNPAIR SWAP OPOP -ROT SWAP PAIR SWAP ;
""")
word('N-PUSH', ': N-PUSH ( N v -- N ) SWAP UNPAIR -ROT SWAP OPUSH SWAP PAIR ;\n')
word('N-INS', defn('N-INS') + defn('LOOK-INS').replace('LOOK-INS', 'LOOK-OUTS').replace('-- d ins', '-- d outs').replace('T2@', 'T3@')
     + defn('N-INS').replace('LOOK-INS', 'LOOK-OUTS').replace('N-INS', 'N-OUTS').replace('-- N ins', '-- N outs')
     + ': N-IO ( N id -- N io ) DUP ROT SWAP N-INS ROT ROT SWAP N-OUTS ROT SWAP PAIR ;\nDEFER EVAL ( N -- N )\n')
word('N-RUN', """\\ Run items on N's stack, then put N's own items back.
: SUB ( N items -- N ) SWAP N-DRAIN -ROT SWAP N-SETI EVAL SWAP N-SETI ;
\\ A callee: its body, and its effect, which only gives a residual word's header.
: CALLEE ( S defs body ins outs -- S ) DROP DROP PAIR PAIR EVAL UNPAIR DROP ;
""")
word('N-CALL', """: N-CALL ( N id -- N )
  DUP ROT SWAP N-IO ROT ROT SWAP N-LOOK ROT PAIR
  SWAP UNPAIR ROT OVER UNPAIR DROP SWAP PAIR ROT SWAP UNPAIR UNPAIR UNPAIR CALLEE SWAP PAIR ;
""")
word('IF-N', """: IF-N ( N TE -- N )
  SWAP N-POP IF SWAP UNPAIR DROP SUB ELSE SWAP UNPAIR NIP SUB THEN EVAL ;
""")
word('EVAL-ITEM', ': EVAL-ITEM ( N item -- N ) DUP UNPAIR DROP 3 = IF UNPAIR NIP IF-N ELSE STEP-N EVAL THEN ;\n')
word('EVAL', ': EVAL ( N -- N ) N-TAKE IF EVAL-ITEM ELSE DROP THEN ;\n')
text('PAIR NIL SWAP PAIR 0 EVAL DROP ;', 'PAIR ONIL SWAP PAIR EVAL UNPAIR DROP OEND ;')
text('ELSE IF RUN-MAIN ELSE COMPILE-ALL THEN THEN ;', 'ELSE IF RUN-MAIN ELSE DROP DROP THEN THEN ;')

# what MAIN reaches, in tsk.fs's order
defs = dict(re.findall(r'^(?s:: (\S+) \(.*? ;)$\n', src, re.M) and
            [(m.group(1), m.group(0)) for m in re.finditer(r'^: (\S+) \((?s:.*?) ;$\n', src, re.M)])
words = parse('\n'.join(defs.values()))


def calls(items):
    for it in items:
        if it[0] == 'call':
            yield it[1]
        elif it[0] == 'if':
            yield from calls(it[1])
            yield from calls(it[2])


seen, todo = {'MAIN'}, ['MAIN']
while todo:
    for c in calls(words[todo.pop()].body):
        if c not in defs:
            sys.exit(f'unknown word {c}')
        if c not in seen:
            seen.add(c)
            todo.append(c)
out, have = ['\\ tski.fs: the interpreter of tsk.fs as a subject (rung 3, step 7). Made by mktski.py; edit that.\n'], set()
for n, d in defs.items():
    if n not in seen:
        continue
    for c in calls(words[n].body):
        if c not in have and c != n:
            w = words[c]
            out.append(f"DEFER {c} ( {'x ' * w.ins}-- {'x ' * w.outs})\n")
            have.add(c)
    out.append(d)
    have.add(n)
open('tski.fs', 'w').write(''.join(out))
print(f'tski.fs: {len(seen)} of {len(defs)} words')
