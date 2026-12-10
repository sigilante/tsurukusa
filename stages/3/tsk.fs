\ tsk.fs: L0, written in L0. One evaluator with two domains (LADDER.md, rung 1).
\
\   compile:   ivm run boot/tsk.iv < prog.fs > prog.iv       ivm: Hedera, byte for byte as
\                                                            seed/tsk0.vi writes it
\   interpret: (cat prog.fs; echo RUN; cat input) | ivm run boot/tsk.iv   runs MAIN directly
\
\ The source is parsed first into a dictionary of bodies. A body is a list of items:
\ ( 0 . n ) a literal, ( 1 . k ) a primitive (codes 6-20), ( 2 . id ) a call, ( 3 . ( then .
\ else ) ) an IF, ( 4 . chars ) a ." text, ( 5 . tok ) an unknown word (reported by the check, then
\ skipped). EVAL walks a body and calls a domain at the three
\ places where interpreting and compiling differ: a primitive (compute, or write its
\ equation), an IF (run one arm, or compile both arms and the rest as fragments), and a
\ call (run the body, or write a graft); it also takes each item, and ends, through the
\ domain. Mode 0 is the number domain, mode 1 the wire domain.
\
\ The file has two parts. The first is L0 itself: the reader, the dictionary, the checker, the
\ number domain and the evaluator; nothing in it spells the IVM. The second is the IVM target:
\ the wire domain, which writes nets. They meet at the target contract, five DEFERred words
\ that the first part calls and the second defines (DESIGN.md, "Where the IVM begins"). The
\ second part also uses the first's words, EVAL, and its encodings of items, entries and A.
\ Errors are printed as lines starting //, which a reader of nets takes as comments.
\
\ State. A = ( fresh . dict ): the next wire number (the target's) and the dictionary.
\ Interpreter state. N = ( stack . ( defs . items ) ), the stack holding values; defs holds the
\ bodies, the dictionary only names and effects.
\ Dictionary entries: ( name . ( id . ( ins . ( outs . body ) ) ) ).

\ ==== Part 1: the language ====

\ ---- Stack and logic ----

: NIP ( a b -- b ) SWAP DROP ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: 2DUP ( a b -- a b a b ) OVER OVER ;
: 0= ( n -- f ) 0 = ;
: OR ( a b -- f ) + 0= 0= ;

\ ---- Lists: a cell is ( tag . ( head . tail ) ), nil is ( 0 . ( 0 . 0 ) ) ----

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
: RANGE ( f n -- l ) DUP 0 = IF DROP DROP NIL ELSE 1 - OVER 1 + SWAP RANGE CONS THEN ;

: S1 ( a -- l ) NIL CONS ;
: S2 ( a b -- l ) S1 CONS ;
: S3 ( a b c -- l ) S2 CONS ;
: S4 ( a b c d -- l ) S3 CONS ;
: S5 ( a b c d e -- l ) S4 CONS ;
: S6 ( a b c d e f -- l ) S5 CONS ;

\ ---- Output ----

: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: .STR ( l -- ) NIL? IF DROP ELSE UNCONS SWAP EMIT .STR THEN ;
: SP ( -- ) 32 EMIT ;
: NL ( -- ) 10 EMIT ;

\ ---- Reading tokens ----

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
: T2@ ( X -- X v ) UNPAIR T1@ -ROT PAIR SWAP ;
: T3@ ( X -- X v ) UNPAIR T2@ -ROT PAIR SWAP ;
: T4@ ( X -- X v ) UNPAIR T3@ -ROT PAIR SWAP ;
: T5@ ( X -- X v ) UNPAIR T4@ -ROT PAIR SWAP ;
: TL1@ ( X -- X v ) UNPAIR DUP -ROT PAIR SWAP ;
: TL2@ ( X -- X v ) UNPAIR TL1@ -ROT PAIR SWAP ;
: TL3@ ( X -- X v ) UNPAIR TL2@ -ROT PAIR SWAP ;
: TL4@ ( X -- X v ) UNPAIR TL3@ -ROT PAIR SWAP ;
: TL5@ ( X -- X v ) UNPAIR TL4@ -ROT PAIR SWAP ;
: TL6@ ( X -- X v ) UNPAIR TL5@ -ROT PAIR SWAP ;

\ ---- Dictionary ----

: ID-OF ( e -- id ) UNPAIR NIP UNPAIR DROP ;
: INS-OF ( e -- ins ) UNPAIR NIP UNPAIR NIP UNPAIR DROP ;
: BODY-OF ( e -- body ) UNPAIR NIP UNPAIR NIP UNPAIR NIP UNPAIR NIP ;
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
\ The latest entry with this id (a definition comes after its DEFER). Used by the target.
: FIND-ID ( id d -- e f )
  NIL? IF DROP DROP 0 0
  ELSE UNCONS ROT ROT T1@ ROT DUP ROT =
    IF DROP NIP 1 ELSE SWAP DROP SWAP FIND-ID THEN
  THEN ;

\ ---- The global A ----

\ A = ( fresh . dict ). The language keeps the dictionary; fresh is the target's (the next
\ wire number), started at 0 and passed along untouched.
: ADD-DICT ( A e -- A ) SWAP UNPAIR ROT SWAP CONS PAIR ;

