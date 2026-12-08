\ spec: 
\ static: 73
\ dynamic: x
: SKEY ( -- c ) KEY ;
: D ( n -- ) 48 + EMIT ;
: MAIN ( -- )
  SKEY 48 - SKEY 48 - OVER OVER < D OVER OVER SWAP < D OVER OVER = D
  OVER OVER + 10 /MOD D D OVER OVER * 10 /MOD D D - 7 /MOD DROP D KEY EMIT ;
