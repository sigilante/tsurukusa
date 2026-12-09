\ // error: `L` would be unfolded for ever: no static IF ends the loop, and no word on it is a memo point
\ The constant 0 rules L out, and the specializer would end. It is refused all the same.
: L ( x -- ) IF KEY L THEN ;
: MAIN ( -- ) 0 IF KEY L ELSE 65 EMIT THEN ;