\ ---- Records: taking items ----

\ Taking the next item from a record ( X . items ), and taking all the rest. N uses them
\ directly; the target lifts them through its own record.
: TK1 ( EI -- EI item f ) UNPAIR NIL? IF PAIR 0 0 ELSE UNCONS ROT SWAP PAIR SWAP 1 THEN ;
: DR1 ( EI -- EI rest ) UNPAIR NIL ROT SWAP PAIR SWAP ;

DEFER EVAL ( S mode -- S )

\ ---- The number domain ----

: N-POP ( N -- N v ) UNPAIR SWAP UNCONS ROT PAIR SWAP ;
: N-PUSH ( N v -- N ) SWAP UNPAIR -ROT CONS SWAP PAIR ;
: N-SETI ( N items -- N ) SWAP UNPAIR UNPAIR DROP ROT PAIR PAIR ;
: N-TAKE ( N -- N item f ) UNPAIR TK1 PAIR -ROT PAIR SWAP UNPAIR ;
: N-DRAIN ( N -- N rest ) UNPAIR DR1 -ROT PAIR SWAP ;
: ARITH ( a b k -- r )
  DUP 11 = IF DROP + ELSE DUP 12 = IF DROP - ELSE DUP 13 = IF DROP * ELSE 14 = IF = ELSE < THEN
  THEN THEN THEN ;
: N-BIN ( N k -- N ) SWAP N-POP SWAP N-POP ROT PAIR ROT SWAP UNPAIR ROT ARITH N-PUSH ;
: NP-B ( N k -- N )
  DUP 16 = IF DROP N-POP SWAP N-POP ROT /MOD -ROT N-PUSH SWAP N-PUSH
  ELSE DUP 17 = IF DROP N-POP SWAP N-POP ROT PAIR N-PUSH
  ELSE DUP 18 = IF DROP N-POP UNPAIR -ROT N-PUSH SWAP N-PUSH
  ELSE 19 = IF KEY N-PUSH ELSE N-POP EMIT THEN THEN THEN THEN ;
: N-PRIM ( N k -- N )
  DUP 6 = IF DROP N-POP DUP ROT SWAP N-PUSH SWAP N-PUSH
  ELSE DUP 7 = IF DROP N-POP DROP
  ELSE DUP 8 = IF DROP N-POP SWAP N-POP ROT ROT SWAP N-PUSH SWAP N-PUSH
  ELSE DUP 9 = IF DROP N-POP SWAP N-POP DUP ROT SWAP N-PUSH ROT N-PUSH SWAP N-PUSH
  ELSE DUP 10 = IF DROP N-POP SWAP N-POP SWAP N-POP ROT ROT SWAP N-PUSH ROT N-PUSH SWAP N-PUSH
  ELSE DUP 16 < IF N-BIN ELSE NP-B
  THEN THEN THEN THEN THEN THEN ;
