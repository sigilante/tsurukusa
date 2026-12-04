\ KEY in several places, as the program's own dynamic input. (After the Gnome's review: its
\ residuals cost 1-2 interactions more than direct, which was run.sh's wrapper MAIN calling
\ MAIN-0; run.sh now renames MAIN-0 to MAIN.)
: . ( n -- ) DUP 10 < IF 48 + EMIT ELSE 10 /MOD . 48 + EMIT THEN ;
: E ( n -- ) KEY KEY + + . KEY DUP 65 < IF DROP 1 ELSE . 2 THEN . ;
