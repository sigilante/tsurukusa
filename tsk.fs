\ tsk.fs: the L0 compiler, written in L0. It reads L0 on stdin and writes ivm: Hedera on
\ stdout, byte for byte as seed/tsk0.vi does for a program without errors (the same wire
\ numbers, net names and layout). Compiled once by the seed; after that it compiles itself.
\
\ State. A = ( fresh . dict ), the compiler's globals: the next wire number and the
\ dictionary. While a fragment (a net) is compiled, C = ( A . ( stack . ( io . ( o . ( name
\ . end ) ) ) ) ): the compile-time stack (a list of wire numbers, top first), the wire
\ carrying IO, the wire of the fragment's outputs, its name, and how it ends. A name is a
\ list of segments ( kind . n ), last segment first; it prints as :t::w3::t5. An end is
\ ( 0 . 0 ), deliver to the outputs, or ( 1 . name ), graft that continuation.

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
: NIL? ( l -- l f ) DUP SPLIT NIP 0= ;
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

\ String constants.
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
: .IND ( -- ) 32 EMIT 32 EMIT ;
: .W ( n -- ) 119 EMIT . ;
: .REST ( items -- ) UNCONS NIL? IF DROP .W ELSE ." ivm:x(" SWAP .W SP .REST ." )" THEN ;
: .BUNDLE ( io items -- ) NIL? IF DROP .W ELSE ." ivm:x(" SWAP .W SP .REST ." )" THEN ;
: .NAME ( name -- ) NIL? IF DROP ." :t" ELSE UNCONS .NAME UNPAIR SWAP ." ::" EMIT . THEN ;
: .YL ( a f -- ) SWAP .IND .W ."  = ivm:y(" DUP .W SP 1 + .W ." )" NL ;
: .XL ( p f -- ) SWAP .IND .W ."  = ivm:x(" DUP .W SP 1 + .W ." )" NL ;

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

\ ---- The globals A and the fragment record C ----

: A-FRESH@ ( A -- A f ) UNPAIR OVER -ROT PAIR SWAP ;
: A-BUMP ( A n -- A ) SWAP UNPAIR ROT ROT + SWAP PAIR ;
: A-WIRES ( A n -- A l ) SWAP A-FRESH@ ROT SWAP OVER RANGE -ROT A-BUMP SWAP ;
: ADD-DICT ( A e -- A ) SWAP UNPAIR ROT SWAP CONS PAIR ;

: FRESH@ ( C -- C f ) UNPAIR SWAP UNPAIR OVER -ROT PAIR ROT PAIR SWAP ;
: DICT@ ( C -- C d ) UNPAIR SWAP UNPAIR DUP -ROT PAIR ROT PAIR SWAP ;
: BUMP ( C n -- C ) SWAP UNPAIR ROT ROT UNPAIR -ROT + SWAP PAIR SWAP PAIR ;
: STACK@ ( C -- C s ) UNPAIR DUP UNPAIR DROP -ROT PAIR SWAP ;
: IO@ ( C -- C io ) UNPAIR DUP UNPAIR NIP UNPAIR DROP -ROT PAIR SWAP ;
: O@ ( C -- C o ) UNPAIR DUP UNPAIR NIP UNPAIR NIP UNPAIR DROP -ROT PAIR SWAP ;
: NAME@ ( C -- C n ) UNPAIR DUP UNPAIR NIP UNPAIR NIP UNPAIR NIP UNPAIR DROP -ROT PAIR SWAP ;
: END@ ( C -- C e ) UNPAIR DUP UNPAIR NIP UNPAIR NIP UNPAIR NIP UNPAIR NIP -ROT PAIR SWAP ;
: PUSH ( C w -- C ) SWAP UNPAIR ROT SWAP UNPAIR -ROT CONS SWAP PAIR PAIR ;
: POP ( C -- C w ) UNPAIR UNPAIR SWAP UNCONS ROT PAIR ROT SWAP PAIR SWAP ;
: IO! ( C io -- C ) SWAP UNPAIR ROT SWAP UNPAIR UNPAIR NIP ROT SWAP PAIR PAIR PAIR ;
: POPN ( C n -- C l ) DUP 0 = IF DROP NIL ELSE 1 - SWAP POP ROT ROT SWAP POPN ROT SWAP CONS THEN ;
: PUSHL ( C l -- C ) NIL? IF DROP ELSE UNCONS ROT SWAP PUSHL SWAP PUSH THEN ;
: .BUNDLE-C ( C -- C ) IO@ SWAP STACK@ ROT SWAP .BUNDLE ;