\ A call. The callee's body and input count are looked up by id in defs (which holds every
\ body), copying only what is found. An id not in defs gives an empty body and 0 inputs;
\ the checker has already refused a call to an unknown word, so that cannot happen.
: LOOK ( id d -- d body )
  NIL? IF NIP NIL
  ELSE UNCONS ROT ROT T1@ ROT 2DUP =
    IF DROP DROP TL4@ -ROT SWAP CONS SWAP ELSE NIP ROT LOOK ROT ROT CONS SWAP THEN
  THEN ;
: N-LOOK ( N id -- N body ) SWAP UNPAIR ROT SWAP UNPAIR -ROT LOOK -ROT SWAP PAIR ROT SWAP PAIR SWAP ;
: LOOK-INS ( id d -- d ins )
  NIL? IF NIP 0
  ELSE UNCONS ROT ROT T1@ ROT 2DUP =
    IF DROP DROP T2@ -ROT SWAP CONS SWAP ELSE NIP ROT LOOK-INS ROT ROT CONS SWAP THEN
  THEN ;
: N-INS ( N id -- N ins ) SWAP UNPAIR ROT SWAP UNPAIR -ROT LOOK-INS -ROT SWAP PAIR ROT SWAP PAIR SWAP ;
\ SPLITN: the list's first n items (front, top first) and what is under them (rest). The
\ checker guarantees the list is long enough; a short list would give a short front.
: SPLITN ( l n -- rest front ) DUP 0= IF DROP NIL ELSE 1 - SWAP UNCONS ROT SPLITN ROT SWAP CONS THEN ;
\ APPEND: front on top of rest.
: APPEND ( front rest -- l ) SWAP NIL? IF DROP ELSE UNCONS ROT APPEND CONS THEN ;
\ N-SPLIT: N's stack becomes its top n items; the items under them are returned as rest.
: N-SPLIT ( N n -- N rest ) SWAP UNPAIR -ROT SWAP SPLITN ROT PAIR SWAP ;
\ N-JOIN: N's stack (the callee's results) is put back on top of rest.
: N-JOIN ( N rest -- N ) SWAP UNPAIR -ROT SWAP APPEND SWAP PAIR ;
\ N-RUN: run the callee's body on N's stack, then go on with the caller's remaining items.
: N-RUN ( N id -- N ) N-LOOK SWAP N-DRAIN -ROT SWAP N-SETI 0 EVAL SWAP N-SETI ;
\ The callee gets only the items its effect takes, so the stack it sees has the same depth
\ at every call: a specializer then meets the same state at every recursion (rung 2).
: N-CALL ( N id -- N ) DUP ROT SWAP N-INS N-SPLIT ROT ROT SWAP N-RUN SWAP N-JOIN ;
: STEP-N ( N item -- N )
  UNPAIR SWAP DUP 0 = IF DROP N-PUSH ELSE DUP 1 = IF DROP N-PRIM
  ELSE DUP 2 = IF DROP N-CALL ELSE 4 = IF .STR ELSE DROP THEN THEN THEN THEN ;
\ IF: run the arm the flag picks, then the rest.
: IF-N ( N TE -- N )
  SWAP N-POP ROT UNPAIR ROT IF DROP ELSE NIP THEN SWAP N-DRAIN -ROT SWAP N-SETI 0 EVAL SWAP N-SETI 0 EVAL ;

\ ---- The target contract ----
\ Mode 1 of the evaluator is the target's: these words are all the language asks of it, and the
\ target part below defines each of them. S is then the target's record, C.

DEFER W-TAKE ( C -- C item f )
DEFER W-STEP ( C item -- C )
DEFER W-IF ( C TE -- C )
DEFER W-END ( C -- C )
DEFER COMPILE-ALL ( defs A -- )

\ ---- The evaluator: one walk, the domain chosen by mode ----

: TAKE-M ( S mode -- S item f ) IF W-TAKE ELSE N-TAKE THEN ;
: STEP-M ( mode S item -- mode S ) ROT DUP IF -ROT W-STEP ELSE -ROT STEP-N THEN ;
: IF-M ( S TE mode -- S ) IF W-IF ELSE IF-N THEN ;
: END-M ( S mode -- S ) IF W-END THEN ;
: EVAL-ITEM ( mode S item -- S ) DUP UNPAIR DROP 3 = IF UNPAIR NIP ROT IF-M ELSE STEP-M SWAP EVAL THEN ;
: EVAL ( S mode -- S ) SWAP OVER TAKE-M IF EVAL-ITEM ELSE DROP SWAP END-M THEN ;

