# Build omix.fs from mix.fs (OFFLINE.md, steps 4 and 4b): each edit must match exactly once.
# Usage: run in spike/rung3 (reads ./mix.fs, writes ./omix.fs): python3 mkomix.py
import sys
src = open('mix.fs').read()
E = []
def ed(old, new): E.append((old, new))

ed("\\ mix.fs: an online specializer for L0, written in L0 (rung 3, step 2; spike/rung3/README.md).",
   "\\ omix.fs: mix.fs made offline where the outer mix needs it (rung 3, steps 4, 4b; OFFLINE.md).\n"
   "\\ Generated from mix.fs by mkomix.py; edit that, not this. Differences from mix.fs:\n"
   "\\  - static input by annotation: a call to SKEY (the subject defines it as KEY) reads the\n"
   "\\    static input (at its end, EOF, statically); every KEY is residual. pos stays 0.\n"
   "\\  - no depth counters or refusals (DEPTH+, DD+): bad annotations loop instead.\n"
   "\\  - frame-local unfolding: a callee sees only its inputs (HIDE, UNHIDE; field 7 holds\n"
   "\\    the slots of what is held below).\n"
   "\\  - ( 5 . e ) opaque static: the subject's static structure (the program it reads) made\n"
   "\\    by its annotation SRAW, or by PAIR of two such. e is self-describing: a number n is\n"
   "\\    ( 0 . n ), a pair ( 1 . ( a . b ) ), so RAW= compares two (joins and memo keys, by\n"
   "\\    value). UNPAIR gives two of them; arithmetic and IF decode numbers (NUMVAL); an opaque\n"
   "\\    number is placed as a literal, an opaque pair in residual code is refused (6).\n"
   "\\  - SKEY: SKEY-ID finds the subject's word SKEY (none: id -1, so no read is static); its\n"
   "\\    id is kept in G (field 9, with SNUM's and SRAW's), and M-CALL tests for it.\n"
   "\\  - SRAW: a call to the subject's word SRAW ( x -- x ) (defined as nothing) makes a wholly\n"
   "\\    static value opaque (tag 5, encoded: STRIP); others are left as they are.\n"
   "\\  - SNUM: a call to the subject's word SNUM ( x -- x ) (defined as nothing) makes an\n"
   "\\    opaque static value (tag 5) an ordinary static number (tag 0), compared at joins and\n"
   "\\    placed as a literal. The subject calls it where a value from its static structure\n"
   "\\    becomes a number it computes with (step 5: the toy's literals).\n"
   "\\  - copies of the list words by binding time, so that an outer mix never reuses a\n"
   "\\    residual word made for one kind of list for another: APPEND-D, REVONTO-D (slot\n"
   "\\    numbers), APPEND-S (item lists), APPEND-A, SPLITN-A (the ast), REVONTO-IN (READ-ALL).\n"
   "\\  - SETTLE keeps the kept slots as slot numbers (HOLD, GC-HELD, PLACE-HELD, PLACE-K,\n"
   "\\    PL-SLOTS), making each a value only as it is placed (step 4b).\n"
   "\\  - rolls and picks write to the code list alone (ROLL-C, PICK-C, CPRIM).\n"
   "\\  - field 7 starts as NIL (the held slots), not 0.\n"
   "\\\n"
   "\\ mix.fs: an online specializer for L0, written in L0 (rung 3, step 2; spike/rung3/README.md).")
# values
ed(": STATIC-T? ( v -- v f ) G0 DUP 0= SWAP 4 = OR ;",
   ": STATIC-T? ( v -- v f ) G0 DUP 0= OVER 4 = OR SWAP 5 = OR ;")
ed(": MK-D ( s -- v ) 3 SWAP PAIR ;",
   ": MK-D ( s -- v ) 3 SWAP PAIR ;\n: MK-5 ( x -- v ) 5 SWAP PAIR ;\n"
   ": NUM-T? ( t -- f ) DUP 2 < SWAP 5 = OR ;")
ed(": SKEL ( v -- sk )\n  TAG DUP 4 = IF DROP",
   "\\ omix: opaque values (tag 5): a number's value, and equality of two encodings.\n"
   ": NUMVAL ( v -- n ) TAG 5 = IF VAL UNPAIR NIP ELSE VAL THEN ;\n"
   ": RAW= ( e1 e2 -- f )\n"
   "  UNPAIR ROT UNPAIR ROT PAIR -ROT OVER =\n"
   "  IF 0= IF UNPAIR = ELSE UNPAIR UNPAIR ROT UNPAIR ROT RAW= -ROT RAW= * THEN\n"
   "  ELSE DROP DROP 0 THEN ;\n"
   ": SKEL ( v -- sk )\n  TAG DUP 4 = OVER 5 = OR IF DROP")
# memo keys keep opaque static values (step 5: GSKEL made the toy's program dynamic in every key)
ed(": GSKEL ( v -- sk )\n  TAG DUP 4 = IF DROP",
   ": GSKEL ( v -- sk )\n  TAG DUP 4 = OVER 5 = OR IF DROP")
