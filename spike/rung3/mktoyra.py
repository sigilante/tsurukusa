# Build toyra.fs from toyr.fs (OFFLINE.md, step 5): the program text is read with SKEY (static
# input, the annotation omix.fs follows); n is still read with KEY. Each edit must match once.
# Usage: run in spike/rung3: python3 mktoyra.py
import sys
src = open('toyr.fs').read()
E = [
 ("\\ toyr.fs: spike/rung2/toyi.fs, the toy interpreter, reading the program it runs (rung 3, step 3).",
  "\\ toyra.fs: toyr.fs with its program text read by SKEY (rung 3, step 5; OFFLINE.md). Made by\n"
  "\\ mktoyra.py from toyr.fs; edit that, not this.\n"
  "\\ toyr.fs: spike/rung2/toyi.fs, the toy interpreter, reading the program it runs (rung 3, step 3)."),
 (": OR ( a b -- f ) + 0 = 0 = ;",
  ": OR ( a b -- f ) + 0 = 0 = ;\n\\ SKEY reads static input: the annotation omix.fs follows (OFFLINE.md).\n: SKEY ( -- c ) KEY ;"),
 (": RNUM ( n -- n c ) KEY DUP", ": RNUM ( n -- n c ) SKEY DUP"),
 ("  DUP 59 = IF DROP\n", "  DUP 59 = OVER 4294967295 = + IF DROP\n"),
 ("      KEY RP\n", "      SKEY RP\n"),
 (": MAIN ( -- ) NIL KEY RP", ": MAIN ( -- ) NIL SKEY RP"),
 # the reader's stack of values (the program as it is built) is static structure: SRAW
 (": RP ( stk c -- stk )\n  DUP 59", ": RP ( stk c -- stk )\n  SWAP SRAW SWAP DUP 59"),
 (": RUN ( defs S id -- S ) ROT NIL SWAP PAIR", ": RUN ( defs S id -- S ) ROT NIL SRAW SWAP PAIR"),
 # a literal from the program becomes a number the toy computes with: SNUM (omix.fs)
 (": STEP ( C S item -- C S )\n  UNPAIR SWAP DUP 0 = IF DROP PUSH EVAL",
  "\\ The annotations omix.fs follows. SNUM: a literal from the program becomes a number.\n"
  "\\ SRAW: the program, and every value of its kind, is static structure, opaque to omix.fs:\n"
  "\\ the reader's stack, and the control state C (one representation for one kind of data:\n"
  "\\ a join compares an opaque value only with an opaque one).\n"
  ": SNUM ( x -- x ) ;\n: SRAW ( x -- x ) ;\n"
  ": STEP ( C S item -- C S )\n  UNPAIR SWAP DUP 0 = IF DROP SNUM PUSH EVAL"),
]
for old, new in E:
    n = src.count(old)
    if n != 1:
        sys.exit(f'edit matches {n} times: {old[:60]!r}')
    src = src.replace(old, new)
open('toyra.fs', 'w').write(src)
print('toyra.fs written,', len(E), 'edits')