\ Dictionary entries: ( name . ( id . ( ins . outs ) ) ).
: ID-OF ( e -- id ) UNPAIR NIP UNPAIR DROP ;
: INS-OF ( e -- ins ) UNPAIR NIP UNPAIR NIP UNPAIR DROP ;
\ The latest entry named tok.
: FIND ( tok d -- e f )
  NIL? IF DROP DROP 0 0
  ELSE UNCONS ROT ROT DUP UNPAIR DROP ROT DUP ROT STR=
    IF DROP NIP 1 ELSE SWAP DROP SWAP FIND THEN
  THEN ;

: WNAME ( id -- name ) 119 SWAP PAIR NIL CONS ;
: RET-END ( -- e ) 0 0 PAIR ;
: GRAFT-END ( name -- e ) 1 SWAP PAIR ;

\ ---- Fragments ----

: .HEADER ( C -- C ) NAME@ .NAME ."  {" NL .IND ." ^ = ivm:x(" .BUNDLE-C SP O@ .W ." )" NL ;
\ Start a fragment: its IO and output wires are the next two.
: MKC ( A name stack end -- C )
  ROT SWAP PAIR ROT A-FRESH@ SWAP 2 A-BUMP -ROT DUP 1 + ROT PAIR PAIR ROT SWAP PAIR PAIR .HEADER ;
: .ENDING ( C -- C )
  END@ UNPAIR SWAP
  IF .IND ." ivm:graft[" .NAME ." ] = ivm:x(" .BUNDLE-C SP O@ .W ." )" NL
  ELSE DROP .IND O@ .W ."  = " .BUNDLE-C NL
  THEN ." }" NL NL ;
\ End a fragment at ; ELSE or THEN (codes 1, 2, 3).
: FINISH ( C code -- A code depth ) SWAP .ENDING STACK@ LEN SWAP UNPAIR DROP -ROT ;

\ ---- The primitives, C -> C ----

: C-DUP ( C -- C ) POP SWAP FRESH@ ROT OVER .YL DUP 1 + ROT SWAP PUSH SWAP PUSH 2 BUMP ;
: C-DROP ( C -- C ) POP .IND .W ."  = ivm:eraser" NL ;
: C-SWAP ( C -- C ) POP SWAP POP ROT ROT SWAP PUSH SWAP PUSH ;
: C-OVER ( C -- C ) POP SWAP POP SWAP FRESH@ ROT OVER .YL DUP ROT SWAP PUSH ROT PUSH SWAP 1 + PUSH 2 BUMP ;
: C-ROT ( C -- C ) POP SWAP POP SWAP POP ROT ROT SWAP PUSH ROT PUSH SWAP PUSH ;
: .BINX ( X -- )
  UNPAIR UNPAIR UNPAIR SWAP .IND .W ROT ."  = ivm:ext:merge[vi:n32:" .STR ." ](" SWAP .W SP .W ." )" NL ;
: C-BIN ( C op -- C )
  SWAP POP SWAP POP SWAP FRESH@ DUP ROT SWAP PUSH 1 BUMP -ROT PAIR ROT SWAP PAIR ROT SWAP PAIR .BINX ;
: .REML ( f -- ) .IND DUP .W ."  = ivm:ext:merge[vi:n32:rem](" DUP 2 + .W SP 4 + .W ." )" NL ;
: .DIVL ( f -- ) .IND DUP 1 + .W ."  = ivm:ext:merge[vi:n32:div](" DUP 3 + .W SP 5 + .W ." )" NL ;
: .DIVMOD ( b a f -- ) SWAP OVER .YL SWAP OVER 2 + .YL DUP .REML .DIVL ;
: C-DIVMOD ( C -- C )
  POP SWAP POP SWAP FRESH@ SWAP OVER 4 + PUSH OVER 5 + PUSH 6 BUMP -ROT PAIR ROT SWAP UNPAIR .DIVMOD ;
: .PAIRL ( b a f -- ) .IND .W ."  = ivm:x(" .W SP .W ." )" NL ;
: C-PAIR ( C -- C ) POP SWAP POP SWAP FRESH@ SWAP OVER PUSH 1 BUMP -ROT PAIR ROT SWAP UNPAIR .PAIRL ;
: C-UNPAIR ( C -- C ) POP SWAP FRESH@ SWAP OVER PUSH OVER 1 + PUSH 2 BUMP -ROT .XL ;
: .KEYL ( io f -- ) .IND SWAP .W ."  = ivm:ext:split[root:io:read_char](" DUP .W SP 1 + .W ." )" NL ;
: C-KEY ( C -- C ) FRESH@ SWAP IO@ ROT SWAP OVER .KEYL DUP 1 + ROT SWAP IO! SWAP PUSH 2 BUMP ;
: .EMITL ( c io f -- ) SWAP .IND .W ."  = ivm:ext:merge[root:io:print_char](" SWAP .W SP .W ." )" NL ;
\ Print a character: c is a wire.
: EMIT-CORE ( C c -- C ) SWAP FRESH@ SWAP IO@ -ROT OVER IO! 1 BUMP -ROT PAIR ROT SWAP UNPAIR .EMITL ;
: C-EMIT ( C -- C ) POP EMIT-CORE ;
: .CHARL ( ch io f -- ) SWAP .IND .W ."  = ivm:ext:merge[root:io:print_char](ivm:n32#" SWAP . SP .W ." )" NL ;
\ ." text": the characters up to the closing quote, read from the source.
: C-DOTQ ( C -- C )
  KEY DUP 34 = OVER 4294967295 = OR
  IF DROP
  ELSE SWAP FRESH@ SWAP IO@ -ROT OVER IO! 1 BUMP -ROT PAIR ROT SWAP UNPAIR .CHARL C-DOTQ
  THEN ;
