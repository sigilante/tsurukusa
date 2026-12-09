\ // error: `MAIN` would be unfolded for ever: no static IF ends the loop, and no word on it is a memo point
\ MAIN cannot be a memo point: its body must go into a word that can.
: MAIN ( -- ) KEY IF 65 EMIT MAIN THEN ;
