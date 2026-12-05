# Build omix.fs from mix.fs (OFFLINE.md, step 4): each edit must match exactly once.
import sys
src = open('mix.fs').read()
E = []
def ed(old, new): E.append((old, new))

ed("\\ mix.fs: an online specializer for L0, written in L0 (rung 3, step 2; spike/rung3/README.md).",
   "\\ omix.fs: mix.fs made offline where the outer mix needs it (rung 3, step 4; OFFLINE.md).\n"
   "\\ Generated from mix.fs by mkomix.py; edit that, not this. Differences from mix.fs:\n"
   "\\  - static input by annotation: a call to SKEY (the subject defines it as KEY) reads the\n"
   "\\    static input (at its end, EOF, statically); every KEY is residual. pos stays 0.\n"
   "\\  - no depth counters or refusals (DEPTH+, DD+): bad annotations loop instead.\n"
   "\\  - frame-local unfolding: a callee sees only its inputs (HIDE, UNHIDE; field 7 holds\n"
   "\\    the slots of what is held below).\n"
   "\\  - ( 5 . x ) opaque static: a raw L0 value the subject paired from static parts. UNPAIR\n"
   "\\    gives two of them; arithmetic and IF use x; joins and shapes trust that it is the\n"
   "\\    same on every path (the offline rule); placing one in residual code is refused (6).\n"
   "\\\n"
   "\\ mix.fs: an online specializer for L0, written in L0 (rung 3, step 2; spike/rung3/README.md).")
# values
ed(": STATIC-T? ( v -- v f ) G0 DUP 0= SWAP 4 = OR ;",
   ": STATIC-T? ( v -- v f ) G0 DUP 0= OVER 4 = OR SWAP 5 = OR ;")
ed(": MK-D ( s -- v ) 3 SWAP PAIR ;",
   ": MK-D ( s -- v ) 3 SWAP PAIR ;\n: MK-5 ( x -- v ) 5 SWAP PAIR ;\n"
   ": RAW? ( t -- f ) DUP 0= SWAP 5 = OR ;\n: NUM-T? ( t -- f ) DUP 2 < SWAP 5 = OR ;")
ed(": SKEL ( v -- sk )\n  TAG DUP 4 = IF DROP",
   ": SKEL ( v -- sk )\n  TAG DUP 4 = OVER 5 = OR IF DROP")
ed("  UNPAIR ROT UNPAIR ROT PAIR -ROT OVER =\n  IF PTAG? IF",
   "  UNPAIR ROT UNPAIR ROT PAIR -ROT OVER =\n  IF DUP 5 = IF DROP DROP 1 ELSE PTAG? IF")
ed("UNPAIR ROT SK= -ROT SK= * ELSE UNPAIR = THEN\n  ELSE DROP DROP 0 THEN ;",
   "UNPAIR ROT SK= -ROT SK= * ELSE UNPAIR = THEN THEN\n  ELSE DROP DROP 0 THEN ;")
# counters
ed(": DEPTH+ ( S -- S ) 0 X7 1 + X7 DROP G7 2000 SWAP < IF DEAD! 1 SET-ERR THEN DD+ ;",
   ": DEPTH+ ( S -- S ) ;")
ed(": DEPTH- ( S -- S ) 0 X7 1 - X7 DROP DD- ;", ": DEPTH- ( S -- S ) ;")
ed(": POS+ ( S -- S ) 0 X10 1 + X10 DROP ;", ": POS+ ( S -- S ) ;")
# placement
ed(": PL-ONE ( S v -- S ) TAG DUP 2 < IF DROP PL-NUM ELSE 3 = IF PL-DYN ELSE PL-PAIR THEN THEN ;",
   ": PL-ONE ( S v -- S )\n  TAG DUP 5 = IF DROP DROP DEAD! 6 SET-ERR\n"
   "  ELSE DUP 2 < IF DROP PL-NUM ELSE 3 = IF PL-DYN ELSE PL-PAIR THEN THEN THEN ;")
# primitives
ed(": L-PAIR ( l -- l ) UNCONS UNCONS -ROT SWAP MK-P SWAP CONS ;",
   ": BOTHRAW? ( a b -- a b f ) TAG RAW? ROT TAG RAW? ROT * -ROT SWAP ROT ;\n"
   ": MKP-SUBJ ( a b -- v ) BOTHRAW? IF VAL SWAP VAL SWAP PAIR MK-5 ELSE MK-P THEN ;\n"
   ": L-PAIR ( l -- l ) UNCONS UNCONS -ROT SWAP MKP-SUBJ SWAP CONS ;")
