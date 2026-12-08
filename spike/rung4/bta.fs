\ bta.fs: rung 3's binding-time analysis (two/bta.py) in L0, for static and dynamic values only: no
\ row, no pairs kept apart, no CALLER>WORD. It reads the memo points, then ; and the program, and
\ writes the annotations that bta.py PROGRAM POINTS --enc writes, byte for byte:
\   (echo "READ EVAL CONCAT ;"; cat toyra.fs) | ivm run bta.iv > ann.txt
\ A program it refuses gives only lines that start with // error: from tsk.fs's check (underflow, arms of
\ different depths, an unknown word) or from the analysis (.ERR). ROW= and the like are taken for names of memo points,
\ and refused as not defined.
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
\ RUN ends the source and selects the interpreter; what follows it is the program's input.
: PTOP ( mode defs nid A -- mode defs nid A )
  NEXT NIL? IF DROP
  ELSE S-COLON TOK= IF DROP DEF CHK PTOP
    ELSE S-DEFER TOK= IF DROP HEAD DROP PTOP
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
\ A list whose elements are counted as they are written (IT+); n is the count of the list around it.
: IT+ ( G -- G ) 2 Z@ 1 + 2 FLD! ;
: L{ ( G -- n G ) 2 Z@ SWAP 0 2 FLD! ;
: }L ( n G -- G ) 2 Z@ END, SWAP 2 FLD! ;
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
: ARITY ( p -- n ) DUP 8 < IF DROP 1 ELSE 10 = IF 3 ELSE 2 THEN THEN ;
: HAS ( l x -- f )
  SWAP NIL? IF DROP DROP 0 ELSE UNCONS -ROT OVER = IF DROP DROP 1 ELSE HAS THEN THEN ;
: L= ( a b -- f )
  NIL? IF DROP NIL? NIP
  ELSE SWAP NIL? IF DROP DROP 0 ELSE UNCONS ROT UNCONS ROT L= -ROT = * THEN THEN ;
\ What both have at the bottom, once each, need not be touched. (Here the lists are bottom first.)
: TRIM? ( sg -- f )
  UNPAIR NIL? IF DROP DROP 0 ELSE SWAP NIL? IF DROP DROP 0
  ELSE UNCONS OVER HAS ROT UNCONS OVER HAS ROT OR 0= -ROT = * THEN THEN ;
: TRIM ( sg -- sg ) DUP TRIM? IF UNPAIR UNCONS NIP SWAP UNCONS NIP SWAP PAIR TRIM THEN ;
\ Depth first, to d steps, in the order bta.py tries them: the first code found at the least d is
\ the one its breadth-first search finds. X = ( labels . ( goal . d ) ).
: ORDER ( -- l ) 8 10 6 9 7 S5 ;
: FITS ( len p -- f )
  2DUP ARITY < 0= -ROT DUP 6 = SWAP 9 = OR IF 7 < ELSE DROP 1 THEN * ;
: APPLY ( X p -- X f )
  SWAP UNPAIR -ROT SWAP OVER LEN OVER FITS IF L-SHUF SWAP PAIR 1 ELSE DROP SWAP PAIR 0 THEN ;
DEFER DFS ( X -- codes f )
: TRYS ( X ps -- codes f )
  NIL? IF DROP DROP NIL 0
  ELSE UNCONS -ROT 2DUP APPLY IF DFS ELSE DROP NIL 0 THEN
    IF CONS -ROT DROP DROP 1 ELSE DROP DROP SWAP TRYS THEN THEN ;
: DFS ( X -- codes f )
  UNPAIR UNPAIR DUP 0= IF DROP L= NIL SWAP ELSE 1 - PAIR PAIR ORDER TRYS THEN ;
\ At most 6 steps. (bta.py goes to 10, and then tries PAIR.)
: DEEPEN ( sg d -- codes f )
  DUP 7 = IF DROP DROP NIL 0
  ELSE 2DUP SWAP UNPAIR ROT PAIR PAIR DFS
    IF -ROT DROP DROP 1 ELSE DROP 1 + DEEPEN THEN THEN ;
: ROUTE, ( G start goal -- G )
  REV SWAP REV SWAP PAIR TRIM UNPAIR REV SWAP REV SWAP PAIR 0 DEEPEN
  IF ELSE SWAP 2 ERR SWAP THEN NUMS, ;