\ ---- Classifying a token ----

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

\ ---- Parsing a body into items ----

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

\ ---- Checking a body's stack effect, as the seed does and with its messages ----
\ K = ( dict . ( errors . depth ) ). A pop from an empty stack is an underflow and leaves the
\ stack empty; an IF's arms must leave the same depth; a word must leave its effect's outputs.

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

\ ---- Definitions ----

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
\ A name defined again. Calls bind by id, and the id is kept, so a later definition replaces the
\ earlier body for every caller, earlier ones too (as IS does for a DEFERred word in Forth). Each
\ caller was checked against the earlier effect, so the effect must be the same.
: EKEY ( e -- k ) T2@ SWAP T3@ NIP SWAP 65536 * + ;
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
\ The body just defined replaces the earlier one in defs, so a word is compiled once.
: DROP-OLD ( mode defs nid A -- mode defs nid A ) ROT UNCONS SWAP T1@ ROT SWAP REMOVE-ID CONS -ROT ;
\ RUN ends the source and selects the interpreter; what follows it is the program's input.
: PTOP ( mode defs nid A -- mode defs nid A )
  NEXT NIL? IF DROP
  ELSE S-COLON TOK= IF DROP DEF REDEF DUP 2 = IF DROP ERR+ ELSE IF DROP-OLD THEN THEN CHK PTOP
    ELSE S-DEFER TOK= IF DROP HEAD DROP REDEF 2 = IF ERR+ THEN PTOP
      ELSE S-RUN TOK= IF DROP RUNFLAG
        ELSE ." // error: `" .STR ." ` outside a definition" NL ERR+ PTOP
  THEN THEN THEN THEN ;

\ ---- Running MAIN, or compiling everything ----

: RUN-MAIN ( defs A -- ) DROP S-MAIN OVER FIND DROP BODY-OF PAIR NIL SWAP PAIR 0 EVAL DROP ;

\ mode = run + 2 * errors. A program with errors is refused, as the seed refuses it: the errors
\ are printed as they are found, and no net is written and nothing is run.
: MAIN? ( A -- A f ) TL1@ S-MAIN SWAP FIND NIP ;
: NOMAIN ( mode defs A -- mode defs A ) MAIN? IF ELSE ." // error: no MAIN" NL ROT 2 + -ROT THEN ;
: GO ( mode defs A -- )
  ROT 2 /MOD IF DROP DROP DROP ELSE IF RUN-MAIN ELSE COMPILE-ALL THEN THEN ;
: MAIN ( -- ) 0 NIL 0 0 NIL PAIR PTOP NIP NOMAIN GO ;

\ ==== Part 2: the IVM target. It defines the contract's words ====

\ While a fragment (a net) is compiled, C = ( A . ( stack . ( io . ( o . ( name . ( end .
\ items ) ) ) ) ) ): the compile-time stack (wire numbers, top first), the wire carrying IO, the
\ wire of the fragment's outputs, its name, how it ends, and the items still to compile. A name
\ is a list of segments ( kind . n ), last first, printed as tsk:w3::t5. An end is ( 0 . 0 ),
\ deliver to the outputs, or ( 1 . name ), graft that continuation.

\ ---- Output: wires ----

: .IND ( -- ) 32 EMIT 32 EMIT ;
: .W ( n -- ) 119 EMIT . ;

\ ---- Lowering: the only words that spell IVM agents or IVM host extrinsics ----

: L-NS ( -- ) ." tsk:" ;
: L-X ( -- ) ." ivm:x(" ;
: L-Y ( -- ) ." ivm:y(" ;
: L-ERA ( -- ) ." ivm:eraser" ;
: L-N32 ( -- ) ." ivm:n32#" ;
: L-GRAFT ( -- ) ." ivm:graft[" ;
: L-MERGE ( -- ) ." ivm:ext:merge[" ;
: L-ARITH ( -- ) ." vi:n32:" ;
: L-PRINT ( -- ) ." root:io:print_char" ;
: L-KEY ( -- ) ." ivm:ext:split[root:io:read_char](" ;
: L-BRANCH ( -- ) ." ivm:ext:merge[ivm:branch](ivm:branch[" ;

