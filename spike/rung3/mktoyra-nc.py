# Build toyra-nc.fs from toyra.fs (OFFLINE.md, step 5, bisection): the toy without CALL. A
# call item is skipped, and RUN enters the entry word's body directly, so no TAKE-N or
# CONCAT runs and the object stack is never split or rebuilt. Each edit must match once.
# Usage: run in spike/rung3 after mktoyra.py: python3 mktoyra-nc.py
import sys
src = open('toyra.fs').read()
E = [
 ("\\ toyra.fs: toyr.fs with", "\\ toyra-nc.fs: toyra.fs without CALL (mktoyra-nc.py; the step 5 bisection).\n\\ toyra.fs: toyr.fs with"),
 ("  ELSE 2 = IF CALL EVAL ELSE DO-IF", "  ELSE 2 = IF DROP EVAL ELSE DO-IF"),
 (": RUN ( defs S id -- S ) ROT NIL SRAW SWAP PAIR -ROT CALL NIP ;",
  ": RUN ( defs S id -- S ) ROT NIL SRAW SWAP PAIR -ROT ROT SWAP ENTRY UNPAIR NIP ENTER ROT EVAL NIP NIP ;"),
]
for old, new in E:
    n = src.count(old)
    if n != 1:
        sys.exit(f'edit matches {n} times: {old[:60]!r}')
    src = src.replace(old, new)
open('toyra-nc.fs', 'w').write(src)
print('toyra-nc.fs written,', len(E), 'edits')
