\ // error: a word has a DEFER but no definition, or more than 8 inputs or outputs
\ bta.py takes this one.
: W ( a b c d e f g h i -- ) DROP DROP DROP DROP DROP DROP DROP DROP DROP ;
: MAIN ( -- ) 1 2 3 4 5 6 7 8 9 W ;