\ ---- Plans: have and want are lists of binding times (0 static, 1 dynamic), top first ----
\ A label is 4 * the place from the top (from i) + 2 * want + have.
: LABELS ( i have want -- l )
  NIL? IF DROP DROP DROP NIL
  ELSE UNCONS -ROT SWAP UNCONS -ROT SWAP 2 * + -ROT PAIR
    -ROT OVER 4 * + -ROT 1 + SWAP UNPAIR SWAP LABELS CONS THEN ;
\ The labels to lift (m = 0), those dynamic before (1), those dynamic after (2).
: KEEP? ( x m -- f )
  SWAP 4 /MOD DROP SWAP DUP 0= IF DROP 2 = ELSE 1 = IF 2 /MOD DROP ELSE 0= 0= THEN THEN ;
: KEEP ( m l -- l )
  NIL? IF NIP ELSE UNCONS ROT DUP ROT KEEP -ROT OVER SWAP KEEP? IF SWAP CONS ELSE DROP THEN THEN ;
\ The places of the labels l, last first.
: PLACES ( acc l -- l ) NIL? IF DROP ELSE UNCONS -ROT 4 /MOD NIP SWAP CONS SWAP PLACES THEN ;
: PLAN1, ( G have want -- G )
  0 -ROT LABELS DUP 0 SWAP KEEP
  NIL? IF DROP DROP 0 #, 0 #, P,
  ELSE ROT 1 #, OVER NIL SWAP PLACES NUMS, -ROT
    SWAP DUP 1 SWAP KEEP ROT SWAP APPEND SWAP 2 SWAP KEEP ROUTE, P, P, THEN ;
: PLAN, ( G have want -- G ) PAIR SWAP 1 Z@ IF SWAP UNPAIR PLAN1, ELSE NIP THEN ;
: ONES ( l -- l ) NIL? IF ELSE UNCONS NIP ONES 1 SWAP CONS THEN ;
: SUM ( l -- n ) NIL? IF DROP 0 ELSE UNCONS SUM + THEN ;

\ ---- Signatures: n binding times as one number, base 12, the top one in the highest digit ----
\ (Two values are used so far; base 12 is for the row and pairs of depth 1, to come. At most 8 fit.)
: PACK ( st acc n -- st sig ) DUP 0= IF DROP ELSE 1 - -ROT 12 * SWAP UNCONS -ROT + ROT PACK THEN ;
\ Push them on st.
: UNPACK ( st sig n -- st )
  DUP 0= IF DROP DROP ELSE 1 - -ROT 12 /MOD -ROT SWAP CONS SWAP ROT UNPACK THEN ;

\ ---- The table ----
\ An entry is ( k . ( out . v ) ): the key k = ( 2 * word id + memo . signature ); out, 0 while the
\ variant is not known to return, else 1 + its outputs' signature; v, 0 or 1 + its number.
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
: VID ( G e -- G e )
  SWAP 1 Z@
  IF SWAP UNPAIR UNPAIR -ROT PAIR SWAP DUP 0= IF DROP NEWV THEN CALL, SWAP UNPAIR ROT PAIR PAIR
  ELSE SWAP THEN ;
: CHANGED ( G -- G ) 1 4 FLD! ;
: LOOKUP ( G k -- G out )
  SWAP 3 Z> ROT SWAP TTAKE IF ELSE ROT CHANGED -ROT THEN
  ROT SWAP VID ROT OVER SWAP CONS ROT SWAP 3 FLD! SWAP UNPAIR NIP UNPAIR DROP ;

\ ---- The walk: st is the stack of binding times; r, whether the path returns ----
: SHUFS ( st p -- start goal )
  DUP ARITY ROT SWAP SPLITN NIP DUP 0 -ROT LABELS DUP ROT L-SHUF 1 SWAP KEEP SWAP 1 SWAP KEEP SWAP ;
: SHUF, ( G st p -- G st p )
  PAIR SWAP 1 #, OVER UNPAIR NIP #, OVER UNPAIR SHUFS ROUTE, P, P, IT+ SWAP UNPAIR ;
