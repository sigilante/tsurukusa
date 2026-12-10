"""Run SKIlark's command line with a larger contraction budget.

SKIlark gives each reduction call (a stretch between two I/O stops, or a
read of a result) at most skilark.STEPS contractions (5,000,000), and has
no flag to change it.  This sets it from the first argument, then runs
``python3 -m skilark`` with the rest.  Run it from a SKIlark checkout:

    python3 steps.py 50000000 --form interpreted "PROGRAM" < input
"""
import os
import sys

sys.path.insert(0, os.getcwd())
import skilark
from skilark import __main__ as cli

n, old = int(sys.argv.pop(1)), skilark.STEPS
skilark.STEPS = n                      # read at call time by every peel
for f in (skilark.Run.drive, skilark.Run.run):
    d = list(f.__defaults__)           # max_steps defaults were bound at import
    assert d.count(old) == 1, f"{f.__qualname__} defaults {d}: SKIlark changed; update steps.py"
    d[d.index(old)] = n
    f.__defaults__ = tuple(d)
sys.exit(cli.main())
