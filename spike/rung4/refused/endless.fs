\ // error: `L` would be unfolded for ever: no static IF ends the loop, and no word on it is a memo point
: L ( x -- ) DUP IF EMIT KEY L ELSE DROP THEN ;
: OUT ( x -- ) L 10 EMIT ;
: MAIN ( -- ) KEY OUT ;
