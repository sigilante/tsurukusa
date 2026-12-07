\ omix.fs: mix.fs made offline where the outer mix needs it (rung 3, steps 4, 4b; OFFLINE.md).
\ Generated from mix.fs by mkomix.py; edit that, not this. Differences from mix.fs:
\  - static input by annotation: a call to SKEY (the subject defines it as KEY) reads the
\    static input (at its end, EOF, statically); every KEY is residual. pos stays 0.
\  - no depth counters or refusals (DEPTH+, DD+): bad annotations loop instead.
\  - frame-local unfolding: a callee sees only its inputs (HIDE, UNHIDE; field 7 holds
\    the slots of what is held below).
\  - ( 5 . e ) opaque static: the subject's static structure (the program it reads) made
\    by its annotation SRAW, or by PAIR of two such. e is self-describing: a number n is
\    ( 0 . n ), a pair ( 1 . ( a . b ) ), so RAW= compares two (joins and memo keys, by
\    value). UNPAIR gives two of them; arithmetic and IF decode numbers (NUMVAL); an opaque
\    number is placed as a literal, an opaque pair in residual code is refused (6).
\  - SKEY: SKEY-ID finds the subject's word SKEY (none: id -1, so no read is static); its
\    id is kept in G (field 9, with SNUM's and SRAW's), and M-CALL tests for it.
\  - SRAW: a call to the subject's word SRAW ( x -- x ) (defined as nothing) makes a wholly
\    static value opaque (tag 5, encoded: STRIP); others are left as they are.
\  - SNUM: a call to the subject's word SNUM ( x -- x ) (defined as nothing) makes an
\    opaque static value (tag 5) an ordinary static number (tag 0), compared at joins and
\    placed as a literal. The subject calls it where a value from its static structure
\    becomes a number it computes with (step 5: the toy's literals).
\  - copies of the list words by binding time, so that an outer mix never reuses a
\    residual word made for one kind of list for another: APPEND-D, REVONTO-D (slot
\    numbers), APPEND-S (item lists), APPEND-A, SPLITN-A (the ast), REVONTO-IN (READ-ALL).
\  - SETTLE keeps the kept slots as slot numbers (HOLD, GC-HELD, PLACE-HELD, PLACE-K,
\    PL-SLOTS), making each a value only as it is placed (step 4b).
\  - rolls and picks write to the code list alone (ROLL-C, PICK-C, CPRIM).
\  - field 7 starts as NIL (the held slots), not 0.
\
\ mix.fs: an online specializer for L0, written in L0 (rung 3, step 2; spike/rung3/README.md).
\
\ build.sh puts tsk.fs's front end (lexer, parser, dictionary, checker: everything before
\ "Compiling everything") in front of this file, so a subject is parsed and checked exactly as
\ tsk parses and checks it, and mix sees only programs tsk accepts.
\
\ Input:   CALLER CALLEE ... ;  SOURCE  RUN  STATIC-INPUT
\ Output:  the residual program, L0 source: DEFER lines, then one definition per residual word.
\          The word specialized is MAIN; the residual MAIN takes the same (dynamic) input,
\          from the point where STATIC-INPUT ends.
\
\ The algorithm is step 1b's (spike/rung3/offline.py with OFFLINE_UNDER_DYN), not mix.py's:
\  - every call is unfolded, except a call from CALLER to CALLEE (the pairs given first) made
\    under dynamic control, i.e. inside a residual IF: that call becomes a residual word, keyed
\    on the callee, the static input position, and the arguments' static parts. A number
\    computed under dynamic control is made dynamic in the key (it would grow without end).
\    So no restarts are needed.
\  - a residual word's output shape (which parts of its results are static) is found by
\    iterating passes to a fixpoint. A call whose callee's shape is not known yet makes the
\    rest of that path dead (Bottom); a pass with a dead word or a changed shape is redone.
\  - an IF on a dynamic flag: each arm is specialized with the rest of the word's body, and
\    the two are joined at the word's end (static results that differ become dynamic).
\  - the residual stack is tracked slot by slot; an operand is brought up by SWAP, ROT or a
\    PAIR/UNPAIR roll, and copied (DUP, OVER, PAIR/UNPAIR pick) when it is still wanted.
\ Not yet: mix.py's cheaper operand placement, refusals with messages, generalization of
\ growing structure, checking that two arms read the same amount of static input.
\
\ Values are tagged pairs, static ones too (L0 cannot tell a number from a pair at run time,
\ and memo keys are compared structurally):
\   ( 0 . n ) static   ( 1 . n ) static, computed under dynamic control
\   ( 2 . ( a . b ) ) a pair with dynamic parts   ( 3 . s ) dynamic: residual stack slot s
\   ( 4 . ( a . b ) ) a pair whose parts are all static (tags 0 and 4), so that walks for
\   slots, skeletons and keys can skip it whole. MK-P chooses between 2 and 4.
\ A skeleton is a value with slots forgotten: ( 3 . 0 ).
\ Residual code is a list of tokens, newest first: ( 0 . n ) literal, ( 1 . k ) primitive (tsk's
\ codes 6-20), ( 2 . id ) call, ( 3 . 0 ) IF, ( 4 . 0 ) ELSE, ( 5 . 0 ) THEN, ( 6 . chars ) .".

\ ---- Records: R = ( f0 . ( f1 . ( ... . 0 ) ) ). Xk swaps field k for a value; Gk copies it.

: X0 ( R v -- R old ) SWAP UNPAIR ROT SWAP PAIR SWAP ;
: X1 ( R v -- R old ) SWAP UNPAIR ROT X0 -ROT PAIR SWAP ;
: X2 ( R v -- R old ) SWAP UNPAIR ROT X1 -ROT PAIR SWAP ;
: X3 ( R v -- R old ) SWAP UNPAIR ROT X2 -ROT PAIR SWAP ;
: X4 ( R v -- R old ) SWAP UNPAIR ROT X3 -ROT PAIR SWAP ;
: X5 ( R v -- R old ) SWAP UNPAIR ROT X4 -ROT PAIR SWAP ;
: X6 ( R v -- R old ) SWAP UNPAIR ROT X5 -ROT PAIR SWAP ;
: X7 ( R v -- R old ) SWAP UNPAIR ROT X6 -ROT PAIR SWAP ;
: X8 ( R v -- R old ) SWAP UNPAIR ROT X7 -ROT PAIR SWAP ;
: X9 ( R v -- R old ) SWAP UNPAIR ROT X8 -ROT PAIR SWAP ;
: X10 ( R v -- R old ) SWAP UNPAIR ROT X9 -ROT PAIR SWAP ;
: X11 ( R v -- R old ) SWAP UNPAIR ROT X10 -ROT PAIR SWAP ;
: X12 ( R v -- R old ) SWAP UNPAIR ROT X11 -ROT PAIR SWAP ;
: X13 ( R v -- R old ) SWAP UNPAIR ROT X12 -ROT PAIR SWAP ;
: X14 ( R v -- R old ) SWAP UNPAIR ROT X13 -ROT PAIR SWAP ;
: X15 ( R v -- R old ) SWAP UNPAIR ROT X14 -ROT PAIR SWAP ;
: X16 ( R v -- R old ) SWAP UNPAIR ROT X15 -ROT PAIR SWAP ;
: X17 ( R v -- R old ) SWAP UNPAIR ROT X16 -ROT PAIR SWAP ;
: X18 ( R v -- R old ) SWAP UNPAIR ROT X17 -ROT PAIR SWAP ;
: X19 ( R v -- R old ) SWAP UNPAIR ROT X18 -ROT PAIR SWAP ;
: G0 ( R -- R v ) UNPAIR OVER -ROT PAIR SWAP ;
: G1 ( R -- R v ) UNPAIR G0 -ROT PAIR SWAP ;
: G2 ( R -- R v ) UNPAIR G1 -ROT PAIR SWAP ;
: G3 ( R -- R v ) UNPAIR G2 -ROT PAIR SWAP ;
: G4 ( R -- R v ) UNPAIR G3 -ROT PAIR SWAP ;
: G5 ( R -- R v ) UNPAIR G4 -ROT PAIR SWAP ;
: G6 ( R -- R v ) UNPAIR G5 -ROT PAIR SWAP ;
: G7 ( R -- R v ) UNPAIR G6 -ROT PAIR SWAP ;
: G8 ( R -- R v ) UNPAIR G7 -ROT PAIR SWAP ;
: G9 ( R -- R v ) UNPAIR G8 -ROT PAIR SWAP ;
: G10 ( R -- R v ) UNPAIR G9 -ROT PAIR SWAP ;
: G11 ( R -- R v ) UNPAIR G10 -ROT PAIR SWAP ;
: G12 ( R -- R v ) UNPAIR G11 -ROT PAIR SWAP ;
: G13 ( R -- R v ) UNPAIR G12 -ROT PAIR SWAP ;
: G14 ( R -- R v ) UNPAIR G13 -ROT PAIR SWAP ;
: G15 ( R -- R v ) UNPAIR G14 -ROT PAIR SWAP ;
: G16 ( R -- R v ) UNPAIR G15 -ROT PAIR SWAP ;
: G17 ( R -- R v ) UNPAIR G16 -ROT PAIR SWAP ;
: G18 ( R -- R v ) UNPAIR G17 -ROT PAIR SWAP ;
: G19 ( R -- R v ) UNPAIR G18 -ROT PAIR SWAP ;

