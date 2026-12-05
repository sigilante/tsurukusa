"""Reduce one compiled L0 word with its inputs left as free ports, and print the normal form.

Usage: python3 openport.py NET.iv WORD [DEPTH]

NET.iv is the L0 compiler's output (boot/tsk.iv); WORD is a net name such as tsk:w6. The
word is called with an io port and DEPTH stack items (default 1), all free, and reduced with
inets (~/Code/inets/src on PYTHONPATH), which follows the IVM's rules but, unlike `ivm run`,
accepts free ports and prints the net it ends with. Free ports: io, s1 (top of stack), s2,
...; io_ and out on the output side. See README, "Net reduction with an open port".
"""
import re
import sys

from inets import bundled, ivy, text
from inets.ivm import IvmHost
from inets.net import Net

src, word = sys.argv[1], sys.argv[2]
depth = int(sys.argv[3]) if len(sys.argv) > 3 else 1
net = Net(bundled("ivm"), IvmHost(ivy.read(open(src).read())))
free = {"io": net.free()}
for i in range(1, depth + 1):
    free[f"s{i}"] = net.free()
free["io_"], free["out"] = net.free(), net.free()
# The stack nests top first, the bottom item bare: x(s1 x(s2 s3)).
stack = free[f"s{depth}"]
for i in range(depth - 1, 0, -1):
    stack = net.make("comb", free[f"s{i}"], stack, param=0)
arg = net.make("comb", net.make("comb", free["io"], stack, param=0),
               net.make("comb", free["io_"], free["out"], param=0), param=0)
net.wire(net.make("graft", param=word), arg)
r = net.reduce("stack", 0, 10 ** 6)
print(f"# {r.reason}, {r.interactions} interactions, flags {sorted(net.flags)}")
out = text.write(net, free)
out = re.sub(r"Fn\(name='([^']*)'[^)]*\)", r"\1", out)
out = re.sub(r"Value\(type='n32', data=(\d+), copy=True\)", r"\1", out)
out = re.sub(r"Value\(type='branch', data=\(([^)]*)\), copy=True\)", r"[\1]", out)
print(out.replace("; ", "\n"))