: I-SHUF ( G st p -- G st ) ROT 1 Z@ IF -ROT SHUF, ELSE -ROT THEN L-SHUF ;
\ x = ( d . ( p . operands ) ), d whether any is dynamic.
: RESULT ( st x -- st )
  UNPAIR UNPAIR DROP DUP 16 = SWAP 18 = OR IF DUP -ROT SWAP CONS CONS ELSE SWAP CONS THEN ;
: OP, ( G x -- G )
  SWAP 2 #, OVER UNPAIR NIP UNPAIR DROP #, OVER UNPAIR DROP #,
  SWAP UNPAIR UNPAIR NIP SWAP IF DUP ONES ELSE DUP THEN PLAN, P, P, P, IT+ ;
: I-OP ( G st p -- G st )
  DUP 18 = IF 1 ELSE 2 THEN ROT SWAP SPLITN ROT SWAP DUP 1 HAS -ROT PAIR PAIR
  DUP ROT SWAP RESULT -ROT OP, SWAP ;
: I-KEY ( G st -- G st ) SWAP 4 #, 0 #, P, IT+ SWAP 1 SWAP CONS ;
: I-SKEY ( G st -- G st ) SWAP 3 #, 0 #, P, IT+ SWAP 0 SWAP CONS ;
: EMIT, ( G bt -- G ) SWAP 5 #, SWAP #, P, IT+ ;
: I-EMIT ( G st -- G st ) UNCONS -ROT EMIT, SWAP ;
: LIT, ( G n -- G ) SWAP 0 #, SWAP #, P, IT+ ;
: I-LIT ( G st n -- G st ) ROT SWAP LIT, SWAP 0 SWAP CONS ;
: I-PRIM ( G st p -- G st )
  DUP 11 < IF I-SHUF ELSE DUP 19 < IF I-OP ELSE 19 = IF I-KEY ELSE I-EMIT THEN THEN THEN ;
: DOTQ, ( G l -- G ) NIL? IF DROP ELSE UNCONS -ROT LIT, 0 EMIT, SWAP DOTQ, THEN ;
\ c = ( 2 * id + memo . ( ins . outs ) )
: CALL ( G st c -- G st r )
  UNPAIR DUP UNPAIR 8 SWAP < SWAP 8 SWAP < OR
  IF DROP DROP SWAP 3 ERR SWAP 0
  ELSE ROT SWAP UNPAIR -ROT 0 SWAP PACK SWAP ROT PAIR -ROT PAIR ROT SWAP LOOKUP
    ROT UNPAIR ROT DUP 0= IF DROP DROP SWAP 1 ERR SWAP 0 ELSE 1 - SWAP UNPACK 1 THEN
  THEN ;
DEFER WALK ( G st items -- G st r )
\ The walk, its items written as a list.
: WALK, ( G st items -- G st r ) PAIR SWAP L{ ROT UNPAIR WALK PAIR -ROT }L SWAP UNPAIR ;
: JOIN ( a b -- l ) NIL? IF NIP ELSE UNCONS ROT UNCONS ROT JOIN -ROT OR SWAP CONS THEN ;
\ The arms end with a and b: a plan for each makes it their join.
: 2PLAN, ( G am bm -- G ) -ROT UNPAIR PLAN, SWAP UNPAIR PLAN, ;
: MEET, ( G b a -- G m )
  2DUP JOIN DUP -ROT PAIR -ROT DUP -ROT PAIR ROT SWAP PAIR ROT SWAP UNPAIR 2PLAN, SWAP ;
\ An arm ends with ( st . r ). If only one returns, the stack is that one's.
: BOTH ( G ar br -- G st r )
  UNPAIR ROT UNPAIR ROT 2DUP *
  IF DROP DROP MEET, SWAP P, P, P, P, IT+ SWAP 1
  ELSE IF DROP DROP 1 ELSE IF NIP 1 ELSE DROP 0 THEN THEN THEN ;
: I-IF ( G st te -- G st r )
  SWAP UNCONS SWAP -ROT PAIR ROT 7 #, ROT #, SWAP
  UNPAIR DUP ROT UNPAIR -ROT PAIR -ROT PAIR SWAP ROT SWAP UNPAIR WALK, PAIR ROT
  ROT SWAP UNPAIR WALK, PAIR SWAP P, -ROT BOTH ;