: .REST ( items -- ) UNCONS NIL? IF DROP .W ELSE L-X SWAP .W SP .REST ." )" THEN ;
: .BUNDLE ( io items -- ) NIL? IF DROP .W ELSE L-X SWAP .W SP .REST ." )" THEN ;
: .NAME ( name -- ) UNCONS NIL? IF DROP L-NS ELSE .NAME ." ::" THEN UNPAIR SWAP EMIT . ;
: .YL ( a f -- ) SWAP .IND .W ."  = " L-Y DUP .W SP 1 + .W ." )" NL ;
: .XL ( p f -- ) SWAP .IND .W ."  = " L-X DUP .W SP 1 + .W ." )" NL ;

\ ---- The global A: fresh wires ----

: A-FRESH@ ( A -- A f ) UNPAIR OVER -ROT PAIR SWAP ;
: A-BUMP ( A n -- A ) SWAP UNPAIR ROT ROT + SWAP PAIR ;
: A-WIRES ( A n -- A l ) SWAP A-FRESH@ ROT SWAP OVER RANGE -ROT A-BUMP SWAP ;

\ ---- The fragment record C ----

: FRESH@ ( C -- C f ) UNPAIR SWAP UNPAIR OVER -ROT PAIR ROT PAIR SWAP ;
: DICT@ ( C -- C d ) UNPAIR SWAP UNPAIR DUP -ROT PAIR ROT PAIR SWAP ;
: BUMP ( C n -- C ) SWAP UNPAIR ROT ROT UNPAIR -ROT + SWAP PAIR SWAP PAIR ;
: STACK@ ( C -- C s ) UNPAIR DUP UNPAIR DROP -ROT PAIR SWAP ;
: IO@ ( C -- C io ) UNPAIR DUP UNPAIR NIP UNPAIR DROP -ROT PAIR SWAP ;
: O@ ( C -- C o ) UNPAIR DUP UNPAIR NIP UNPAIR NIP UNPAIR DROP -ROT PAIR SWAP ;
: NAME@ ( C -- C n ) UNPAIR DUP UNPAIR NIP UNPAIR NIP UNPAIR NIP UNPAIR DROP -ROT PAIR SWAP ;
: END@ ( C -- C e ) UNPAIR DUP UNPAIR NIP UNPAIR NIP UNPAIR NIP UNPAIR NIP UNPAIR DROP -ROT PAIR SWAP ;
: PUSH ( C w -- C ) SWAP UNPAIR ROT SWAP UNPAIR -ROT CONS SWAP PAIR PAIR ;
: POP ( C -- C w ) UNPAIR UNPAIR SWAP UNCONS ROT PAIR ROT SWAP PAIR SWAP ;
: IO! ( C io -- C ) SWAP UNPAIR ROT SWAP UNPAIR UNPAIR NIP ROT SWAP PAIR PAIR PAIR ;
: POPN ( C n -- C l ) DUP 0 = IF DROP NIL ELSE 1 - SWAP POP ROT ROT SWAP POPN ROT SWAP CONS THEN ;
: PUSHL ( C l -- C ) NIL? IF DROP ELSE UNCONS ROT SWAP PUSHL SWAP PUSH THEN ;
: .BUNDLE-C ( C -- C ) IO@ SWAP STACK@ ROT SWAP .BUNDLE ;

\ Taking the next item from C, and taking all the rest: one word per level of the record, each
\ lifting the one below.
: TK2 ( X -- X item f ) UNPAIR TK1 PAIR -ROT PAIR SWAP UNPAIR ;
: TK3 ( X -- X item f ) UNPAIR TK2 PAIR -ROT PAIR SWAP UNPAIR ;
: TK4 ( X -- X item f ) UNPAIR TK3 PAIR -ROT PAIR SWAP UNPAIR ;
: TK5 ( X -- X item f ) UNPAIR TK4 PAIR -ROT PAIR SWAP UNPAIR ;
: W-TAKE ( C -- C item f ) UNPAIR TK5 PAIR -ROT PAIR SWAP UNPAIR ;
: DR2 ( X -- X rest ) UNPAIR DR1 -ROT PAIR SWAP ;
: DR3 ( X -- X rest ) UNPAIR DR2 -ROT PAIR SWAP ;
: DR4 ( X -- X rest ) UNPAIR DR3 -ROT PAIR SWAP ;
: DR5 ( X -- X rest ) UNPAIR DR4 -ROT PAIR SWAP ;
: DRAIN ( C -- C rest ) UNPAIR DR5 -ROT PAIR SWAP ;

