#!/bin/sh
# Write cases/*.txt and cases-x/*.txt from cases.txt (the program text toyra-nc.fs reads).
set -eu
cd "$(dirname "$0")"
grep -v '^#' cases.txt | while read -r dir name src; do
  mkdir -p "$dir"
  python3 progtext0.py "$src" > "$dir/$name.txt"
done