\ The state S, threaded through everything:
\   0 ast (abstract stack, top first)  1 res (residual stack slots, top first)  2 code
\   3 input (static input still unread)  4 dead  5 dyn (dynamic IFs we are inside)
\   6 fresh (next slot)  7 depth (nested unfoldings)  8 placed (during PLACE)
\   9 pending (values PLACE has still to place)  10 pos (static input read so far)
\   11 wid (word whose body is being walked)  12 base (ast depth below that word's inputs)
\   13 items (the rest of that body)  14 points  15 G  16 self (residual word being made)
\   17 np (its parameter count)  18 scratch  19 dd (nested unfoldings made under dynamic control)
\ The globals G: 0 memo  1 defs  2 changed  3 bottom  4 words (the subject's, a trie: TLOOK)
\   5 nextid  6 points  7 input (all static input)  8 err: 0, or why mix refuses (.ERRMSG).
\   A refusal is printed as a // error line instead of the residual, as tsk prints its errors.
\ A memo entry is ( id . ( key . ( has-shape . shapes ) ) ); key = ( callee . ( pos . args ) )
\ as a value; shapes, one skeleton per output, top first. A def is
\ ( id . ( ( nparams . nouts ) . code ) ).

: NEW-S ( -- S )
  NIL NIL NIL NIL 0 0 0 NIL 0 NIL 0 0 0 NIL NIL 0 0 0 NIL 0 0
  PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR ;
\ Copy field k of S's G.
: SET-ERR ( S e -- S ) SWAP 0 X15 ROT X8 DROP X15 DROP ;
: SG8 ( S -- S v ) 0 X15 G8 ROT ROT X15 DROP SWAP ;
: SG4 ( S -- S v ) 0 X15 G4 ROT ROT X15 DROP SWAP ;
: SG6 ( S -- S v ) 0 X15 G6 ROT ROT X15 DROP SWAP ;
: SG7 ( S -- S v ) 0 X15 G7 ROT ROT X15 DROP SWAP ;

\ ---- Values ----

: MK-S ( n -- v ) 0 SWAP PAIR ;
: MK-C ( n -- v ) 1 SWAP PAIR ;
: STATIC-T? ( v -- v f ) G0 DUP 0= OVER 4 = OR SWAP 5 = OR ;
: MK-P ( a b -- v ) STATIC-T? ROT STATIC-T? ROT * -ROT SWAP PAIR SWAP IF 4 ELSE 2 THEN SWAP PAIR ;
: MK-D ( s -- v ) 3 SWAP PAIR ;
: MK-5 ( x -- v ) 5 SWAP PAIR ;
: NUM-T? ( t -- f ) DUP 2 < SWAP 5 = OR ;
: TAG ( v -- v t ) G0 ;
: PTAG? ( t -- f ) DUP 2 = SWAP 4 = OR ;
: VAL ( v -- x ) UNPAIR NIP ;
\ omix: opaque values (tag 5): a number's value, and equality of two encodings.
: NUMVAL ( v -- n ) TAG 5 = IF VAL UNPAIR NIP ELSE VAL THEN ;
: RAW= ( e1 e2 -- f )
  UNPAIR ROT UNPAIR ROT PAIR -ROT OVER =
  IF 0= IF UNPAIR = ELSE UNPAIR UNPAIR ROT UNPAIR ROT RAW= -ROT RAW= * THEN
  ELSE DROP DROP 0 THEN ;
: SKEL ( v -- sk )
  TAG DUP 4 = OVER 5 = OR IF DROP ELSE DUP 2 = IF DROP VAL UNPAIR SKEL SWAP SKEL SWAP MK-P
  ELSE 3 = IF DROP 0 MK-D ELSE VAL MK-S THEN THEN THEN ;
\ As SKEL, but a number computed under dynamic control becomes dynamic.
: GSKEL ( v -- sk )
  TAG DUP 4 = OVER 5 = OR IF DROP ELSE DUP 2 = IF DROP VAL UNPAIR GSKEL SWAP GSKEL SWAP MK-P
  ELSE 0 = IF ELSE DROP 0 MK-D THEN THEN THEN ;
: SK= ( a b -- f )
  UNPAIR ROT UNPAIR ROT PAIR -ROT OVER =
  IF DUP 5 = IF DROP UNPAIR RAW= ELSE PTAG? IF UNPAIR UNPAIR ROT UNPAIR ROT SK= -ROT SK= * ELSE UNPAIR = THEN THEN
  ELSE DROP DROP 0 THEN ;
: BOTHP? ( a b -- a b f ) TAG PTAG? ROT TAG PTAG? ROT * -ROT SWAP ROT ;
: JOIN-SK ( a b -- sk )
  OVER OVER SK= IF DROP
  ELSE BOTHP? IF VAL SWAP VAL UNPAIR ROT UNPAIR ROT SWAP JOIN-SK -ROT JOIN-SK SWAP MK-P
    ELSE DROP DROP 0 MK-D THEN
  THEN ;
: SKEL-ALL ( l -- l ) NIL? IF ELSE UNCONS SWAP SKEL SWAP SKEL-ALL CONS THEN ;
: GSKEL-ALL ( l -- l ) NIL? IF ELSE UNCONS SWAP GSKEL SWAP GSKEL-ALL CONS THEN ;
: SKLIST= ( a b -- f )
  NIL? IF DROP NIL? NIP
  ELSE SWAP NIL? IF DROP DROP 0 ELSE UNCONS ROT UNCONS ROT SKLIST= -ROT SK= * THEN THEN ;
\ The dynamic slots of v, right to left (a list's head ends up on top), onto acc.
: VLEAVES ( acc v -- acc )
  TAG DUP 2 = IF DROP VAL UNPAIR ROT SWAP VLEAVES SWAP VLEAVES
  ELSE 3 = IF VAL SWAP CONS ELSE DROP THEN THEN ;
: VLEAVES* ( acc l -- acc ) NIL? IF DROP ELSE UNCONS -ROT VLEAVES SWAP VLEAVES* THEN ;
: KEYLIST ( l -- v ) NIL? IF DROP 0 MK-S ELSE UNCONS KEYLIST MK-P THEN ;
: KL>LIST ( v -- l ) TAG 0 = IF DROP NIL ELSE VAL UNPAIR KL>LIST CONS THEN ;

\ ---- Small list and number helpers ----

: MAX ( a b -- m ) OVER OVER < IF NIP ELSE DROP THEN ;
: COUNT ( s l -- s n ) NIL? IF DROP 0 ELSE UNCONS -ROT OVER = ROT ROT SWAP COUNT ROT + THEN ;
: NUMLIST= ( a b -- f )
  NIL? IF DROP NIL? NIP
  ELSE SWAP NIL? IF DROP DROP 0 ELSE UNCONS ROT UNCONS ROT NUMLIST= -ROT = * THEN THEN ;
: REMOVE ( l d -- x l ) DUP 0= IF DROP UNCONS ELSE 1 - SWAP UNCONS ROT REMOVE ROT SWAP CONS THEN ;
: MOVE ( l d -- l ) REMOVE CONS ;
: NTHL ( l d -- l x )
  DUP 0= IF DROP UNCONS OVER -ROT CONS SWAP
  ELSE 1 - SWAP UNCONS ROT NTHL -ROT CONS SWAP THEN ;
: DEPTH-OF ( s l -- s d ) UNCONS -ROT OVER = IF NIP 0 ELSE SWAP DEPTH-OF 1 + THEN ;
: DEPTH-BELOW ( s l k -- s d )
  DUP 0= IF DROP DEPTH-OF ELSE 1 - SWAP UNCONS NIP SWAP DEPTH-BELOW 1 + THEN ;
: DROPN ( l n -- l ) DUP 0= IF DROP ELSE 1 - SWAP UNCONS NIP SWAP DROPN THEN ;
: TAKEN ( l n -- l ) DUP 0= IF DROP DROP NIL ELSE 1 - SWAP UNCONS ROT TAKEN CONS THEN ;
: ZIP ( a b -- l )
  SWAP NIL? IF NIP ELSE UNCONS ROT UNCONS ROT SWAP ZIP -ROT PAIR SWAP CONS THEN ;
: FILTER-IN ( l u -- k )
  SWAP NIL? IF NIP
  ELSE UNCONS ROT DUP ROT SWAP FILTER-IN -ROT COUNT IF SWAP CONS ELSE DROP THEN THEN ;
: PAIR= ( a b -- f ) UNPAIR ROT UNPAIR ROT = -ROT = * ;
: MEMBER2 ( x l -- f )
  NIL? IF DROP DROP 0 ELSE UNCONS -ROT OVER PAIR= IF DROP DROP 1 ELSE SWAP MEMBER2 THEN THEN ;

\ ---- Fields of S ----

: APUSH ( S v -- S ) SWAP 0 X0 ROT SWAP CONS X0 DROP ;
: APOP ( S -- S v ) 0 X0 UNCONS ROT SWAP X0 DROP SWAP ;
: APOPN ( S n -- S l ) SWAP 0 X0 ROT SPLITN -ROT X0 DROP SWAP ;
: PUSHRES ( S n -- S ) SWAP 0 X1 ROT SWAP CONS X1 DROP ;
: RES-DROP ( S -- S ) 0 X1 UNCONS NIP X1 DROP ;
: CODE+ ( S tok -- S ) SWAP 0 X2 ROT SWAP CONS X2 DROP ;
: PRIM+ ( S k -- S ) 1 SWAP PAIR CODE+ ;
: DEAD! ( S -- S ) 1 X4 DROP ;
: DYN+ ( S -- S ) 0 X5 1 + X5 DROP ;
: DYN- ( S -- S ) 0 X5 1 - X5 DROP ;
: FRESH ( S -- S n ) 0 X6 DUP 1 + ROT SWAP X6 DROP SWAP ;
: NEWSLOT ( S -- S v ) FRESH DUP ROT SWAP PUSHRES SWAP MK-D ;
\ More than 2000 nested unfoldings: the path is made dead and mix refuses (err 1). More than
\ 200 of them made under dynamic control (err 5) usually means a recursive word reached
\ inside a residual IF is not a specialization point; each such unfolding keeps values on
\ the stack, and each step scans them, so the time to reach a depth grows faster than its
\ square (FIB with its point missing took 14 minutes to reach 400).
: DD+ ( S -- S ) G5 IF 0 X19 1 + X19 DROP G19 200 SWAP < IF DEAD! 5 SET-ERR THEN THEN ;
: DD- ( S -- S ) G5 IF 0 X19 1 - X19 DROP THEN ;
: DEPTH+ ( S -- S ) ;
: DEPTH- ( S -- S ) ;
: K+ ( S -- S ) 0 X8 1 + X8 DROP ;
: K- ( S -- S ) 0 X8 1 - X8 DROP ;
: PEND-PUSH ( S v -- S ) SWAP 0 X9 ROT SWAP CONS X9 DROP ;
: PEND-POP ( S -- S v ) 0 X9 UNCONS ROT SWAP X9 DROP SWAP ;
: POS+ ( S -- S ) ;
\ The slots that are wanted: the leaves of the ast and of the values still to place.
\ omix: copies of APPEND for lists whose binding times differ to an outer mix, so that a
\ residual word it makes of one is never reused for another: -D for slot numbers
\ (dynamic: their number is the program's), -S for the subject's item lists (static),
\ -A for the ast's values (tags static, held and put back by HIDE and UNHIDE).
: APPEND-D ( front rest -- l ) SWAP NIL? IF DROP ELSE UNCONS ROT APPEND-D CONS THEN ;
: REVONTO-D ( acc l -- l ) NIL? IF DROP ELSE UNCONS -ROT SWAP CONS SWAP REVONTO-D THEN ;
: APPEND-S ( front rest -- l ) SWAP NIL? IF DROP ELSE UNCONS ROT APPEND-S CONS THEN ;
: APPEND-A ( front rest -- l ) SWAP NIL? IF DROP ELSE UNCONS ROT APPEND-A CONS THEN ;
: SPLITN-A ( l n -- rest front ) DUP 0= IF DROP NIL ELSE 1 - SWAP UNCONS ROT SPLITN-A ROT SWAP CONS THEN ;
: LIVE ( S -- S l ) G0 NIL SWAP VLEAVES* SWAP G9 ROT SWAP VLEAVES* SWAP G7 ROT APPEND-D ;

\ ---- The residual stack ----

\ Bring the slot at depth d to the top: SWAP, ROT, or a roll through PAIR/UNPAIR.
: CPRIM ( c k -- c ) 1 SWAP PAIR SWAP CONS ;
: ROLL-C ( c d -- c )
  DUP 0= IF DROP ELSE DUP 1 = IF DROP 8 CPRIM ELSE DUP 2 = IF DROP 10 CPRIM
  ELSE 1 - SWAP 17 CPRIM SWAP ROLL-C 8 CPRIM 18 CPRIM 10 CPRIM THEN THEN THEN ;
: ROLL-T ( S d -- S ) SWAP 0 X2 ROT ROLL-C X2 DROP ;
: RES-MOVE ( S d -- S ) SWAP 0 X1 ROT MOVE X1 DROP ;
: ROLL ( S d -- S ) DUP ROT SWAP ROLL-T SWAP RES-MOVE ;
\ Copy the slot at depth d to the top: DUP, OVER, or a pick through PAIR/UNPAIR.
: PICK-C ( c d -- c )
  DUP 0= IF DROP 6 CPRIM ELSE DUP 1 = IF DROP 9 CPRIM
  ELSE 1 - SWAP 17 CPRIM SWAP PICK-C 8 CPRIM 18 CPRIM 10 CPRIM THEN THEN ;
: PICK-T ( S d -- S ) SWAP 0 X2 ROT PICK-C X2 DROP ;
: RES-PICK ( S d -- S ) SWAP 0 X1 ROT NTHL SWAP CONS X1 DROP ;
: PICK ( S d -- S ) DUP ROT SWAP PICK-T SWAP RES-PICK ;
\ Drop the slots nothing wants any more.
: FIRST-DEAD ( live res -- live d f )
  NIL? IF DROP 0 0
  ELSE UNCONS -ROT OVER COUNT NIP 0= IF NIP 0 1 ELSE SWAP FIRST-DEAD SWAP 1 + SWAP THEN THEN ;
\ STASH / UNSTASH: see mkomix.py (binding-time improvement for placement and GC).
: G-STUB ( -- g ) 0 0 0 0 0 0 0 0 0 0 PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR PAIR ;
: STASH ( S -- k S ) NIL SWAP 0 X3 ROT CONS SWAP 0 X5 ROT CONS SWAP 0 X10 ROT CONS SWAP 0 X11 ROT CONS SWAP 0 X12 ROT CONS SWAP 0 X13 ROT CONS SWAP 0 X14 ROT CONS SWAP G-STUB X15 ROT CONS SWAP 0 X16 ROT CONS SWAP 0 X17 ROT CONS SWAP 0 X18 ROT CONS SWAP 0 X19 ROT CONS SWAP ;
: UNSTASH ( k S -- S ) SWAP UNCONS -ROT X19 DROP SWAP UNCONS -ROT X18 DROP SWAP UNCONS -ROT X17 DROP SWAP UNCONS -ROT X16 DROP SWAP UNCONS -ROT X15 G8 NIP DUP IF SET-ERR ELSE DROP THEN SWAP UNCONS -ROT X14 DROP SWAP UNCONS -ROT X13 DROP SWAP UNCONS -ROT X12 DROP SWAP UNCONS -ROT X11 DROP SWAP UNCONS -ROT X10 DROP SWAP UNCONS -ROT X5 DROP SWAP UNCONS -ROT X3 DROP SWAP DROP ;
: STASH-I ( S -- k S ) NIL SWAP 0 X2 ROT CONS SWAP 0 X3 ROT CONS SWAP 0 X4 ROT CONS SWAP 0 X5 ROT CONS SWAP 0 X7 ROT CONS SWAP 0 X8 ROT CONS SWAP 0 X9 ROT CONS SWAP 0 X10 ROT CONS SWAP 0 X11 ROT CONS SWAP 0 X12 ROT CONS SWAP 0 X13 ROT CONS SWAP 0 X14 ROT CONS SWAP G-STUB X15 ROT CONS SWAP 0 X16 ROT CONS SWAP 0 X17 ROT CONS SWAP 0 X18 ROT CONS SWAP 0 X19 ROT CONS SWAP ;
: UNSTASH-I ( k S -- S ) SWAP UNCONS -ROT X19 DROP SWAP UNCONS -ROT X18 DROP SWAP UNCONS -ROT X17 DROP SWAP UNCONS -ROT X16 DROP SWAP UNCONS -ROT X15 G8 NIP DUP IF SET-ERR ELSE DROP THEN SWAP UNCONS -ROT X14 DROP SWAP UNCONS -ROT X13 DROP SWAP UNCONS -ROT X12 DROP SWAP UNCONS -ROT X11 DROP SWAP UNCONS -ROT X10 DROP SWAP UNCONS -ROT X9 DROP SWAP UNCONS -ROT X8 DROP SWAP UNCONS -ROT X7 DROP SWAP UNCONS -ROT X5 DROP SWAP UNCONS -ROT X4 DROP SWAP UNCONS -ROT X3 DROP SWAP UNCONS -ROT X2 DROP SWAP DROP ;
: GC0 ( S -- S ) LIVE SWAP G1 ROT SWAP FIRST-DEAD IF ROT SWAP ROLL 7 PRIM+ RES-DROP NIP GC0 ELSE DROP DROP THEN ;
: GC ( S -- S ) STASH GC0 UNSTASH ;
: DROP-SLOT? ( S s -- S )
  SWAP LIVE ROT SWAP COUNT 0= IF SWAP G1 ROT SWAP DEPTH-OF NIP ROLL 7 PRIM+ RES-DROP ELSE DROP THEN ;
\ After DROP: only the dropped value's slots can have become dead. (An operation frees none:
\ PLACE moves a slot only if nothing else wants it, and the operation consumes it. So the
\ full GC, which costs the residual stack's size times the live slots', runs only at forks
\ and at the end of a body.)
: GC-L0 ( S l -- S ) NIL? IF DROP ELSE UNCONS -ROT DROP-SLOT? SWAP GC-L0 THEN ;
: GC-L ( S l -- S ) SWAP STASH ROT GC-L0 UNSTASH ;
: CONSUME0 ( S n -- S ) DUP 0= IF DROP ELSE 1 - SWAP RES-DROP SWAP CONSUME0 THEN ;
: CONSUME ( S n -- S ) SWAP STASH ROT CONSUME0 UNSTASH ;

\ PLACE: put values on top of the residual stack, the first deepest; returns how many slots.
\ A number is a literal; a dynamic slot is rolled up, or copied if it is still wanted; a pair
\ is built with PAIR.
DEFER PL-ONE ( S v -- S )
: PL-NUM ( S v -- S ) VAL 0 SWAP PAIR CODE+ FRESH PUSHRES K+ ;
: RES-DEPTH ( S s -- S s d ) SWAP G1 SWAP G8 ROT SWAP PAIR SWAP -ROT UNPAIR DEPTH-BELOW ;
: PL-DYN ( S v -- S )
  VAL SWAP LIVE ROT SWAP COUNT 0= 0= -ROT RES-DEPTH NIP ROT IF PICK ELSE ROLL THEN K+ ;
: PL-PAIR ( S v -- S )
  VAL UNPAIR ROT SWAP PEND-PUSH SWAP PL-ONE PEND-POP PL-ONE
  17 PRIM+ RES-DROP RES-DROP FRESH PUSHRES K- ;
: PL-ONE ( S v -- S )
  TAG DUP 5 = IF DROP VAL UNPAIR SWAP 0= IF MK-S PL-NUM ELSE DROP DEAD! 6 SET-ERR THEN
  ELSE DUP 2 < IF DROP PL-NUM ELSE 3 = IF PL-DYN ELSE PL-PAIR THEN THEN THEN ;
: PL-LOOP0 ( S -- S ) G9 NIL? IF DROP ELSE DROP PEND-POP PL-ONE PL-LOOP0 THEN ;
: PL-LOOP ( S -- S ) STASH PL-LOOP0 UNSTASH ;
: PLACE ( S vals -- S n ) X9 DROP 0 X8 DROP PL-LOOP 0 X8 ;

\ A residual operation: place the operands, write the token, push nout new dynamic results.
: OUTS ( S n -- S ) DUP 0= IF DROP ELSE 1 - SWAP NEWSLOT APUSH SWAP OUTS THEN ;
: RESID ( S vals tn -- S )
  -ROT PLACE ROT UNPAIR ROT PAIR -ROT CODE+ SWAP UNPAIR ROT SWAP CONSUME SWAP OUTS ;

\ ---- Primitives ----

: L-DROP ( l -- l ) UNCONS NIP ;
: L-DUP ( l -- l ) UNCONS SWAP DUP ROT CONS CONS ;
: L-SWAP ( l -- l ) UNCONS UNCONS ROT SWAP CONS CONS ;
: L-OVER ( l -- l ) UNCONS UNCONS SWAP DUP ROT CONS ROT SWAP CONS CONS ;
: L-ROT ( l -- l ) UNCONS UNCONS UNCONS ROT SWAP CONS ROT SWAP CONS CONS ;
: BOTH5? ( a b -- a b f ) TAG 5 = ROT TAG 5 = ROT * -ROT SWAP ROT ;
: MKP-SUBJ ( a b -- v ) BOTH5? IF VAL SWAP VAL SWAP PAIR 1 SWAP PAIR MK-5 ELSE MK-P THEN ;
: L-PAIR ( l -- l ) UNCONS UNCONS -ROT SWAP MKP-SUBJ SWAP CONS ;
: TAGNUM ( S n -- S v ) SWAP G5 0= 0= ROT SWAP IF MK-C ELSE MK-S THEN ;
: POP2 ( S -- S xy ) APOP SWAP APOP ROT PAIR ;
: NUMS? ( xy -- xy f ) UNPAIR TAG NUM-T? ROT TAG NUM-T? ROT * -ROT SWAP PAIR SWAP ;
: RESID-BIN ( S xy k -- S )
  SWAP UNPAIR S2 SWAP DUP 16 = IF 2 ELSE 1 THEN SWAP 1 SWAP PAIR SWAP PAIR RESID ;
: COMPUTE ( S xy k -- S )
  SWAP UNPAIR NUMVAL SWAP NUMVAL SWAP ROT
  DUP 16 = IF DROP /MOD SWAP ROT SWAP TAGNUM APUSH SWAP TAGNUM APUSH
  ELSE ARITH TAGNUM APUSH THEN ;
: STATIC-BIN ( S xy k -- S )
  DUP 16 = IF OVER UNPAIR NIP NUMVAL 0= ELSE 0 THEN IF RESID-BIN ELSE COMPUTE THEN ;
: M-BIN ( S k -- S ) SWAP POP2 ROT OVER NUMS? NIP IF STATIC-BIN ELSE RESID-BIN THEN ;
: M-UNPAIR ( S -- S )
  APOP TAG DUP 5 = IF DROP VAL UNPAIR NIP UNPAIR MK-5 SWAP MK-5 SWAP ROT ROT APUSH SWAP APUSH
  ELSE PTAG? IF VAL UNPAIR ROT ROT APUSH SWAP APUSH ELSE S1 1 18 PAIR 2 PAIR RESID THEN THEN ;
: M-EMIT ( S -- S ) APOP S1 1 20 PAIR 0 PAIR RESID ;
: M-KEY ( S -- S ) NIL 1 19 PAIR 1 PAIR RESID ;
\ A call to SKEY: the next static character, or EOF, statically.
: M-SKEY ( S -- S )
  0 X3 NIL? IF X3 DROP 4294967295 MK-S APUSH
  ELSE UNCONS SWAP MK-S -ROT X3 DROP SWAP APUSH THEN ;
: AST ( S -- S l ) 0 X0 ;
: AST! ( S l -- S ) X0 DROP ;
: M-PRIM ( S k -- S )
  DUP 6 = IF DROP AST L-DUP AST! ELSE DUP 7 = IF DROP APOP NIL SWAP VLEAVES GC-L
  ELSE DUP 8 = IF DROP AST L-SWAP AST! ELSE DUP 9 = IF DROP AST L-OVER AST!
  ELSE DUP 10 = IF DROP AST L-ROT AST! ELSE DUP 17 < IF M-BIN
  ELSE DUP 17 = IF DROP AST L-PAIR AST! ELSE DUP 18 = IF DROP M-UNPAIR
  ELSE 19 = IF M-KEY ELSE M-EMIT
  THEN THEN THEN THEN THEN THEN THEN THEN THEN ;

\ ---- Shapes: lifting results to the residual stack, and instantiating them ----

\ The values to place for outputs v with skeletons sk: nothing where sk is static, the
\ parts of a pair where both are pairs (right first), else v itself.
DEFER LIFT1 ( acc v sk -- acc )
: LIFT-P ( acc v sk -- acc )
  VAL SWAP VAL UNPAIR ROT UNPAIR ROT SWAP PAIR -ROT PAIR ROT ROT UNPAIR LIFT1 SWAP UNPAIR LIFT1 ;
: LIFT1 ( acc v sk -- acc )
  STATIC-T? IF DROP DROP
  ELSE TAG 2 = IF OVER TAG NIP PTAG? IF LIFT-P ELSE DROP SWAP CONS THEN ELSE DROP SWAP CONS THEN
  THEN ;
: LIFT-ALL ( acc l -- acc ) NIL? IF DROP ELSE UNCONS -ROT UNPAIR LIFT1 SWAP LIFT-ALL THEN ;
\ outs and shapes are top first; the values come out in placing order, the deepest first.
: LIFT ( outs shapes -- vals ) ZIP REV NIL SWAP LIFT-ALL REV ;
\ A skeleton made a value: new slots, pushed on res in the order LIFT places them.
: INST ( S sk -- S v )
  TAG DUP 2 = IF DROP VAL UNPAIR ROT SWAP INST ROT SWAP -ROT INST ROT MK-P
  ELSE 3 = IF DROP NEWSLOT THEN THEN ;
: INST-ALL0 ( S l -- S ) NIL? IF DROP ELSE UNCONS -ROT INST APUSH SWAP INST-ALL0 THEN ;
: INST-ALL ( S l -- S ) SWAP STASH-I ROT INST-ALL0 UNSTASH-I ;
\ The ast below the current word's inputs, and the current word's outputs above it.
: BENEATH ( S -- S l ) G0 DUP LEN ROT G12 ROT SWAP - ROT SWAP DROPN ;
: AOUTS ( S -- S l ) G0 DUP LEN ROT G12 ROT SWAP - ROT SWAP TAKEN ;
\ The slots under the current word's inputs, in res order.
: KEEP ( S -- S keep ) BENEATH NIL SWAP VLEAVES* SWAP G7 ROT APPEND-D SWAP G1 ROT FILTER-IN ;
\ omix: the kept slots stay slot numbers (an outer mix sees a list of numbers of unknown
\ length, not of tagged values). HOLD makes them field 7, which LIVE counts, and returns
\ the old field 7. keep already holds field 7's slots (KEEP adds them), so field 7 is
\ replaced, not added to (counted twice, a kept slot looked live and was copied).
: HOLD ( S keep -- S old7 ) X7 ;
: GC-HELD ( S keep -- S ) HOLD SWAP GC SWAP X7 DROP ;
: PLACE-HELD ( S keep vals -- S n ) -ROT HOLD ROT ROT SWAP PLACE ROT ROT SWAP X7 DROP SWAP ;
\ Place the slots ks (deepest first) and then vals, vals pending meanwhile so that LIVE
\ counts their slots; returns how many slots vals took.
: PL-SLOTS0 ( S ks -- S ) NIL? IF DROP ELSE UNCONS -ROT MK-D PL-DYN SWAP PL-SLOTS0 THEN ;
: PL-SLOTS ( S ks -- S ) SWAP STASH ROT PL-SLOTS0 UNSTASH ;
: PLACE-K ( S ks vals -- S n )
  ROT SWAP X9 DROP 0 X8 DROP SWAP PL-SLOTS G8 SWAP PL-LOOP 0 X8 ROT - ;
\ PLACE-K with field 7 empty: ks moves the kept slots (field 7's among them) into place.
: PLACE-K0 ( S ks vals -- S n )
  PAIR SWAP NIL HOLD ROT SWAP -ROT UNPAIR PLACE-K ROT ROT SWAP X7 DROP SWAP ;
\ End a body: the residual stack becomes exactly keep (at the bottom, in order) and then
\ vals; returns how many slots vals took. The ast is left empty.
: SETTLE ( S keep vals -- S n )
  ROT OVER AST! ROT DUP ROT SWAP GC-HELD NIL AST!
  G1 SWAP -ROT OVER NUMLIST=
  IF ROT PLACE-HELD ELSE NIL SWAP REVONTO-D ROT PLACE-K0 THEN ;

\ ---- Dynamic IF: fork, specialize each arm with the rest of the body, join ----

\ Sa and Sb start with no code, the rest of the body after their arm, and dyn one higher;
\ fk = ( keep . prefix ), prefix being the code before the IF. Only Sa gets the globals
\ (they are handed to Sb after Sa has run), so the fork does not copy them.
: FORK ( S v te -- Sa X )
  -ROT S1 PLACE CONSUME GC NIL X2 SWAP KEEP ROT PAIR ROT ROT NIL X13
  ROT UNPAIR ROT SWAP OVER APPEND-S -ROT APPEND-S ROT DYN+ 0 X15 SWAP DUP ROT X15 DROP
  ROT X13 DROP -ROT SWAP X13 DROP
  ROT PAIR ;
\ A dead arm means this pass is redone.
: BOTTOM! ( S -- S ) 0 X15 1 X3 DROP X15 DROP ;
\ One arm is dead (only while shapes are unknown; that pass is redone): take the other.
: ADOPT ( fk S -- S ) SWAP UNPAIR NIP SWAP 0 X2 ROT APPEND X2 DROP DYN- ;
: SH* ( l -- l ) NIL? IF ELSE UNCONS SWAP UNPAIR SKEL SWAP SKEL JOIN-SK SWAP SH* CONS THEN ;
: SHAPES ( oa ob -- l ) ZIP SH* ;
: SETTLE-ARM ( S keep sh -- S ) ROT AOUTS ROT LIFT ROT SWAP SETTLE DROP ;
: ARM-INFO ( R -- R keep sh ) UNPAIR SWAP DUP ROT PAIR SWAP UNPAIR ;
: SA2 ( R S -- R S ) SWAP ARM-INFO PAIR ROT SWAP UNPAIR SETTLE-ARM ;
\ Both arms live: settle each to keep + the joined outputs, then one state after THEN.
: MERGE ( fk Sa Sb -- S )
  AOUTS ROT AOUTS ROT SHAPES SWAP BENEATH X18 DROP SWAP
  -ROT PAIR -ROT SWAP UNPAIR -ROT SWAP PAIR SWAP PAIR
  SWAP UNPAIR ROT SWAP SA2 ROT ROT SWAP SA2
  NIL X2 SWAP G6 NIP PAIR ROT SWAP UNPAIR ROT G6 ROT MAX X6 DROP
  NIL X2 ROT PAIR ROT UNPAIR 3 0 PAIR SWAP CONS ROT UNPAIR -ROT SWAP APPEND
  4 0 PAIR SWAP CONS APPEND 5 0 PAIR SWAP CONS ROT SWAP X2 DROP
  SWAP UNPAIR ROT ROT X1 DROP NIL X18 X0 DROP SWAP REV INST-ALL DYN- ;
\ After a refusal, both arms are dead, so the refusal unwinds at once (else each level above
\ would adopt its live arm and go on).
: JOIN ( Sb Sa fk -- S )
  -ROT SG8 IF DEAD! SWAP DEAD! SWAP THEN G4 2 * ROT G4 ROT +
  DUP 3 = IF DROP DROP NIP DYN-
  ELSE DUP 2 = IF DROP SWAP 0 X15 NIP X15 DROP ADOPT BOTTOM!
  ELSE 1 = IF DROP ADOPT BOTTOM! ELSE MERGE THEN THEN THEN ;

DEFER SEQ ( S -- S )
\ Once mix has refused (an err in G), the second arm is not explored: it is marked dead, and
\ the refusal ends the pass. (Without this, a missing specialization point in a doubly
\ recursive word explored an exponential tree before stopping.)
: ARM2 ( S -- S ) SG8 IF DEAD! ELSE SEQ THEN ;
: DYN-IF ( S v te -- S )
  FORK SWAP SEQ 0 X15 ROT UNPAIR -ROT SWAP X15 DROP ARM2 0 X15 ROT PAIR ROT SWAP UNPAIR SWAP
  ROT SWAP X15 DROP SWAP JOIN ;
\ Canonical names for the slots an arm made (RENUM, used by WALK). The live slots numbered n0
\ and up (n0: the fresh counter, field 6, when the arm began) are renamed n0, n0+1, ... from
\ the bottom, wherever they occur (field 1, the residual stack; field 0, the ast; field 9,
\ the values still to place), and the counter is set after them. Older slots keep their
\ names, so the joins of this mix's own dynamic IFs, which keep older slots by name, are
\ unaffected. MS1, MAP-SLOT: a slot through the map (old . new pairs); MAP-VAL, MAP-VL,
\ MAP-SL: a value, a list of values, a list of slots; MKMAP: the map from the bottom-first
\ slot list.
: MS1 ( s l -- s' )
  NIL? IF DROP ELSE UNCONS -ROT UNPAIR -ROT OVER = IF DROP NIP ELSE NIP SWAP MS1 THEN THEN ;
: MAP-SLOT ( m s -- m s' ) OVER MS1 ;
: MAP-VAL ( m v -- m v' )
  TAG DUP 3 = IF DROP VAL MAP-SLOT MK-D
  ELSE 2 = IF VAL UNPAIR -ROT MAP-VAL ROT ROT SWAP MAP-VAL ROT SWAP PAIR 2 SWAP PAIR
  THEN THEN ;
: MAP-VL ( m l -- m l' )
  NIL? IF ELSE UNCONS -ROT MAP-VAL SWAP ROT MAP-VL ROT SWAP CONS THEN ;
: MAP-SL ( m l -- m l' )
  NIL? IF ELSE UNCONS -ROT MAP-SLOT SWAP ROT MAP-SL ROT SWAP CONS THEN ;
: MKMAP ( fn l -- fn m )
  NIL? IF ELSE UNCONS -ROT OVER UNPAIR DROP OVER SWAP <
    IF DROP SWAP MKMAP
    ELSE OVER UNPAIR NIP PAIR SWAP UNPAIR 1 + PAIR ROT MKMAP ROT SWAP CONS THEN
  THEN ;
: RENUM ( S f0 -- S )
  DUP PAIR SWAP G1 NIL SWAP REVONTO-D ROT SWAP MKMAP SWAP UNPAIR NIP ROT SWAP X6 DROP SWAP
  SWAP NIL X1 ROT SWAP MAP-SL ROT SWAP X1 DROP
  NIL X0 ROT SWAP MAP-VL ROT SWAP X0 DROP
  NIL X9 ROT SWAP MAP-VL ROT SWAP X9 DROP NIP ;
\ A static IF: the chosen arm is prepended to the items still to walk, and walked here to the
\ end of the body, then the slots it made are renamed (RENUM). The residual is what walking
\ on would give; the difference shows only to a mix specializing this one, to which the test
\ may be dynamic: both arms then end at the same place (no items left) with the same slot
\ names wherever they leave the same layout, and its join keeps them (rung 3, step 3b).
: PREPEND ( S l -- S ) SWAP 0 X13 ROT SWAP APPEND-S X13 DROP ;
: WALK ( S arm -- S ) SWAP G6 ROT ROT SWAP PREPEND SEQ SWAP RENUM ;
: M-IF ( S te -- S )
  SWAP APOP TAG NUM-T? IF NUMVAL ROT SWAP IF UNPAIR DROP ELSE UNPAIR NIP THEN WALK
  ELSE ROT DYN-IF THEN ;

\ ---- Calls ----

\ The subject's words, indexed: ( d . t ), t a binary trie on the word id, d levels (just
\ enough for the largest id), bit 0 first, whose leaves are ( 1 . ( body . ins ) ), or 0 for
\ an id with no definition (a DEFER never defined: a call to it is refused, err 2). A lookup copies one leaf and rebuilds one path,
\ where a walk of tsk's definitions list cost hundreds of interactions per word defined.
: TLOOK ( t id d -- t x )
  DUP 0= IF DROP DROP DUP
  ELSE 1 - SWAP 2 /MOD ROT PAIR ROT UNPAIR PAIR ROT
    IF UNPAIR ROT UNPAIR TLOOK -ROT PAIR SWAP ELSE UNPAIR SWAP ROT UNPAIR TLOOK -ROT SWAP PAIR SWAP THEN
  THEN ;
: SPLIT2 ( l -- evens odds )
  NIL? IF DROP NIL NIL
  ELSE UNCONS SPLIT2 ROT UNPAIR SWAP 2 /MOD ROT PAIR SWAP IF SWAP CONS ELSE ROT CONS SWAP THEN THEN ;
: BUILD ( l d -- t )
  DUP 0= IF DROP NIL? IF DROP 0 ELSE UNCONS DROP UNPAIR NIP THEN
  ELSE 1 - SWAP SPLIT2 ROT DUP ROT SWAP BUILD -ROT BUILD SWAP PAIR THEN ;
: OUTS-OF ( e -- outs ) UNPAIR NIP UNPAIR NIP UNPAIR NIP UNPAIR DROP ;
: ENT>X ( e -- p ) DUP ID-OF SWAP DUP BODY-OF OVER INS-OF PAIR SWAP OUTS-OF PAIR 1 SWAP PAIR PAIR ;
: ENTS>X ( l -- l ) NIL? IF ELSE UNCONS SWAP ENT>X SWAP ENTS>X CONS THEN ;
: MAXID ( l -- l m ) NIL? IF 0 ELSE UNCONS MAXID ROT G0 ROT MAX -ROT SWAP CONS SWAP THEN ;
: BITS ( m -- d ) DUP 0= IF DROP 0 ELSE 2 /MOD NIP BITS 1 + THEN ;
: DEFS>TRIE ( defs -- w ) ENTS>X MAXID BITS DUP ROT SWAP BUILD PAIR ;
: TL ( w id -- w x ) SWAP UNPAIR ROT PAIR OVER SWAP UNPAIR ROT TLOOK ROT ROT PAIR SWAP ;
: GET-BI ( G id -- G body ins )
  SWAP 0 X4 ROT TL ROT ROT X4 DROP SWAP UNPAIR SWAP
  IF UNPAIR DROP UNPAIR ELSE DROP 2 X8 DROP NIL 0 THEN ;
: GET-OUTS ( G id -- G outs )
  SWAP 0 X4 ROT TL ROT ROT X4 DROP SWAP UNPAIR SWAP
  IF UNPAIR NIP ELSE DROP 0 THEN ;
: SGET-BI ( S id -- S body ins ) SWAP 0 X15 ROT GET-BI PAIR SWAP ROT SWAP X15 DROP SWAP UNPAIR ;
: SGET-OUTS ( S id -- S outs ) SWAP 0 X15 ROT GET-OUTS SWAP ROT SWAP X15 DROP SWAP ;
\ Enter a callee's body (X = ( ( body . ins ) . id )); the frame saved is ( wid . ( base . items ) ).
: ENTER ( S X -- S FR )
  UNPAIR ROT SWAP X11 SWAP ROT UNPAIR SWAP ROT SWAP X13 -ROT G0 LEN ROT - X12
  ROT PAIR ROT SWAP PAIR ;
: LEAVE ( S FR -- S ) UNPAIR -ROT X11 DROP SWAP UNPAIR ROT SWAP X13 DROP SWAP X12 DROP ;
\ omix: an unfolded callee sees only its inputs. The rest of the ast is held in the frame
\ (R = ( rest . old7 )), its slots in field 7 so that LIVE and KEEP still count them, and
\ put back under the callee's outputs on return. The state at a recursive word's entry is
\ then the same at every depth of a non-tail recursion.
: HIDE ( S n -- S R )
  SWAP 0 X0 ROT SPLITN-A ROT SWAP X0 DROP 0 X7 ROT OVER OVER VLEAVES* -ROT SWAP PAIR -ROT X7 DROP SWAP ;
: UNHIDE ( S R -- S ) UNPAIR ROT SWAP X7 DROP 0 X0 ROT APPEND-A X0 DROP ;
: ENTER2 ( S X -- S FR ) DUP UNPAIR DROP UNPAIR NIP ROT SWAP HIDE -ROT SWAP ENTER ROT PAIR ;
: LEAVE2 ( S FR -- S ) UNPAIR -ROT LEAVE SWAP UNHIDE ;
: UNFOLD ( S id -- S ) DUP ROT SWAP SGET-BI PAIR ROT PAIR ENTER2 SWAP SEQ SWAP LEAVE2 ;

\ The memo table.
: MLOOK ( key l -- key id f )
  NIL? IF DROP 0 0
  ELSE UNCONS SWAP UNPAIR H@ NIP PAIR ROT DUP ROT UNPAIR ROT SK=
    IF ROT DROP 1 ELSE DROP SWAP MLOOK THEN
  THEN ;
: MEMO-LOOK ( G key -- G key id f ) SWAP 0 X0 DUP ROT SWAP X0 DROP -ROT MLOOK ;
\ More than 256 residual words: static data that grows under dynamic control (each call a new
\ key), which mix does not generalize. Refused (err 3).
: MEMO-ADD ( G key -- G id )
  SWAP 0 X5 DUP 1 + ROT SWAP X5 DROP -ROT SWAP 0 NIL PAIR PAIR OVER SWAP PAIR
  ROT 0 X0 ROT SWAP CONS X0 DROP SWAP
  OVER G5 NIP 256 SWAP < IF SWAP 3 X8 DROP SWAP THEN ;
: E-ID? ( id e -- id e f ) G0 ROT DUP ROT = ROT SWAP ;
: MSH ( id l -- f sh )
  UNCONS SWAP ROT SWAP E-ID? IF NIP NIP UNPAIR NIP UNPAIR NIP UNPAIR ELSE DROP SWAP MSH THEN ;
: MKEY ( id l -- key )
  UNCONS SWAP ROT SWAP E-ID? IF NIP NIP UNPAIR NIP UNPAIR DROP ELSE DROP SWAP MKEY THEN ;
: MEMO-SHAPE ( G id -- G f sh ) SWAP 0 X0 DUP ROT SWAP X0 DROP -ROT MSH ;
: MEMO-KEY ( G id -- G key ) SWAP 0 X0 DUP ROT SWAP X0 DROP -ROT MKEY ;
: MSET ( l X -- l )
  SWAP NIL? IF NIP
  ELSE UNCONS -ROT OVER UNPAIR DROP SWAP E-ID? ROT DROP
    IF UNPAIR NIP UNPAIR DROP SWAP UNPAIR 1 SWAP PAIR ROT SWAP PAIR PAIR SWAP CONS
    ELSE -ROT MSET CONS THEN
  THEN ;
: MEMO-SETSH ( G id sh -- G ) PAIR SWAP 0 X0 ROT MSET X0 DROP ;
: SMEMO-FIND ( S key -- S mid )
  SWAP 0 X15 ROT MEMO-LOOK IF NIP ELSE DROP MEMO-ADD THEN SWAP ROT SWAP X15 DROP SWAP ;
: SMEMO-SHAPE ( S mid -- S mid f sh )
  DUP ROT 0 X15 ROT MEMO-SHAPE PAIR SWAP ROT SWAP X15 DROP -ROT UNPAIR ;
: SMEMO-KEY ( S id -- S key ) SWAP 0 X15 ROT MEMO-KEY SWAP ROT SWAP X15 DROP SWAP ;

: CELL-PARTS? ( sk -- f )
  VAL UNPAIR SWAP TAG 0 = IF VAL 1 = IF TAG NIP PTAG? ELSE DROP 0 THEN ELSE DROP DROP 0 THEN ;
\ A list cell ( 1 . ( item . rest ) ) as a skeleton: a pair (tag 2, or 4 when all static).
: CELL? ( sk -- f ) TAG PTAG? IF CELL-PARTS? ELSE DROP 0 THEN ;
: TNIL ( -- sk ) 0 0 PAIR 0 0 PAIR 0 0 PAIR PAIR 4 SWAP PAIR PAIR 4 SWAP PAIR ;
: MK-CELL ( rest -- sk ) 0 MK-D SWAP PAIR 2 SWAP PAIR 0 1 PAIR SWAP PAIR 2 SWAP PAIR ;
: GEN-SK ( sk d -- sk )
  SWAP TAG 5 = IF NIP
  ELSE DUP CELL?
    IF SWAP DUP 0= IF DROP DROP 0 MK-D
      ELSE 1 - SWAP VAL UNPAIR NIP VAL UNPAIR NIP SWAP GEN-SK MK-CELL THEN
    ELSE DUP TNIL SK= IF NIP ELSE DROP DROP 0 MK-D THEN THEN THEN ;
: GEN-SH ( sh -- sh ) NIL? IF ELSE UNCONS SWAP 4 GEN-SK SWAP GEN-SH CONS THEN ;
: SPINE-LEN ( sk n -- n )
  OVER CELL? IF 1 + SWAP VAL UNPAIR NIP VAL UNPAIR NIP SWAP SPINE-LEN ELSE NIP THEN ;
: EL-KIND ( sk -- sk k ) TAG DUP 3 = IF DROP 0 ELSE 5 = IF 1 ELSE DUP 0 SPINE-LEN 2 + THEN THEN ;
: EL-TRICK ( sk -- sk ) EL-KIND
  DUP 1 = IF DROP VAL 5 SWAP PAIR
  ELSE DUP 2 = IF DROP DROP TNIL
  ELSE DUP 3 = IF DROP DROP TNIL MK-CELL
  ELSE DUP 4 = IF DROP DROP TNIL MK-CELL MK-CELL
  ELSE DUP 5 = IF DROP DROP TNIL MK-CELL MK-CELL MK-CELL
  ELSE 6 = IF DROP TNIL MK-CELL MK-CELL MK-CELL MK-CELL
  ELSE DROP 0 MK-D THEN THEN THEN THEN THEN THEN ;
: SH-TRICK ( sh n -- sh )
  DUP 0= IF DROP DROP NIL ELSE 1 - SWAP UNCONS SWAP EL-TRICK SWAP ROT SH-TRICK CONS THEN ;
: TRICK-S ( S sh -- S sh ) SWAP G18 ROT SWAP SH-TRICK ;
\ A call made a residual word: key ( callee . ( pos . args ) ), args generalized to the closed family (GEN-SH).
: KEY-OF ( S id -- S key )
  MK-S SWAP G10 MK-S SWAP G9 GSKEL-ALL GEN-SH KEYLIST ROT SWAP MK-P ROT SWAP MK-P ;
: CALL-EMIT ( S mid sh -- S )
  ROT SWAP TRICK-S ROT SWAP
  PAIR SWAP 0 X9 DUP GSKEL-ALL GEN-SH LIFT PLACE ROT UNPAIR SWAP 2 SWAP PAIR PAIR -ROT CONSUME
  SWAP UNPAIR ROT SWAP CODE+ SWAP REV INST-ALL ;
: MEMO-CALL ( S id -- S )
  SWAP OVER SGET-OUTS X18 DROP SWAP
  DUP ROT SWAP SGET-BI NIP APOPN X9 DROP SWAP KEY-OF SMEMO-FIND SMEMO-SHAPE
  SWAP IF CALL-EMIT ELSE DROP DROP DEAD! THEN ;
: POINT? ( S id -- S id f ) OVER G11 NIP OVER PAIR ROT G14 ROT SWAP MEMBER2 ROT SWAP ;
: M-CALL0 ( S id -- S )
  OVER G5 NIP 0= IF UNFOLD ELSE POINT? IF MEMO-CALL ELSE UNFOLD THEN THEN ;

\ ---- The walk ----

: SG9 ( S -- S v ) 0 X15 G9 ROT ROT X15 DROP SWAP ;
: M-SNUM ( S -- S ) APOP TAG 5 = IF NUMVAL MK-S THEN APUSH ;
\ The encoding of a wholly static value: a number ( 0 . n ), a pair ( 1 . ( a . b ) ).
: STRIP ( v -- e )
  TAG DUP 4 = IF DROP VAL UNPAIR STRIP SWAP STRIP SWAP PAIR 1 SWAP PAIR
  ELSE 5 = IF VAL ELSE VAL 0 SWAP PAIR THEN THEN ;
: M-SRAW ( S -- S ) APOP STATIC-T? IF STRIP MK-5 THEN APUSH ;
\ G field 9: ( SKEY's id . ( SNUM's id . SRAW's id ) ).
: M-CALL ( S id -- S )
  SWAP SG9 UNPAIR DROP ROT DUP ROT = IF DROP M-SKEY
  ELSE SWAP SG9 UNPAIR NIP UNPAIR DROP ROT DUP ROT = IF DROP M-SNUM
  ELSE SWAP SG9 UNPAIR NIP UNPAIR NIP UNPAIR DROP ROT DUP ROT = IF DROP M-SRAW ELSE M-CALL0 THEN THEN THEN ;
: STEP ( S item -- S )
  UNPAIR SWAP
  DUP 0 = IF DROP MK-S APUSH
  ELSE DUP 1 = IF DROP M-PRIM
  ELSE DUP 2 = IF DROP M-CALL
  ELSE DUP 3 = IF DROP M-IF
  ELSE 4 = IF 6 SWAP PAIR CODE+ ELSE DROP THEN
  THEN THEN THEN THEN ;
: SEQ ( S -- S )
  G4 IF ELSE 0 X13 NIL? IF X13 DROP ELSE UNCONS ROT SWAP X13 DROP SWAP STEP SEQ THEN THEN ;

\ ---- One residual word, one pass, passes to a fixpoint ----

: UNPACK-KEY ( key -- kid pos args ) VAL UNPAIR SWAP VAL SWAP VAL UNPAIR SWAP VAL SWAP KL>LIST ;
: S-FROM ( G id -- S )
  SWAP NEW-S SWAP X15 DROP OVER X16 DROP SWAP SMEMO-KEY UNPACK-KEY
  PAIR PAIR UNPAIR -ROT X11 DROP SWAP UNPAIR -ROT X10 DROP SWAP X18 DROP
  SG7 SWAP G10 ROT SWAP DROPN X3 DROP
  SG6 X14 DROP ;
: SH2* ( l -- l ) NIL? IF ELSE UNCONS SWAP UNPAIR JOIN-SK SWAP SH2* CONS THEN ;
: JOINSH ( a b -- sh ) ZIP SH2* ;
: SET-SHAPE ( S sh -- S ) OVER G16 NIP SWAP PAIR SWAP 0 X15 ROT UNPAIR MEMO-SETSH 1 X2 DROP X15 DROP ;
: MKDEF ( S n -- G )
  OVER G17 NIP SWAP PAIR SWAP NIL X2 ROT SWAP PAIR OVER G16 NIP SWAP PAIR
  SWAP 0 X15 NIP 0 X1 ROT SWAP CONS X1 DROP ;
: LIVE-END ( S -- G )
  G11 SGET-OUTS X18 DROP
  AOUTS SKEL-ALL GEN-SH OVER G16 NIP ROT SWAP SMEMO-SHAPE PAIR SWAP DROP ROT SWAP UNPAIR
  SWAP IF OVER OVER JOINSH GEN-SH ROT DROP ROT SWAP TRICK-S ROT OVER SWAP SKLIST= 0=
  ELSE DROP 1 THEN
  IF SWAP OVER SET-SHAPE SWAP THEN
  SWAP AOUTS ROT LIFT NIL SWAP SETTLE MKDEF ;
: END-SPEC ( S -- G ) G4 IF 0 X15 NIP 1 X3 DROP ELSE LIVE-END THEN ;
: SMID ( S -- S mid ) SG9 UNPAIR NIP UNPAIR NIP UNPAIR NIP ;
\ Specialize S as word c (static): its body, then the walk.
: SPEC-C ( S c -- G )
  SWAP OVER X11 DROP SWAP SGET-BI ROT 0 X18 ROT SH-TRICK REV INST-ALL
  G1 LEN X17 DROP SWAP X13 DROP SEQ END-SPEC ;
\ The Trick: wid is a point's callee or MAIN; find which, and specialize with it static.
: TRICK-W ( S pts -- G )
  NIL? IF DROP SMID SPEC-C
  ELSE UNCONS SWAP UNPAIR NIP ROT G11 ROT DUP ROT =
    IF ROT DROP SPEC-C ELSE DROP SWAP TRICK-W THEN
  THEN ;
: SPEC-W ( S -- G ) G14 TRICK-W ;
: PASS-LOOP ( G id -- G )
  OVER G8 NIP IF DROP
  ELSE OVER G5 NIP OVER SWAP < IF DUP ROT SWAP S-FROM SPEC-W SWAP 1 + PASS-LOOP ELSE DROP THEN
  THEN ;
\ Passes until nothing changes; a refusal stops them, and so does the 30th pass (err 4).
: DRIVE ( G n -- G )
  SWAP 0 X2 DROP 0 X3 DROP NIL X1 DROP 0 PASS-LOOP
  G8 IF NIP
  ELSE G2 SWAP G3 ROT + IF SWAP 1 - DUP IF DRIVE ELSE DROP 4 X8 DROP THEN ELSE NIP THEN
  THEN ;

\ ---- Printing the residual program ----

: PRIM-NAME ( k -- l )
  DUP 6 = IF DROP S-DUP ELSE DUP 7 = IF DROP S-DROP ELSE DUP 8 = IF DROP S-SWAP
  ELSE DUP 9 = IF DROP S-OVER ELSE DUP 10 = IF DROP S-ROT ELSE DUP 11 = IF DROP S-PLUS
  ELSE DUP 12 = IF DROP S-MINUS ELSE DUP 13 = IF DROP S-STAR ELSE DUP 14 = IF DROP S-EQ
  ELSE DUP 15 = IF DROP S-LT ELSE DUP 16 = IF DROP S-DIVMOD ELSE DUP 17 = IF DROP S-PAIR
  ELSE DUP 18 = IF DROP S-UNPAIR ELSE 19 = IF S-KEY ELSE S-EMIT
  THEN THEN THEN THEN THEN THEN THEN THEN THEN THEN THEN THEN THEN THEN ;
: .NAME ( id -- ) DUP 0= IF DROP S-MAIN .STR ELSE 88 EMIT . THEN ;
: .XS ( n -- ) DUP 0= IF DROP ELSE 120 EMIT SP 1 - .XS THEN ;
: .EFF ( np n -- ) 40 EMIT SP SWAP .XS 45 EMIT 45 EMIT SP .XS 41 EMIT ;
: .TOK ( tok -- )
  UNPAIR SWAP
  DUP 0 = IF DROP . ELSE DUP 1 = IF DROP PRIM-NAME .STR ELSE DUP 2 = IF DROP .NAME
  ELSE DUP 3 = IF DROP DROP S-IF .STR ELSE DUP 4 = IF DROP DROP S-ELSE .STR
  ELSE 5 = IF DROP S-THEN .STR ELSE 46 EMIT 34 EMIT SP .STR 34 EMIT
  THEN THEN THEN THEN THEN THEN ;
: .DEFER ( def -- ) ." DEFER " UNPAIR SWAP .NAME SP UNPAIR DROP UNPAIR .EFF NL ;
\ The code, kept newest first, printed oldest first without reversing it (a list of unknown
\ length, to a mix specializing this one, is then walked once, not reversed into a growing one).
: .RCODE ( l -- ) NIL? IF DROP ELSE UNCONS .RCODE .TOK SP THEN ;
: .DEF ( def -- ) ." : " UNPAIR SWAP .NAME SP UNPAIR SWAP UNPAIR .EFF SP .RCODE 59 EMIT NL ;
: .DEFERS ( l -- ) NIL? IF DROP ELSE UNCONS SWAP .DEFER .DEFERS THEN ;
: .DEFS ( l -- ) NIL? IF DROP ELSE UNCONS SWAP .DEF .DEFS THEN ;
: .ERRMSG ( e -- )
  DUP 1 = IF DROP ." more than 2000 nested unfoldings (static recursion that does not end?)"
  ELSE DUP 2 = IF DROP ." a call to a word that is declared but never defined"
  ELSE DUP 3 = IF DROP ." more than 256 residual words (static data that grows under dynamic control?)"
  ELSE DUP 4 = IF DROP ." no fixpoint after 30 passes"
  ELSE 5 = IF ." more than 200 nested unfoldings under dynamic control (a recursive word missing from the specialization points?)"
  ELSE ." static structure (tag 5) placed in residual code"
  THEN THEN THEN THEN THEN ;
: PRINT ( G -- ) G8 DUP IF ." // error: mix: " .ERRMSG NL DROP ELSE DROP G1 NIP DUP .DEFERS .DEFS THEN ;

\ ---- Main ----

\ As tsk.fs's (they sit in the part build.sh leaves out).
: MAIN? ( A -- A f ) TL1@ S-MAIN SWAP FIND NIP ;
: NOMAIN ( mode defs A -- mode defs A ) MAIN? IF ELSE ." // error: no MAIN" NL ROT 2 + -ROT THEN ;

\ The points, pairs of names up to ; (f = 0 if the input ends first or a pair is cut short).
: RD-POINTS ( acc -- acc f )
  NEXT NIL? IF DROP 0
  ELSE S-SEMI TOK= IF DROP 1
    ELSE NEXT NIL? IF DROP DROP 0 ELSE S-SEMI TOK= IF DROP DROP 0
      ELSE PAIR SWAP CONS RD-POINTS THEN THEN
    THEN
  THEN ;
: FOUND? ( d tok -- d f ) OVER FIND NIP ;
\ Are both names of every point defined?
: CHECK-PTS ( d l -- d f )
  NIL? IF DROP 1
  ELSE UNCONS -ROT UNPAIR SWAP ROT SWAP FOUND? ROT SWAP -ROT FOUND? ROT * ROT SWAP
    IF CHECK-PTS ELSE DROP 0 THEN
  THEN ;
: ID-BY-NAME ( d tok -- d id ) OVER FIND DROP ID-OF ;
: RES1 ( d p -- d ip ) UNPAIR -ROT ID-BY-NAME ROT ROT SWAP ID-BY-NAME ROT SWAP PAIR ;
: RESOLVE ( d l -- d l ) NIL? IF ELSE UNCONS -ROT RES1 ROT ROT SWAP RESOLVE ROT SWAP CONS THEN ;
\ omix: the input's own reversal, so that an outer mix's division can name it alone.
: REVONTO-IN ( acc l -- l ) NIL? IF DROP ELSE UNCONS -ROT SWAP CONS SWAP REVONTO-IN THEN ;
: READ-ALL ( acc -- l ) KEY EOF? IF DROP NIL SWAP REVONTO-IN ELSE SWAP CONS READ-ALL THEN ;
: ROOTMEMO ( mid -- memo ) MK-S 0 MK-S 0 MK-S MK-P MK-P 0 NIL PAIR PAIR 0 SWAP PAIR S1 ;
: MK-G ( defs ids mid inpsk -- G )
  UNPAIR 0 PAIR 0 SWAP PAIR PAIR ROT SWAP PAIR 1 SWAP PAIR ROT SWAP PAIR 0 SWAP PAIR 0 SWAP PAIR NIL SWAP PAIR
  SWAP ROOTMEMO SWAP PAIR ;
: S-SKEY ( -- l ) 83 75 69 89 S4 ;
: SKEY-ID ( d -- d id ) S-SKEY FOUND? IF S-SKEY ID-BY-NAME ELSE 4294967295 THEN ;
: S-SNUM ( -- l ) 83 78 85 77 S4 ;
: SNUM-ID ( d -- d id ) S-SNUM FOUND? IF S-SNUM ID-BY-NAME ELSE 4294967295 THEN ;
: S-SRAW ( -- l ) 83 82 65 87 S4 ;
: SRAW-ID ( d -- d id ) S-SRAW FOUND? IF S-SRAW ID-BY-NAME ELSE 4294967295 THEN ;
: ANN-IDS ( d -- d ids ) SKEY-ID SWAP SNUM-ID SWAP SRAW-ID SWAP S-MAIN ID-BY-NAME ROT SWAP PAIR ROT SWAP PAIR ROT SWAP PAIR ;
: MIX-GO ( pts defs A -- )
  SWAP DEFS>TRIE SWAP UNPAIR NIP ROT DUP ROT SWAP CHECK-PTS
  IF SWAP RESOLVE SWAP ANN-IDS SWAP S-MAIN ID-BY-NAME NIP NIL READ-ALL ROT PAIR MK-G 30 DRIVE PRINT
  ELSE ." // error: mix: a specialization point names an unknown word" NL DROP DROP DROP THEN ;
: MAIN ( -- )
  NIL RD-POINTS
  IF 0 NIL 0 0 NIL PAIR PTOP NIP NOMAIN ROT 2 /MOD IF DROP DROP DROP DROP ELSE DROP MIX-GO THEN
  ELSE DROP ." // error: mix: the specialization points must be pairs of names, ending with ;" NL THEN ;