ed("  UNPAIR ROT UNPAIR ROT PAIR -ROT OVER =\n  IF PTAG? IF",
   "  UNPAIR ROT UNPAIR ROT PAIR -ROT OVER =\n  IF DUP 5 = IF DROP UNPAIR RAW= ELSE PTAG? IF")
ed("UNPAIR ROT SK= -ROT SK= * ELSE UNPAIR = THEN\n  ELSE DROP DROP 0 THEN ;",
   "UNPAIR ROT SK= -ROT SK= * ELSE UNPAIR = THEN THEN\n  ELSE DROP DROP 0 THEN ;")
# counters
ed(": DEPTH+ ( S -- S ) 0 X7 1 + X7 DROP G7 2000 SWAP < IF DEAD! 1 SET-ERR THEN DD+ ;",
   ": DEPTH+ ( S -- S ) ;")
ed(": DEPTH- ( S -- S ) 0 X7 1 - X7 DROP DD- ;", ": DEPTH- ( S -- S ) ;")
ed(": POS+ ( S -- S ) 0 X10 1 + X10 DROP ;", ": POS+ ( S -- S ) ;")
# placement
ed(": PL-ONE ( S v -- S ) TAG DUP 2 < IF DROP PL-NUM ELSE 3 = IF PL-DYN ELSE PL-PAIR THEN THEN ;",
   ": PL-ONE ( S v -- S )\n  TAG DUP 5 = IF DROP VAL UNPAIR SWAP 0= IF MK-S PL-NUM ELSE DROP DEAD! 6 SET-ERR THEN\n"
   "  ELSE DUP 2 < IF DROP PL-NUM ELSE 3 = IF PL-DYN ELSE PL-PAIR THEN THEN THEN ;")
# primitives
ed(": L-PAIR ( l -- l ) UNCONS UNCONS -ROT SWAP MK-P SWAP CONS ;",
   ": BOTH5? ( a b -- a b f ) TAG 5 = ROT TAG 5 = ROT * -ROT SWAP ROT ;\n"
   ": MKP-SUBJ ( a b -- v ) BOTH5? IF VAL SWAP VAL SWAP PAIR 1 SWAP PAIR MK-5 ELSE MK-P THEN ;\n"
   ": L-PAIR ( l -- l ) UNCONS UNCONS -ROT SWAP MKP-SUBJ SWAP CONS ;")
ed(": NUMS? ( xy -- xy f ) UNPAIR TAG 2 < ROT TAG 2 < ROT * -ROT SWAP PAIR SWAP ;",
   ": NUMS? ( xy -- xy f ) UNPAIR TAG NUM-T? ROT TAG NUM-T? ROT * -ROT SWAP PAIR SWAP ;")
ed("  APOP TAG PTAG? IF VAL UNPAIR ROT ROT APUSH SWAP APUSH ELSE",
   "  APOP TAG DUP 5 = IF DROP VAL UNPAIR NIP UNPAIR MK-5 SWAP MK-5 SWAP ROT ROT APUSH SWAP APUSH\n"
   "  ELSE PTAG? IF VAL UNPAIR ROT ROT APUSH SWAP APUSH ELSE")
ed("S1 1 18 PAIR 2 PAIR RESID THEN ;", "S1 1 18 PAIR 2 PAIR RESID THEN THEN ;")
ed(": M-KEY ( S -- S )\n  0 X3 NIL? IF X3 DROP NIL 1 19 PAIR 1 PAIR RESID\n"
   "  ELSE UNCONS SWAP MK-S -ROT X3 DROP SWAP APUSH POS+ THEN ;",
   ": M-KEY ( S -- S ) NIL 1 19 PAIR 1 PAIR RESID ;\n"
   "\\ A call to SKEY: the next static character, or EOF, statically.\n"
   ": M-SKEY ( S -- S )\n  0 X3 NIL? IF X3 DROP 4294967295 MK-S APUSH\n"
   "  ELSE UNCONS SWAP MK-S -ROT X3 DROP SWAP APUSH THEN ;")