: ITEM ( G st item -- G st r )
  UNPAIR SWAP
  DUP 0 = IF DROP I-LIT 1
  ELSE DUP 1 = IF DROP I-PRIM 1
  ELSE DUP 2 = IF DROP CALL
  ELSE DUP 3 = IF DROP I-IF
  ELSE 4 = IF ROT SWAP DOTQ, SWAP 1
  ELSE DROP I-SKEY 1 THEN THEN THEN THEN THEN ;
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
  SWAP OVER UNPAIR DROP 2 /MOD NIP SWAP 8 Z> ROT SWAP FETCH -ROT 8 FLD! SWAP
  ROT SWAP UNPAIR -ROT PAIR SWAP OVER W-ST SWAP PAIR ROT SWAP UNPAIR ;
\ Put the outputs o of k in the table.
: SETE ( o e -- e c ) UNPAIR ROT SWAP UNPAIR -ROT OVER = 0= -ROT SWAP PAIR SWAP -ROT PAIR SWAP ;
: SETOUT ( G k o -- G )
  PAIR SWAP 3 Z> ROT UNPAIR -ROT SWAP TTAKE DROP ROT SWAP SETE IF ROT CHANGED -ROT THEN SWAP CONS 3 FLD! ;
\ Walk the variant k once, and note what it returns. A memo point's outputs are dynamic.
: FIX ( G k -- G )
  ENTER WALK
  IF ROT MEMO? IF SWAP ONES SWAP THEN UNPAIR UNPAIR NIP ROT SWAP 0 SWAP PACK NIP 1 + SETOUT
  ELSE DROP NIP THEN ;
: FIXES ( G ks -- G ) NIL? IF DROP ELSE UNCONS -ROT FIX SWAP FIXES THEN ;
: KEYS ( T -- T ks )
  NIL? IF NIL
  ELSE UNCONS SWAP UNPAIR SWAP DUP ROT PAIR PAIR SWAP KEYS ROT UNPAIR -ROT SWAP CONS -ROT SWAP CONS SWAP THEN ;
\ Every variant in turn, until nothing changes.
: ROUNDS ( G -- G ) 0 4 FLD! 3 Z> KEYS -ROT 3 FLD! SWAP FIXES 4 Z@ IF ROUNDS THEN ;

: HEAD, ( w G -- w G )
  OVER W-INS #, OVER W-ST REV NUMS, OVER W-OUTS #, SWAP MEMO? ROT SWAP #, ;
: TAIL, ( G w st -- G )
  SWAP MEMO? IF SWAP DUP ONES ELSE SWAP DUP THEN
  SWAP OVER PAIR -ROT PAIR -ROT UNPAIR PLAN, SWAP UNPAIR SUM SWAP W-ST SUM ROT SWAP #, SWAP #,
  0 #, 0 #, 0 #, P, P, P, P, P, P, P, P, P, P, ;
: VARIANT, ( G k -- G ) ENTER PAIR SWAP ROT SWAP HEAD, ROT UNPAIR WALK, DROP ROT SWAP TAIL, ;
: VARIANTS, ( G ks -- G ) NIL? IF DROP ELSE UNCONS -ROT VARIANT, SWAP VARIANTS, THEN ;
\ Until the queue is empty.
: DRIVE, ( G -- G ) 6 Z> NIL? IF 6 FLD! ELSE REV SWAP NIL 6 FLD! SWAP VARIANTS, DRIVE, THEN ;
\ ik = ( number . key )
: MEMO1, ( G ik -- G )
  UNPAIR DUP UNPAIR DROP 2 /MOD DROP IF -ROT #, SWAP VARIANT, P, IT+ ELSE DROP DROP THEN ;
: MEMOS, ( G i ks -- G )
  NIL? IF DROP DROP
  ELSE UNCONS -ROT PAIR ROT SWAP DUP -ROT MEMO1, SWAP UNPAIR DROP 1 + ROT MEMOS, THEN ;
: ANNOTATE ( G -- G )
  1 1 FLD! 0 7 FLD! DRIVE, 5 Z@ END, 0 2 FLD! 9 Z@ REV UNCONS NIP 1 SWAP MEMOS, 2 Z@ END, P, ;