: C-NUM ( C tok -- C ) SWAP FRESH@ ROT OVER .IND .W ."  = ivm:n32#" .STR NL PUSH 1 BUMP ;

\ A call: pop the inputs, take fresh wires for the outputs and the new IO, graft the word.
: OUTS-OF-Q ( Q -- Q outs ) DUP UNPAIR DROP UNPAIR NIP UNPAIR DROP ;
: .CALLQ ( Q f -- )
  SWAP UNPAIR SWAP UNPAIR UNPAIR .IND ." ivm:graft[:t::w" . ." ] = ivm:x(" -ROT .BUNDLE SP
  2DUP + -ROT RANGE .BUNDLE ." )" NL ;
: C-CALLE ( C e -- C )
  UNPAIR NIP UNPAIR UNPAIR ROT PAIR -ROT POPN ROT PAIR
  SWAP IO@ ROT SWAP PAIR
  SWAP FRESH@ ROT OUTS-OF-Q -ROT OVER .CALLQ
  PAIR SWAP OVER UNPAIR + IO! OVER UNPAIR SWAP RANGE PUSHL OVER UNPAIR DROP 1 + BUMP NIP ;
: C-WORD ( C tok -- C ) SWAP DICT@ ROT SWAP FIND IF C-CALLE ELSE DROP ." // error: unknown word" NL THEN ;
: C-OTHER ( C tok -- C ) NUMBER? IF C-NUM ELSE C-WORD THEN ;

