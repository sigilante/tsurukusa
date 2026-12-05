\ micro.fs: the smallest subject for the second projection (rung 3, step 3).
\ The program is text, read with KEY up to ; : i adds 1, d doubles, s squares, anything
\ else subtracts 1. It runs on n, read after the program. As mix.fs's static input, the
\ program text is static and n dynamic: mix.fs specializing micro.fs to a program compiles
\ it, and mix.py specializing mix.fs to micro.fs (the text dynamic) would make a compiler
\ (it does not finish: README, step 3; micro2.fs, step 3b, is the subject that works).
\ The program is kept as one number, its operations as digits in base 5 (so at most 13):
\ a list, whose length the text decides, defeats mix.py's generalization (README, step 3).
: READ ( n -- n ) KEY DUP 48 < IF DROP ELSE 48 - SWAP 10 * + READ THEN ;
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: CODE ( c -- k ) DUP 105 = IF DROP 1 ELSE DUP 100 = IF DROP 2 ELSE 115 = IF 3 ELSE 4 THEN THEN THEN ;
: OP ( n k -- n )
  DUP 1 = IF DROP 1 + ELSE DUP 2 = IF DROP 2 * ELSE 3 = IF DUP * ELSE 1 - THEN THEN THEN ;
: PROG ( p -- p ) KEY DUP 59 = IF DROP ELSE CODE SWAP 5 * + PROG THEN ;
\ Run the operations before the last first, then the last.
: RUNP ( n p -- n ) DUP 0 = IF DROP ELSE 5 /MOD ROT SWAP RUNP SWAP OP THEN ;
: MAIN ( -- ) 0 PROG 0 READ SWAP RUNP . 10 EMIT ;