: WNAME ( id -- name ) 119 SWAP PAIR NIL CONS ;
: RET-END ( -- e ) 0 0 PAIR ;
: GRAFT-END ( name -- e ) 1 SWAP PAIR ;

\ ---- Fragments ----

: .HEADER ( C -- C ) NAME@ .NAME ."  {" NL .IND ." ^ = " L-X .BUNDLE-C SP O@ .W ." )" NL ;
\ Start a fragment: its IO and output wires are the next two.
: MKC ( A name stack end items -- C )
  PAIR ROT SWAP PAIR ROT A-FRESH@ SWAP 2 A-BUMP -ROT DUP 1 + ROT PAIR PAIR ROT SWAP PAIR PAIR .HEADER ;
: W-END ( C -- C )
  END@ UNPAIR SWAP
  IF .IND L-GRAFT .NAME ." ] = " L-X .BUNDLE-C SP O@ .W ." )" NL
  ELSE DROP .IND O@ .W ."  = " .BUNDLE-C NL
  THEN ." }" NL NL ;

\ ---- The wire domain: primitives, C -> C ----

: C-DUP ( C -- C ) POP SWAP FRESH@ ROT OVER .YL DUP 1 + ROT SWAP PUSH SWAP PUSH 2 BUMP ;
: C-DROP ( C -- C ) POP .IND .W ."  = " L-ERA NL ;
: C-SWAP ( C -- C ) POP SWAP POP ROT ROT SWAP PUSH SWAP PUSH ;
: C-OVER ( C -- C ) POP SWAP POP SWAP FRESH@ ROT OVER .YL DUP ROT SWAP PUSH ROT PUSH SWAP 1 + PUSH 2 BUMP ;
: C-ROT ( C -- C ) POP SWAP POP SWAP POP ROT ROT SWAP PUSH ROT PUSH SWAP PUSH ;
: .BINX ( X -- )
  UNPAIR UNPAIR UNPAIR SWAP .IND .W ROT ."  = " L-MERGE L-ARITH .STR ." ](" SWAP .W SP .W ." )" NL ;
: C-BIN ( C op -- C )
  SWAP POP SWAP POP SWAP FRESH@ DUP ROT SWAP PUSH 1 BUMP -ROT PAIR ROT SWAP PAIR ROT SWAP PAIR .BINX ;
: .REML ( f -- ) .IND DUP .W ."  = " L-MERGE L-ARITH ." rem](" DUP 2 + .W SP 4 + .W ." )" NL ;
: .DIVL ( f -- ) .IND DUP 1 + .W ."  = " L-MERGE L-ARITH ." div](" DUP 3 + .W SP 5 + .W ." )" NL ;
: .DIVMOD ( b a f -- ) SWAP OVER .YL SWAP OVER 2 + .YL DUP .REML .DIVL ;
: C-DIVMOD ( C -- C )
  POP SWAP POP SWAP FRESH@ SWAP OVER 4 + PUSH OVER 5 + PUSH 6 BUMP -ROT PAIR ROT SWAP UNPAIR .DIVMOD ;