# IF
ed("  SWAP APOP TAG 2 < IF VAL ROT SWAP", "  SWAP APOP TAG NUM-T? IF NUMVAL ROT SWAP")
ed("  SWAP UNPAIR VAL SWAP VAL SWAP ROT\n  DUP 16 =", "  SWAP UNPAIR NUMVAL SWAP NUMVAL SWAP ROT\n  DUP 16 =")
ed("  DUP 16 = IF OVER UNPAIR NIP VAL 0= ELSE 0 THEN IF RESID-BIN", "  DUP 16 = IF OVER UNPAIR NIP NUMVAL 0= ELSE 0 THEN IF RESID-BIN")
# calls
ed(": M-CALL ( S id -- S )", ": M-CALL0 ( S id -- S )")
ed(": STEP ( S item -- S )",
   ": SG9 ( S -- S v ) 0 X15 G9 ROT ROT X15 DROP SWAP ;\n"
   ": M-SNUM ( S -- S ) APOP TAG 5 = IF NUMVAL MK-S THEN APUSH ;\n"
   "\\ The encoding of a wholly static value: a number ( 0 . n ), a pair ( 1 . ( a . b ) ).\n"
   ": STRIP ( v -- e )\n"
   "  TAG DUP 4 = IF DROP VAL UNPAIR STRIP SWAP STRIP SWAP PAIR 1 SWAP PAIR\n"
   "  ELSE 5 = IF VAL ELSE VAL 0 SWAP PAIR THEN THEN ;\n"
   ": M-SRAW ( S -- S ) APOP STATIC-T? IF STRIP MK-5 THEN APUSH ;\n"
   "\\ G field 9: ( SKEY's id . ( SNUM's id . SRAW's id ) ).\n"
   ": M-CALL ( S id -- S )\n"
   "  SWAP SG9 UNPAIR DROP ROT DUP ROT = IF DROP M-SKEY\n"
   "  ELSE SWAP SG9 UNPAIR NIP UNPAIR DROP ROT DUP ROT = IF DROP M-SNUM\n"
   "  ELSE SWAP SG9 UNPAIR NIP UNPAIR NIP ROT DUP ROT = IF DROP M-SRAW ELSE M-CALL0 THEN THEN THEN ;\n"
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
   ": S-SNUM ( -- l ) 83 78 85 77 S4 ;\n"
   ": SNUM-ID ( d -- d id ) S-SNUM FOUND? IF S-SNUM ID-BY-NAME ELSE 4294967295 THEN ;\n"
   ": S-SRAW ( -- l ) 83 82 65 87 S4 ;\n"
   ": SRAW-ID ( d -- d id ) S-SRAW FOUND? IF S-SRAW ID-BY-NAME ELSE 4294967295 THEN ;\n"
   ": ANN-IDS ( d -- d ids ) SKEY-ID SWAP SNUM-ID SWAP SRAW-ID ROT SWAP PAIR ROT SWAP PAIR ;\n"
   ": MIX-GO ( pts defs A -- )")
ed("  IF SWAP RESOLVE SWAP S-MAIN ID-BY-NAME NIP NIL READ-ALL MK-G 30 DRIVE PRINT",
   "  IF SWAP RESOLVE SWAP ANN-IDS SWAP S-MAIN ID-BY-NAME NIP NIL READ-ALL ROT PAIR MK-G 30 DRIVE PRINT")

# frame-local unfolding (the Poet's idea 3; OFFLINE.md): the callee sees only its inputs
ed("  NIL NIL NIL NIL 0 0 0 0 0 NIL 0 0 0 NIL NIL 0 0 0 NIL 0 0\n",
   "  NIL NIL NIL NIL 0 0 0 NIL 0 NIL 0 0 0 NIL NIL 0 0 0 NIL 0 0\n")
ed(": LIVE ( S -- S l ) G0 NIL SWAP VLEAVES* SWAP G9 ROT SWAP VLEAVES* ;",
   "\\ omix: copies of APPEND for lists whose binding times differ to an outer mix, so that a\n"
   "\\ residual word it makes of one is never reused for another: -D for slot numbers\n"
   "\\ (dynamic: their number is the program's), -S for the subject's item lists (static),\n"
   "\\ -A for the ast's values (tags static, held and put back by HIDE and UNHIDE).\n"
   ": APPEND-D ( front rest -- l ) SWAP NIL? IF DROP ELSE UNCONS ROT APPEND-D CONS THEN ;\n"
   ": REVONTO-D ( acc l -- l ) NIL? IF DROP ELSE UNCONS -ROT SWAP CONS SWAP REVONTO-D THEN ;\n"
   ": APPEND-S ( front rest -- l ) SWAP NIL? IF DROP ELSE UNCONS ROT APPEND-S CONS THEN ;\n"
   ": APPEND-A ( front rest -- l ) SWAP NIL? IF DROP ELSE UNCONS ROT APPEND-A CONS THEN ;\n"
   ": SPLITN-A ( l n -- rest front ) DUP 0= IF DROP NIL ELSE 1 - SWAP UNCONS ROT SPLITN-A ROT SWAP CONS THEN ;\n"
   ": LIVE ( S -- S l ) G0 NIL SWAP VLEAVES* SWAP G9 ROT SWAP VLEAVES* SWAP G7 ROT APPEND-D ;")
ed(": KEEP ( S -- S keep ) BENEATH NIL SWAP VLEAVES* SWAP G1 ROT FILTER-IN ;",
   ": KEEP ( S -- S keep ) BENEATH NIL SWAP VLEAVES* SWAP G7 ROT APPEND-D SWAP G1 ROT FILTER-IN ;")