\ ---- The program, its calls resolved ----
\ ( 2 . id ) becomes ( 2 . ( 2 * id + memo . ( ins . outs ) ) ), or ( 5 . 0 ) for SKEY.
\ X = ( D . ( M . sk ) ): D the effects, ( id . ( ins . outs ) ); M the memo points' ids; sk SKEY's.
: RCALL ( X id -- X item )
  SWAP UNPAIR DUP -ROT PAIR -ROT UNPAIR ROT DUP ROT =
  IF DROP DROP 5 0 PAIR
  ELSE DUP ROT SWAP HAS OVER 2 * + SWAP ROT UNPAIR -ROT FETCH -ROT SWAP PAIR -ROT PAIR 2 SWAP PAIR THEN ;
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
: G0 ( B k -- G )
  SWAP NIL 0 0 0 0 1 0 0 0 0 0 PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR SWAP 8 FLD!
  OVER QUEUE SWAP 0 1 PAIR PAIR S1 3 FLD! ;
: .TOKS ( l -- ) NIL? IF DROP ELSE UNCONS SWAP UNPAIR SWAP IF EMIT ELSE . THEN SP .TOKS THEN ;
: .ERR ( e -- )
  ." // error: " DUP 1 = IF DROP ." a word or an arm never returns"
  ELSE 2 = IF ." a shuffle needs PAIR, or more than 6 steps"
  ELSE ." a word has a DEFER but no definition, or more than 8 inputs or outputs" THEN THEN NL ;
: .G ( G -- ) 7 Z@ DUP IF .ERR DROP ELSE DROP 0 Z> REV .TOKS DROP 59 EMIT NL THEN ;
: ANALYZE ( defs ms main -- )
  ROT BODIES ROT OVER EFFS SWAP PAIR SWAP RESB NIP SWAP 2 * 1 + 0 PAIR G0 ROUNDS ANNOTATE .G ;
: IDS ( dict names -- dict ids bad )
  NIL? IF 0
  ELSE UNCONS -ROT 2DUP SWAP FIND
    IF ID-OF NIP 0 ELSE DROP ." // error: the memo point `" .STR ." ` is not defined" NL 0 1 THEN
    PAIR -ROT SWAP IDS PAIR ROT UNPAIR ROT UNPAIR ROT OR -ROT CONS SWAP THEN ;
: S-SKEY ( -- l ) 83 75 69 89 S4 ;
: IN-OUT ( e -- ins outs ) ENT-NIO ROT DROP ;
\ The analysis takes SKEY to push one value; the residual MAIN is ( -- ).
: SKEY-OK ( dict -- dict f )
  DUP S-SKEY SWAP FIND IF IN-OUT 1 = SWAP 0= * ELSE DROP 1 THEN
  DUP IF ELSE ." // error: SKEY is not ( -- c )" NL THEN ;
: MAIN-OK ( dict -- dict f )
  DUP S-MAIN SWAP FIND IF IN-OUT + 0= ELSE DROP 0 THEN
  DUP IF ELSE ." // error: there is no MAIN ( -- )" NL THEN ;
: START ( names defs dict -- )
  ROT IDS PAIR SWAP SKEY-OK SWAP MAIN-OK ROT * ROT UNPAIR ROT 0= OR
  IF DROP DROP DROP
  ELSE SWAP DUP S-SKEY SWAP FIND IF ID-OF ELSE DROP 4294967295 THEN
    ROT SWAP PAIR SWAP S-MAIN SWAP FIND DROP ID-OF
    2DUP SWAP UNPAIR DROP SWAP HAS
    IF DROP DROP DROP ." // error: MAIN cannot be a memo point" NL ELSE ANALYZE THEN
  THEN ;
: NAMES ( l -- l ) NEXT NIL? IF DROP ELSE S-SEMI TOK= IF DROP ELSE SWAP CONS NAMES THEN THEN ;
: MAIN ( -- )
  NIL NAMES 0 NIL 0 0 NIL PAIR PTOP NIP UNPAIR NIP ROT
  DUP 1 = IF ." // error: RUN in the program" NL THEN
  IF DROP DROP DROP ELSE START THEN ;