: .PAIRL ( b a f -- ) .IND .W ."  = " L-X .W SP .W ." )" NL ;
: C-PAIR ( C -- C ) POP SWAP POP SWAP FRESH@ SWAP OVER PUSH 1 BUMP -ROT PAIR ROT SWAP UNPAIR .PAIRL ;
: C-UNPAIR ( C -- C ) POP SWAP FRESH@ SWAP OVER PUSH OVER 1 + PUSH 2 BUMP -ROT .XL ;
: .KEYL ( io f -- ) .IND SWAP .W ."  = " L-KEY DUP .W SP 1 + .W ." )" NL ;
: C-KEY ( C -- C ) FRESH@ SWAP IO@ ROT SWAP OVER .KEYL DUP 1 + ROT SWAP IO! SWAP PUSH 2 BUMP ;
: .EMITL ( c io f -- ) SWAP .IND .W ."  = " L-MERGE L-PRINT ." ](" SWAP .W SP .W ." )" NL ;
: C-EMIT ( C -- C ) POP SWAP FRESH@ SWAP IO@ -ROT OVER IO! 1 BUMP -ROT PAIR ROT SWAP UNPAIR .EMITL ;
: .CHARL ( ch io f -- ) SWAP .IND .W ."  = " L-MERGE L-PRINT ." ](" L-N32 SWAP . SP .W ." )" NL ;
: CHAR-CORE ( C ch -- C ) SWAP FRESH@ SWAP IO@ -ROT OVER IO! 1 BUMP -ROT PAIR ROT SWAP UNPAIR .CHARL ;
: C-DOTQ ( C chars -- C ) NIL? IF DROP ELSE UNCONS -ROT CHAR-CORE SWAP C-DOTQ THEN ;
: C-LIT ( C n -- C ) SWAP FRESH@ ROT OVER .IND .W ."  = " L-N32 . NL PUSH 1 BUMP ;

\ A call: pop the inputs, take fresh wires for the outputs and the new IO, graft the word.
: OUTS-OF-Q ( Q -- Q outs ) DUP UNPAIR DROP UNPAIR NIP UNPAIR DROP ;
: .CALLQ ( Q f -- )
  SWAP UNPAIR SWAP UNPAIR UNPAIR .IND L-GRAFT L-NS ." w" . ." ] = " L-X -ROT .BUNDLE SP
  2DUP + -ROT RANGE .BUNDLE ." )" NL ;
: C-CALLE ( C e -- C )
  UNPAIR NIP UNPAIR UNPAIR UNPAIR DROP ROT PAIR -ROT POPN ROT PAIR
  SWAP IO@ ROT SWAP PAIR
  SWAP FRESH@ ROT OUTS-OF-Q -ROT OVER .CALLQ
  PAIR SWAP OVER UNPAIR + IO! OVER UNPAIR SWAP RANGE PUSHL OVER UNPAIR DROP 1 + BUMP NIP ;
: C-CALLID ( C id -- C ) SWAP DICT@ ROT SWAP FIND-ID IF C-CALLE ELSE DROP THEN ;

: D-D ( C code -- C )
  DUP 17 = IF DROP C-PAIR ELSE DUP 18 = IF DROP C-UNPAIR ELSE DUP 19 = IF DROP C-KEY
  ELSE 20 = IF C-EMIT THEN THEN THEN THEN ;
: D-C ( C code -- C )
  DUP 13 = IF DROP 109 117 108 S3 C-BIN ELSE DUP 14 = IF DROP 101 113 S2 C-BIN
  ELSE DUP 15 = IF DROP 108 116 S2 C-BIN ELSE DUP 16 = IF DROP C-DIVMOD ELSE D-D THEN THEN THEN THEN ;
: D-B ( C code -- C )
  DUP 9 = IF DROP C-OVER ELSE DUP 10 = IF DROP C-ROT ELSE DUP 11 = IF DROP 97 100 100 S3 C-BIN
  ELSE DUP 12 = IF DROP 115 117 98 S3 C-BIN ELSE D-C THEN THEN THEN THEN ;
: DISPATCH ( C code -- C )
  DUP 6 = IF DROP C-DUP ELSE DUP 7 = IF DROP C-DROP
  ELSE DUP 8 = IF DROP C-SWAP ELSE D-B THEN THEN THEN ;

: W-STEP ( C item -- C )
  UNPAIR SWAP DUP 0 = IF DROP C-LIT ELSE DUP 1 = IF DROP DISPATCH
  ELSE DUP 2 = IF DROP C-CALLID ELSE 4 = IF C-DOTQ ELSE DROP THEN THEN THEN THEN ;

