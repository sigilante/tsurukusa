# Rung 2, step 1: the bar, set by hand

*2026-12-04. Before writing `mix`, count what its output could cost. FIB(20), `ivm run -d`,
Vine cf0c325.*

| Program | Interactions | × tsk(FIB) | Depth |
|---|---|---|---|
| `fib20.fs` compiled by `boot/tsk.iv` | 350,327 | 1 | 246 |
| `fib20-r2.fs`: the interpreter specialized by hand, stack kept as a run-time list | 6,304,571 | 18 | 383,143 |
| `fib20.fs` run by the rung-1 interpreter (`RUN`) | 69,094,443 | 197 | 11,514,491 |

The interpreter's own parse of `fib20.fs` costs 130,157 of its 69.1M (measured with `MAIN`'s
body emptied).

What the rows say:

- **The program text and the dispatch are worth 11×.** `fib20-r2.fs` is what a specializer
  produces if it splits the interpreter's state `N = (stack . (items . defs))` at the top
  but keeps the object stack whole: `items` and `defs` are static and vanish, along with the
  dispatch on item codes, but every primitive still pops and pushes a list.
- **The object stack is worth the other 18×, and all the parallelism.** Because the list is
  threaded through every step, depth grows from 246 to 383K. The interpreter's depth, 11.5M,
  is nearly its whole run.
- **Split fully, the residual is FIB.** L0's stack effects are static, so at each point the
  interpreter's stack has a known depth and slot k of the object stack can become slot k of
  the residual's stack. Each primitive the interpreter applies to the object stack then
  becomes the same primitive in the residual, and the residual's shuffles are FIB's own. So
  for this interpreter, an L0 residual needs no stack scheduling, and the Jones test can be
  the strict one: the residual is FIB up to renaming (1×). This is the claim step 2 tests.

The I/O channel is not in `N`: the number domain calls `EMIT` and `KEY` directly, so the
residual does not thread it.

# Rung 2, step 2: a specializer that meets the bar (prototype, in Python)

*2026-12-04. `mix.py` is scaffolding, like the Vine seed: it settles the algorithm before
`mix` is written in L0. Counts are `ivm run -d`, Vine cf0c325.*

`toyi.fs` is a toy interpreter in L0, with the rung-1 representations (lists of tagged
items, `defs`, the object stack as a list) and the primitives other than `PAIR`, `UNPAIR`,
`KEY` and `."`. `quote.py` turns a program into an L0 word that builds it as data.
`mix.py PROGRAM ENTRY 1` specializes `ENTRY` with its one input unknown, and writes the
residual L0 program. `run.sh` regenerates the table (outputs in `out/`).

| Program (`E` on 20; counter on 7) | Compiled directly | Toy interpreter | Residual of `mix` |
|---|---|---|---|
| `cases/fib.fs`: FIB and a decimal printer | 350,330 | 67,635,520 | **350,330** |
| `cases/evenodd.fs`: mutual recursion | 643 | 119,006 | **559** |
| `cases/sumsq.fs`: recursion and a helper | 550 | 121,789 | **470** |
| `cases/rotover.fs`: `ROT`, `OVER` | 84 | 18,715 | **69** |
| `cases/counter.fs`: a static counter that grows | 158 | 27,077 | no residual: generalization needed |

Every residual prints what the program prints. On FIB it is the program itself: `EVAL-0` is
FIB token for token apart from a `SWAP SWAP`, which costs nothing, and `EVAL-1` is `.`. Its
interaction count and depth (247) equal the direct compile's: Jones-optimal on this example.
The other residuals cost less than the direct compile because `mix` also inlines the
non-recursive words and folds constants.

How `mix.py` works (online, polyvariant):

- **Values** are static numbers, static pairs of values, or dynamic slots. Pairs are
  partially static: the interpreter's object stack is a static spine with dynamic leaves, so
  its `PAIR`/`UNPAIR` traffic costs nothing in the residual.
- **Calls are unfolded**, unless the same word with the same static skeleton of inputs is
  already being unfolded; then that key becomes a residual word and the run restarts. The
  residual words' output shapes are found by iterating to a fixpoint.
- **An IF on a dynamic flag** becomes a residual IF; each arm is specialized with the rest
  of the word's body, and the two are joined at the word's end (differing statics are lifted
  to dynamic values).
- **The residual stack is tracked slot by slot.** An operand is brought to the top when it
  is used: by `SWAP`/`ROT`, which cost nothing in a net, or deeper by a roll built from
  `PAIR`/`UNPAIR`. A slot still referenced is copied; a slot no longer referenced is dropped.
  Step 1's worry about stack scheduling did not arise.

What this does not show yet:

- **The interpreter was adapted to the specializer.** The toy's call hands the callee only
  the items its effect declares (`TAKE-N`, `CONCAT`). The rung-1 interpreter passes the whole
  stack, so its depth grows with recursion and every call would have a new key. Rewriting
  the interpreter like this (a binding-time improvement) is standard practice.
- **Generalization.** `counter.fs` keeps a counter that is static and grows, so every call
  has a new key and unfolding does not stop. The guard reports it; nothing generalizes.
- **Unchecked input.** `mix` assumes the program's effects are right: its joins rely on
  them. Two of my test programs had effect errors that only `tsk`'s checker caught. `mix`
  should run only on checked programs.
- **`mix` is in Python.** The rung's claim is a specializer written in L0.
- **The subject is the toy, not the rung-1 interpreter** (no `PAIR`, `UNPAIR`, `KEY` or
  `."` in the interpreted program).
