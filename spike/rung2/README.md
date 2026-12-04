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
