#!/bin/sh
# Net reduction with open ports (README, "Net reduction with an open port"). Needs IVM and
# inets (INETS, default ~/Code/inets/src).
set -eu
cd "$(dirname "$0")"
IVM=${IVM:-ivm}
export PYTHONPATH=${INETS:-$HOME/Code/inets/src}
mkdir -p ../out/netpe
"$IVM" run --no-stats ../../../boot/tsk.iv < micro3.fs > ../out/netpe/micro3.iv
echo "== ivm run (n = 3): $("$IVM" run --no-stats ../out/netpe/micro3.iv)"
echo "== SPEC (P RUNP), n free"; python3 openport.py ../out/netpe/micro3.iv tsk:w6
echo "== SPECP (P RUNP .), n free"; python3 openport.py ../out/netpe/micro3.iv tsk:w8
echo "== RUNP, program and n free"; python3 openport.py ../out/netpe/micro3.iv tsk:w4 2
printf 'iv:main {\n  ^ = ivm:x(io0 io1)\n  io0 = io1\n  w1 = ivm:n32#3\n}\n' > ../out/netpe/dangle.iv
echo "== ivm run on a net with an unconnected wire:"
"$IVM" run ../out/netpe/dangle.iv 2>&1 | grep -o 'DisconnectedWire[^ ]*' || true
