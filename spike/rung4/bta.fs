\ bta.fs: rung 3's binding-time analysis (two/bta.py) in L0. It reads a list of points, then ; and the program, and writes
\ the annotations that bta.py PROGRAM POINTS --enc writes, byte for byte on the programs both take (README.md says which
\ only one takes). To build it, and to run it on rung 3's row toy:
\   ivm run --no-stats ../../boot/tsk.iv < bta.fs > bta.iv
\   (echo "READ CALLEE:2:3 ROW=S0/PUSH/POP/S-END PAIRS=1 ;"; cat ../rung3/two/toys.fs) | ivm run --no-stats bta.iv > ann.txt
\ The points are bta.py's, with spaces for commas: WORD, WORD:i:j, ROW=a/b/c/d and PAIRS=1. CALLER>WORD and deeper
\ pairs are not known here: they are taken for names of words, and refused as not defined.
\ A program it refuses gives only lines that start with // error: from tsk.fs's check (underflow, arms of
\ different depths, an unknown word), from START, or from the analysis (.ERR).
\
\ ================ The parser and the effect check: tsk.fs's, word for word ================

: NIP ( a b -- b ) SWAP DROP ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
: 0= ( n -- f ) 0 = ;
: OR ( a b -- f ) + 0= 0= ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: SPLIT ( l -- p g ) UNPAIR SWAP ;
\ Tests the tag only: DUP of the list would copy all of it.
: NIL? ( l -- l f ) UNPAIR OVER 0= -ROT PAIR SWAP ;
: UNCONS ( l -- h t ) SPLIT DROP UNPAIR ;
: STR= ( a b -- f )
  SPLIT ROT SPLIT ROT
  OVER OVER * 0 =
  IF = ROT DROP SWAP DROP
  ELSE DROP DROP UNPAIR ROT UNPAIR ROT SWAP STR= ROT ROT = *
  THEN ;
: TOK= ( tok lit -- tok f ) OVER STR= ;
: REVONTO ( acc l -- l ) NIL? IF DROP ELSE UNCONS -ROT SWAP CONS SWAP REVONTO THEN ;
: REV ( l -- l ) NIL SWAP REVONTO ;
: LEN ( l -- n ) NIL? IF DROP 0 ELSE UNCONS NIP LEN 1 + THEN ;
: S1 ( a -- l ) NIL CONS ;
: S2 ( a b -- l ) S1 CONS ;
: S3 ( a b c -- l ) S2 CONS ;
: S4 ( a b c d -- l ) S3 CONS ;
: S5 ( a b c d e -- l ) S4 CONS ;
: S6 ( a b c d e f -- l ) S5 CONS ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: .STR ( l -- ) NIL? IF DROP ELSE UNCONS SWAP EMIT .STR THEN ;
: SP ( -- ) 32 EMIT ;
: NL ( -- ) 10 EMIT ;
: WS? ( c -- c f ) DUP 32 = OVER 10 = OR OVER 9 = OR OVER 13 = OR ;
: EOF? ( c -- c f ) DUP 4294967295 = ;
: SKIPWS ( -- c ) KEY WS? IF DROP SKIPWS THEN ;
: ACC ( acc c -- acc c ) WS? IF ELSE EOF? IF ELSE SWAP CONS KEY ACC THEN THEN ;
: TOKEN ( -- tok c ) NIL SKIPWS ACC SWAP REV SWAP ;
: SKIPLINE ( -- ) KEY DUP 10 = SWAP 4294967295 = OR IF ELSE SKIPLINE THEN ;
: S-BSL ( -- l ) 92 S1 ;
\ The next token, with \ comments skipped; empty at the end of input.
: NEXT ( -- tok ) TOKEN SWAP S-BSL TOK= IF DROP 10 = IF ELSE SKIPLINE THEN NEXT ELSE NIP THEN ;
: DIGITS? ( l -- f )
  NIL? IF DROP 1
  ELSE UNCONS SWAP DUP 48 < SWAP 57 SWAP < OR IF DROP 0 ELSE DIGITS? THEN
  THEN ;
: NUMBER? ( tok -- tok f ) DUP NIL? IF DROP 0 ELSE DIGITS? THEN ;
: NUMACC ( n l -- n ) NIL? IF DROP ELSE UNCONS -ROT 48 - SWAP 10 * + SWAP NUMACC THEN ;
: NUM-VAL ( tok -- n ) 0 SWAP NUMACC ;
: S-RP ( -- l ) 41 S1 ;
: SKIPC ( -- ) NEXT S-RP TOK= IF DROP ELSE NIL? IF DROP ELSE DROP SKIPC THEN THEN ;
: DQ ( acc -- acc ) KEY DUP 34 = OVER 4294967295 = OR IF DROP ELSE SWAP CONS DQ THEN ;
: DOTQ-TEXT ( -- chars ) NIL DQ REV ;
\ Field getters that copy only the field, not the record: H@ reads the head of a pair, each
\ Tk@ the field k places further in, TLk@ the tail after k fields.
: H@ ( X -- X a ) UNPAIR OVER -ROT PAIR SWAP ;
: T1@ ( X -- X v ) UNPAIR H@ -ROT PAIR SWAP ;
: TL1@ ( X -- X v ) UNPAIR DUP -ROT PAIR SWAP ;
: TL2@ ( X -- X v ) UNPAIR TL1@ -ROT PAIR SWAP ;
: ID-OF ( e -- id ) UNPAIR NIP UNPAIR DROP ;
: SB3 ( X items -- X ) SWAP UNPAIR DROP SWAP PAIR ;
: SB2 ( X items -- X ) SWAP UNPAIR ROT SB3 PAIR ;
: SB1 ( X items -- X ) SWAP UNPAIR ROT SB2 PAIR ;
: SET-BODY ( e items -- e ) SWAP UNPAIR ROT SB1 PAIR ;
\ The latest entry named tok.
: FIND ( tok d -- e f )
  NIL? IF DROP DROP 0 0
  ELSE UNCONS ROT ROT H@ ROT DUP ROT STR=
    IF DROP NIP 1 ELSE SWAP DROP SWAP FIND THEN
  THEN ;
: ADD-DICT ( A e -- A ) SWAP UNPAIR ROT SWAP CONS PAIR ;
\ SPLITN: the list's first n items (front, top first) and what is under them (rest). The
\ checker guarantees the list is long enough; a short list would give a short front.
: SPLITN ( l n -- rest front ) DUP 0= IF DROP NIL ELSE 1 - SWAP UNCONS ROT SPLITN ROT SWAP CONS THEN ;
: S-SEMI ( -- l ) 59 S1 ;
: S-ELSE ( -- l ) 69 76 83 69 S4 ;
: S-THEN ( -- l ) 84 72 69 78 S4 ;
: S-IF ( -- l ) 73 70 S2 ;
: S-LP ( -- l ) 40 S1 ;
: S-DUP ( -- l ) 68 85 80 S3 ;
: S-DROP ( -- l ) 68 82 79 80 S4 ;
: S-SWAP ( -- l ) 83 87 65 80 S4 ;
: S-OVER ( -- l ) 79 86 69 82 S4 ;
: S-ROT ( -- l ) 82 79 84 S3 ;
: S-PLUS ( -- l ) 43 S1 ;
: S-MINUS ( -- l ) 45 S1 ;
: S-STAR ( -- l ) 42 S1 ;
: S-EQ ( -- l ) 61 S1 ;
: S-LT ( -- l ) 60 S1 ;
: S-DIVMOD ( -- l ) 47 77 79 68 S4 ;
: S-PAIR ( -- l ) 80 65 73 82 S4 ;
: S-UNPAIR ( -- l ) 85 78 80 65 73 82 S6 ;
: S-KEY ( -- l ) 75 69 89 S3 ;
: S-EMIT ( -- l ) 69 77 73 84 S4 ;
: S-DOTQ ( -- l ) 46 34 S2 ;
: S-COLON ( -- l ) 58 S1 ;
: S-DEFER ( -- l ) 68 69 70 69 82 S5 ;
: S-MAIN ( -- l ) 77 65 73 78 S4 ;
: S-RUN ( -- l ) 82 85 78 S3 ;
: CL-F ( tok -- tok code ) S-DOTQ TOK= IF 21 ELSE 0 THEN ;
: CL-E ( tok -- tok code )
  S-PAIR TOK= IF 17 ELSE S-UNPAIR TOK= IF 18 ELSE S-KEY TOK= IF 19 ELSE S-EMIT TOK= IF 20 ELSE CL-F
  THEN THEN THEN THEN ;
: CL-D ( tok -- tok code )
  S-STAR TOK= IF 13 ELSE S-EQ TOK= IF 14 ELSE S-LT TOK= IF 15 ELSE S-DIVMOD TOK= IF 16 ELSE CL-E
  THEN THEN THEN THEN ;
: CL-C ( tok -- tok code )
  S-OVER TOK= IF 9 ELSE S-ROT TOK= IF 10 ELSE S-PLUS TOK= IF 11 ELSE S-MINUS TOK= IF 12 ELSE CL-D
  THEN THEN THEN THEN ;
: CL-B ( tok -- tok code )
  S-LP TOK= IF 5 ELSE S-DUP TOK= IF 6 ELSE S-DROP TOK= IF 7 ELSE S-SWAP TOK= IF 8 ELSE CL-C
  THEN THEN THEN THEN ;
