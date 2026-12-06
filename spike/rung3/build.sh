#!/bin/sh
# Build out/mix-full.fs: tsk.fs's front end (everything before "Compiling everything")
# followed by mix.fs; then compile it with boot/tsk.iv to out/mix.iv.
set -eu
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
mkdir -p out
sed '/^\\ ---- Compiling everything/,$d' ../../tsk.fs > out/mix-full.fs
cat mix.fs >> out/mix-full.fs
"$IVM" run --no-stats ../../boot/tsk.iv < out/mix-full.fs > out/mix.iv
if grep '^//' out/mix.iv; then exit 1; fi
echo "built out/mix.iv ($(wc -c < out/mix.iv) bytes)"