\ A comment ( ... ) inside a definition.
: S-RP ( -- l ) 41 S1 ;
: SKIPC ( -- ) NEXT S-RP TOK= IF DROP ELSE NIL? IF DROP ELSE DROP SKIPC THEN THEN ;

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
\ 0 other (a number or a call), 1 ; or end of input, 2 ELSE, 3 THEN, 4 IF, 5 (, 6-21 primitives.
: CLASSIFY ( tok -- tok code )
  NIL? IF 1 ELSE
  S-SEMI TOK= IF 1 ELSE S-ELSE TOK= IF 2 ELSE S-THEN TOK= IF 3 ELSE S-IF TOK= IF 4 ELSE CL-B
  THEN THEN THEN THEN THEN ;

\ ---- Dispatch ----

: D-E ( C code -- C ) 21 = IF C-DOTQ THEN ;
: D-D ( C code -- C )
  DUP 17 = IF DROP C-PAIR ELSE DUP 18 = IF DROP C-UNPAIR ELSE DUP 19 = IF DROP C-KEY
  ELSE DUP 20 = IF DROP C-EMIT ELSE D-E THEN THEN THEN THEN ;
: D-C ( C code -- C )
  DUP 13 = IF DROP 109 117 108 S3 C-BIN ELSE DUP 14 = IF DROP 101 113 S2 C-BIN
  ELSE DUP 15 = IF DROP 108 116 S2 C-BIN ELSE DUP 16 = IF DROP C-DIVMOD ELSE D-D THEN THEN THEN THEN ;
: D-B ( C code -- C )
  DUP 9 = IF DROP C-OVER ELSE DUP 10 = IF DROP C-ROT ELSE DUP 11 = IF DROP 97 100 100 S3 C-BIN
  ELSE DUP 12 = IF DROP 115 117 98 S3 C-BIN ELSE D-C THEN THEN THEN THEN ;
: DISPATCH ( C code -- C )
  DUP 5 = IF DROP SKIPC ELSE DUP 6 = IF DROP C-DUP ELSE DUP 7 = IF DROP C-DROP
  ELSE DUP 8 = IF DROP C-SWAP ELSE D-B THEN THEN THEN THEN ;

\ ---- IF: close this fragment with a branch, compile the arms and the continuation ----

DEFER FRAG ( A name stack end -- A term depth )

: .NE-LINE ( f i -- ) .IND SWAP .W ."  = ivm:ext:merge[vi:n32:ne](ivm:n32#0 " .W ." )" NL ;
: .SUBNAME ( name s k -- ) SWAP PAIR SWAP CONS .NAME ;
: .BR-LINE ( C i -- C )
  .IND DUP .W ."  = ivm:ext:merge[ivm:branch](ivm:branch[" SWAP NAME@ ROT 1 +
  OVER OVER 101 .SUBNAME ." , " 116 .SUBNAME ." ] ivm:x(" .BUNDLE-C SP O@ .W ." ))" NL ." }" NL NL ;
\ K = ( s . ( name . end ) ): the IF's number, the fragment's name, and how it ends.
: K-NAME ( K k -- K n ) OVER UNPAIR UNPAIR DROP -ROT PAIR SWAP CONS ;
: K-END ( K -- K e ) DUP UNPAIR NIP UNPAIR NIP ;
\ The arguments of an arm of kind k (116 THEN, 101 ELSE): its name, d fresh wires, and an
\ end that grafts the continuation.
: ARM-ARGS ( A Kd k -- Kd A name stack end )
  OVER UNPAIR ROT ROT SWAP K-NAME SWAP 107 K-NAME NIP GRAFT-END PAIR PAIR SWAP -ROT UNPAIR -ROT
  A-WIRES ROT UNPAIR -ROT SWAP ROT ;
: ARM ( A Kd k -- A Kd term depth ) ARM-ARGS FRAG PAIR -ROT SWAP ROT UNPAIR ;
\ IF without ELSE: an ELSE arm that only grafts the continuation.
: IDARM ( A Kd -- A Kd ) 101 ARM-ARGS MKC .ENDING UNPAIR DROP SWAP ;
: CONT ( d1 A Kd -- A term depth )
  UNPAIR DROP 107 K-NAME SWAP K-END NIP PAIR ROT SWAP -ROT A-WIRES ROT UNPAIR -ROT SWAP ROT FRAG ;
: IF-ARMS ( A K d -- A term depth )
  PAIR 116 ARM SWAP 2 = IF -ROT 101 ARM DROP DROP ELSE -ROT IDARM THEN CONT ;
: C-IF ( C -- A term depth )
  POP SWAP FRESH@ ROT OVER .NE-LINE SWAP 2 BUMP SWAP DUP ROT SWAP .BR-LINE SWAP 1 + SWAP
  STACK@ LEN SWAP NAME@ SWAP END@ SWAP UNPAIR DROP
  -ROT PAIR PAIR ROT SWAP UNPAIR ROT SWAP PAIR ROT IF-ARMS ;

\ Compile tokens until ; ELSE or THEN.
: LOOP ( C -- A term depth )
  NEXT CLASSIFY
  DUP 1 < IF DROP C-OTHER LOOP
  ELSE DUP 4 < IF NIP FINISH
  ELSE DUP 4 = IF DROP DROP C-IF
  ELSE NIP DISPATCH LOOP
  THEN THEN THEN ;

: FRAG ( A name stack end -- A term depth ) MKC LOOP ;

\ ---- Definitions ----

\ ( ins outs side -- ins outs ): count the names of a stack effect up to ")".
: EFFECT ( ins outs side -- ins outs )
  NEXT NIL? IF DROP DROP ELSE
  S-RP TOK= IF DROP DROP ELSE
  45 45 S2 TOK= IF DROP DROP 1 EFFECT ELSE
  DROP DUP IF SWAP 1 + SWAP ELSE ROT 1 + -ROT THEN EFFECT
  THEN THEN THEN ;
\ The name, the "(", and the effect. A name already in the dictionary (from DEFER) keeps
\ its id; a new one takes the next.
: HEAD ( nid A -- nid A entry )
  NEXT OVER UNPAIR NIP OVER SWAP FIND
  IF ID-OF ELSE DROP ROT DUP 1 + -ROT PAIR ROT SWAP UNPAIR THEN
  NEXT DROP 0 0 0 EFFECT PAIR PAIR PAIR DUP -ROT ADD-DICT SWAP ;
: BODY ( nid A entry -- nid A )
  DUP INS-OF ROT SWAP A-WIRES ROT ID-OF WNAME SWAP RET-END FRAG DROP DROP ;
: .MAIN ( A -- )
  UNPAIR NIP S-MAIN SWAP FIND
  IF ID-OF ." iv:main {" NL ."   ^ = ivm:x(io0 io1)" NL ."   ivm:graft[:t::w" . ." ] = ivm:x(io0 io1)" NL ." }" NL
  ELSE DROP ." // error: no MAIN" NL
  THEN ;
: TOP ( nid A -- )
  NEXT NIL? IF DROP NIP .MAIN
  ELSE S-COLON TOK= IF DROP HEAD BODY
    ELSE S-DEFER TOK= IF DROP HEAD DROP
      ELSE DROP ." // error: outside a definition" NL
    THEN THEN TOP
  THEN ;

: MAIN ( -- ) 0 0 NIL PAIR TOP ;
