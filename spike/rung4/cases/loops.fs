\ spec: LOOP,EXEC
\ static: +[-]d;
\ dynamic: 3
\ ops: + - d(double) s(square) k(acc += KEY-48) p(emit acc+65) [ body ] (while acc != 0)
: NIL ( -- l ) 0 0 PAIR 0 SWAP PAIR ;
: CONS ( h t -- l ) PAIR 1 SWAP PAIR ;
: NIL? ( l -- l f ) UNPAIR OVER 0 = ROT ROT PAIR SWAP ;
: UNCONS ( l -- h t ) UNPAIR SWAP DROP UNPAIR ;
: SKEY ( -- c ) KEY ;
\ reverse l onto acc
: REVONTO ( acc l -- l ) NIL? IF DROP ELSE UNCONS ROT ROT SWAP CONS SWAP REVONTO THEN ;
\ read items until ] or ; ; the reversed list is returned with the terminator
: PARSE ( l -- l c )
  SKEY DUP 59 = OVER 93 = + IF
  ELSE DUP 91 = IF DROP NIL PARSE DROP NIL SWAP REVONTO 1 SWAP PAIR SWAP CONS PARSE
  ELSE 0 SWAP PAIR SWAP CONS PARSE THEN THEN ;
: OP ( acc c -- acc )
  DUP 43 = IF DROP 1 +
  ELSE DUP 45 = IF DROP 1 -
  ELSE DUP 100 = IF DROP DUP +
  ELSE DUP 115 = IF DROP DUP *
  ELSE DUP 107 = IF DROP KEY 48 - +
  ELSE DUP 112 = IF DROP DUP 65 + EMIT
  ELSE DROP THEN THEN THEN THEN THEN THEN ;
DEFER EXEC ( x x -- x )
: LOOP ( b acc -- b acc ) DUP 0 = IF ELSE OVER SWAP EXEC LOOP THEN ;
: ITEM ( acc it -- acc ) UNPAIR SWAP IF SWAP LOOP SWAP DROP ELSE OP THEN ;
: EXEC ( prog acc -- acc ) SWAP NIL? IF DROP ELSE UNCONS ROT ROT ITEM EXEC THEN ;
: MAIN ( -- ) NIL PARSE DROP NIL SWAP REVONTO KEY 48 - EXEC DUP 65 + EMIT DROP ;
