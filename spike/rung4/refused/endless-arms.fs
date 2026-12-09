\ // error: `L2` would be unfolded for ever: no static IF ends the loop, and no word on it is a memo point
\ Both arms of a dynamic IF loop: the word named is the one in the second.
: L1 ( -- ) KEY IF 65 EMIT L1 THEN ;
: L2 ( -- ) KEY IF 66 EMIT L2 THEN ;
: MAIN ( -- ) KEY IF L1 ELSE L2 THEN ;
