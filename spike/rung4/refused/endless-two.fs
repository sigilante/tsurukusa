\ // error: `A` would be unfolded for ever: no static IF ends the loop, and no word on it is a memo point
\ spec: P
\ A and B call each other from both arms of a static IF. P is a memo point, and W ends by one arm: neither is named.
: SKEY ( -- c ) KEY ;
DEFER B ( s -- )
: P ( x -- ) DUP IF EMIT KEY P ELSE DROP THEN ;
: W ( s -- ) DUP IF 1 - W ELSE DROP THEN ;
: A ( s -- ) KEY P DUP W KEY IF DUP IF 1 - B ELSE B THEN ELSE DROP THEN ;
: B ( s -- ) KEY IF A ELSE W THEN ;
: MAIN ( -- ) SKEY 48 - DUP W IF 3 A ELSE KEY P THEN ;