\ 0 other (a number or a call), 1 ; or end of input, 2 ELSE, 3 THEN, 4 IF, 5 (, 6-20
\ primitives, 21 ."
: CLASSIFY ( tok -- tok code )
  NIL? IF 1 ELSE
  S-SEMI TOK= IF 1 ELSE S-ELSE TOK= IF 2 ELSE S-THEN TOK= IF 3 ELSE S-IF TOK= IF 4 ELSE CL-B
  THEN THEN THEN THEN THEN ;
DEFER PSEQ ( A -- A items term )
: P-OTHER ( A acc tok -- A acc )
  NUMBER? IF NUM-VAL 0 SWAP PAIR SWAP CONS
  ELSE ROT DUP UNPAIR NIP ROT DUP ROT FIND
    IF ID-OF 2 SWAP PAIR NIP ELSE DROP 5 SWAP PAIR THEN ROT CONS
  THEN ;
: P-IF ( A acc -- A acc ) SWAP PSEQ 2 = IF SWAP PSEQ DROP ROT SWAP ELSE NIL THEN PAIR 3 SWAP PAIR ROT CONS ;
\ Items up to ; ELSE or THEN, newest first, and the terminator's code.
: PS ( A acc -- A acc term )
  NEXT CLASSIFY
  DUP 1 < IF DROP P-OTHER PS
  ELSE DUP 4 < IF NIP
  ELSE DUP 4 = IF DROP DROP P-IF PS
  ELSE DUP 5 = IF DROP DROP SKIPC PS
  ELSE DUP 21 = IF DROP DROP DOTQ-TEXT 4 SWAP PAIR SWAP CONS PS
  ELSE NIP 1 SWAP PAIR SWAP CONS PS
  THEN THEN THEN THEN THEN ;
: PSEQ ( A -- A items term ) NIL PS SWAP REV SWAP ;
: PN-C ( k -- l )
  DUP 16 = IF DROP S-DIVMOD ELSE DUP 17 = IF DROP S-PAIR ELSE DUP 18 = IF DROP S-UNPAIR
  ELSE 19 = IF S-KEY ELSE S-EMIT THEN THEN THEN THEN ;
: PN-B ( k -- l )
  DUP 11 = IF DROP S-PLUS ELSE DUP 12 = IF DROP S-MINUS ELSE DUP 13 = IF DROP S-STAR
  ELSE DUP 14 = IF DROP S-EQ ELSE DUP 15 = IF DROP S-LT ELSE PN-C THEN THEN THEN THEN THEN ;
: PNAME ( k -- l )
  DUP 6 = IF DROP S-DUP ELSE DUP 7 = IF DROP S-DROP ELSE DUP 8 = IF DROP S-SWAP
  ELSE DUP 9 = IF DROP S-OVER ELSE DUP 10 = IF DROP S-ROT ELSE PN-B THEN THEN THEN THEN THEN ;
: PE-A ( k -- i o )
  DUP 6 = IF DROP 1 2 ELSE DUP 7 = IF DROP 1 0 ELSE DUP 8 = IF DROP 2 2
  ELSE 9 = IF 2 3 ELSE 3 3 THEN THEN THEN THEN ;
: PE-B ( k -- i o )
  DUP 16 < IF DROP 2 1 ELSE DUP 16 = IF DROP 2 2 ELSE DUP 17 = IF DROP 2 1
  ELSE DUP 18 = IF DROP 1 2 ELSE 19 = IF 0 1 ELSE 1 0 THEN THEN THEN THEN THEN ;
: PEFF ( k -- i o ) DUP 11 < IF PE-A ELSE PE-B THEN ;
: .UF1 ( name -- ) ." // error: stack underflow at `" .STR ." `" NL ;
: .UFN ( name n -- ) DUP 0= IF DROP DROP ELSE 1 - SWAP DUP .UF1 SWAP .UFN THEN ;
\ Take ins from depth d: the depth left, and how many pops found the stack empty.
: CUT ( d ins -- d miss ) 2DUP < IF SWAP - 0 SWAP ELSE - 0 THEN ;
: UF2 ( name e d ins outs -- e d )
  -ROT CUT ROT ROT + SWAP -ROT PAIR -ROT DUP ROT SWAP .UFN SWAP UNPAIR ROT ROT + SWAP ;
: S-EFF ( S name io -- S ) ROT UNPAIR ROT UNPAIR UF2 PAIR ;
: K-EFF ( K name io -- K ) PAIR SWAP UNPAIR ROT UNPAIR S-EFF PAIR ;
: KD@ ( K -- K d ) TL2@ ;
: KD! ( K d -- K ) SWAP UNPAIR UNPAIR DROP ROT PAIR PAIR ;
: KE+ ( K -- K ) UNPAIR UNPAIR SWAP 1 + SWAP PAIR PAIR ;
\ The dictionary entry with this id, copying only that entry.
: ELOOK ( id d -- d e )
  NIL? IF NIP NIL
  ELSE UNCONS ROT ROT T1@ ROT 2DUP =
    IF DROP DROP DUP -ROT SWAP CONS SWAP ELSE NIP ROT ELOOK ROT ROT CONS SWAP THEN
  THEN ;
: ENT-NIO ( e -- name ins outs ) UNPAIR UNPAIR NIP UNPAIR UNPAIR DROP ;
DEFER CK ( K items -- K )
: CK-PRIM ( K code -- K ) DUP PNAME SWAP PEFF PAIR K-EFF ;
: CK-CALL ( K id -- K ) SWAP UNPAIR -ROT ELOOK ROT SWAP ENT-NIO PAIR S-EFF PAIR ;
: CK-UNK ( K tok -- K ) ." // error: unknown word `" .STR ." `" NL KE+ ;
: ARMS ( K d2 d1 -- K )
  2DUP = IF NIP KD!
  ELSE ." // error: IF arms leave " DUP . ."  and " SWAP . ."  items" NL KD! KE+ THEN ;
: CK-IF ( K TE -- K )
  SWAP S-IF 1 0 PAIR K-EFF KD@ ROT UNPAIR ROT PAIR -ROT CK KD@ -ROT SWAP UNPAIR ROT SWAP KD!
  SWAP CK KD@ ROT ARMS ;
: CK-ITEM ( K item -- K )
  UNPAIR SWAP
  DUP 0 = IF DROP DROP UNPAIR UNPAIR 1 + PAIR PAIR
  ELSE DUP 1 = IF DROP CK-PRIM
  ELSE DUP 2 = IF DROP CK-CALL
  ELSE DUP 3 = IF DROP CK-IF
  ELSE 4 = IF DROP ELSE CK-UNK
  THEN THEN THEN THEN THEN ;
: CK ( K items -- K ) NIL? IF DROP ELSE UNCONS -ROT CK-ITEM SWAP CK THEN ;
: LEAVES ( name outs e d -- n )
  ROT 2DUP = IF DROP DROP NIP
  ELSE PAIR ROT ." // error: `" .STR ." ` leaves " UNPAIR SWAP . ."  items, but its effect says " . NL
    1 + THEN ;
\ The number of errors in one definition, each printed as it is found.
: CHECK-E ( dict entry -- n )
  UNPAIR ROT SWAP UNPAIR NIP UNPAIR SWAP 0 SWAP PAIR ROT SWAP PAIR SWAP UNPAIR ROT SWAP CK
  UNPAIR NIP UNPAIR LEAVES ;
: EFFECT ( ins outs side -- ins outs )
  NEXT NIL? IF DROP DROP ELSE
  S-RP TOK= IF DROP DROP ELSE
  45 45 S2 TOK= IF DROP DROP 1 EFFECT ELSE
  DROP DUP IF SWAP 1 + SWAP ELSE ROT 1 + -ROT THEN EFFECT
  THEN THEN THEN ;
\ The name, the "(", and the effect, entered with an empty body. A name already in the
\ dictionary (from DEFER) keeps its id; a new one takes the next.
: HEAD ( nid A -- nid A entry )
  NEXT OVER UNPAIR NIP OVER SWAP FIND
  IF ID-OF ELSE DROP ROT DUP 1 + -ROT PAIR ROT SWAP UNPAIR THEN
  NEXT DROP 0 0 0 EFFECT NIL PAIR PAIR PAIR PAIR DUP -ROT ADD-DICT SWAP ;
\ A definition: its head, then its body. The entry with its body goes only into defs: the
\ dictionary, which every lookup copies, holds names and effects, never bodies.
: DEF ( defs nid A -- defs nid A )
  HEAD SWAP PSEQ DROP ROT SWAP SET-BODY SWAP PAIR ROT SWAP UNPAIR -ROT SWAP CONS -ROT ;
: RUNFLAG ( mode defs nid A -- mode defs nid A ) PAIR PAIR SWAP 1 + SWAP UNPAIR UNPAIR ;
: ERR+ ( mode defs nid A -- mode defs nid A ) PAIR PAIR SWAP 2 + SWAP UNPAIR UNPAIR ;
\ Check the definition just parsed (the head of defs) against the dictionary.
: CHK ( mode defs nid A -- mode defs nid A )
  PAIR SWAP UNCONS OVER SWAP CONS -ROT SWAP TL2@ ROT CHECK-E 2 * -ROT PAIR -ROT + SWAP UNPAIR UNPAIR ;
\ A name defined again (tsk.fs): the later body replaces the earlier one for every caller, so
\ the effect must be the same.
: EKEY ( e -- k ) UNPAIR NIP UNPAIR NIP UNPAIR SWAP 65536 * SWAP UNPAIR DROP + ;
\ The newest entry of d against the older one of its name: 0 none, 1 the same effect, 2 another
\ (an error, printed).
: SAME-EFF ( d -- k )
  UNCONS SWAP H@ ROT FIND
  IF EKEY SWAP H@ SWAP EKEY ROT =
    IF DROP 1 ELSE ." // error: `" .STR ." ` is defined again with another effect" NL 2 THEN
  ELSE DROP DROP 0 THEN ;
: REDEF ( mode defs nid A -- mode defs nid A k ) TL1@ SAME-EFF ;
\ The list without its entry of this id (there is at most one).
: REMOVE-ID ( l id -- l )
  SWAP NIL? IF NIP
  ELSE UNCONS -ROT T1@ ROT 2DUP =
    IF DROP DROP DROP ELSE NIP ROT SWAP REMOVE-ID CONS THEN
  THEN ;
\ The body just defined replaces the earlier one in defs.
: DROP-OLD ( mode defs nid A -- mode defs nid A ) ROT UNCONS SWAP T1@ ROT SWAP REMOVE-ID CONS -ROT ;
\ RUN ends the source and selects the interpreter; what follows it is the program's input.
: PTOP ( mode defs nid A -- mode defs nid A )
  NEXT NIL? IF DROP
  ELSE S-COLON TOK= IF DROP DEF REDEF DUP 2 = IF DROP ERR+ ELSE IF DROP-OLD THEN THEN CHK PTOP
    ELSE S-DEFER TOK= IF DROP HEAD DROP REDEF 2 = IF ERR+ THEN PTOP
      ELSE S-RUN TOK= IF DROP RUNFLAG
        ELSE ." // error: `" .STR ." ` outside a definition" NL ERR+ PTOP
  THEN THEN THEN THEN ;
\ mode = run + 2 * errors. A program with errors is refused, as the seed refuses it: the errors
\ are printed as they are found, and no net is written and nothing is run.
: MAIN? ( A -- A f ) TL1@ S-MAIN SWAP FIND NIP ;
: APPEND ( front rest -- l ) SWAP NIL? IF DROP ELSE UNCONS ROT APPEND CONS THEN ;

\ ================ The analysis ================

\ ---- Records, as in mix.fs: Z> takes field i out, leaving 0; Z@ copies that field only ----
: FLD! ( r v i -- r )
  DUP 0= IF DROP SWAP UNPAIR NIP PAIR
  ELSE -ROT SWAP UNPAIR ROT PAIR ROT 1 - SWAP UNPAIR ROT FLD! PAIR THEN ;
: Z> ( Z i -- Z v )
  DUP 0= IF DROP UNPAIR 0 SWAP PAIR SWAP ELSE 1 - SWAP UNPAIR ROT Z> -ROT PAIR SWAP THEN ;
: Z@ ( Z i -- Z v )
  DUP 0= IF DROP UNPAIR SWAP DUP ROT PAIR SWAP ELSE 1 - SWAP UNPAIR ROT Z@ -ROT PAIR SWAP THEN ;

\ ---- Writing the annotations: tokens ( 0 . number ) and ( 1 . letter ), only when annotating ----
: T+ ( G t -- G ) SWAP 1 Z@ IF 0 Z> ROT SWAP CONS 0 FLD! ELSE NIP THEN ;
: #, ( G n -- G ) 0 SWAP PAIR T+ ;
: P, ( G -- G ) 1 80 PAIR T+ ;
: C*, ( G n -- G ) DUP 0= IF DROP ELSE 1 - SWAP 1 67 PAIR T+ SWAP C*, THEN ;
\ The end of a list of n elements.
: END, ( G n -- G ) SWAP 1 78 PAIR T+ SWAP C*, ;
: NUMS1, ( G l -- G ) NIL? IF DROP ELSE UNCONS -ROT #, SWAP NUMS1, THEN ;
: NUMS, ( G l -- G ) DUP LEN -ROT NUMS1, SWAP END, ;
\ A list whose elements are counted as they are written (IT+); the count of the list around it is put by.
: IT+ ( G -- G ) 2 Z@ 1 + 2 FLD! ;
\ Values are put by in G while something else is written: the last in is the first out.
: >H ( G v -- G ) SWAP 10 Z> ROT SWAP CONS 10 FLD! ;
: H> ( G -- G v ) 10 Z> UNCONS ROT SWAP 10 FLD! SWAP ;
: L{ ( G -- G ) 2 Z@ >H 0 2 FLD! ;
: }L ( G -- G ) 2 Z@ END, H> 2 FLD! ;
\ The first error is kept; later ones may only follow from it.
: ERR ( G e -- G ) SWAP 7 Z@ IF NIP ELSE SWAP 7 FLD! THEN ;

\ ---- Residual shuffles: the shortest code from one list of labels to another (top first) ----
: L-DUP ( l -- l ) UNCONS OVER SWAP CONS CONS ;
: L-DROP ( l -- l ) UNCONS NIP ;
: L-SWAP ( l -- l ) UNCONS UNCONS ROT SWAP CONS CONS ;
: L-OVER ( l -- l ) UNCONS UNCONS OVER SWAP CONS ROT SWAP CONS CONS ;
: L-ROT ( l -- l ) UNCONS UNCONS UNCONS SWAP -ROT CONS ROT SWAP CONS CONS ;
: L-SHUF ( l p -- l )
  DUP 6 = IF DROP L-DUP ELSE DUP 7 = IF DROP L-DROP ELSE DUP 8 = IF DROP L-SWAP
  ELSE 9 = IF L-OVER ELSE L-ROT THEN THEN THEN THEN ;
\ A label is ( n . 0 ), or ( PT . ( a . b ) ), two labels in one slot.
: PT ( -- n ) 1023 ;
: L-PAIR ( l -- l ) UNCONS UNCONS -ROT SWAP PAIR PT SWAP PAIR SWAP CONS ;
: L-UNPAIR ( l -- l ) UNCONS SWAP UNPAIR NIP UNPAIR -ROT SWAP CONS CONS ;
: L-OP ( l p -- l ) DUP 17 = IF DROP L-PAIR ELSE DUP 18 = IF DROP L-UNPAIR ELSE L-SHUF THEN THEN ;
: ARITY ( p -- n ) DUP 8 < OVER 18 = OR IF DROP 1 ELSE 10 = IF 3 ELSE 2 THEN THEN ;
: X= ( a b -- f )
  UNPAIR ROT UNPAIR ROT PAIR -ROT 2DUP =
  IF DROP PT = IF UNPAIR UNPAIR ROT UNPAIR ROT X= -ROT X= * ELSE DROP 1 THEN ELSE DROP DROP DROP 0 THEN ;
: HAS ( l x -- f )
  SWAP NIL? IF DROP DROP 0 ELSE UNCONS -ROT OVER = IF DROP DROP 1 ELSE HAS THEN THEN ;
: XHAS ( l x -- f )
  SWAP NIL? IF DROP DROP 0 ELSE UNCONS -ROT OVER X= IF DROP DROP 1 ELSE XHAS THEN THEN ;
: L= ( a b -- f )
  NIL? IF DROP NIL? NIP
  ELSE SWAP NIL? IF DROP DROP 0 ELSE UNCONS ROT UNCONS ROT L= -ROT X= * THEN THEN ;
\ What both have at the bottom, once each, need not be touched. (Here the lists are bottom first.)
: TRIM? ( sg -- f )
  UNPAIR NIL? IF DROP DROP 0 ELSE SWAP NIL? IF DROP DROP 0
  ELSE UNCONS OVER XHAS ROT UNCONS OVER XHAS ROT OR 0= -ROT X= * THEN THEN ;
: TRIM ( sg -- sg ) DUP TRIM? IF UNPAIR UNCONS NIP SWAP UNCONS NIP SWAP PAIR TRIM THEN ;
\ Depth first, to d steps, in the order bta.py tries them: the first code found at the least d is
\ the one its breadth-first search finds. X = ( labels . ( ( goal . ops ) . d ) ).
\ At most 7 labels after a step. GROW: 1 + how many more there are.
: GROW ( p -- n ) DUP 6 = OVER 9 = OR OVER 18 = OR IF DROP 2 ELSE DUP 7 = SWAP 17 = OR 0= THEN ;
: FITS ( l p -- f )
  OVER LEN OVER 2DUP ARITY < 0= -ROT GROW + 9 < *
  IF 18 = IF UNCONS DROP UNPAIR DROP PT = ELSE DROP 1 THEN ELSE DROP DROP 0 THEN ;
: APPLY ( X p -- X f )
  SWAP UNPAIR -ROT SWAP 2DUP FITS IF L-OP SWAP PAIR 1 ELSE DROP SWAP PAIR 0 THEN ;
DEFER DFS ( X -- codes f )
: TRYS ( X ps -- codes f )
  NIL? IF DROP DROP NIL 0
  ELSE UNCONS -ROT 2DUP APPLY IF DFS ELSE DROP NIL 0 THEN
    IF CONS -ROT DROP DROP 1 ELSE DROP DROP SWAP TRYS THEN THEN ;
: DFS ( X -- codes f )
  UNPAIR UNPAIR DUP 0= IF DROP UNPAIR DROP L= NIL SWAP
  ELSE 1 - SWAP DUP UNPAIR NIP -ROT SWAP PAIR ROT SWAP PAIR SWAP TRYS THEN ;
\ At most 6 steps. (bta.py goes to 10 without PAIR, and then to 12 with it.) sg = ( start . ( goal . ops ) )
: DEEPEN ( sg d -- codes f )
  DUP 7 = IF DROP DROP NIL 0
  ELSE 2DUP SWAP UNPAIR ROT PAIR PAIR DFS
    IF -ROT DROP DROP 1 ELSE DROP 1 + DEEPEN THEN THEN ;
\ With PAIR if a pair must be built, or if the goal, trimmed, has 4 different labels or more: something must be
\ done to the lowest, with at most two over it, so one is lost. (The labels of the start are all different.)
: ANYP ( l -- f ) NIL? IF DROP 0 ELSE UNCONS SWAP UNPAIR DROP PT = IF DROP 1 ELSE ANYP THEN THEN ;
: DISTINCT ( l -- n ) NIL? IF DROP 0 ELSE UNCONS SWAP OVER SWAP XHAS 0= SWAP DISTINCT + THEN ;
: OPS ( goal -- ps )
  DUP ANYP SWAP DISTINCT 3 SWAP < OR IF 17 18 6 9 7 S5 10 SWAP CONS 8 SWAP CONS ELSE 8 10 6 9 7 S5 THEN ;
: ROUTE ( G start goal -- G codes )
  REV SWAP REV SWAP PAIR TRIM UNPAIR REV SWAP REV SWAP DUP OPS PAIR PAIR 0 DEEPEN
  IF ELSE SWAP 2 ERR SWAP THEN ;

\ ---- Binding times: 0 static, 1 dynamic, 2 the row, 3 + 3 * a + b a pair kept apart ----
: HALVES ( x -- a b ) 3 - 3 /MOD SWAP ;
: ONES ( l -- l ) NIL? IF ELSE UNCONS NIP ONES 1 SWAP CONS THEN ;
: ANY ( l -- f ) NIL? IF DROP 0 ELSE UNCONS SWAP IF DROP 1 ELSE ANY THEN THEN ;
: SPLIT? ( l -- f ) NIL? IF DROP 0 ELSE UNCONS SWAP 3 < IF SPLIT? ELSE DROP 1 THEN THEN ;
\ The leaves, top first.
: FLATS ( st -- l )
  NIL? IF ELSE UNCONS FLATS SWAP DUP 3 < IF SWAP CONS ELSE HALVES -ROT SWAP CONS CONS THEN THEN ;
: BITS ( l -- l ) NIL? IF ELSE UNCONS BITS SWAP 0= 0= SWAP CONS THEN ;
: COUNT ( l x -- n ) SWAP NIL? IF DROP DROP 0 ELSE UNCONS -ROT OVER = -ROT COUNT + THEN ;
: SLOTS ( st -- n ) FLATS 1 COUNT ;
: ROWS ( st -- n ) FLATS 2 COUNT ;
\ A memo point's outputs are dynamic, but for the row.
: DYN ( l -- l ) NIL? IF ELSE UNCONS DYN SWAP 2 = 1 + SWAP CONS THEN ;
: J1 ( x y -- z ) 2DUP = IF DROP ELSE DROP DROP 1 THEN ;
: J ( x y -- z )
  2DUP = IF DROP
  ELSE 2DUP 3 < SWAP 3 < OR IF DROP DROP 1
  ELSE HALVES ROT HALVES ROT J1 -ROT J1 3 * + 3 + THEN THEN ;
: JOIN ( a b -- l ) NIL? IF NIP ELSE UNCONS ROT UNCONS ROT JOIN -ROT J SWAP CONS THEN ;

\ ---- Plans: have and want are lists of binding times, top first ----
\ The label of a leaf x that is to be y: 4 * its place from the top (from i) + 2 * ( y = 1 ) + ( x = 1 ).
: LB ( i y x -- X ) 1 = SWAP 1 = 2 * + SWAP 4 * + 0 PAIR ;
: LV1 ( i yx -- i X ) OVER SWAP UNPAIR LB SWAP 1 + SWAP ;
\ ab = ( a . b ), the two leaves of a pair, the one for b above.
: LV2 ( i ya-xa yb-xb -- i Xa Xb ) ROT SWAP LV1 -ROT SWAP LV1 ROT ;
\ A pair that is to be one value is one label, both its leaves dynamic after; one that stays a pair is two.
: LV ( i y x -- i Xs )
  DUP 3 < IF PAIR LV1 S1
  ELSE OVER 3 <
    IF NIP HALVES 1 SWAP PAIR SWAP 1 SWAP PAIR SWAP LV2 PAIR PT SWAP PAIR S1
    ELSE HALVES ROT HALVES ROT PAIR -ROT SWAP PAIR SWAP LV2 SWAP S1 CONS THEN THEN ;
: LABELS ( i have want -- Q )
  NIL? IF DROP DROP DROP NIL
  ELSE UNCONS ROT UNCONS ROT PAIR -ROT PAIR ROT SWAP UNPAIR LV
    -ROT SWAP UNPAIR LABELS APPEND THEN ;
: LEAVES-OF ( Q -- Q )
  NIL? IF ELSE UNCONS LEAVES-OF SWAP UNPAIR OVER PT =
    IF NIP UNPAIR -ROT SWAP CONS CONS ELSE PAIR SWAP CONS THEN THEN ;
\ The labels to lift (m = 0), those dynamic before (1), those dynamic after (2).
: KEEP? ( X m -- f )
  SWAP UNPAIR DROP 4 /MOD DROP SWAP DUP 0= IF DROP 2 = ELSE 1 = IF 2 /MOD DROP ELSE 0= 0= THEN THEN ;
: KEEP ( m l -- l )
  NIL? IF NIP ELSE UNCONS ROT DUP ROT KEEP -ROT OVER SWAP KEEP? IF SWAP CONS ELSE DROP THEN THEN ;
\ The places of the labels l, last first; a pair's is that of its lower leaf.
: PLACE ( X -- i ) UNPAIR OVER PT = IF NIP UNPAIR DROP UNPAIR THEN DROP 4 /MOD NIP ;
: PLACES ( acc l -- l ) NIL? IF DROP ELSE UNCONS -ROT PLACE SWAP CONS SWAP PLACES THEN ;
: PLACES, ( G l -- G ) NIL SWAP PLACES NUMS, ;
\ Lift what Q says, then shuffle and pair to get Q.
: PLANQ, ( G Q -- G )
  DUP LEAVES-OF DUP 0 SWAP KEEP DUP ROT 1 SWAP KEEP APPEND ROT 2 SWAP KEEP PAIR PAIR
  SWAP 1 #, OVER UNPAIR DROP PLACES, SWAP UNPAIR NIP UNPAIR ROUTE NUMS, P, P, ;
: LIFT? ( Q -- Q f ) DUP 0 SWAP KEEP NIL? NIP 0= ;
: PLANL, ( G Q -- G ) LIFT? IF PLANQ, ELSE DROP 0 #, 0 #, P, THEN ;
: PLAN, ( G have want -- G ) PAIR SWAP 1 Z@ IF SWAP UNPAIR 0 -ROT LABELS PLANL, ELSE NIP THEN ;
\ The plan of Q as an item.
: PLANI, ( G Q -- G ) SWAP 8 #, SWAP PLANQ, 0 END, P, 0 #, 0 #, P, P, P, IT+ ;
: COLLAPSE ( have want -- have' c )
  NIL? IF DROP DROP NIL 0
  ELSE UNCONS ROT UNCONS ROT COLLAPSE PAIR -ROT DUP 2 SWAP < ROT 3 < *
    IF DROP UNPAIR DROP 1 SWAP CONS 1 ELSE SWAP UNPAIR -ROT CONS SWAP THEN THEN ;
\ hw = ( have . want ): the frame have is to become want. The pairs that must be one value are built here,
\ by two items; have is the frame then. A plan does the rest.
: SETTLE, ( G hw -- G hw )
  DUP UNPAIR ROWS SWAP ROWS = IF ELSE SWAP 5 ERR SWAP THEN
  DUP UNPAIR COLLAPSE
  IF SWAP UNPAIR SWAP ROT DUP -ROT 0 -ROT LABELS -ROT SWAP PAIR -ROT SWAP OVER PLANI,
    9 #, OVER LEAVES-OF LEN #, SWAP PLACES, P, 0 END, P, P, IT+ SWAP
  ELSE DROP THEN ;

\ ---- Signatures: n binding times as one number, base 12, the top one in the highest digit ----
\ At most 8 fit.
\ In a key, h * C8 is added: h, at most 4, is how many dynamic slots the callers hold over the row.
: C8 ( -- n ) 429981696 ;
: PACK ( st acc n -- st sig ) DUP 0= IF DROP ELSE 1 - -ROT 12 * SWAP UNCONS -ROT + ROT PACK THEN ;
\ Push them on st.
: UNPACK ( st sig n -- st )
  DUP 0= IF DROP DROP ELSE 1 - -ROT 12 /MOD -ROT SWAP CONS SWAP ROT UNPACK THEN ;

\ ---- The table ----
\ An entry is ( k . ( out . v ) ): the key k = ( 2 * word id + memo . signature ); out, 0 while the
\ variant is not known to return, else 1 + its outputs' signature; v, 0 or 1 + its number.
: JSIG ( a b -- c )
  2DUP = IF DROP ELSE 12 /MOD ROT 12 /MOD ROT JSIG -ROT J SWAP 12 * + THEN ;
: K= ( a b -- a b f ) 2DUP UNPAIR ROT UNPAIR ROT = -ROT = * ;
\ Take the entry of k out of the table, or make one (f = 0).
: TTAKE ( k T -- T e f )
  NIL? IF SWAP 0 0 PAIR PAIR 0
  ELSE UNCONS -ROT UNPAIR -ROT K=
    IF NIP SWAP PAIR 1 ELSE ROT PAIR -ROT SWAP TTAKE PAIR -ROT CONS SWAP UNPAIR THEN THEN ;
\ Add a key to the queue (6) and to the list of all (9).
: QUEUE ( G k -- G ) DUP ROT 6 Z> ROT SWAP CONS 6 FLD! 9 Z> ROT SWAP CONS 9 FLD! ;
\ ko = ( k . out ). Number a variant met for the first time, and queue it.
: NEWV ( G ko -- G ko v )
  SWAP 5 Z@ 1 + DUP ROT SWAP 5 FLD! ROT DUP UNPAIR DROP ROT SWAP QUEUE -ROT SWAP ;
: CALL, ( G ko v -- G ko v )
  PAIR SWAP 6 #, OVER UNPAIR NIP 1 - #, OVER UNPAIR DROP UNPAIR DROP UNPAIR DROP 2 /MOD DROP #,
  P, P, IT+ SWAP UNPAIR ;
\ The calls and IFs of the variant being written, last first, for ENDLESS: an IF is its flag, the first arm, 2, the
\ second arm and 3; a call of variant v, if it is unfolded, is 3 + v (v from 1).
: NOTE ( G t -- G ) SWAP 1 Z@ IF 17 Z> ROT SWAP CONS 17 FLD! ELSE NIP THEN ;
: NOTEC ( G ko v -- G ko v )
  OVER UNPAIR DROP UNPAIR DROP 2 /MOD DROP IF ELSE PAIR SWAP OVER UNPAIR NIP 3 + NOTE SWAP UNPAIR THEN ;
: VID ( G e -- G e )
  SWAP 1 Z@
  IF SWAP UNPAIR UNPAIR -ROT PAIR SWAP DUP 0= IF DROP NEWV THEN CALL, NOTEC SWAP UNPAIR ROT PAIR PAIR
  ELSE SWAP THEN ;
: CHANGED ( G -- G ) 1 4 FLD! ;
: NEWK ( G k -- G ) SWAP CHANGED 12 Z> ROT SWAP CONS 12 FLD! ;
: LOOKUP ( G k -- G out )
  SWAP 3 Z> ROT SWAP TTAKE IF ELSE DUP UNPAIR DROP -ROT PAIR -ROT NEWK SWAP UNPAIR THEN
  ROT SWAP VID ROT OVER SWAP CONS ROT SWAP 3 FLD! SWAP UNPAIR NIP UNPAIR DROP ;

\ ---- The walk: st is the stack of binding times; r, whether the path returns ----
\ The labels of the leaves p works on, before and after.
: SHUFS ( st p -- L L' )
  DUP ARITY ROT SWAP SPLITN NIP DUP ONES 0 -ROT LABELS DUP ROT L-SHUF LEAVES-OF SWAP LEAVES-OF SWAP ;
\ Does p copy or drop the row?
: ROW-LOST ( st p -- f )
  DUP 8 < IF DROP ELSE 9 = IF UNCONS NIP ELSE DROP NIL THEN THEN
  NIL? IF DROP 0 ELSE UNCONS DROP S1 ROWS THEN ;
: SHUF, ( G st p -- G )
  2DUP ROW-LOST IF ROT 5 ERR -ROT THEN
  DUP -ROT SHUFS PAIR OVER ARITY OVER UNPAIR DROP LEN =
  IF -ROT SWAP 1 #, SWAP #, SWAP
  ELSE NIP SWAP 9 #, OVER UNPAIR DROP LEN #, OVER UNPAIR NIP PLACES, P, SWAP THEN
  UNPAIR 1 SWAP KEEP SWAP 1 SWAP KEEP SWAP ROUTE NUMS, P, P, IT+ ;
: I-SHUF ( G st p -- G st ) 2DUP L-SHUF -ROT PAIR ROT 1 Z@ IF SWAP UNPAIR SHUF, ELSE NIP THEN SWAP ;
\ x = ( d . ( p . operands ) ), d whether any is dynamic.
: RESULT ( st x -- st )
  UNPAIR UNPAIR DROP DUP 16 = SWAP 18 = OR IF DUP -ROT SWAP CONS CONS ELSE SWAP CONS THEN ;
\ Write primitive p on operands of which some are pairs: they are made one value each.
: OUTN ( p -- n ) DUP 16 = IF DROP 2 ELSE 20 = IF 0 ELSE 1 THEN THEN ;
\ sn = ( codes . nout ): the codes to write then, and how many values they leave.
: EMITX, ( G ins sn -- G )
  OVER ROWS IF ROT 5 ERR -ROT THEN
  SWAP DUP ONES 0 -ROT LABELS DUP LEAVES-OF PAIR ROT 8 #, OVER UNPAIR NIP PLANL,
  OVER UNPAIR SWAP ROUTE PAIR ROT SWAP UNPAIR ROT DUP -ROT UNPAIR DROP APPEND ROT SWAP NUMS, P,
  ROT UNPAIR NIP LEN #, SWAP UNPAIR NIP #, P, P, P, IT+ ;
: EMITN, ( G ins p -- G ) DUP S1 SWAP OUTN PAIR EMITX, ;
: OP1, ( G x -- G )
  SWAP 2 #, OVER UNPAIR NIP UNPAIR DROP #, OVER UNPAIR DROP #,
  SWAP UNPAIR UNPAIR NIP SWAP IF DUP ONES ELSE DUP THEN PLAN, P, P, P, IT+ ;
: OP, ( G x -- G )
  SWAP 1 Z@ IF SWAP DUP UNPAIR NIP UNPAIR NIP DUP ROWS IF ROT 5 ERR -ROT THEN SPLIT? IF UNPAIR NIP UNPAIR SWAP EMITN, ELSE OP1, THEN ELSE NIP THEN ;
: I-OP1 ( G st p -- G st )
  DUP 18 = IF 1 ELSE 2 THEN ROT SWAP SPLITN ROT SWAP DUP ANY -ROT PAIR PAIR
  DUP ROT SWAP RESULT -ROT OP, SWAP ;
\ PAIR of two values, not both static, is a pair kept apart, if PAIRS=1; UNPAIR of one is nothing.
: KIND ( st -- x )
  UNCONS UNCONS DROP SWAP 2DUP 3 < SWAP 3 < * IF SWAP 3 * + DUP IF 3 + THEN ELSE DROP DROP 0 THEN ;
: I-PAIR ( G st -- G st )
  DUP KIND ROT 11 Z@ ROT * ROT SWAP
  DUP IF SWAP UNCONS NIP UNCONS NIP CONS ELSE DROP 17 I-OP1 THEN ;
: I-UNPAIR ( G st -- G st )
  UNCONS SWAP DUP 3 < IF SWAP CONS 18 I-OP1 ELSE HALVES -ROT SWAP CONS CONS THEN ;
: I-OP ( G st p -- G st )
  DUP 17 = IF DROP I-PAIR ELSE DUP 18 = IF DROP I-UNPAIR ELSE I-OP1 THEN THEN ;
: I-KEY ( G st -- G st ) SWAP 4 #, 0 #, P, IT+ SWAP 1 SWAP CONS ;
: I-SKEY ( G st -- G st ) SWAP 3 #, 0 #, P, IT+ SWAP 0 SWAP CONS ;
: EMIT, ( G bt -- G ) SWAP 5 #, SWAP #, P, IT+ ;
: I-EMIT ( G st -- G st )
  UNCONS -ROT DUP 2 < IF EMIT, ELSE SWAP 1 Z@ IF SWAP S1 20 EMITN, ELSE NIP THEN THEN SWAP ;
: LIT, ( G n -- G ) SWAP 0 #, SWAP #, P, IT+ ;
: I-LIT ( G st n -- G st ) ROT SWAP LIT, SWAP 0 SWAP CONS ;
: I-PRIM ( G st p -- G st )
  DUP 11 < IF I-SHUF ELSE DUP 19 < IF I-OP ELSE 19 = IF I-KEY ELSE I-EMIT THEN THEN THEN ;
: DOTQ, ( G l -- G ) NIL? IF DROP ELSE UNCONS -ROT LIT, 0 EMIT, SWAP DOTQ, THEN ;

\ ---- The row: the subject's object stack is the residual stack, below every dynamic slot ----
\ So it cannot be copied, dropped or joined with anything else, and there is one at a time. A push puts a
\ value below the slots held over the row, the callers' (13) and this frame's; a pop takes one from there.
: HELD ( G st -- G st n ) DUP SLOTS ROT 13 Z@ ROT + ROT SWAP ;
: HELDL ( n -- l ) DUP 0= IF DROP NIL ELSE DUP 0 PAIR SWAP 1 - HELDL CONS THEN ;
\ The value over n slots, and under them.
: TURN ( n -- over under ) HELDL DUP 0 0 PAIR SWAP CONS SWAP 0 0 PAIR S1 APPEND ;
\ An item with no plan: take k entries off, write the codes, put n on.
: ROW, ( G codes kn -- G )
  -ROT SWAP 8 #, 0 #, 0 #, P, SWAP NUMS, P, SWAP UNPAIR -ROT #, SWAP #, P, P, P, IT+ ;
: ROW? ( G st -- G st ) UNCONS OVER 2 = IF ELSE ROT 5 ERR -ROT THEN CONS ;
: R-OPEN ( G st -- G st )
  DUP ROWS ROT 15 Z@ ROT OR IF 5 ERR THEN NIL 0 1 PAIR ROW, SWAP 2 SWAP CONS ;
: R-CLOSE ( G st -- G st ) ROW? UNCONS NIP SWAP NIL 1 0 PAIR ROW, SWAP ;
: R-POP ( G st -- G st )
  ROW? HELD ROT 1 Z@ IF SWAP TURN SWAP ROUTE 0 1 PAIR ROW, ELSE NIP THEN SWAP 1 SWAP CONS ;
: PUSH, ( G nv -- G ) UNPAIR S1 -ROT TURN ROUTE 0 PAIR ROT SWAP EMITX, ;
: R-PUSH ( G st -- G st )
  UNCONS ROT SWAP ROW? HELD PAIR ROT SWAP UNPAIR ROT PAIR ROT 1 Z@ IF SWAP PUSH, ELSE NIP THEN SWAP ;
: I-ROW ( G st i -- G st )
  DUP 0= IF DROP R-OPEN ELSE DUP 1 = IF DROP R-PUSH ELSE 2 = IF R-POP ELSE R-CLOSE THEN THEN THEN ;

\ ---- Calls: c = ( ( rw . 2 * id + memo ) . ( ins . outs ) ), rw whether the word works on the row ----
\ The callee's h goes in 14: 9 if the call is refused. mr = ( memo . what stays on the stack ).
: ROWH ( G mr -- G )
  UNPAIR DUP ROWS IF ROT 5 ERR -ROT THEN SLOTS ROT 13 Z@ ROT + ROT OVER *
  OVER 4 SWAP < OR IF DROP 6 ERR 9 THEN 14 FLD! ;
: CALLEE-H ( G st c -- G st c )
  DUP UNPAIR DROP UNPAIR SWAP
  IF 2 /MOD DROP -ROT PAIR DUP UNPAIR UNPAIR NIP UNPAIR DROP SPLITN DROP SWAP -ROT PAIR ROT SWAP ROWH SWAP UNPAIR
  ELSE DROP ROT 0 14 FLD! -ROT THEN ;
: CALL1 ( G st c -- G st r )
  UNPAIR SWAP UNPAIR NIP SWAP DUP UNPAIR 8 SWAP < SWAP 8 SWAP < OR
  IF DROP DROP SWAP 3 ERR SWAP 0
  ELSE ROT SWAP UNPAIR -ROT 0 SWAP PACK SWAP ROT PAIR -ROT PAIR
    ROT 14 Z@ C8 * ROT UNPAIR ROT + PAIR LOOKUP
    ROT UNPAIR ROT DUP 0= IF DROP DROP SWAP 1 ERR SWAP 0 ELSE 1 - SWAP UNPACK 1 THEN
  THEN ;
: CALL ( G st c -- G st r ) CALLEE-H ROT 14 Z@ 9 = IF NIP SWAP 0 ELSE -ROT CALL1 THEN ;
DEFER WALK ( G st items -- G st r )
\ The arms of an IF are written as two lists; both must be walked before either can be ended, as the
\ ends must agree. So the first is put by, with its count, while the second is walked.
: HIDE ( G -- G ) 0 Z> >H NIL 0 FLD! 2 Z@ >H 0 2 FLD! ;
\ Take the second out, tc, and bring the first back.
: UNHIDE ( G -- G tc ) 0 Z> SWAP 2 Z@ ROT SWAP PAIR SWAP H> 2 FLD! H> 0 FLD! SWAP ;
\ End the first, and put the second after it.
: RESUME ( G tc -- G ) SWAP 2 Z@ END, SWAP UNPAIR ROT SWAP 2 FLD! 0 Z> ROT SWAP APPEND 0 FLD! ;
\ The first arm ends with a, the second with b: make each their join.
: ARMS, ( G ba -- G )
  UNPAIR 2DUP JOIN DUP ROT SWAP PAIR -ROT PAIR -ROT SETTLE, SWAP H> RESUME ROT SETTLE, SWAP }L P,
  ROT UNPAIR PLAN, SWAP UNPAIR PLAN, P, P, P, P, IT+ ;
\ An arm ends with ( st . r ). If only one returns, the stack is that one's.
: BOTH ( G ar br -- G st r )
  UNPAIR ROT UNPAIR ROT 2DUP *
  IF DROP DROP 2DUP JOIN -ROT PAIR ROT 1 Z@ IF SWAP ARMS, ELSE NIP H> DROP H> DROP THEN SWAP 1
  ELSE IF DROP DROP 1 ELSE IF NIP 1 ELSE DROP 0 THEN THEN ROT H> DROP H> DROP -ROT THEN ;
: I-IF ( G st te -- G st r )
  SWAP UNCONS ROT PAIR -ROT DUP 1 SWAP < IF SWAP 4 ERR SWAP THEN SWAP 7 #, SWAP DUP -ROT #, SWAP NOTE L{
  SWAP UNPAIR UNPAIR ROT DUP -ROT PAIR -ROT SWAP PAIR -ROT >H SWAP UNPAIR WALK PAIR
  SWAP 2 NOTE H> SWAP HIDE SWAP UNPAIR SWAP WALK PAIR SWAP 3 NOTE UNHIDE >H -ROT BOTH ;
: ITEM ( G st item -- G st r )
  UNPAIR SWAP
  DUP 0 = IF DROP I-LIT 1
  ELSE DUP 1 = IF DROP I-PRIM 1
  ELSE DUP 2 = IF DROP CALL
  ELSE DUP 3 = IF DROP I-IF
  ELSE DUP 4 = IF DROP ROT SWAP DOTQ, SWAP 1
  ELSE DUP 5 = IF DROP DROP I-SKEY 1
  ELSE DROP I-ROW 1 THEN THEN THEN THEN THEN THEN ;
: WALK ( G st items -- G st r )
  NIL? IF DROP 1
  ELSE UNCONS -ROT PAIR ROT SWAP UNPAIR ITEM IF ROT WALK ELSE ROT DROP 0 THEN THEN ;

\ ---- Variants ----
\ The entry of id in a list of ( id . x ), copying only x; ( 99 . 0 ) if it has none.
: FETCH ( id l -- l x )
  NIL? IF NIP 99 0 PAIR
  ELSE UNCONS -ROT UNPAIR -ROT 2DUP =
    IF DROP OVER PAIR ROT CONS SWAP ELSE ROT PAIR -ROT SWAP FETCH -ROT CONS SWAP THEN THEN ;
\ w = ( k . ( ins . outs ) )
: W-INS ( w -- n ) UNPAIR NIP UNPAIR DROP ;
: W-OUTS ( w -- n ) UNPAIR NIP UNPAIR NIP ;
: W-ST ( w -- st ) DUP UNPAIR DROP UNPAIR NIP SWAP W-INS NIL -ROT UNPACK ;
: MEMO? ( w -- w m ) DUP UNPAIR DROP UNPAIR DROP 2 /MOD DROP ;
: ENTER ( G k -- w G st body )
  DUP UNPAIR NIP C8 /MOD NIP ROT SWAP 13 FLD! SWAP
  SWAP OVER UNPAIR DROP 2 /MOD NIP SWAP 8 Z> ROT SWAP FETCH -ROT 8 FLD! SWAP
  ROT SWAP UNPAIR -ROT PAIR SWAP OVER W-ST SWAP PAIR ROT SWAP UNPAIR
  PAIR SWAP OVER UNPAIR DROP ROWS 15 FLD! SWAP UNPAIR ;
\ Join the outputs o to those k has in the table. (They may not only grow: static in one round, a pair in the
\ next, and the join of these is dynamic.)
: WITH ( o out -- o out ) DUP IF DUP ROT 1 - SWAP 1 - JSIG 1 + SWAP THEN ;
: SETE ( o e -- e c )
  UNPAIR ROT SWAP UNPAIR -ROT WITH OVER = 0= -ROT SWAP PAIR SWAP -ROT PAIR SWAP ;
: SETOUT ( G k o -- G )
  PAIR SWAP 3 Z> ROT UNPAIR -ROT SWAP TTAKE DROP ROT SWAP SETE IF ROT CHANGED -ROT THEN SWAP CONS 3 FLD! ;
\ Walk the variant k once, and note what it returns. A memo point's outputs are dynamic.
: FIX ( G k -- G )
  ENTER WALK
  IF ROT MEMO? IF SWAP DYN SWAP THEN UNPAIR UNPAIR NIP ROT SWAP 0 SWAP PACK NIP 1 + SETOUT
  ELSE DROP NIP THEN ;
: FIXES ( G ks -- G ) NIL? IF DROP ELSE UNCONS -ROT FIX SWAP FIXES THEN ;
\ Every variant in turn, in the order met (bta.py's: with pairs it can matter), until nothing changes.
: ROUNDS ( G -- G ) 0 4 FLD! 12 Z@ REV FIXES 4 Z@ IF ROUNDS THEN ;

\ The outputs of w in the table, as a list.
: OUTS@ ( G w -- G w res )
  DUP UNPAIR DROP ROT 3 Z> ROT SWAP TTAKE DROP DUP UNPAIR NIP UNPAIR DROP -ROT SWAP CONS
  ROT SWAP 3 FLD! -ROT DUP IF 1 - THEN OVER W-OUTS NIL -ROT UNPACK ;
\ A memo point that takes the row says which static inputs are its widths (WORD:i:j, 0 the deepest; in 16).
\ 1 + the place of input i among the static entries; 0 if it is not static.
: WIDTH ( in i -- n )
  OVER LEN OVER SWAP <
  IF SWAP REV SWAP SPLITN SWAP UNCONS DROP IF DROP 0 ELSE FLATS 0 COUNT 1 + THEN ELSE DROP DROP 0 THEN ;
: WIDTH2 ( in ij -- ww ) 2DUP UNPAIR DROP WIDTH -ROT UNPAIR NIP WIDTH PAIR ;
: WIDTHS ( G w -- G w ww )
  MEMO? OVER W-ST ROWS *
  IF DUP UNPAIR DROP UNPAIR DROP 2 /MOD NIP ROT 16 Z@ ROT SWAP FETCH NIP ROT DUP W-ST ROT WIDTH2
    DUP UNPAIR * IF ELSE ROT 7 ERR -ROT THEN
  ELSE 0 0 PAIR THEN ;
\ v = ( inputs . ( outputs . ( memo . widths ) ) ), the variant being written.
: V-RES ( v -- res ) UNPAIR NIP UNPAIR DROP ;
: V-MEMO ( v -- m ) UNPAIR NIP UNPAIR NIP UNPAIR DROP ;
: V-WW ( v -- ww ) UNPAIR NIP UNPAIR NIP UNPAIR NIP ;
: HEAD, ( v G -- v G )
  OVER UNPAIR DROP FLATS DUP LEN ROT SWAP #, SWAP REV BITS NUMS, OVER V-RES FLATS LEN #, OVER V-MEMO #, ;
: LIFTS, ( G hw -- G ) UNPAIR 0 -ROT LABELS LIFT? IF PLANI, ELSE DROP THEN ;
\ The body leaves st. A memo point's plan makes it what the table says; a word that is unfolded has no plan, and an item does it.
: TAIL, ( v G st -- G )
  ROT DUP V-RES ROT SWAP PAIR ROT SWAP SETTLE, >H OVER V-MEMO
  IF H> SWAP }L SWAP UNPAIR PLAN, ELSE H> LIFTS, }L 0 #, 0 #, P, THEN
  OVER UNPAIR DROP SLOTS #, OVER V-RES SLOTS #, SWAP V-WW UNPAIR -ROT #, SWAP #, 0 #, P, P, P, P, P, P, P, P, P, P, ;
: V-REC ( wr ww -- v ) SWAP UNPAIR -ROT MEMO? ROT PAIR ROT SWAP PAIR SWAP W-ST SWAP PAIR ;
: VARIANT, ( G k -- G )
  ENTER PAIR >H SWAP WIDTHS -ROT OUTS@ PAIR ROT V-REC SWAP HEAD,
  H> SWAP L{ SWAP UNPAIR WALK DROP TAIL, ;
\ Write it, and put ( word id . its calls and IFs ) in 18.
: V+ ( G k -- G )
  DUP UNPAIR DROP 2 /MOD NIP -ROT VARIANT, 17 Z> ROT SWAP PAIR SWAP NIL 17 FLD! 18 Z> ROT SWAP CONS 18 FLD! ;
: VARIANTS, ( G ks -- G ) NIL? IF DROP ELSE UNCONS -ROT V+ SWAP VARIANTS, THEN ;
\ Until the queue is empty.
: DRIVE, ( G -- G ) 6 Z> NIL? IF 6 FLD! ELSE REV SWAP NIL 6 FLD! SWAP VARIANTS, DRIVE, THEN ;
\ ik = ( number . key )
: MEMO1, ( G ik -- G )
  UNPAIR DUP UNPAIR DROP 2 /MOD DROP IF -ROT #, SWAP VARIANT, P, IT+ ELSE DROP DROP THEN ;
: MEMOS, ( G i ks -- G )
  NIL? IF DROP DROP
  ELSE UNCONS -ROT PAIR ROT SWAP DUP -ROT MEMO1, SWAP UNPAIR DROP 1 + ROT MEMOS, THEN ;

\ ---- Is a word unfolded for ever? ----
\ The specializer ends a body if it ends each item; a memo point's call at once; an IF on a dynamic flag if it ends
\ both arms, on a static one if it can end either. S is the set of variants that end, as NOTE writes calls of them. A
\ variant not in it has a call that keeps it out, its block. (A loop that a static IF might end is not found.)
\ The block of an IF, from those of its arms (0: none) and its flag.
: B-IF ( x y d -- b ) IF DUP IF NIP ELSE DROP THEN ELSE SWAP IF ELSE DROP 0 THEN THEN ;
: B-CALL ( S t -- S b ) 2DUP HAS IF DROP 0 THEN ;
\ The first block in l, up to the end of the arm, t; b is one found before, or 0.
: BLOCK ( l b S -- l b S t )
  ROT NIL? IF -ROT 9
  ELSE UNCONS SWAP DUP 3 <
    IF PAIR -ROT PAIR SWAP UNPAIR ROT UNPAIR ROT
    ELSE DUP 3 =
      IF DROP SWAP 0 SWAP BLOCK DROP ROT SWAP 0 SWAP BLOCK
        PAIR ROT SWAP UNPAIR -ROT PAIR -ROT PAIR ROT SWAP UNPAIR ROT SWAP B-IF
      ELSE ROT SWAP B-CALL -ROT PAIR SWAP THEN
      ROT DUP IF NIP ELSE DROP THEN SWAP UNPAIR ROT SWAP BLOCK THEN THEN ;
: BLOCKS ( S l -- S b ) SWAP 0 SWAP BLOCK DROP ROT DROP SWAP ;
\ U: the variants not in S, ( 3 + v . ( word id . calls and IFs ) ). Move those that end to S, until none does.
: PASS ( S U -- S U c )
  NIL? IF 0
  ELSE UNCONS -ROT DUP UNPAIR NIP UNPAIR NIP ROT SWAP BLOCKS
    IF ROT PASS PAIR ROT SWAP UNPAIR -ROT CONS SWAP
    ELSE SWAP UNPAIR DROP SWAP CONS SWAP PASS DROP 1 THEN THEN ;
: ENDS ( S U -- S U ) PASS IF ENDS THEN ;
: NUMBER ( n l -- U ) NIL? IF NIP ELSE UNCONS ROT DUP 1 - ROT NUMBER -ROT SWAP PAIR SWAP CONS THEN ;
\ From x = ( word id . calls and IFs ), n times to its block. As many times as U has variants leads into a loop.
: FOLLOW ( SU n x -- id )
  OVER 0= IF NIP NIP UNPAIR DROP
  ELSE UNPAIR NIP SWAP 1 - -ROT SWAP UNPAIR ROT ROT SWAP BLOCKS ROT FETCH -ROT PAIR -ROT FOLLOW THEN ;
\ The id of a word on the loop goes in 18.
: ENDLESS ( G -- G )
  7 Z@
  IF ELSE 18 Z> DUP LEN 3 + SWAP NUMBER NIL SWAP ENDS
    NIL? IF DROP DROP ELSE DUP LEN OVER REV UNCONS DROP UNPAIR NIP PAIR -ROT PAIR SWAP UNPAIR FOLLOW 18 FLD! 8 ERR THEN THEN ;
: ANNOTATE ( G -- G )
  1 1 FLD! 0 7 FLD! DRIVE, ENDLESS 5 Z@ END, 0 2 FLD! 9 Z@ REV UNCONS NIP 1 SWAP MEMOS, 2 Z@ END, P, ;

\ ---- The program, its calls resolved ----
\ ( 2 . id ) becomes ( 2 . ( ( rw . 2 * id + memo ) . ( ins . outs ) ) ), or ( 5 . 0 ) for SKEY, or ( 6 . i ) for a
\ word of ROW=. X = ( D . E ): D the effects, ( id . ( ins . outs ) ); E = ( ( M . sk ) . ( RI . RW ) ): the ids of the memo
\ points, of SKEY, of the words of ROW=, and of the words that work on the row.
: INDEX ( l x -- i ) SWAP NIL? IF DROP DROP 9 ELSE UNCONS -ROT OVER = IF DROP DROP 0 ELSE INDEX 1 + THEN THEN ;
: RCALL1 ( E id -- item )
  SWAP UNPAIR ROT ROT UNPAIR ROT DUP ROT =
  IF DROP DROP DROP 5 0 PAIR
  ELSE DUP ROT SWAP HAS OVER 2 * + ROT ROT SWAP UNPAIR ROT DUP -ROT HAS -ROT INDEX
    DUP 4 < IF NIP NIP 6 SWAP PAIR ELSE DROP SWAP PAIR 2 SWAP PAIR THEN THEN ;
: RCALL ( X id -- X item )
  SWAP UNPAIR ROT 2DUP RCALL1 PAIR ROT SWAP UNPAIR -ROT SWAP FETCH ROT UNPAIR
  OVER 2 = IF ROT PAIR PAIR ELSE ROT DROP PAIR THEN -ROT SWAP PAIR SWAP ;
DEFER RES ( X items -- X items )
: RES1 ( X item -- X item )
  UNPAIR OVER 2 = IF NIP RCALL
  ELSE OVER 3 = IF UNPAIR ROT DROP -ROT RES -ROT SWAP RES ROT SWAP PAIR 3 SWAP PAIR
  ELSE PAIR THEN THEN ;
: RES ( X items -- X items ) NIL? IF ELSE UNCONS -ROT RES1 -ROT SWAP RES ROT SWAP CONS THEN ;
\ The bodies: ( id . ( ( ins . outs ) . items ) ), from tsk.fs's entries.
: BODIES ( defs -- B )
  NIL? IF ELSE UNCONS SWAP UNPAIR NIP UNPAIR UNPAIR UNPAIR -ROT PAIR SWAP PAIR PAIR SWAP BODIES CONS THEN ;
: EFFS ( B -- D ) NIL? IF ELSE UNCONS SWAP UNPAIR UNPAIR DROP PAIR SWAP EFFS CONS THEN ;
: RESB ( X B -- X B )
  NIL? IF
  ELSE UNCONS -ROT UNPAIR UNPAIR -ROT PAIR -ROT RES ROT UNPAIR ROT PAIR PAIR -ROT SWAP RESB ROT SWAP CONS THEN ;

\ ---- Reading, and the whole ----
\ G: 0 the tokens written, last first   1 whether annotating   2 the elements of the list being written
\    3 the table   4 whether it changed   5 how many variants are numbered   6 the queue of their keys
\    7 the error   8 the bodies   9 the keys of all numbered variants, last first
\   10 what is put by   11 whether PAIRS=1   12 the keys of the table, last first
\   13 h of the variant walked   14 h of the callee   15 whether the variant takes the row   16 the widths
\   17 the calls and IFs of the variant being written   18 those of all, last first; then the word of error 8
: G0 ( B k -- G )
  SWAP NIL 0 0 0 0 1 0 0 0 0 0 0 0 0 0 0 0 NIL NIL 0 PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR
  PAIR PAIR PAIR PAIR SWAP 8 FLD!
  OVER S1 12 FLD! OVER QUEUE SWAP 0 1 PAIR PAIR S1 3 FLD! ;
: .TOKS ( l -- ) NIL? IF DROP ELSE UNCONS SWAP UNPAIR SWAP IF EMIT ELSE . THEN SP .TOKS THEN ;
: .ERR ( e -- )
  ." // error: " DUP 1 = IF DROP ." a word or an arm never returns"
  ELSE DUP 2 = IF DROP ." a shuffle needs more than 6 steps"
  ELSE DUP 4 = IF DROP ." IF on a pair or the row"
  ELSE DUP 5 = IF DROP ." the row is copied, dropped, joined with something else, used as a value, or not where it must be"
  ELSE DUP 6 = IF DROP ." slots are held over the row at a call: any at a memo point's, or more than 4"
  ELSE 7 = IF ." a memo point takes the row, and its widths are not given (WORD:i:j) or not static"
  ELSE ." a word has a DEFER but no definition, or more than 8 inputs or outputs" THEN THEN THEN THEN THEN THEN NL ;
: .LOOP ( name -- ) ." // error: `" .STR ." ` would be unfolded for ever: no static IF ends the loop, and no word on it is a memo point" NL ;
\ N: the words' names, ( id . name ).
: .G ( N G -- )
  7 Z@ DUP 8 = IF DROP 18 Z@ NIP SWAP FETCH NIP .LOOP
  ELSE DUP IF .ERR DROP DROP ELSE DROP 0 Z> REV .TOKS DROP DROP 59 EMIT NL THEN THEN ;
: W-NAMES ( defs -- N ) NIL? IF ELSE UNCONS W-NAMES SWAP UNPAIR UNPAIR DROP SWAP PAIR SWAP CONS THEN ;
\ The words that call one of S, themselves or through others, are added to S.
DEFER CALLS ( S items -- S f )
: CALLS1 ( S item -- S f )
  UNPAIR OVER 2 = IF NIP OVER SWAP HAS
  ELSE OVER 3 = IF NIP UNPAIR -ROT CALLS IF NIP 1 ELSE SWAP CALLS THEN ELSE DROP DROP 0 THEN THEN ;
: CALLS ( S items -- S f ) NIL? IF DROP 0 ELSE UNCONS -ROT CALLS1 IF NIP 1 ELSE SWAP CALLS THEN THEN ;
: ADD1 ( S b -- S b c )
  DUP UNPAIR UNPAIR NIP PAIR ROT SWAP UNPAIR ROT SWAP CALLS ROT SWAP
  IF 2DUP HAS IF DROP 0 ELSE SWAP CONS 1 THEN ELSE DROP 0 THEN ROT SWAP ;
: ADD ( S B -- S B c )
  NIL? IF 0
  ELSE UNCONS -ROT ADD1 PAIR -ROT SWAP ADD PAIR ROT SWAP UNPAIR ROT UNPAIR ROT OR -ROT SWAP CONS SWAP THEN ;
: CALLERS ( S B -- S B ) ADD IF CALLERS THEN ;
\ What the first line asks for, o: 0 whether PAIRS=1   1 the memo points, ( id . widths )   2 the words of ROW=   3 SKEY's id
\ 4 how many errors
: IDS-OF ( l -- ids ) NIL? IF ELSE UNCONS IDS-OF SWAP UNPAIR DROP SWAP CONS THEN ;
: MKE ( o RW -- E )
  SWAP 1 Z@ IDS-OF SWAP 3 Z@ ROT SWAP PAIR SWAP 2 Z@ NIP ROT PAIR PAIR ;
: ANALYZE ( o defs main -- )
  OVER W-NAMES PAIR -ROT PAIR SWAP UNPAIR -ROT SWAP UNPAIR ROT
  -ROT BODIES SWAP 2 Z@ ROT CALLERS -ROT 2DUP MKE NIP ROT DUP EFFS ROT PAIR SWAP RESB NIP
  ROT 2 * 1 + 0 PAIR G0 SWAP 0 Z@ ROT SWAP 11 FLD! SWAP 1 Z@ NIP 16 FLD! ROUNDS ANNOTATE .G ;
\ Cut l at the first c.
: SPLITC ( c l -- a b f )
  NIL? IF NIP NIL 0
  ELSE UNCONS -ROT 2DUP = IF DROP DROP NIL SWAP 1 ELSE -ROT SWAP SPLITC PAIR -ROT CONS SWAP UNPAIR THEN THEN ;
: WIDTHS-OF ( l f -- ij ) IF 58 SWAP SPLITC DROP NUM-VAL SWAP NUM-VAL SWAP PAIR ELSE DROP 99 99 PAIR THEN ;
: ID1 ( dict name -- dict x bad )
  58 SWAP SPLITC WIDTHS-OF PAIR SWAP OVER UNPAIR DROP OVER FIND
  IF ID-OF ROT UNPAIR NIP PAIR 0
  ELSE DROP SWAP UNPAIR DROP ." // error: `" .STR ." `, among the points, is not defined" NL 0 1 THEN ;
: IDS ( dict names -- dict ids bad )
  NIL? IF 0 ELSE UNCONS -ROT ID1 PAIR -ROT SWAP IDS PAIR ROT UNPAIR ROT UNPAIR ROT OR -ROT CONS SWAP THEN ;
: S-SKEY ( -- l ) 83 75 69 89 S4 ;
: IN-OUT ( e -- ins outs ) ENT-NIO ROT DROP ;
\ The analysis takes SKEY to push one value; the residual MAIN is ( -- ).
: SKEY-OK ( dict -- dict f )
  DUP S-SKEY SWAP FIND IF IN-OUT 1 = SWAP 0= * ELSE DROP 1 THEN
  DUP IF ELSE ." // error: SKEY is not ( -- c )" NL THEN ;
: MAIN-OK ( dict -- dict f )
  DUP S-MAIN SWAP FIND IF IN-OUT + 0= ELSE DROP 0 THEN
  DUP IF ELSE ." // error: there is no MAIN ( -- )" NL THEN ;
: S-PAIRS1 ( -- l ) 73 82 83 61 49 S5 65 SWAP CONS 80 SWAP CONS ;
: S-ROW ( -- l ) 82 79 87 S3 ;
: SLASHES ( l -- names ) 47 SWAP SPLITC IF SLASHES CONS ELSE DROP S1 THEN ;
: OPT ( o name -- o )
  S-PAIRS1 TOK= IF DROP 1 0 FLD!
  ELSE DUP 61 SWAP SPLITC PAIR SWAP S-ROW STR= SWAP UNPAIR ROT *
    IF NIP SLASHES 2 FLD! ELSE DROP SWAP 1 Z> ROT SWAP CONS 1 FLD! THEN THEN ;
: OPTS ( o names -- o ) NIL? IF DROP ELSE UNCONS -ROT OPT SWAP OPTS THEN ;
: O0 ( -- o ) 0 NIL NIL 0 0 0 PAIR PAIR PAIR PAIR PAIR ;
: BAD+ ( o bad -- o ) SWAP 4 Z@ ROT + 4 FLD! ;
\ The words of ROW= must have these effects. (One that is not defined is found later.)
: ROW-EFFS ( -- l ) 0 1 PAIR 2 1 PAIR 1 2 PAIR 1 0 PAIR S4 ;
: ROW1 ( dict name io -- dict bad )
  SWAP ROT SWAP OVER FIND
  IF IN-OUT PAIR ROT UNPAIR ROT UNPAIR ROT = -ROT = * 0= ELSE DROP NIP 0 THEN ;
: ROW-BAD ( dict names effs -- dict bad )
  NIL? IF DROP NIL? NIP 0=
  ELSE SWAP NIL? IF DROP DROP 1
  ELSE UNCONS ROT UNCONS ROT SWAP PAIR -ROT PAIR ROT SWAP UNPAIR ROW1 IF NIP 1 ELSE SWAP UNPAIR ROW-BAD THEN THEN THEN ;
: O-ROW ( dict o -- dict o )
  2 Z@ NIL? IF DROP
  ELSE ROT SWAP ROW-EFFS ROW-BAD
    DUP IF ." // error: ROW= is not four words ( -- R ) ( R v -- R ) ( R -- R v ) ( R -- )" NL THEN
    ROT SWAP BAD+ THEN ;
\ Names become ids.
: O-ID1 ( dict o names -- dict o ids ) ROT SWAP IDS PAIR ROT SWAP UNPAIR ROT SWAP BAD+ SWAP ;
: O-IDS ( dict o -- dict o ) 1 Z> O-ID1 1 FLD! 2 Z> O-ID1 IDS-OF 2 FLD! ;
: O-WORDS ( dict o -- dict o )
  SWAP SKEY-OK SWAP MAIN-OK ROT * 0= ROT SWAP BAD+
  SWAP DUP S-SKEY SWAP FIND IF ID-OF ELSE DROP 4294967295 THEN ROT SWAP 3 FLD! ;
: START ( names defs dict -- )
  ROT O0 SWAP OPTS O-ROW O-IDS O-WORDS 4 Z@
  IF DROP DROP DROP
  ELSE SWAP S-MAIN SWAP FIND DROP ID-OF SWAP 1 Z@ IDS-OF ROT DUP -ROT HAS
    IF DROP DROP DROP ." // error: MAIN cannot be a memo point" NL ELSE ROT SWAP ANALYZE THEN
  THEN ;
: NAMES ( l -- l ) NEXT NIL? IF DROP ELSE S-SEMI TOK= IF DROP ELSE SWAP CONS NAMES THEN THEN ;
: MAIN ( -- )
  NIL NAMES 0 NIL 0 0 NIL PAIR PTOP NIP UNPAIR NIP ROT
  DUP 1 = IF ." // error: RUN in the program" NL THEN
  IF DROP DROP DROP ELSE START THEN ;