\ ---- The wire domain: IF. Close this fragment with a branch; compile the THEN arm, the
\ ELSE arm and the rest as fragments of their own ----

: FRAG ( A name stack end items -- C ) MKC 1 EVAL ;

: .NE-LINE ( f i -- ) .IND SWAP .W ."  = " L-MERGE L-ARITH ." ne](" L-N32 ." 0 " .W ." )" NL ;
: .SUBNAME ( name s k -- ) SWAP PAIR SWAP CONS .NAME ;
: .BR-LINE ( C i -- C )
  .IND DUP .W ."  = " L-BRANCH SWAP NAME@ ROT 1 +
  OVER OVER 101 .SUBNAME ." , " 116 .SUBNAME ." ] " L-X .BUNDLE-C SP O@ .W ." ))" NL ." }" NL NL ;
\ Pop the flag, write the branch, close the fragment; s is the IF's number.
: EMIT-BR ( C -- C s ) POP SWAP FRESH@ ROT OVER .NE-LINE SWAP 2 BUMP SWAP DUP ROT SWAP .BR-LINE SWAP 1 + ;

\ F = ( name . ( end . ( s . ( d . ( then . ( else . rest ) ) ) ) ) ).
: F-NAME ( F -- F x ) H@ ;
: F-END ( F -- F x ) T1@ ;
: F-S ( F -- F x ) T2@ ;
: F-D ( F -- F x ) T3@ ;
: F-THEN ( F -- F x ) T4@ ;
: F-ELSE ( F -- F x ) T5@ ;
: F-REST ( F -- F x ) TL6@ ;
: SUBN ( F k -- F n ) SWAP F-S ROT SWAP PAIR SWAP F-NAME ROT SWAP CONS ;
: TR-OF ( R -- TR ) UNPAIR SWAP UNPAIR ROT PAIR PAIR ;
\ An arm of kind k (116 THEN, 101 ELSE): P = ( name . ( end . items ) ), and d.
: ARM-P ( F k -- P d )
  2DUP SUBN NIP SWAP 116 = IF SWAP F-THEN ELSE SWAP F-ELSE THEN
  SWAP 107 SUBN GRAFT-END ROT PAIR ROT SWAP PAIR SWAP F-D NIP ;
: ARM ( A F k -- A F d1 )
  OVER SWAP ARM-P PAIR ROT SWAP UNPAIR ROT SWAP A-WIRES ROT UNPAIR UNPAIR PAIR -ROT SWAP ROT UNPAIR
  FRAG STACK@ LEN SWAP UNPAIR DROP -ROT ;
: CONT ( d1 A F -- C )
  107 SUBN SWAP F-END SWAP F-REST NIP PAIR PAIR ROT ROT SWAP A-WIRES ROT UNPAIR UNPAIR PAIR -ROT SWAP
  ROT UNPAIR FRAG ;
: W-IF ( C TE -- C )
  SWAP DRAIN ROT SWAP PAIR SWAP EMIT-BR SWAP STACK@ LEN ROT SWAP PAIR ROT TR-OF SWAP UNPAIR ROT PAIR PAIR
  SWAP END@ SWAP NAME@ ROT PAIR ROT SWAP UNPAIR ROT PAIR PAIR SWAP UNPAIR DROP SWAP
  116 ARM -ROT 101 ARM DROP CONT ;

\ ---- Compiling everything ----

: CBODY ( A e -- A )
  DUP INS-OF ROT SWAP A-WIRES ROT DUP ID-OF WNAME SWAP BODY-OF ROT SWAP RET-END SWAP FRAG UNPAIR DROP ;
: CDEFS ( A defs -- A ) NIL? IF DROP ELSE UNCONS -ROT CBODY SWAP CDEFS THEN ;
: .MAIN ( A -- )
  UNPAIR NIP S-MAIN SWAP FIND
  IF ID-OF ." iv:main {" NL ."   ^ = " L-X ." io0 io1)" NL
    ."   " L-GRAFT L-NS ." w" . ." ] = " L-X ." io0 io1)" NL ." }" NL
  ELSE DROP
  THEN ;
: COMPILE-ALL ( defs A -- ) SWAP REV CDEFS .MAIN ;