ed(": NUMS? ( xy -- xy f ) UNPAIR TAG 2 < ROT TAG 2 < ROT * -ROT SWAP PAIR SWAP ;",
   ": NUMS? ( xy -- xy f ) UNPAIR TAG NUM-T? ROT TAG NUM-T? ROT * -ROT SWAP PAIR SWAP ;")
ed("  APOP TAG PTAG? IF VAL UNPAIR ROT ROT APUSH SWAP APUSH ELSE",
   "  APOP TAG DUP 5 = IF DROP VAL UNPAIR MK-5 SWAP MK-5 SWAP ROT ROT APUSH SWAP APUSH\n"
   "  ELSE PTAG? IF VAL UNPAIR ROT ROT APUSH SWAP APUSH ELSE")
ed("S1 1 18 PAIR 2 PAIR RESID THEN ;", "S1 1 18 PAIR 2 PAIR RESID THEN THEN ;")
ed(": M-KEY ( S -- S )\n  0 X3 NIL? IF X3 DROP NIL 1 19 PAIR 1 PAIR RESID\n"
   "  ELSE UNCONS SWAP MK-S -ROT X3 DROP SWAP APUSH POS+ THEN ;",
   ": M-KEY ( S -- S ) NIL 1 19 PAIR 1 PAIR RESID ;\n"
   "\\ A call to SKEY: the next static character, or EOF, statically.\n"
   ": M-SKEY ( S -- S )\n  0 X3 NIL? IF X3 DROP 4294967295 MK-S APUSH\n"
   "  ELSE UNCONS SWAP MK-S -ROT X3 DROP SWAP APUSH THEN ;")
# IF
ed("  SWAP APOP TAG 2 < IF VAL ROT SWAP", "  SWAP APOP TAG NUM-T? IF VAL ROT SWAP")
# calls
ed(": M-CALL ( S id -- S )", ": M-CALL0 ( S id -- S )")
ed(": STEP ( S item -- S )",
   ": SG9 ( S -- S v ) 0 X15 G9 ROT ROT X15 DROP SWAP ;\n"
   ": M-CALL ( S id -- S ) SWAP SG9 ROT DUP ROT = IF DROP M-SKEY ELSE M-CALL0 THEN ;\n"
   ": STEP ( S item -- S )")
# errors
ed("  ELSE 4 = IF .\" no fixpoint after 30 passes\"\n"
   "  ELSE .\" more than 200 nested unfoldings under dynamic control (a recursive word missing from the specialization points?)\"\n"
   "  THEN THEN THEN THEN ;",
   "  ELSE DUP 4 = IF DROP .\" no fixpoint after 30 passes\"\n"
   "  ELSE 5 = IF .\" more than 200 nested unfoldings under dynamic control (a recursive word missing from the specialization points?)\"\n"
   "  ELSE .\" static structure (tag 5) placed in residual code\"\n"
   "  THEN THEN THEN THEN THEN ;")
# main: SKEY's id in G field 9
ed(": MK-G ( defs ids mid inp -- G )\n  0 0 PAIR PAIR",
   ": MK-G ( defs ids mid inpsk -- G )\n  UNPAIR 0 PAIR 0 SWAP PAIR PAIR")
ed(": MIX-GO ( pts defs A -- )",
   ": S-SKEY ( -- l ) 83 75 69 89 S4 ;\n"
   ": SKEY-ID ( d -- d id ) S-SKEY FOUND? IF S-SKEY ID-BY-NAME ELSE 4294967295 THEN ;\n"
   ": MIX-GO ( pts defs A -- )")
ed("  IF SWAP RESOLVE SWAP S-MAIN ID-BY-NAME NIP NIL READ-ALL MK-G 30 DRIVE PRINT",
   "  IF SWAP RESOLVE SWAP SKEY-ID SWAP S-MAIN ID-BY-NAME NIP NIL READ-ALL ROT PAIR MK-G 30 DRIVE PRINT")

# frame-local unfolding (the Poet's idea 3; OFFLINE.md): the callee sees only its inputs
ed("  NIL NIL NIL NIL 0 0 0 0 0 NIL 0 0 0 NIL NIL 0 0 0 NIL 0 0\n",
   "  NIL NIL NIL NIL 0 0 0 NIL 0 NIL 0 0 0 NIL NIL 0 0 0 NIL 0 0\n")
