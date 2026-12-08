\ mix.fs: the offline specializer of rung 3 (two/tl.fs), rewritten so that it can be its own
\ subject (rung 4; README.md). It reads the same annotations (two/bta.py PROGRAM SPEC --enc) and the
\ subject's static input, and prints the same residual, byte for byte.
\
\ What differs from tl.fs: the state Z holds nothing that the annotations determine. The
\ annotated program P is passed beside Z, not in it, and the abstract stack has no tags: the
\ binding time of every entry is known from the item at hand. So for bta.py P and all that is
\ taken from it are static, Z is dynamic as a whole, and Z is one residual stack slot.
\ What follows from that:
\ - EMIT and the memo keys take binding times from the annotations, where tl.fs read the tags. At the end
\   of a dynamic IF only the arms' values are compared: bta.py gives both arms the same binding times.
\ - The annotations are read with SKEY, the word bta.py takes for static input; the subject's own
\   static input (item 3) is read with KEY, since to a generated compiler it is dynamic.
\ - The arms of a dynamic IF add their code to Z's in place; tl.fs collected each and appended it.
\ - A field or an entry is taken out or copied alone (Z>, Z@, TAKE, GET), never the whole record or list.
\
\ Values: a static value is ( 0 . n ) a number or ( 1 . ( a . b ) ) a pair; the place of a dynamic
\ entry of the abstract stack is held by ( 0 . 0 ). Tokens, plans and items are tl.fs's.
\
\ Z is ( values . ( code . ( rid . ( err . ( depth . ( memo . ( pending . ( words . 0 ) ) ) ) ) ) ) ):
\   0 the abstract stack's values, top first     1 the residual code, last token first
\   2 the next rid     3 the error (tl.fs's numbers)     4 the depth of dynamic IFs, plus 1 in a residual word: SKEY is an error unless 0
\   5 the memo table   6 the pending words   7 the residual words (5 to 7 as in tl.fs)

\ ---- Basics ----
: NIP ( a b -- b ) SWAP DROP ;
: -ROT ( a b c -- c a b ) ROT ROT ;
: 0= ( a -- f ) 0 = ;
: OR ( a b -- f ) + 0 = 0 = ;
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = -ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR NIP UNPAIR ;
: REVONTO ( acc l -- l ) NIL? IF DROP ELSE UNCONS -ROT SWAP CONS SWAP REVONTO THEN ;
: REV ( l -- l ) NIL SWAP REVONTO ;
: NTH ( l j -- e ) DUP 0= IF DROP UNCONS DROP ELSE 1 - SWAP UNCONS NIP SWAP NTH THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: SP ( -- ) 32 EMIT ;
: NL ( -- ) 10 EMIT ;
\ The subject's static input: bta.py knows this word by name.
: SKEY ( -- c ) KEY ;

\ ---- Records ----
: FLD ( r i -- v ) DUP 0= IF DROP UNPAIR DROP ELSE 1 - SWAP UNPAIR NIP SWAP FLD THEN ;
\ FLD! puts v in field i; Z> takes field i out, leaving 0; Z@ copies that field only.
: FLD! ( r v i -- r )
  DUP 0= IF DROP SWAP UNPAIR NIP PAIR
  ELSE -ROT SWAP UNPAIR ROT PAIR ROT 1 - SWAP UNPAIR ROT FLD! PAIR THEN ;
: Z> ( Z i -- Z v )
  DUP 0= IF DROP UNPAIR 0 SWAP PAIR SWAP ELSE 1 - SWAP UNPAIR ROT Z> -ROT PAIR SWAP THEN ;
: Z@ ( Z i -- Z v )
  DUP 0= IF DROP UNPAIR SWAP DUP ROT PAIR SWAP ELSE 1 - SWAP UNPAIR ROT Z@ -ROT PAIR SWAP THEN ;
\ The first state. (A memo point, only so that bta.py takes it for dynamic.)
: MKZ ( -- Z )
  NIL NIL 1 0 0 NIL NIL NIL 0 PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR ;

\ ---- Reading the annotations: numbers, N, C, P, up to ; ----
: RNUM ( n -- n c ) SKEY DUP 48 < OVER 57 SWAP < OR IF ELSE 48 - SWAP 10 * + RNUM THEN ;
: RD ( stk c -- stk )
  DUP 59 = OVER 4294967295 = + IF DROP
  ELSE DUP 48 < OVER 57 SWAP < OR
    IF DUP 78 = IF DROP NIL SWAP CONS
      ELSE DUP 67 = IF DROP UNCONS UNCONS -ROT SWAP CONS SWAP CONS
      ELSE 80 = IF UNCONS UNCONS -ROT SWAP PAIR SWAP CONS THEN THEN THEN
      SKEY RD
    ELSE 48 - RNUM -ROT SWAP CONS SWAP RD THEN
  THEN ;

\ ---- The abstract stack and the residual code ----
: DV ( -- v ) 0 0 PAIR ;
: SNUM ( n -- v ) 0 SWAP PAIR ;
: APUSH ( Z v -- Z ) SWAP UNPAIR -ROT CONS SWAP PAIR ;
: APOP ( Z -- Z v ) UNPAIR SWAP UNCONS ROT PAIR SWAP ;
: TOK ( Z tok -- Z ) SWAP UNPAIR ROT SWAP UNPAIR -ROT CONS SWAP PAIR PAIR ;
: TPRIM ( Z p -- Z ) 1 SWAP PAIR TOK ;
: TLIT ( Z n -- Z ) 0 SWAP PAIR TOK ;
: ERR ( Z e -- Z ) 3 FLD! ;
: LIFT ( Z sv -- Z ) UNPAIR SWAP IF UNPAIR -ROT LIFT SWAP LIFT 17 TPRIM ELSE TLIT THEN ;
\ Take the value j places below the top, leaving a dynamic entry.
: TAKE ( l j -- l v )
  DUP 0= IF DROP UNCONS SWAP DV ROT CONS SWAP ELSE 1 - SWAP UNCONS ROT TAKE -ROT CONS SWAP THEN ;
: LIFT-AT ( Z j -- Z ) SWAP 0 Z> ROT TAKE -ROT 0 FLD! SWAP LIFT ;
: LIFTS ( Z js -- Z ) NIL? IF DROP ELSE UNCONS -ROT LIFT-AT SWAP LIFTS THEN ;
: CODES ( Z ps -- Z ) NIL? IF DROP ELSE UNCONS -ROT TPRIM SWAP CODES THEN ;
: PLAN ( Z plan -- Z ) UNPAIR SWAP IF UNPAIR -ROT LIFTS SWAP CODES ELSE DROP THEN ;
: DPUSHN ( Z n -- Z ) DUP 0= IF DROP ELSE 1 - SWAP DV APUSH SWAP DPUSHN THEN ;
: ADROPN ( Z n -- Z ) DUP 0= IF DROP ELSE 1 - SWAP APOP DROP SWAP ADROPN THEN ;
: APOPN ( Z n -- Z l ) DUP 0= IF DROP NIL ELSE 1 - SWAP APOP -ROT SWAP APOPN ROT SWAP CONS THEN ;

\ ---- Shuffles of the abstract stack (top first) ----
: L-DUP ( l -- l ) UNCONS OVER SWAP CONS CONS ;
: L-DROP ( l -- l ) UNCONS NIP ;
: L-SWAP ( l -- l ) UNCONS UNCONS ROT SWAP CONS CONS ;
: L-OVER ( l -- l ) UNCONS UNCONS OVER SWAP CONS ROT SWAP CONS CONS ;
: L-ROT ( l -- l ) UNCONS UNCONS UNCONS SWAP -ROT CONS ROT SWAP CONS CONS ;
: L-SHUF ( l p -- l )
  DUP 6 = IF DROP L-DUP ELSE DUP 7 = IF DROP L-DROP ELSE DUP 8 = IF DROP L-SWAP
  ELSE 9 = IF L-OVER ELSE L-ROT THEN THEN THEN THEN ;
: I-SHUF ( Z x -- Z ) UNPAIR -ROT SWAP UNPAIR SWAP ROT L-SHUF SWAP PAIR SWAP CODES ;

\ ---- Primitives ----
: ARITH ( a b p -- r )
  DUP 11 = IF DROP + ELSE DUP 12 = IF DROP - ELSE DUP 13 = IF DROP *
  ELSE 14 = IF = ELSE < THEN THEN THEN THEN ;
: NUM ( sv -- n ) UNPAIR NIP ;
: NUM? ( Z sv -- Z n ) UNPAIR SWAP IF DROP 2 ERR 0 THEN ;
: S-BIN ( Z p -- Z )
  SWAP APOP NUM? SWAP APOP NUM? ROT PAIR ROT SWAP UNPAIR ROT
  DUP 16 = IF DROP /MOD SWAP ROT SWAP SNUM APUSH SWAP SNUM APUSH
  ELSE ARITH SNUM APUSH THEN ;
: S-PAIR ( Z -- Z ) APOP SWAP APOP ROT PAIR 1 SWAP PAIR APUSH ;
: S-UNPAIR ( Z -- Z )
  APOP UNPAIR SWAP IF UNPAIR SWAP ROT SWAP APUSH SWAP APUSH
  ELSE DROP 3 ERR 0 SNUM APUSH 0 SNUM APUSH THEN ;
: S-OP ( Z p -- Z ) DUP 17 = IF DROP S-PAIR ELSE DUP 18 = IF DROP S-UNPAIR ELSE S-BIN THEN THEN ;
: NINS ( p -- n ) 18 = IF 1 ELSE 2 THEN ;
: NOUTS ( p -- n ) DUP 16 = SWAP 18 = OR IF 2 ELSE 1 THEN ;
: D-OP ( Z p plan -- Z )
  ROT SWAP PLAN SWAP DUP NINS ROT SWAP ADROPN SWAP DUP ROT SWAP TPRIM SWAP NOUTS DPUSHN ;
: I-OP ( Z x -- Z ) UNPAIR UNPAIR SWAP IF D-OP ELSE DROP S-OP THEN ;
: I-EMITN ( Z x -- Z )
  UNPAIR -ROT UNPAIR -ROT PLAN ROT UNPAIR -ROT ADROPN ROT CODES SWAP DPUSHN ;
\ GET copies entry j of l; PICK1 copies it only if js, the picks still to come, names it again, and
\ else takes it. (js is static. The frame may hold the whole interpreted program.)
: GET ( l j -- l v )
  DUP 0= IF DROP UNCONS SWAP DUP ROT CONS SWAP ELSE 1 - SWAP UNCONS ROT GET -ROT CONS SWAP THEN ;
: HAS ( js j -- f )
  SWAP NIL? IF DROP DROP 0 ELSE UNCONS -ROT OVER = IF DROP DROP 1 ELSE HAS THEN THEN ;
: PICK1 ( l j js -- l v ) OVER HAS IF GET ELSE TAKE THEN ;
\ Push the entries js of l, in order.
: PICKS ( Z l js -- Z )
  NIL? IF DROP DROP
  ELSE UNCONS DUP -ROT PAIR ROT SWAP UNPAIR PICK1
    PAIR ROT SWAP UNPAIR SWAP -ROT APUSH ROT ROT SWAP PICKS THEN ;
\ ( ( k . js ) . codes ): the top k entries become those js places from the top, deepest first.
: I-PERM ( Z x -- Z ) UNPAIR -ROT UNPAIR -ROT APOPN ROT PICKS SWAP CODES ;

\ ---- Input and output ----
: I-SKEY ( Z -- Z ) 4 Z@ IF 4 ERR THEN KEY SNUM APUSH ;
: I-KEY ( Z -- Z ) 19 TPRIM DV APUSH ;
: I-EMIT ( Z bt -- Z ) IF APOP DROP ELSE APOP LIFT THEN 20 TPRIM ;

\ ---- Static values compared ----
: SV= ( a b -- f )
  UNPAIR ROT UNPAIR ROT PAIR ROT ROT OVER = IF
    IF UNPAIR UNPAIR ROT UNPAIR ROT SV= -ROT SV= *
    ELSE UNPAIR = THEN
  ELSE DROP DROP 0 THEN ;
: SVS= ( a b -- f )
  NIL? IF DROP NIL? NIP
  ELSE SWAP NIL? IF DROP DROP 0 ELSE UNCONS ROT UNCONS ROT SVS= -ROT SV= * THEN THEN ;
: KEY= ( a b -- f ) UNPAIR ROT UNPAIR ROT PAIR -ROT = IF UNPAIR SVS= ELSE DROP 0 THEN ;

\ ---- The memo table (tl.fs says how it works) ----
\ The static values of the entries l (bottom first), whose binding times are sig.
: SVALS ( l sig -- l )
  NIL? IF DROP DROP NIL
  ELSE UNCONS SWAP IF SWAP UNCONS NIP SWAP SVALS ELSE SWAP UNCONS ROT SVALS CONS THEN THEN ;
: SVH ( h sv -- h ) UNPAIR SWAP IF UNPAIR -ROT SVH SWAP SVH 31 * 7 + ELSE SWAP 31 * + 1 + THEN ;
: SVSH ( h l -- h ) NIL? IF DROP ELSE UNCONS -ROT SVH SWAP SVSH THEN ;
: SAMEH ( hk e -- hk e f )
  SWAP UNPAIR SWAP DUP ROT PAIR ROT UNPAIR SWAP DUP ROT PAIR
  ROT SWAP PAIR -ROT = SWAP UNPAIR ROT ;
: SAMEK ( hk e -- hk e f ) OVER OVER UNPAIR NIP UNPAIR DROP SWAP UNPAIR NIP KEY= ;
: MLOOK ( hk l -- hk l rid f )
  NIL? IF 0 0
  ELSE UNCONS -ROT SAMEH IF SAMEK ELSE 0 THEN
    IF UNPAIR UNPAIR DUP -ROT PAIR ROT SWAP PAIR PAIR ROT SWAP UNPAIR ROT CONS SWAP 1
    ELSE -ROT SWAP MLOOK PAIR PAIR ROT SWAP UNPAIR -ROT CONS SWAP UNPAIR THEN
  THEN ;
: MEMO+ ( Z e -- Z ) SWAP 5 Z> ROT SWAP CONS 5 FLD! ;
: PEND+ ( Z x -- Z ) SWAP 6 Z> ROT SWAP CONS 6 FLD! ;
: MNEW ( Z hk -- Z rid )
  SWAP 2 Z@ SWAP OVER 1 + 2 FLD! -ROT DUP -ROT SWAP UNPAIR ROT PAIR DUP -ROT PAIR
  SWAP PAIR ROT SWAP UNPAIR -ROT MEMO+ SWAP PEND+ SWAP ;
: MFIND ( Z key -- Z rid )
  DUP UNPAIR SVSH SWAP PAIR SWAP 5 Z> ROT SWAP MLOOK
  IF -ROT NIP ROT SWAP 5 FLD! SWAP ELSE DROP ROT SWAP 5 FLD! SWAP MNEW THEN ;

\ ---- The walk: P, the annotated program ( variants . memos ), goes down with the items ----
DEFER SPEC ( Z P items -- Z )
: VAR ( P vid -- v ) SWAP UNPAIR DROP SWAP NTH ;
: M-CALL ( Z P vid -- Z )
  DUP ROT SWAP VAR PAIR DUP UNPAIR NIP 0 FLD SWAP -ROT APOPN REV
  ROT DUP UNPAIR NIP 1 FLD ROT SWAP SVALS OVER UNPAIR DROP SWAP PAIR ROT SWAP MFIND
  2 SWAP PAIR TOK SWAP UNPAIR NIP 2 FLD DPUSHN ;
\ An unfolded callee sees only its inputs: the rest, R, waits on the stack.
: SPLITN ( l n -- rest front ) DUP 0= IF DROP NIL ELSE 1 - SWAP UNCONS ROT SPLITN ROT SWAP CONS THEN ;
: HIDE ( Z n -- R Z ) SWAP UNPAIR SWAP ROT SPLITN ROT PAIR ;
\ The n entries of l, then R.
: ONTO ( l R n -- l )
  DUP 0= IF DROP NIP
  ELSE 1 - -ROT SWAP UNCONS ROT PAIR ROT SWAP UNPAIR ROT ONTO CONS THEN ;
: UNHIDE ( R Z n -- Z ) -ROT UNPAIR -ROT SWAP PAIR ROT SWAP UNPAIR ROT ONTO SWAP PAIR ;
\ A memo point: one word of a generated compiler for each variant of the subject.
: BODY ( Z P vid -- Z ) OVER SWAP VAR 4 FLD SPEC ;
: UNFOLD ( Z P vid -- Z )
  OVER OVER VAR PAIR PAIR DUP UNPAIR NIP UNPAIR NIP 0 FLD SWAP -ROT HIDE
  ROT DUP -ROT UNPAIR UNPAIR DROP BODY SWAP UNPAIR NIP UNPAIR NIP 2 FLD UNHIDE ;
: I-CALL ( Z P x -- Z ) UNPAIR IF M-CALL ELSE UNFOLD THEN ;
\ IF, br = ( ( then . else ) . ( tplan . eplan ) ).
: RUNARM ( Z P items plan -- Z ) -ROT PAIR ROT SWAP UNPAIR SPEC SWAP PLAN ;
: T-ARM ( Z P br -- Z ) UNPAIR UNPAIR DROP SWAP UNPAIR DROP SWAP RUNARM ;
: E-ARM ( Z P br -- Z ) UNPAIR UNPAIR NIP SWAP UNPAIR NIP SWAP RUNARM ;
: S-IF ( Z P br -- Z ) ROT APOP NUM IF -ROT T-ARM ELSE -ROT E-ARM THEN ;
\ A dynamic flag: both arms from the same values, their code in place between IF, ELSE and
\ THEN. They must end with the same static values.
: D-IF ( Z P br -- Z )
  PAIR SWAP APOP DROP 4 Z@ 1 + 4 FLD! 3 0 PAIR TOK 0 Z@
  -ROT OVER UNPAIR T-ARM 4 0 PAIR TOK
  ROT SWAP 0 Z> -ROT SWAP 0 FLD!
  ROT UNPAIR E-ARM 5 0 PAIR TOK
  0 Z@ ROT SVS= IF ELSE 5 ERR THEN 4 Z@ 1 - 4 FLD! ;
: I-IF ( Z P x -- Z ) UNPAIR SWAP IF D-IF ELSE S-IF THEN ;
: ITEM ( Z P item -- Z )
  UNPAIR SWAP
  DUP 6 = IF DROP I-CALL
  ELSE DUP 7 = IF DROP I-IF
  ELSE ROT DROP
  DUP 0 = IF DROP SNUM APUSH
  ELSE DUP 1 = IF DROP I-SHUF
  ELSE DUP 2 = IF DROP I-OP
  ELSE DUP 3 = IF DROP DROP I-SKEY
  ELSE DUP 4 = IF DROP DROP I-KEY
  ELSE DUP 5 = IF DROP I-EMIT
  ELSE 8 = IF I-EMITN
  ELSE I-PERM THEN THEN THEN THEN THEN THEN THEN THEN THEN ;
: SPEC ( Z P items -- Z )
  NIL? IF DROP DROP
  ELSE UNCONS -ROT OVER -ROT PAIR -ROT SWAP PAIR -ROT UNPAIR ITEM SWAP UNPAIR SPEC THEN ;

\ ---- Residual words ----
\ hdr = ( rid . ( nin . nout ) ); the code is Z's.
: DEF+ ( hdr Z -- Z )
  1 Z> ROT UNPAIR ROT SWAP UNPAIR ROT PAIR PAIR PAIR SWAP 7 Z> ROT SWAP CONS 7 FLD! ;
\ The frame of a residual word: its inputs, from its signature and static values, bottom first.
: FRAME ( sig svals -- l )
  SWAP NIL? IF DROP DROP NIL
  ELSE UNCONS ROT ROT IF FRAME DV SWAP CONS ELSE UNCONS ROT SWAP FRAME CONS THEN THEN ;
: WID ( svals i -- n ) DUP 0= IF NIP ELSE 1 - NTH NUM THEN ;
: IO ( svals v -- io )
  OVER OVER 8 FLD WID OVER 6 FLD + -ROT DUP 9 FLD ROT SWAP WID SWAP 7 FLD + PAIR ;
\ W = ( Z . ( svals . rid ) ): specialize variant v for its static inputs svals, as word rid.
: SPEC-V ( W P v -- Z )
  PAIR SWAP UNPAIR ROT SWAP OVER UNPAIR NIP SWAP UNPAIR -ROT DUP ROT IO
  ROT SWAP PAIR SWAP ROT DUP UNPAIR NIP 1 FLD ROT FRAME REV
  -ROT -ROT PAIR ROT SWAP UNPAIR -ROT 0 FLD! NIL 1 FLD! 1 4 FLD!
  ROT DUP -ROT UNPAIR 4 FLD SPEC SWAP UNPAIR NIP 5 FLD PLAN DEF+ ;
\ The Trick: vid is dynamic, but it is one of the memo variants ms, a static list; pm = ( P . ms ).
: TRICK ( W vid pm -- Z )
  UNPAIR NIL? IF DROP DROP DROP UNPAIR DROP 6 ERR
  ELSE UNCONS PAIR PAIR OVER OVER UNPAIR NIP UNPAIR DROP UNPAIR DROP =
    IF NIP UNPAIR UNPAIR DROP UNPAIR NIP SPEC-V ELSE UNPAIR UNPAIR NIP PAIR TRICK THEN
  THEN ;
: DRIVE ( Z P -- Z )
  DUP ROT 6 Z> NIL? IF DROP NIP NIP
  ELSE UNCONS ROT SWAP 6 FLD! SWAP UNPAIR SWAP UNPAIR ROT PAIR ROT SWAP PAIR SWAP ROT
    DUP UNPAIR NIP PAIR TRICK SWAP DRIVE
  THEN ;
: ROOT ( Z P -- Z )
  DUP 0 VAR PAIR DUP ROT SWAP UNPAIR 4 FLD SPEC SWAP UNPAIR NIP 5 FLD PLAN 0 0 0 PAIR PAIR SWAP DEF+ ;

\ ---- Printing ----
: .PRIM ( p -- )
  DUP 6 = IF DROP 68 EMIT 85 EMIT 80 EMIT
  ELSE DUP 7 = IF DROP 68 EMIT 82 EMIT 79 EMIT 80 EMIT
  ELSE DUP 8 = IF DROP 83 EMIT 87 EMIT 65 EMIT 80 EMIT
  ELSE DUP 9 = IF DROP 79 EMIT 86 EMIT 69 EMIT 82 EMIT
  ELSE DUP 10 = IF DROP 82 EMIT 79 EMIT 84 EMIT
  ELSE DUP 11 = IF DROP 43 EMIT
  ELSE DUP 12 = IF DROP 45 EMIT
  ELSE DUP 13 = IF DROP 42 EMIT
  ELSE DUP 14 = IF DROP 61 EMIT
  ELSE DUP 15 = IF DROP 60 EMIT
  ELSE DUP 16 = IF DROP 47 EMIT 77 EMIT 79 EMIT 68 EMIT
  ELSE DUP 17 = IF DROP 80 EMIT 65 EMIT 73 EMIT 82 EMIT
  ELSE DUP 18 = IF DROP 85 EMIT 78 EMIT 80 EMIT 65 EMIT 73 EMIT 82 EMIT
  ELSE 19 = IF 75 EMIT 69 EMIT 89 EMIT ELSE 69 EMIT 77 EMIT 73 EMIT 84 EMIT THEN
  THEN THEN THEN THEN THEN THEN THEN THEN THEN THEN THEN THEN THEN ;
: .NAME ( rid -- ) DUP 0= IF DROP 77 EMIT 65 EMIT 73 EMIT 78 EMIT ELSE 88 EMIT . THEN ;
: .XS ( n -- ) DUP 0= IF DROP ELSE 120 EMIT SP 1 - .XS THEN ;
: .EFF ( nin nout -- ) 40 EMIT SP SWAP .XS 45 EMIT 45 EMIT SP .XS 41 EMIT ;
: .TOK ( tok -- )
  UNPAIR SWAP DUP 0 = IF DROP .
  ELSE DUP 1 = IF DROP .PRIM
  ELSE DUP 2 = IF DROP .NAME
  ELSE DUP 3 = IF DROP DROP 73 EMIT 70 EMIT
  ELSE 4 = IF DROP 69 EMIT 76 EMIT 83 EMIT 69 EMIT
  ELSE DROP 84 EMIT 72 EMIT 69 EMIT 78 EMIT THEN THEN THEN THEN THEN ;
: .CODE ( l -- ) NIL? IF DROP ELSE UNCONS SWAP .TOK SP .CODE THEN ;
: .HDR ( def -- ) UNPAIR SWAP .NAME SP UNPAIR UNPAIR DROP .EFF ;
: .DEFERS ( l -- )
  NIL? IF DROP ELSE UNCONS SWAP 68 EMIT 69 EMIT 70 EMIT 69 EMIT 82 EMIT SP .HDR NL .DEFERS THEN ;
: .DEFS ( l -- )
  NIL? IF DROP
  ELSE UNCONS SWAP 58 EMIT SP DUP .HDR SP UNPAIR NIP UNPAIR NIP UNPAIR NIP REV .CODE
    59 EMIT NL .DEFS THEN ;
: PRINT ( Z -- )
  3 Z@ IF 47 EMIT 47 EMIT SP 101 EMIT 114 EMIT 114 EMIT 111 EMIT 114 EMIT SP 3 Z@ . NL DROP
  ELSE 7 FLD DUP .DEFERS .DEFS THEN ;

: MAIN ( -- ) NIL SKEY RD UNCONS DROP DUP MKZ SWAP ROOT SWAP DRIVE PRINT ;
