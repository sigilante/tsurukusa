\ A dynamic IF whose arms output copies of slots that also lie beneath the IF: settle must
\ leave the kept slots in place at the bottom (rung 3, step 4b: place moved a kept slot with
\ ROT DUP, and the code after the join read the wrong slots). The Gnome's reproduction,
\ with its four inputs made from n: for n = 1, `4 2 1` (the old mix.py gave `3 2 1`).
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: G ( a a -- x x x ) DUP 5 < IF DUP + DUP + DUP ELSE OVER + OVER THEN ;
: E ( n -- ) DUP 1 + DUP 1 + DUP 1 + OVER ROT DUP G DROP DROP DROP DROP . . . ;
