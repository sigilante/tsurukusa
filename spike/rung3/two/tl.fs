\ tl.fs: the offline inner in L0 (rung 3, steps 6 to 8; OFFLINE.md). tlmix.py's algorithm, in the
\ part of L0 an online outer can fold: it follows bta.py's annotations, and decides nothing
\ from the values it computes except at the subject's static IFs and in the memo table's
\ lookup (and the driver's Trick, which only finds which static variant a pending word is).
\ An unfolded callee sees only its inputs (HIDE, UNHIDE), so an outer mix's keys hold one
\ frame at a time; the abstract stack is two lists, tags and values, so an outer division can
\ keep the tags static and the values dynamic (both for self-application; OFFLINE.md).
\
\ It differs from tlmix.py in one refusal: SKEY under a dynamic IF is always error 4 here, where
\ tlmix.py lets both arms read the same input.
\
\ Input: bta.py's encoding of the annotated subject (bta.py PROGRAM SPEC --enc: numbers, N C
\ P, then ;; the item codes are in encode()'s docstring), then the subject's own
\ input: SKEY reads it statically, KEY is residual.
\ Output: the residual program, its words named X1, X2, ... and the entry MAIN; a line
\ "// error n" alone, and no residual, if the specialization was refused (n below).
\
\ Values. A static value is tagged: ( 0 . n ) a number, ( 1 . ( a . b ) ) a pair. An entry
\ of the abstract stack is ( 0 . sv ) static or ( 1 . 0 ) dynamic; the residual stack holds
\ exactly the dynamic entries, in order. A residual token is ( 0 . n ) a literal,
\ ( 1 . p ) a primitive, ( 2 . rid ) a call, ( 3 . 0 ) IF, ( 4 . 0 ) ELSE, ( 5 . 0 ) THEN.
\ Primitive codes: 6 DUP 7 DROP 8 SWAP 9 OVER 10 ROT 11 + 12 - 13 * 14 = 15 < 16 /MOD
\ 17 PAIR 18 UNPAIR 19 KEY 20 EMIT.
\
\ The state Z is a record ( f0 . ( f1 . ... ( f9 . 0 ) ) ):
\   0 the abstract stack's tags (a list, top first; 0 S, 1 D); its values are field 9
\   1 the residual code (a list, last token first)
\   2 the memo table (a list of ( hash . ( ( vid . svals ) . rid ) ))
\   3 the pending entries (a list of ( ( vid . svals ) . rid ))
\   4 the next rid
\   5 the error (the last, if several): 0 none, 1 unused, 2 a static pair used as a number, 3 UNPAIR of a static
\     number, 4 SKEY under a dynamic IF or in a residual word, 5 the arms of a dynamic IF
\     disagree on a static value, 6 a pending word not among the memo variants
\   6 nonzero where static input may not be read: the depth of dynamic IFs, plus 1 inside a
\     residual word (used only for error 4)
\   7 the annotated program ( variants . memos )
\   8 the residual words (a list of ( rid . ( nin . ( nout . code ) ) ))
\   9 the abstract stack's values (top first: a static value, or 0 for a dynamic entry)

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
: APPEND ( a b -- l ) SWAP REV REVONTO ;
: NTH ( l j -- e ) DUP 0= IF DROP UNCONS DROP ELSE 1 - SWAP UNCONS NIP SWAP NTH THEN ;
: NTH! ( l e j -- l )
  DUP 0= IF DROP SWAP UNCONS NIP CONS
  ELSE PAIR SWAP UNCONS ROT UNPAIR 1 - NTH! CONS THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: SP ( -- ) 32 EMIT ;
: NL ( -- ) 10 EMIT ;

\ ---- Records ----
: FLD ( r i -- v ) DUP 0= IF DROP UNPAIR DROP ELSE 1 - SWAP UNPAIR NIP SWAP FLD THEN ;
: FLD! ( r v i -- r )
  DUP 0= IF DROP SWAP UNPAIR NIP PAIR
  ELSE PAIR SWAP UNPAIR ROT UNPAIR 1 - FLD! PAIR THEN ;
: Z@ ( Z i -- Z v ) OVER SWAP FLD ;
\ Take field i out, leaving 0: for a field the caller then replaces with FLD!. Z@ would copy it, and where
\ the field is dynamic to an outer mix the generated compiler would make that copy too.
: Z> ( Z i -- Z v )
  DUP 0= IF DROP UNPAIR 0 SWAP PAIR SWAP ELSE 1 - SWAP UNPAIR ROT Z> -ROT PAIR SWAP THEN ;
: MKZ ( prog -- Z )
  NIL NIL 0 PAIR PAIR PAIR 0 SWAP PAIR 0 SWAP PAIR 1 SWAP PAIR
  NIL SWAP PAIR NIL SWAP PAIR NIL SWAP PAIR NIL SWAP PAIR ;

\ ---- Reading the annotations: numbers, N, C, P, up to ; ----
: RNUM ( n -- n c ) KEY DUP 48 < OVER 57 SWAP < OR IF ELSE 48 - SWAP 10 * + RNUM THEN ;
: RD ( stk c -- stk )
  DUP 59 = OVER 4294967295 = + IF DROP
  ELSE DUP 48 < OVER 57 SWAP < OR
    IF DUP 78 = IF DROP NIL SWAP CONS
      ELSE DUP 67 = IF DROP UNCONS UNCONS -ROT SWAP CONS SWAP CONS
      ELSE 80 = IF UNCONS UNCONS -ROT SWAP PAIR SWAP CONS THEN THEN THEN
      KEY RD
    ELSE 48 - RNUM -ROT SWAP CONS SWAP RD THEN
  THEN ;

\ ---- The abstract stack and the residual code ----
: DENT ( -- e ) 1 0 PAIR ;
: SENT ( sv -- e ) 0 SWAP PAIR ;
: SNUM ( n -- e ) 0 SWAP PAIR SENT ;
\ The abstract stack is kept as two lists of the same length, so that an outer mix can hold
\ the binding times static and the values dynamic (a division by field): field 0 the tags
\ (0 S, 1 D), field 9 the values (a static value, or 0 for a dynamic entry).
: ZIPE ( tags vals -- st )
  SWAP NIL? IF DROP DROP NIL
  ELSE UNCONS ROT UNCONS ROT SWAP ZIPE -ROT PAIR SWAP CONS THEN ;
: UNZIPE ( st -- tags vals )
  NIL? IF DROP NIL NIL ELSE UNCONS UNZIPE ROT UNPAIR ROT CONS -ROT SWAP CONS SWAP THEN ;
: ST> ( Z -- Z st ) 0 Z> SWAP 9 Z> ROT SWAP ZIPE ;
: ST! ( Z st -- Z ) UNZIPE ROT SWAP 9 FLD! SWAP 0 FLD! ;
: APUSH ( Z e -- Z ) UNPAIR ROT 9 Z> ROT SWAP CONS 9 FLD! 0 Z> ROT SWAP CONS 0 FLD! ;
: APOP ( Z -- Z e ) 0 Z> UNCONS ROT SWAP 0 FLD! 9 Z> UNCONS ROT SWAP 9 FLD! -ROT PAIR ;
: TOK ( Z tok -- Z ) SWAP 1 Z> ROT SWAP CONS 1 FLD! ;
: TPRIM ( Z p -- Z ) 1 SWAP PAIR TOK ;
: TLIT ( Z n -- Z ) 0 SWAP PAIR TOK ;
: ERR ( Z e -- Z ) 5 FLD! ;
\ Lift a static value: its literal, or its parts and PAIR.
: LIFT ( Z sv -- Z ) UNPAIR SWAP IF UNPAIR -ROT LIFT SWAP LIFT 17 TPRIM ELSE TLIT THEN ;
\ Lift the entry j places below the top (it must be static) and mark it dynamic.
: LIFT-AT ( Z j -- Z )
  SWAP ST> ROT PAIR SWAP OVER UNPAIR NTH UNPAIR NIP LIFT SWAP UNPAIR DENT SWAP NTH! ST! ;
: LIFTS ( Z js -- Z ) NIL? IF DROP ELSE UNCONS -ROT LIFT-AT SWAP LIFTS THEN ;
: CODES ( Z ps -- Z ) NIL? IF DROP ELSE UNCONS -ROT TPRIM SWAP CODES THEN ;
\ A plan, from bta.py: ( 0 . 0 ), or ( 1 . ( js . codes ) ).
: PLAN ( Z plan -- Z ) UNPAIR SWAP IF UNPAIR -ROT LIFTS SWAP CODES ELSE DROP THEN ;
: DPUSHN ( Z n -- Z ) DUP 0= IF DROP ELSE 1 - SWAP DENT APUSH SWAP DPUSHN THEN ;
\ The top n entries, top first.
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
\ ( p . codes ): the shuffle on the abstract stack, its residual shuffle emitted.
: I-SHUF ( Z x -- Z )
  UNPAIR SWAP ROT OVER SWAP 0 Z> ROT L-SHUF 0 FLD! 9 Z> ROT L-SHUF 9 FLD! SWAP CODES ;

\ ---- Primitives ----
: ARITH ( a b p -- r )
  DUP 11 = IF DROP + ELSE DUP 12 = IF DROP - ELSE DUP 13 = IF DROP *
  ELSE 14 = IF = ELSE < THEN THEN THEN THEN ;
: SV ( e -- sv ) UNPAIR NIP ;
: NUM ( sv -- n ) UNPAIR NIP ;
: NUM? ( Z sv -- Z n ) UNPAIR SWAP IF DROP 2 ERR 0 THEN ;
: S-BIN ( Z p -- Z )
  SWAP APOP SV NUM? SWAP APOP SV NUM? ROT PAIR ROT SWAP UNPAIR ROT
  DUP 16 = IF DROP /MOD SWAP ROT SWAP SNUM APUSH SWAP SNUM APUSH
  ELSE ARITH SNUM APUSH THEN ;
: S-PAIR ( Z -- Z ) APOP SV SWAP APOP SV ROT PAIR 1 SWAP PAIR SENT APUSH ;
: S-UNPAIR ( Z -- Z )
  APOP SV UNPAIR SWAP IF UNPAIR SWAP SENT ROT SWAP APUSH SWAP SENT APUSH
  ELSE DROP 3 ERR 0 SNUM APUSH 0 SNUM APUSH THEN ;
: S-OP ( Z p -- Z ) DUP 17 = IF DROP S-PAIR ELSE DUP 18 = IF DROP S-UNPAIR ELSE S-BIN THEN THEN ;
: NINS ( p -- n ) 18 = IF 1 ELSE 2 THEN ;
: NOUTS ( p -- n ) DUP 16 = SWAP 18 = OR IF 2 ELSE 1 THEN ;
\ A dynamic primitive: the plan makes its operands dynamic and on top; then the primitive.
: D-OP ( Z p plan -- Z )
  ROT SWAP PLAN SWAP DUP NINS ROT SWAP APOPN DROP SWAP DUP ROT SWAP TPRIM SWAP NOUTS DPUSHN ;
\ ( p . ( res . plan ) ).
: I-OP ( Z x -- Z ) UNPAIR UNPAIR SWAP IF D-OP ELSE DROP S-OP THEN ;

\ ( ( plan . codes ) . ( k . nout ) ): the plan, k entries off, the codes, nout dynamic ones on.
: I-EMITN ( Z x -- Z )
  UNPAIR -ROT UNPAIR -ROT PLAN ROT UNPAIR -ROT APOPN DROP ROT CODES SWAP DPUSHN ;
\ ( ( k . js ) . codes ): the top k entries become those js places from the top, deepest first.
: PICKS ( Z l js -- Z )
  NIL? IF DROP DROP
  ELSE UNCONS ROT SWAP PAIR SWAP OVER UNPAIR DROP SWAP NTH ROT SWAP APUSH SWAP UNPAIR PICKS THEN ;
: I-PERM ( Z x -- Z ) UNPAIR -ROT UNPAIR -ROT APOPN ROT PICKS SWAP CODES ;

\ ---- Input and output ----
: I-SKEY ( Z -- Z ) 6 Z@ IF 4 ERR THEN KEY SNUM APUSH ;
: I-KEY ( Z -- Z ) 19 TPRIM DENT APUSH ;
: I-EMIT ( Z bt -- Z ) DROP APOP UNPAIR SWAP IF DROP ELSE LIFT THEN 20 TPRIM ;

\ ---- Static values compared ----
: SV= ( a b -- f )
  UNPAIR ROT UNPAIR ROT PAIR ROT ROT OVER = IF
    IF UNPAIR UNPAIR ROT UNPAIR ROT SV= -ROT SV= *
    ELSE UNPAIR = THEN
  ELSE DROP DROP 0 THEN ;
: SVS= ( a b -- f )
  NIL? IF DROP NIL? NIP
  ELSE SWAP NIL? IF DROP DROP 0 ELSE UNCONS ROT UNCONS ROT SVS= -ROT SV= * THEN THEN ;
: ENT= ( a b -- f )
  UNPAIR ROT UNPAIR ROT PAIR ROT ROT OVER = IF
    IF DROP 1 ELSE UNPAIR SV= THEN
  ELSE DROP DROP 0 THEN ;
: ENTS= ( a b -- f )
  NIL? IF DROP NIL? NIP
  ELSE SWAP NIL? IF DROP DROP 0 ELSE UNCONS ROT UNCONS ROT ENTS= -ROT ENT= * THEN THEN ;
: KEY= ( a b -- f ) UNPAIR ROT UNPAIR ROT PAIR -ROT = IF UNPAIR SVS= ELSE DROP 0 THEN ;

\ ---- The memo table ----
\ The static values among a list of entries.
: SVALS ( l -- l ) NIL? IF ELSE UNCONS SVALS SWAP UNPAIR SWAP IF DROP ELSE SWAP CONS THEN THEN ;
\ A hash of a static value, or of a list of them, carried on from h (mod 2^32).
: SVH ( h sv -- h ) UNPAIR SWAP IF UNPAIR -ROT SVH SWAP SVH 31 * 7 + ELSE SWAP 31 * + 1 + THEN ;
: SVSH ( h l -- h ) NIL? IF DROP ELSE UNCONS -ROT SVH SWAP SVSH THEN ;
\ The table's entries are e = ( hash . ( key . rid ) ); hk is ( hash . key ). Every key holds
\ what its word's static inputs hold (for an interpreter, the whole program), so a lookup
\ does not copy the table, copies the key only to hash it and to compare it, and compares it only
\ where the hashes agree. KEY= decides. MLOOK gives the table back as it was.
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
: MEMO+ ( Z e -- Z ) SWAP 2 Z> ROT SWAP CONS 2 FLD! ;
: PEND+ ( Z x -- Z ) SWAP 3 Z> ROT SWAP CONS 3 FLD! ;
\ A new residual word for hk: a fresh rid, entered in the memo table and the pending list.
: MNEW ( Z hk -- Z rid )
  SWAP 4 Z@ SWAP OVER 1 + 4 FLD! -ROT DUP -ROT SWAP UNPAIR ROT PAIR DUP -ROT PAIR
  SWAP PAIR ROT SWAP UNPAIR -ROT MEMO+ SWAP PEND+ SWAP ;
: MFIND ( Z key -- Z rid )
  DUP UNPAIR SVSH SWAP PAIR SWAP 2 Z> ROT SWAP MLOOK
  IF -ROT NIP ROT SWAP 2 FLD! SWAP ELSE DROP ROT SWAP 2 FLD! SWAP MNEW THEN ;

\ ---- The walk ----
DEFER SPEC ( Z items -- Z )
: VAR ( Z vid -- Z v ) SWAP 7 Z@ UNPAIR DROP ROT NTH ;
\ A memo call: the residual word for ( vid . the static inputs ), and nout dynamic results.
: M-CALL ( Z vid -- Z )
  DUP ROT SWAP VAR 0 FLD APOPN REV SVALS ROT DUP ROT PAIR ROT SWAP MFIND
  2 SWAP PAIR TOK SWAP VAR 2 FLD DPUSHN ;
\ ( vid . memo ).
: SPLITN ( l n -- rest front ) DUP 0= IF DROP NIL ELSE 1 - SWAP UNCONS ROT SPLITN ROT SWAP CONS THEN ;
\ Frame-local unfolding: an unfolded callee sees only its n inputs; the rest of the stack,
\ R = ( tags . values ), waits on the inner's own stack, not in Z, and goes back under the
\ callee's outputs. An outer mix's keys for SPEC then hold one frame, whatever the depth.
: HIDE ( Z n -- Z R )
  DUP ROT 0 Z> ROT SPLITN ROT SWAP 0 FLD! ROT SWAP 9 Z> ROT SPLITN ROT SWAP 9 FLD! -ROT PAIR ;
: UNHIDE ( Z R -- Z ) UNPAIR SWAP ROT 0 Z> ROT APPEND 0 FLD! 9 Z> ROT APPEND 9 FLD! ;
: UNFOLD ( Z vid -- Z ) VAR DUP 0 FLD ROT SWAP HIDE ROT 4 FLD ROT SWAP SPEC SWAP UNHIDE ;
: I-CALL ( Z x -- Z ) UNPAIR IF M-CALL ELSE UNFOLD THEN ;
\ IF, br = ( ( then . else ) . ( tplan . eplan ) ). A static flag picks an arm.
: S-IF ( Z br -- Z )
  SWAP APOP SV NUM ROT UNPAIR ROT
  IF UNPAIR DROP SWAP UNPAIR DROP ELSE UNPAIR NIP SWAP UNPAIR NIP THEN
  ROT SWAP SPEC SWAP PLAN ;
\ One arm of a dynamic IF, x = ( items . plan ), from the stack st, with empty code.
: ARM ( Z st x -- Z st code )
  -ROT ST! NIL 1 FLD! SWAP UNPAIR ROT ROT SPEC SWAP PLAN ST> SWAP 1 Z> ROT SWAP ;
: BR>X ( br -- x ) UNPAIR UNPAIR ROT UNPAIR ROT PAIR -ROT SWAP PAIR SWAP PAIR ;
\ A dynamic flag: both arms, which must end with the same static values; IF a ELSE b THEN.
: D-IF ( Z br -- Z )
  SWAP APOP DROP 6 Z@ 1 + 6 FLD! ST> SWAP 1 Z> ROT SWAP PAIR ROT BR>X PAIR SWAP
  OVER UNPAIR UNPAIR DROP SWAP UNPAIR DROP SWAP ARM PAIR ROT PAIR SWAP
  OVER UNPAIR NIP UNPAIR UNPAIR NIP SWAP UNPAIR DROP SWAP ARM PAIR
  ROT UNPAIR UNPAIR DROP UNPAIR NIP
  3 0 PAIR SWAP CONS SWAP UNPAIR ROT APPEND 4 0 PAIR SWAP CONS
  ROT UNPAIR ROT APPEND 5 0 PAIR SWAP CONS
  -ROT OVER ENTS= 0= IF ROT 5 ERR -ROT THEN
  ROT SWAP ST! SWAP 1 FLD! 6 Z@ 1 - 6 FLD! ;
\ ( flag . br ).
: I-IF ( Z x -- Z ) UNPAIR SWAP IF D-IF ELSE S-IF THEN ;
: ITEM ( Z item -- Z )
  UNPAIR SWAP
  DUP 0 = IF DROP SNUM APUSH
  ELSE DUP 1 = IF DROP I-SHUF
  ELSE DUP 2 = IF DROP I-OP
  ELSE DUP 3 = IF DROP DROP I-SKEY
  ELSE DUP 4 = IF DROP DROP I-KEY
  ELSE DUP 5 = IF DROP I-EMIT
  ELSE DUP 6 = IF DROP I-CALL
  ELSE DUP 7 = IF DROP I-IF
  ELSE 8 = IF I-EMITN
  ELSE I-PERM THEN THEN THEN THEN THEN THEN THEN THEN THEN ;
: SPEC ( Z items -- Z ) NIL? IF DROP ELSE UNCONS -ROT ITEM SWAP SPEC THEN ;

\ ---- Residual words ----
\ hdr = ( rid . ( nin . nout ) ); the code is Z's.
: DEF+ ( hdr Z -- Z )
  1 Z> ROT UNPAIR ROT SWAP UNPAIR ROT PAIR PAIR PAIR SWAP 8 Z> ROT SWAP CONS 8 FLD! ;
\ The frame of a residual word: its inputs, from its signature and static values, bottom first.
: FRAME ( sig svals -- l )
  SWAP NIL? IF DROP DROP NIL
  ELSE UNCONS ROT ROT IF FRAME DENT SWAP CONS
    ELSE UNCONS ROT SWAP FRAME SWAP SENT SWAP CONS THEN THEN ;
\ The residual word's inputs and outputs: its D slots, and the row's widths if it takes the row
\ (static inputs of the word, at 1 + their place among svals; 0 for none).
: WID ( svals i -- n ) DUP 0= IF NIP ELSE 1 - NTH NUM THEN ;
: IO ( svals v -- io )
  OVER OVER 8 FLD WID OVER 6 FLD + -ROT DUP 9 FLD ROT SWAP WID SWAP 7 FLD + PAIR ;
\ Specialize variant v (static) for its static inputs svals, as residual word rid.
: SPEC-V ( Z svals rid v -- Z )
  PAIR OVER OVER UNPAIR SWAP -ROT IO PAIR SWAP UNPAIR NIP PAIR
  SWAP ROT SWAP ROT DUP UNPAIR NIP 1 FLD ROT FRAME REV ROT SWAP ST!
  NIL 1 FLD! 1 6 FLD!
  OVER UNPAIR NIP 4 FLD SPEC OVER UNPAIR NIP 5 FLD PLAN
  SWAP UNPAIR DROP SWAP DEF+ ;
\ The Trick: a pending word's vid comes from the memo table, but it is one of the memo
\ variants ms, a static list of ( vid . variant ); find it, and specialize with it static.
: TRICK ( Z Q vid ms -- Z )
  NIL? IF DROP DROP DROP 6 ERR
  ELSE UNCONS -ROT OVER OVER UNPAIR DROP =
    IF NIP NIP UNPAIR NIP SWAP UNPAIR ROT SPEC-V ELSE DROP SWAP TRICK THEN
  THEN ;
: DRIVE ( Z -- Z )
  3 Z> NIL? IF DROP
  ELSE UNCONS ROT SWAP 3 FLD! SWAP UNPAIR SWAP UNPAIR ROT PAIR
    SWAP PAIR OVER 7 FLD UNPAIR NIP SWAP UNPAIR ROT TRICK DRIVE
  THEN ;
: ROOT ( Z -- Z ) 0 VAR DUP 4 FLD ROT SWAP SPEC SWAP 5 FLD PLAN 0 0 0 PAIR PAIR SWAP DEF+ ;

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
\ A refused specialization prints only "// error n", so that nothing downstream mistakes a
\ partial residual for a program.
: PRINT ( Z -- )
  5 Z@ IF 47 EMIT 47 EMIT SP 101 EMIT 114 EMIT 114 EMIT 111 EMIT 114 EMIT SP 5 Z@ . NL DROP
  ELSE 8 FLD DUP .DEFERS .DEFS THEN ;

: MAIN ( -- ) NIL KEY RD UNCONS DROP MKZ ROOT DRIVE PRINT ;
