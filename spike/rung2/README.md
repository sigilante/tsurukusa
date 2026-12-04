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

# The cases

Each program in `cases/` defines `E ( n -- )`; `run.sh` runs it on n = 20 (7 for the last
three), either as `MAIN ( -- ) n E 10 EMIT` or, for the rung-1 interpreter, reading n from
the input (`READ`, added by `run.sh`).

| Case | What it tests |
|---|---|
| `fib.fs` | Non-tail double recursion (FIB) and a recursive decimal printer `.` |
| `fibread.fs` | FIB on a number read from the input; the subject of `mix(tsk.fs, source)` |
| `evenodd.fs` | Mutual recursion through `DEFER` |
| `sumsq.fs` | Non-tail recursion with a helper word that should be inlined |
| `rotover.fs` | `ROT`/`OVER` on static and dynamic values; constant folding |
| `counter.fs` | A static counter that grows under dynamic control: must generalize |
| `counters.fs` | Two growing counters, one stepped by a computed amount: must generalize |
| `twins.fs` | Two words of one shape, differing only in literals: must not generalize |

All counts in the tables are `Total` interactions reported by `ivm run -d`: the net rewrites
annihilate, commute, copy and erase, plus the IVM's graft (expanding a named net, i.e. a
call) and extrinsic (a host operation: 32-bit arithmetic and I/O) steps.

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

# Rung 2, step 3: generalization, and the rung-1 interpreter as the subject

*2026-12-05. `mix.py` still in Python. `run.sh` regenerates both tables.*

## Generalization

Recursion under static control is unfolded: it ends by itself (a parser's loops, `LOOK`,
`SPLITN`). A call is generalized only when it is reached through a dynamic IF from an
ancestor call of the same word whose static data has the same structure, and the two
differ only in numbers that static arithmetic computed *inside a dynamic IF* (tagged `C`).
Those numbers become dynamic, the generalized key becomes a residual word, and the run
restarts.

The tag is what keeps the interpreted program static. Every number in `tsk`'s parsed
program, its literals and word ids among them, is computed by the parser, but the parser
runs before any dynamic IF, so none of them is tagged. A counter in the interpreted loop is
incremented inside one, so it is.

Two rules failed first, and the cases that showed it are in `cases/`:

- *Only computed numbers generalize* (any static arithmetic): would generalize the parsed
  program, whose numbers are all computed.
- *Three distinct keys of the same shape*: `evenodd` meets `RUN`'s call of `E`, `EVEN?`'s
  call of `ODD?` and `ODD?`'s call of `EVEN?`, three keys of one shape, before any repeats,
  and the word ids were generalized. A cycle through k words of one shape beats any count.

`twins.fs` (two words of one shape, differing only in literals, calling each other) checks
that the program is not generalized; `counter.fs` and `counters.fs` check that counters are.

## The rung-1 interpreter

`tsk.fs`'s number domain now hands a callee only the items its effect takes (`N-CALL`:
`N-INS`, `N-SPLIT`, `N-RUN`, `N-JOIN`), the change made in the toy. All tests pass, the
fixpoint holds, and interpreter mode still matches the compiled program on every test.
Costs: self-compilation 120.9M interactions (from 114.2M: more code to compile); the
interpreter on `tests/fib.fs` 83.0M (from 69.8M: every call now splits and joins the
stack).

`mix.py ../../tsk.fs MAIN 0 STATIC` specializes the whole of `tsk.fs`, with `STATIC` (the
program's source followed by `RUN`) as the first part of its input and the rest of the input
dynamic. Parsing, checking and the dispatch all happen at specialization time; what is left
is the program. That is the first projection: `mix(interpreter, source) = executable`.

| Case (n read from input) | Compiled directly | `tsk.fs` interpreting | `mix(tsk.fs, source)` |
|---|---|---|---|
| fib (n = 20) | 350,385 | 92,132,616 | **350,378** |
| evenodd | 698 | 410,972 | **607** |
| sumsq | 605 | 423,241 | **518** |
| rotover | 139 | 276,165 | **117** |
| counter (n = 7) | 194 | 226,100 | **187** |
| counters (n = 7) | 425 | 402,684 | **369** |
| twins (n = 7) | 155 | 253,660 | **136** |

Every residual prints what the program prints and costs no more than the direct compile.
For fib the residual is the source program: `EVAL-2` is FIB, `EVAL-3` is `.`, `EVAL-1` is
`READ`, with `READ`'s first step unrolled into `MAIN`. Each run of `mix` on `tsk.fs` takes
about 1.6 s and 50 MB. Generalization fires on `counter` and `counters` only.

What is still open: `mix` is in Python. Not covered by the cases: `PAIR`/`UNPAIR` in the
interpreted program on data that is partly dynamic, `."`, and residual words that would
read static input (refused, with a message). The comparison is on these seven programs.