ed(": LIVE ( S -- S l ) G0 NIL SWAP VLEAVES* SWAP G9 ROT SWAP VLEAVES* ;",
   "\\ omix: copies of APPEND and SPLITN for lists that are dynamic to an outer mix (slots,\n"
   "\\ the ast), so that a residual word it makes of them is never reused for the static\n"
   "\\ item lists (PREPEND, APOPN keep the originals).\n"
   ": APPEND-D ( front rest -- l ) SWAP NIL? IF DROP ELSE UNCONS ROT APPEND-D CONS THEN ;\n"
   ": REVONTO-D ( acc l -- l ) NIL? IF DROP ELSE UNCONS -ROT SWAP CONS SWAP REVONTO-D THEN ;\n"
   "\\ and one for the subject's item lists (FORK, PREPEND), which stay static to it.\n"
   ": APPEND-S ( front rest -- l ) SWAP NIL? IF DROP ELSE UNCONS ROT APPEND-S CONS THEN ;\n"
   ": SPLITN-D ( l n -- rest front ) DUP 0= IF DROP NIL ELSE 1 - SWAP UNCONS ROT SPLITN-D ROT SWAP CONS THEN ;\n"
   ": LIVE ( S -- S l ) G0 NIL SWAP VLEAVES* SWAP G9 ROT SWAP VLEAVES* SWAP G7 ROT APPEND-D ;")
ed(": KEEP ( S -- S keep ) BENEATH NIL SWAP VLEAVES* SWAP G1 ROT FILTER-IN ;",
   ": KEEP ( S -- S keep ) BENEATH NIL SWAP VLEAVES* SWAP G7 ROT APPEND-D SWAP G1 ROT FILTER-IN ;")
ed(": UNFOLD ( S id -- S ) DUP ROT SWAP SGET-BI PAIR ROT PAIR ENTER SWAP DEPTH+ SEQ DEPTH- SWAP LEAVE ;",
   "\\ omix: an unfolded callee sees only its inputs. The rest of the ast is held in the frame\n"
   "\\ (R = ( rest . old7 )), its slots in field 7 so that LIVE and KEEP still count them, and\n"
   "\\ put back under the callee's outputs on return. The state at a recursive word's entry is\n"
   "\\ then the same at every depth of a non-tail recursion.\n"
   ": HIDE ( S n -- S R )\n"
   "  SWAP 0 X0 ROT SPLITN-D ROT SWAP X0 DROP 0 X7 ROT OVER OVER VLEAVES* -ROT SWAP PAIR -ROT X7 DROP SWAP ;\n"
   ": UNHIDE ( S R -- S ) UNPAIR ROT SWAP X7 DROP 0 X0 ROT APPEND-D X0 DROP ;\n"
   ": ENTER2 ( S X -- S FR ) DUP UNPAIR DROP UNPAIR NIP ROT SWAP HIDE -ROT SWAP ENTER ROT PAIR ;\n"
   ": LEAVE2 ( S FR -- S ) UNPAIR -ROT LEAVE SWAP UNHIDE ;\n"
   ": UNFOLD ( S id -- S ) DUP ROT SWAP SGET-BI PAIR ROT PAIR ENTER2 SWAP SEQ SWAP LEAVE2 ;")

# READ-ALL's reversal gets its own word, so that a division can name it alone
ed(": READ-ALL ( acc -- l ) KEY EOF? IF DROP REV ELSE SWAP CONS READ-ALL THEN ;",
   "\\ omix: the input's own reversal, so that an outer mix's division can name it alone.\n"
   ": REVONTO-IN ( acc l -- l ) NIL? IF DROP ELSE UNCONS -ROT SWAP CONS SWAP REVONTO-IN THEN ;\n"
   ": READ-ALL ( acc -- l ) KEY EOF? IF DROP NIL SWAP REVONTO-IN ELSE SWAP CONS READ-ALL THEN ;")

ed("  ROT UNPAIR ROT SWAP OVER APPEND -ROT APPEND ROT DYN+",
   "  ROT UNPAIR ROT SWAP OVER APPEND-S -ROT APPEND-S ROT DYN+")
ed(": PREPEND ( S l -- S ) SWAP 0 X13 ROT SWAP APPEND X13 DROP ;",
   ": PREPEND ( S l -- S ) SWAP 0 X13 ROT SWAP APPEND-S X13 DROP ;")

ed("  DUP PAIR SWAP G1 REV ROT SWAP MKMAP", "  DUP PAIR SWAP G1 NIL SWAP REVONTO-D ROT SWAP MKMAP")
for old, new in E:
    n = src.count(old)
    if n != 1:
        sys.exit(f'edit matches {n} times: {old[:70]!r}')
    src = src.replace(old, new)
open('omix.fs', 'w').write(src)
print('omix.fs written,', len(E), 'edits')
