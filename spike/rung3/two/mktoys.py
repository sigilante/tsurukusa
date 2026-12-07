#!/usr/bin/env python3
"""Build toys.fs from ../toyra.fs (OFFLINE.md, step 7): the toy whose object stack an offline
mix can keep on the residual stack (binding time R in bta.py). Every edit must match once.

- S0 opens an object stack and S-END closes an empty one; with PUSH and POP they are the only
  words that touch it (bta.py's row words).
- A program's entry is ( ins . ( outs . body ) ). A call runs the callee on the whole stack (its
  effect keeps it to its inputs), so TAKE-N and CONCAT go.
- CALLEE ( S C ins outs -- S ) is the memo point; ins and outs only give a residual word's header.
- DO-IF runs the arm the flag picks, then, after THEN, the rest of the body once.

Usage: python3 mktoys.py (after ../mktoyra.py; writes toys.fs here)."""
import os
import re
import sys
os.chdir(os.path.dirname(os.path.abspath(__file__)))
src = open('../toyra.fs').read()


def text(old, new):
    global src
    if src.count(old) != 1:
        sys.exit(f'matches {src.count(old)} times: {old[:60]!r}')
    src = src.replace(old, new)


def word(name, new):
    """Replace the definition of name."""
    m = re.findall(r'^: ' + re.escape(name) + r' \(.*? ;\n', src, re.M | re.S)
    if len(m) != 1:
        sys.exit(f'{name} is defined {len(m)} times')
    text(m[0], new)


text("\\ toyra.fs: toyr.fs with", "\\ toys.fs: toyra.fs with its object stack marked (step 7). Made by mktoys.py; edit that.\n\\ toyra.fs: toyr.fs with")
text("entries (ins . body);", "entries (ins . (outs . body));")
text("""\\ A call hands the callee only the `ins` items its effect declares, and puts the callee's
\\ results back on the rest (TAKE-N, CONCAT). With the stack depth inside each call fixed, a
\\ specializer meets the same depth at every recursion. (tsk.fs's interpreter now does the
\\ same: N-CALL.) Unlike tsk.fs,""", """\\ A call runs the callee on the whole stack; its effect keeps it to its inputs. Unlike tsk.fs,""")
word('PUSH', """: PUSH ( S v -- S ) SWAP CONS ;
\\ Open an object stack; close an empty one.
: S0 ( -- S ) NIL ;
: S-END ( S -- ) DROP ;
""")
word('TAKE-N', '')
word('CONCAT', '')
text("\\ A call: run the callee on its `ins` items, then put its results back on the rest.\n",
     "\\ Run a callee: C is its body; ins and outs, its effect, only give a residual word's header.\n")
word('CALL', """: CALLEE ( S C ins outs -- S ) DROP DROP SWAP EVAL NIP ;
: CALL ( C S id -- C S )
  ROT SWAP ENTRY SWAP OVER UNPAIR NIP UNPAIR NIP ENTER ROT PAIR ROT SWAP
  UNPAIR UNPAIR UNPAIR DROP CALLEE ;
""")
text("\\ Run an arm, then the rest of the current body.\n", "\\ Run an arm, and drop its spent program.\n")
word('RUN-ARM', ': RUN-ARM ( C S arm -- C S ) ROT SWAP ENTER ROT EVAL NIP ;\n')
text("\\ IF: pop the flag; each arm runs itself and the rest, so both end in the same state.\n",
     "\\ IF: pop the flag, run the arm it picks, then the rest of the body.\n")
word('DO-IF', """: DO-IF ( C S te -- C S )
  SWAP POP IF SWAP UNPAIR DROP RUN-ARM ELSE SWAP UNPAIR NIP RUN-ARM THEN EVAL ;
""")
text("\\ Run word `id` of program `defs` on the stack S.\n",
     "\\ Run word `id` of program `defs` on the stack S, then drop its results and close S.\n")
word('RUN', """: CLOSE ( S n -- ) DUP 0 = IF DROP S-END ELSE 1 - SWAP POP DROP SWAP CLOSE THEN ;
: OUTS ( C id -- C n ) ENTRY UNPAIR NIP UNPAIR DROP ;
: RUN ( defs S id -- )
  ROT NIL SRAW SWAP PAIR OVER OUTS -ROT SWAP PAIR ROT SWAP UNPAIR
  ROT SWAP CALL NIP SWAP CLOSE ;
""")
word('MAIN', ': MAIN ( -- ) NIL SKEY RP UNCONS UNCONS DROP 0 READ S0 SWAP PUSH ROT RUN 10 EMIT ;\n')
open('toys.fs', 'w').write(src)
