\ Static data that grows in structure under dynamic control: s gains one PAIR per step.
\ mix cannot generalize structure, so it must refuse ("grows in structure"), not loop.
\ (From the Gnome's review, 2026-12-05.)
: G ( n s -- ) OVER 0 = IF DROP DROP ELSE SWAP 1 - SWAP 1 PAIR 65 EMIT G THEN ;
: E ( n -- ) 0 G ;