ed(": UNFOLD ( S id -- S ) DUP ROT SWAP SGET-BI PAIR ROT PAIR ENTER SWAP DEPTH+ SEQ DEPTH- SWAP LEAVE ;",
   "\\ omix: an unfolded callee sees only its inputs. The rest of the ast is held in the frame\n"
   "\\ (R = ( rest . old7 )), its slots in field 7 so that LIVE and KEEP still count them, and\n"
   "\\ put back under the callee's outputs on return. The state at a recursive word's entry is\n"
   "\\ then the same at every depth of a non-tail recursion.\n"
   ": HIDE ( S n -- S R )\n"
   "  SWAP 0 X0 ROT SPLITN-A ROT SWAP X0 DROP 0 X7 ROT OVER OVER VLEAVES* -ROT SWAP PAIR -ROT X7 DROP SWAP ;\n"
   ": UNHIDE ( S R -- S ) UNPAIR ROT SWAP X7 DROP 0 X0 ROT APPEND-A X0 DROP ;\n"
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
# Option (b) of OFFLINE.md's evaluation: SETTLE keeps the kept slots as slot numbers (field 7
# while it collects garbage and places vals; then each slot made a value only as it is
# placed), never as a list of tagged values, whose length the program decides.
ed(": KD ( l -- l ) NIL? IF ELSE UNCONS SWAP MK-D SWAP KD CONS THEN ;\n"
   "\\ End a body: the residual stack becomes exactly keep (at the bottom, in order) and then\n"
   "\\ vals; returns how many slots vals took. The ast is left empty.\n"
   ": SETTLE ( S keep vals -- S n )\n"
   "  PAIR DUP UNPAIR SWAP KD SWAP APPEND ROT SWAP X0 DROP GC\n"
   "  G1 ROT DUP UNPAIR DROP ROT NUMLIST=\n"
   "  IF UNPAIR SWAP KD ROT SWAP X0 DROP SWAP PLACE\n"
   "  ELSE UNPAIR SWAP DUP LEN -ROT REV KD SWAP APPEND ROT NIL X0 DROP SWAP PLACE ROT - THEN\n"
   "  SWAP NIL X0 DROP SWAP ;",
   "\\ omix: the kept slots stay slot numbers (an outer mix sees a list of numbers of unknown\n"
   "\\ length, not of tagged values). HOLD makes them field 7, which LIVE counts, and returns\n"
   "\\ the old field 7. keep already holds field 7's slots (KEEP adds them), so field 7 is\n"
   "\\ replaced, not added to (counted twice, a kept slot looked live and was copied).\n"
   ": HOLD ( S keep -- S old7 ) X7 ;\n"
   ": GC-HELD ( S keep -- S ) HOLD SWAP GC SWAP X7 DROP ;\n"
   ": PLACE-HELD ( S keep vals -- S n ) -ROT HOLD ROT ROT SWAP PLACE ROT ROT SWAP X7 DROP SWAP ;\n"
   "\\ Place the slots ks (deepest first) and then vals, vals pending meanwhile so that LIVE\n"
   "\\ counts their slots; returns how many slots vals took.\n"
   ": PL-SLOTS ( S ks -- S ) NIL? IF DROP ELSE UNCONS -ROT MK-D PL-DYN SWAP PL-SLOTS THEN ;\n"
   ": PLACE-K ( S ks vals -- S n )\n"
   "  ROT SWAP X9 DROP 0 X8 DROP SWAP PL-SLOTS G8 SWAP PL-LOOP 0 X8 ROT - ;\n"
   "\\ PLACE-K with field 7 empty: ks moves the kept slots (field 7's among them) into place.\n"
   ": PLACE-K0 ( S ks vals -- S n )\n"
   "  PAIR SWAP NIL HOLD ROT SWAP -ROT UNPAIR PLACE-K ROT ROT SWAP X7 DROP SWAP ;\n"
   "\\ End a body: the residual stack becomes exactly keep (at the bottom, in order) and then\n"
   "\\ vals; returns how many slots vals took. The ast is left empty.\n"
   ": SETTLE ( S keep vals -- S n )\n"
   "  ROT OVER AST! ROT DUP ROT SWAP GC-HELD NIL AST!\n"
   "  G1 SWAP -ROT OVER NUMLIST=\n"
   "  IF ROT PLACE-HELD ELSE NIL SWAP REVONTO-D ROT PLACE-K0 THEN ;")
# The rolls and picks write only code, so they take the code list, not the whole state: an
# outer mix's division then names one list (ROLL-C:0, PICK-C:0), and the rest of the state
# does not enter their memo keys (step 4b: 63 of 105 keys were ROLL-T and PICK-T).
ed(": ROLL-T ( S d -- S )\n"
   "  DUP 0= IF DROP ELSE DUP 1 = IF DROP 8 PRIM+ ELSE DUP 2 = IF DROP 10 PRIM+\n"
   "  ELSE 1 - SWAP 17 PRIM+ SWAP ROLL-T 8 PRIM+ 18 PRIM+ 10 PRIM+ THEN THEN THEN ;",
   ": CPRIM ( c k -- c ) 1 SWAP PAIR SWAP CONS ;\n"
   ": ROLL-C ( c d -- c )\n"
   "  DUP 0= IF DROP ELSE DUP 1 = IF DROP 8 CPRIM ELSE DUP 2 = IF DROP 10 CPRIM\n"
   "  ELSE 1 - SWAP 17 CPRIM SWAP ROLL-C 8 CPRIM 18 CPRIM 10 CPRIM THEN THEN THEN ;\n"
   ": ROLL-T ( S d -- S ) SWAP 0 X2 ROT ROLL-C X2 DROP ;")
ed(": PICK-T ( S d -- S )\n"
   "  DUP 0= IF DROP 6 PRIM+ ELSE DUP 1 = IF DROP 9 PRIM+\n"
   "  ELSE 1 - SWAP 17 PRIM+ SWAP PICK-T 8 PRIM+ 18 PRIM+ 10 PRIM+ THEN THEN ;",
   ": PICK-C ( c d -- c )\n"
   "  DUP 0= IF DROP 6 CPRIM ELSE DUP 1 = IF DROP 9 CPRIM\n"
   "  ELSE 1 - SWAP 17 CPRIM SWAP PICK-C 8 CPRIM 18 CPRIM 10 CPRIM THEN THEN ;\n"
   ": PICK-T ( S d -- S ) SWAP 0 X2 ROT PICK-C X2 DROP ;")
# Binding-time improvement (step 5): placement and GC read only the slot bookkeeping of S
# (fields 0, 1, 2, 4, 6, 7, 8, 9) and G's error field. Each loop runs on S with the other
# fields swapped for constants (STASH), so an outer mix's memo keys for these loops do not
# carry the body being walked (13), the word (11) or the globals (15): on the toy's second
# projection 349 of 791 keys were PL-ONE, differing in those fields alone. G's stand-in is
# a record whose err (field 8) is 0; UNSTASH copies an error set there to the real G.
FIELDS = [3, 5, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19]
# INST-ALL reads only fresh (6) and res (1) and pushes on the ast (0); it hides the residual
# code (2), dead (4), held (7), placed (8) and pending (9) too (step 5: INST's keys varied in them).
FIELDS_I = sorted(FIELDS + [2, 4, 7, 8, 9])
def stash(i):
    return ('G-STUB' if i == 15 else '0') + f' X{i} ROT CONS SWAP'
def unstash(i):
    if i == 15:
        return 'SWAP UNCONS -ROT X15 G8 NIP DUP IF SET-ERR ELSE DROP THEN'
    return f'SWAP UNCONS -ROT X{i} DROP'
ed(": GC ( S -- S ) LIVE",
   "\\ STASH / UNSTASH: see mkomix.py (binding-time improvement for placement and GC).\n"
   ": G-STUB ( -- g ) 0 0 0 0 0 0 0 0 0 0 PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR ;\n"
   ": STASH ( S -- k S ) NIL SWAP " + ' '.join(stash(i) for i in FIELDS) + " ;\n"
   ": UNSTASH ( k S -- S ) " + ' '.join(unstash(i) for i in reversed(FIELDS)) + " SWAP DROP ;\n"
   ": STASH-I ( S -- k S ) NIL SWAP " + ' '.join(stash(i) for i in FIELDS_I) + " ;\n"
   ": UNSTASH-I ( k S -- S ) " + ' '.join(unstash(i) for i in reversed(FIELDS_I)) + " SWAP DROP ;\n"
   ": GC0 ( S -- S ) LIVE")
ed("ROLL 7 PRIM+ RES-DROP NIP GC ELSE DROP DROP THEN ;",
   "ROLL 7 PRIM+ RES-DROP NIP GC0 ELSE DROP DROP THEN ;\n"
   ": GC ( S -- S ) STASH GC0 UNSTASH ;")
ed(": GC-L ( S l -- S ) NIL? IF DROP ELSE UNCONS -ROT DROP-SLOT? SWAP GC-L THEN ;",
   ": GC-L0 ( S l -- S ) NIL? IF DROP ELSE UNCONS -ROT DROP-SLOT? SWAP GC-L0 THEN ;\n"
   ": GC-L ( S l -- S ) SWAP STASH ROT GC-L0 UNSTASH ;")
ed(": CONSUME ( S n -- S ) DUP 0= IF DROP ELSE 1 - SWAP RES-DROP SWAP CONSUME THEN ;",
   ": CONSUME0 ( S n -- S ) DUP 0= IF DROP ELSE 1 - SWAP RES-DROP SWAP CONSUME0 THEN ;\n"
   ": CONSUME ( S n -- S ) SWAP STASH ROT CONSUME0 UNSTASH ;")
ed(": PL-LOOP ( S -- S ) G9 NIL? IF DROP ELSE DROP PEND-POP PL-ONE PL-LOOP THEN ;",
   ": PL-LOOP0 ( S -- S ) G9 NIL? IF DROP ELSE DROP PEND-POP PL-ONE PL-LOOP0 THEN ;\n"
   ": PL-LOOP ( S -- S ) STASH PL-LOOP0 UNSTASH ;")
ed(": PL-SLOTS ( S ks -- S ) NIL? IF DROP ELSE UNCONS -ROT MK-D PL-DYN SWAP PL-SLOTS THEN ;",
   ": PL-SLOTS0 ( S ks -- S ) NIL? IF DROP ELSE UNCONS -ROT MK-D PL-DYN SWAP PL-SLOTS0 THEN ;\n"
   ": PL-SLOTS ( S ks -- S ) SWAP STASH ROT PL-SLOTS0 UNSTASH ;")
ed(": INST-ALL ( S l -- S ) NIL? IF DROP ELSE UNCONS -ROT INST APUSH SWAP INST-ALL THEN ;",
   ": INST-ALL0 ( S l -- S ) NIL? IF DROP ELSE UNCONS -ROT INST APUSH SWAP INST-ALL0 THEN ;\n"
   ": INST-ALL ( S l -- S ) SWAP STASH-I ROT INST-ALL0 UNSTASH-I ;")
# Step 5, arity-only case split (Neal, 2026-12-07; needs MIX_CPS in the outer). A residual
# word's recorded output shapes are generalized to a closed family (GEN-SK): a dynamic value,
# an opaque value, or an L0 list spine of at most 4 cells with dynamic items ending in the
# static nil. Where a shape comes from the memo table (dynamic once the table is), TRICK-S
# rebuilds it from a number (EL-KIND, residual in the outer: MIX_DIV EL-KIND:0) by a chain of
# IFs, one static skeleton per arm; the count of outputs is the callee's declared outs (now
# kept in the word trie next to body and ins), carried in field 18. In the first projection
# the split is the identity; the generalization makes residual words return constants as
# runtime values, so the first projection is no longer byte-identical to mix.fs.
ed(": ENT>X ( e -- p ) DUP ID-OF SWAP DUP BODY-OF SWAP INS-OF PAIR 1 SWAP PAIR PAIR ;",
   ": OUTS-OF ( e -- outs ) UNPAIR NIP UNPAIR NIP UNPAIR NIP UNPAIR DROP ;\n"
   ": ENT>X ( e -- p ) DUP ID-OF SWAP DUP BODY-OF OVER INS-OF PAIR SWAP OUTS-OF PAIR 1 SWAP PAIR PAIR ;")
ed("  IF UNPAIR ELSE DROP 2 X8 DROP NIL 0 THEN ;",
   "  IF UNPAIR DROP UNPAIR ELSE DROP 2 X8 DROP NIL 0 THEN ;\n"
   ": GET-OUTS ( G id -- G outs )\n"
   "  SWAP 0 X4 ROT TL ROT ROT X4 DROP SWAP UNPAIR SWAP\n"
   "  IF UNPAIR NIP ELSE DROP 0 THEN ;")
ed(": SGET-BI ( S id -- S body ins ) SWAP 0 X15 ROT GET-BI PAIR SWAP ROT SWAP X15 DROP SWAP UNPAIR ;",
   ": SGET-BI ( S id -- S body ins ) SWAP 0 X15 ROT GET-BI PAIR SWAP ROT SWAP X15 DROP SWAP UNPAIR ;\n"
   ": SGET-OUTS ( S id -- S outs ) SWAP 0 X15 ROT GET-OUTS SWAP ROT SWAP X15 DROP SWAP ;")
ed(": CALL-EMIT ( S mid sh -- S )\n",
   ": CELL-PARTS? ( sk -- f )\n"
   "  VAL UNPAIR SWAP TAG 0 = IF VAL 1 = IF TAG NIP PTAG? ELSE DROP 0 THEN ELSE DROP DROP 0 THEN ;\n"
   "\\ A list cell ( 1 . ( item . rest ) ) as a skeleton: a pair (tag 2, or 4 when all static).\n"
   ": CELL? ( sk -- f ) TAG PTAG? IF CELL-PARTS? ELSE DROP 0 THEN ;\n"
   ": TNIL ( -- sk ) 0 0 PAIR 0 0 PAIR 0 0 PAIR PAIR 4 SWAP PAIR PAIR 4 SWAP PAIR ;\n"
   ": MK-CELL ( rest -- sk ) 0 MK-D SWAP PAIR 2 SWAP PAIR 0 1 PAIR SWAP PAIR 2 SWAP PAIR ;\n"
   ": GEN-SK ( sk d -- sk )\n"
   "  SWAP TAG 5 = IF NIP\n"
   "  ELSE DUP CELL?\n"
   "    IF SWAP DUP 0= IF DROP DROP 0 MK-D\n"
   "      ELSE 1 - SWAP VAL UNPAIR NIP VAL UNPAIR NIP SWAP GEN-SK MK-CELL THEN\n"
   "    ELSE DUP TNIL SK= IF NIP ELSE DROP DROP 0 MK-D THEN THEN THEN ;\n"
   ": GEN-SH ( sh -- sh ) NIL? IF ELSE UNCONS SWAP 4 GEN-SK SWAP GEN-SH CONS THEN ;\n"
   ": SPINE-LEN ( sk n -- n )\n"
   "  OVER CELL? IF 1 + SWAP VAL UNPAIR NIP VAL UNPAIR NIP SWAP SPINE-LEN ELSE NIP THEN ;\n"
   ": EL-KIND ( sk -- sk k ) TAG DUP 3 = IF DROP 0 ELSE 5 = IF 1 ELSE DUP 0 SPINE-LEN 2 + THEN THEN ;\n"
   ": EL-TRICK ( sk -- sk ) EL-KIND\n"
   "  DUP 1 = IF DROP VAL 5 SWAP PAIR\n"
   "  ELSE DUP 2 = IF DROP DROP TNIL\n"
   "  ELSE DUP 3 = IF DROP DROP TNIL MK-CELL\n"
   "  ELSE DUP 4 = IF DROP DROP TNIL MK-CELL MK-CELL\n"
   "  ELSE DUP 5 = IF DROP DROP TNIL MK-CELL MK-CELL MK-CELL\n"
   "  ELSE 6 = IF DROP TNIL MK-CELL MK-CELL MK-CELL MK-CELL\n"
   "  ELSE DROP 0 MK-D THEN THEN THEN THEN THEN THEN ;\n"
   ": SH-TRICK ( sh n -- sh )\n"
   "  DUP 0= IF DROP DROP NIL ELSE 1 - SWAP UNCONS SWAP EL-TRICK SWAP ROT SH-TRICK CONS THEN ;\n"
   ": TRICK-S ( S sh -- S sh ) SWAP G18 ROT SWAP SH-TRICK ;\n"
   ": CALL-EMIT ( S mid sh -- S )\n  ROT SWAP TRICK-S ROT SWAP\n")
ed(": MEMO-CALL ( S id -- S )\n  DUP ROT",
   ": MEMO-CALL ( S id -- S )\n  SWAP OVER SGET-OUTS X18 DROP SWAP\n  DUP ROT")
ed(": LIVE-END ( S -- G )\n"
   "  AOUTS SKEL-ALL OVER G16 NIP ROT SWAP SMEMO-SHAPE PAIR SWAP DROP ROT SWAP UNPAIR\n"
   "  SWAP IF OVER OVER JOINSH ROT DROP DUP ROT SKLIST= 0= ELSE DROP 1 THEN\n",
   ": LIVE-END ( S -- G )\n"
   "  G11 SGET-OUTS X18 DROP\n"
   "  AOUTS SKEL-ALL GEN-SH OVER G16 NIP ROT SWAP SMEMO-SHAPE PAIR SWAP DROP ROT SWAP UNPAIR\n"
   "  SWAP IF OVER OVER JOINSH GEN-SH ROT DROP ROT SWAP TRICK-S ROT OVER SWAP SKLIST= 0=\n"
   "  ELSE DROP 1 THEN\n")
# The Trick on the driver (step 5, after the bisection; OFFLINE.md). A residual word's
# memo key names the subject word it specializes (field 11, wid), and S-FROM fetched that
# word's body by it. To an outer mix the memo table is dynamic, so the body was dynamic and
# the outer specialized SEQ on unknown code (13 of 43 SEQ keys in the call-free toy's run).
# But wid is one of a static set: a point's callee, or MAIN for residual 0. SPEC-W tries
# each in turn and specializes with the matching one, static; each arm runs SEQ and END-SPEC
# whole, so no join at the IF chain merges the arms' code. MAIN's id joins the annotation
# ids in G field 9: ( SKEY . ( SNUM . ( SRAW . MAIN ) ) ).
ed(": ANN-IDS ( d -- d ids ) SKEY-ID SWAP SNUM-ID SWAP SRAW-ID ROT",
   ": ANN-IDS ( d -- d ids ) SKEY-ID SWAP SNUM-ID SWAP SRAW-ID SWAP S-MAIN ID-BY-NAME ROT SWAP PAIR ROT")
ed("  ELSE SWAP SG9 UNPAIR NIP UNPAIR NIP ROT DUP ROT = IF DROP M-SRAW",
   "  ELSE SWAP SG9 UNPAIR NIP UNPAIR NIP UNPAIR DROP ROT DUP ROT = IF DROP M-SRAW")
ed("  G11 SGET-BI DROP X13 DROP SG6 X14 DROP ;\n", "  SG6 X14 DROP ;\n")
ed(": PASS-LOOP ( G id -- G )\n",
   ": SMID ( S -- S mid ) SG9 UNPAIR NIP UNPAIR NIP UNPAIR NIP ;\n"
   "\\ Specialize S as word c (static): its body, then the walk.\n"
   ": SPEC-C ( S c -- G ) SWAP OVER X11 DROP SWAP SGET-BI DROP X13 DROP SEQ END-SPEC ;\n"
   "\\ The Trick: wid is a point's callee or MAIN; find which, and specialize with it static.\n"
   ": TRICK-W ( S pts -- G )\n"
   "  NIL? IF DROP SMID SPEC-C\n"
   "  ELSE UNCONS SWAP UNPAIR NIP ROT G11 ROT DUP ROT =\n"
   "    IF ROT DROP SPEC-C ELSE DROP SWAP TRICK-W THEN\n"
   "  THEN ;\n"
   ": SPEC-W ( S -- G ) G14 TRICK-W ;\n"
   ": PASS-LOOP ( G id -- G )\n")
ed("OVER SWAP < IF DUP ROT SWAP S-FROM SEQ END-SPEC SWAP 1 + PASS-LOOP",
   "OVER SWAP < IF DUP ROT SWAP S-FROM SPEC-W SWAP 1 + PASS-LOOP")
# The arity split on inputs (step 5; OFFLINE.md). S-FROM rebuilt a residual word's abstract
# arguments from its memo key, which is dynamic to an outer mix, so the abstract stack's shape
# was dynamic (wholly, in 20 of 65 SEQ keys of the call-free toy). As for outputs: a key's
# arguments are generalized to the closed family (GEN-SH), a call lifts its arguments by the
# same skeletons, and SPEC-C, where the word is static, rebuilds each argument from its kind
# (SH-TRICK, the word's ins giving the count) before instantiating it.
# (KEY-OF moves below GEN-SH, before its one caller's CALL-EMIT.)
ed("\\ A call made a residual word: key ( callee . ( pos . args ) ), args generalized.\n: KEY-OF ( S id -- S key )\n  MK-S SWAP G10 MK-S SWAP G9 GSKEL-ALL KEYLIST ROT SWAP MK-P ROT SWAP MK-P ;\n", "")
ed(": CALL-EMIT ( S mid sh -- S )\n",
   "\\ A call made a residual word: key ( callee . ( pos . args ) ), args generalized to the closed family (GEN-SH).\n"
   ": KEY-OF ( S id -- S key )\n  MK-S SWAP G10 MK-S SWAP G9 GSKEL-ALL GEN-SH KEYLIST ROT SWAP MK-P ROT SWAP MK-P ;\n"
   ": CALL-EMIT ( S mid sh -- S )\n")
ed("  PAIR SWAP 0 X9 DUP GSKEL-ALL LIFT PLACE",
   "  PAIR SWAP 0 X9 DUP GSKEL-ALL GEN-SH LIFT PLACE")
ed("  PAIR PAIR UNPAIR -ROT X11 DROP SWAP UNPAIR -ROT X10 DROP SWAP REV INST-ALL\n  G1 LEN X17 DROP SG7",
   "  PAIR PAIR UNPAIR -ROT X11 DROP SWAP UNPAIR -ROT X10 DROP SWAP X18 DROP\n  SG7")
ed(": SPEC-C ( S c -- G ) SWAP OVER X11 DROP SWAP SGET-BI DROP X13 DROP SEQ END-SPEC ;",
   ": SPEC-C ( S c -- G )\n"
   "  SWAP OVER X11 DROP SWAP SGET-BI ROT 0 X18 ROT SH-TRICK REV INST-ALL\n"
   "  G1 LEN X17 DROP SWAP X13 DROP SEQ END-SPEC ;")
# Diagnostic (OMIX_DIAG=1; not for results): each caller of INST-ALL gets its own copy of
# the loop (INST-J for MERGE, INST-C for CALL-EMIT), so an outer mix's memo keys name it.
import os
if os.environ.get('OMIX_DIAG'):
    ed(": INST-ALL ( S l -- S ) SWAP STASH-I ROT INST-ALL0 UNSTASH-I ;\n",
       ": INST-ALL ( S l -- S ) SWAP STASH-I ROT INST-ALL0 UNSTASH-I ;\n"
       ": INST-J ( S sk -- S v )\n"
       "  TAG DUP 2 = IF DROP VAL UNPAIR ROT SWAP INST-J ROT SWAP -ROT INST-J ROT MK-P\n"
       "  ELSE 3 = IF DROP NEWSLOT THEN THEN ;\n"
       ": INST-ALL0J ( S l -- S ) NIL? IF DROP ELSE UNCONS -ROT INST-J APUSH SWAP INST-ALL0J THEN ;\n"
       ": INST-ALLJ ( S l -- S ) SWAP STASH-I ROT INST-ALL0J UNSTASH-I ;\n"
       ": INST-C ( S sk -- S v )\n"
       "  TAG DUP 2 = IF DROP VAL UNPAIR ROT SWAP INST-C ROT SWAP -ROT INST-C ROT MK-P\n"
       "  ELSE 3 = IF DROP NEWSLOT THEN THEN ;\n"
       ": INST-ALL0C ( S l -- S ) NIL? IF DROP ELSE UNCONS -ROT INST-C APUSH SWAP INST-ALL0C THEN ;\n"
       ": INST-ALLC ( S l -- S ) SWAP STASH-I ROT INST-ALL0C UNSTASH-I ;\n")
    ed("NIL X18 X0 DROP SWAP REV INST-ALL DYN- ;", "NIL X18 X0 DROP SWAP REV INST-ALLJ DYN- ;")
    ed("  SWAP UNPAIR ROT SWAP CODE+ SWAP REV INST-ALL ;", "  SWAP UNPAIR ROT SWAP CODE+ SWAP REV INST-ALLC ;")
for old, new in E:
    n = src.count(old)
    if n != 1:
        sys.exit(f'edit matches {n} times: {old[:70]!r}')
    src = src.replace(old, new)
open('omix.fs', 'w').write(src)
print('omix.fs written,', len(E), 'edits')
