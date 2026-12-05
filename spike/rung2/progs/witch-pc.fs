\ A two-instruction interpreter with a numeric program counter.
\ op at pc 0: n := n-1, halt if n was 0, else pc+1.  op at pc 1: emit A, pc-1.
: STEP ( n pc -- ) DUP 0 = IF DROP DUP 0 = IF DROP ELSE 1 - 0 1 + STEP THEN ELSE DROP 65 EMIT 1 1 - STEP THEN ;
: MAIN ( -- ) KEY 48 - 0 STEP 10 EMIT ;
