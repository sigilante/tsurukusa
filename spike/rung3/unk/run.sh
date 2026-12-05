#!/bin/sh
# Step 3c: the second projection with the program's length unknown (README). Three runs of
# mix.py on mix.fs and micro2.fs, capped (20, 10 and 15 minutes), then mix.fs alone on
# micro2.fs with no program. Needs IVM, gtimeout, out/mix-full.fs and out/mix.iv (./build.sh).
set -u
cd "$(dirname "$0")/.."
IVM=${IVM:-ivm}
O=out/unk
mkdir -p $O
{ echo 'READ READ . . ;'; cat micro2.fs; echo RUN; } > $O/static.txt
probe() {  # name cap env...
  n=$1 cap=$2; shift 2
  env "$@" MIX_JOIN_SHARE=1 MIX_TRACE=1 gtimeout $cap \
    python3 ../rung2/mix.py out/mix-full.fs MAIN 0 $O/static.txt > $O/$n.fs 2> $O/$n.err
  echo "== $n ($*): exit $?, $(wc -c < $O/$n.fs) bytes out"
  grep 'new key' $O/$n.err | cut -c1-160
  grep '^trace: t' $O/$n.err | tail -1 | cut -c1-200
}
probe a 1200
probe b 600 MIX_GEN_STRUCT=1
probe c 900 MIX_GEN_STRUCT=20
echo "== mix.fs on micro2.fs, no program:"
"$IVM" run -d out/mix.iv < $O/static.txt 2> $O/inner.st
awk '/Total/ {print "interactions", $2}' $O/inner.st
