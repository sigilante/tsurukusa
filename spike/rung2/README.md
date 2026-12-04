# Rung 2 spike: a specializer for L0 (prototype, in Python)

*Current state, 2026-12-05. `mix.py` is scaffolding, like the Vine seed: it settles the
algorithm before `mix` is written in L0, which is the rung's claim and is not done. Counts
are the `Total` of `ivm run -d`, Vine cf0c325.*

`mix.py` specializes an L0 program to part of its input. Applied to the rung-1 interpreter
with a program's source as the static part of the input, `mix(tsk.fs, source)`, it gives
back the program: parsing, effect checking and the interpreter's dispatch all happen at
specialization time. That is the first Futamura projection. On the cases below, every
residual prints what the program prints and costs no more interactions than the program
compiled directly.

## Checking it

`IVM=... ./run.sh` (outputs in `out/`, gitignored) runs three parts, compares outputs, prints
each with its interaction count, and exits 1 on any mismatch or unexpected refusal:

1. **toy:** each case compiled directly, run by the toy interpreter (`toyi.fs` + the program
   quoted as data by `quote.py`), and as the residual of `mix(toy, program)`;
2. **tsk:** each case reading n from its input, compiled directly, run by `tsk.fs`'s
   interpreter (source, `RUN`, input), and as the residual of `mix(tsk.fs, source + RUN)`;
3. **tests:** `tests/*.fs` (not `err_*`) through `mix(tsk.fs, source + RUN)`, against the
   golden `NAME.out`. `tests/fib.fs` is skipped: its control is all static, so `mix` would run
   FIB(20) at specialization time (minutes, in Python).

Nothing in CI runs this script yet.

## The cases

Each program in `cases/` defines `E ( n -- )`. Part 1 runs `MAIN ( -- ) n E 10 EMIT`; part 2
adds `READ` and runs `MAIN ( -- ) 0 READ E 10 EMIT` with n (and `AB7`) as input.

| Case | What it tests |
|---|---|
| `fib.fs` | Non-tail double recursion (FIB) and a recursive decimal printer `.` |
| `evenodd.fs` | Mutual recursion through `DEFER` |
| `sumsq.fs` | Non-tail recursion with a helper word that should be inlined |
| `rotover.fs` | `ROT`/`OVER` on static and dynamic values; constant folding |
| `counter.fs` | A static counter that grows under dynamic control: must generalize |
| `counters.fs` | Two growing counters, one stepped by a computed amount: must generalize |
| `twins.fs` | Two words of one shape, differing only in literals: must not generalize |
| `keys.fs` | `KEY` in several places (from the Gnome's review) |
| `grows.fs` | Static data that grows in structure: must be refused, not loop (from the Gnome) |
| `fibread.fs` | A full program reading n; not used by `run.sh` (part 2 builds the same) |

The interaction counts include all six kinds `ivm` reports: the net rewrites annihilate,
commute, copy and erase, and the IVM's graft (expanding a named net: one per call) and
extrinsic (a host operation: 32-bit arithmetic and I/O). For fib the residual and the direct
compile agree in every kind; elsewhere the residual's saving is mostly grafts (see
"Emergent optimizations").

## Results

**Part 2, the rung-1 interpreter** (n = 20; 7 for counter, counters, twins):

| Case | Compiled directly | `tsk.fs` interpreting | `mix(tsk.fs, source)` |
|---|---|---|---|
| fib | 350,385 | 92,132,616 | **350,376** |
| evenodd | 698 | 416,280 | **605** |
| sumsq | 605 | 426,203 | **516** |
| rotover | 139 | 282,005 | **115** |
| counter | 194 | 226,100 | **185** |
| counters | 425 | 402,684 | **367** |
| twins | 155 | 253,660 | **134** |
| keys | 143 | 269,038 | **133** |
| grows | | | refused, as it must be |

**Part 1, the toy interpreter:**

| Case | Compiled directly | Toy interpreter | `mix(toy, program)` |
|---|---|---|---|
| fib | 350,330 | 67,635,520 | **350,330** |
| evenodd | 643 | 119,006 | **559** |
| sumsq | 550 | 121,789 | **470** |
| rotover | 84 | 18,715 | **69** |
| counter | 158 | 27,077 | **158** |
| counters | 389 | 91,343 | **340** |
| twins | 119 | 23,561 | **107** |

(`keys` and `grows` use `KEY` and `PAIR`, which `quote.py` cannot quote for the toy.)

**Part 3:** `cat`, `defer`, `nested`, `sq` and `strings` (which uses `."`) all specialize
through `mix(tsk.fs, source)` and print their golden output.

For fib, the residual is the source program: `EVAL-2` is FIB token for token apart from a
`SWAP SWAP` (free in a net), `EVAL-3` is `.`, `EVAL-1` is `READ`, and `READ`'s first step is
unrolled into `MAIN`. With the toy as subject, the residual equals the direct compile in
interactions (350,330) and depth (247): Jones-optimal on this example. A run of `mix` on
`tsk.fs` takes 1-5 s and 35-110 MB on these cases; the Gnome saw up to 45 s and 400 MB on
programs whose static loops run long (timed on a loaded machine; not confirmed).

The Gnome also ran about 35 further programs through part 2's route and found no wrong
output: `PAIR`/`UNPAIR` on partly dynamic data, `."` in dynamic arms and called words, arms
leaving different statics, nested dynamic IFs, 3 outputs, 20 inputs, `DEFER`, deep and
non-tail recursion, three-way same-shape mutual recursion, `KEY` past end of input. Its
programs are not in this repository.

## How `mix.py` works

Online and polyvariant. The module docstring is the reference; in short:

- **Values** are static numbers, static pairs of values, or dynamic slots. Pairs are
  partially static, so the interpreter's object stack (a static spine with dynamic leaves)
  costs nothing in the residual.
- **Calls are unfolded**, unless the same word with the same static skeleton of inputs (and
  input position) is already being unfolded; that key then becomes a residual word and the
  run restarts. Residual words' output shapes are found by iterating to a fixpoint.
- **An IF on a dynamic flag** becomes a residual IF; each arm is specialized with the rest
  of the word's body, and the two are joined at the word's end (differing statics are lifted
  to dynamic values). Code size therefore doubles with each dynamic IF that follows another
  in one word body: the Angel measured 1.7 KB of residual for 6 such IFs in a row and 106 KB
  for 12.
- **The residual stack is tracked slot by slot.** An operand is brought to the top when it
  is used: by `SWAP`/`ROT`, which cost nothing in a net, or, from below the third slot, by a
  roll built from `PAIR`/`UNPAIR` (one annihilation per level). For fib no roll was needed;
  `counters` needs one (`ROT ROT PAIR SWAP ROT ROT UNPAIR` in its residual) and is still
  cheaper than the direct compile.
- **Static input:** with a file argument, `KEY` returns its characters at specialization
  time, and is residual once they are used up.

## Generalization

Recursion under static control is unfolded: it ends by itself (a parser's loops, `LOOK`,
`SPLITN`). A call is generalized only when it is reached through a dynamic IF from an
ancestor call of the same word whose static data has the same structure, and every number
in which the two keys differ is a counter on at least one side: computed by static
arithmetic *inside a dynamic IF* (tagged `C`). Those numbers become dynamic, the
generalized key becomes a residual word, and the run restarts. "Reached through a dynamic
IF" means the ancestor was entered outside the IF the call is in; the innermost such
ancestor is used. The tag stays with a number wherever it is copied; keys compare numbers by
value, ignoring it. "At least one side" covers a counter whose first step is taken before
the first dynamic IF.

The tag is what keeps the interpreted program static. Every number in `tsk`'s parsed
program, literals and word ids among them, is computed by the parser, but the parser runs
before any dynamic IF, so none of them is tagged, and two program numbers differ only as
untagged against untagged.

Two rules failed first:

- *Only computed numbers generalize* (any static arithmetic): would generalize the parsed
  program, whose numbers are all computed.
- *Three distinct keys of the same shape*: `evenodd` meets `RUN`'s call of `E`, `EVEN?`'s
  call of `ODD?` and `ODD?`'s call of `EVEN?`, three keys of one shape, before any repeats,
  and the word ids were generalized. A cycle through k words of one shape beats any count.

**Structure is not generalized.** Static data that grows in structure (`grows.fs`: a pair
nested one level deeper per step) would make every key new. `mix` refuses once one word has
more than 1000 nested unfoldings under dynamic control. A homeomorphic-embedding test was
tried first; used to refuse rather than to generalize, it fired on every case, since a small
key embeds in almost any larger one.

## The change to the rung-1 interpreter

`tsk.fs`'s number domain hands a callee only the items its effect takes (`N-CALL`: `N-INS`,
`N-SPLIT`, `N-RUN`, `N-JOIN`), as the toy does. Without it the stack a callee sees grows
with recursion depth, and every recursive call has a new key. Rewriting an interpreter for
its specializer (a binding-time improvement) is standard practice.

`boot/tsk.iv` was rebuilt by the seed. All tests pass, the compiled fixpoint holds
(`tests/boot.sh`), and interpreter mode matches the compiled program on every test. The
interpreted-compiler fixpoint (the interpreter compiling `tsk.fs`, LADDER.md) is being
rerun on the changed `tsk.fs`. Costs: self-compilation 120.9M interactions (from 114.2M:
more code to compile); the interpreter on `tests/fib.fs` 83.0M (from 69.8M: every call now
splits and joins the stack).

## Emergent optimizations

`mix` has four rules: unfold, compute what is static, memoize where a call repeats, join
dynamic arms at the word's end. These optimizations come out of them without being written:

| Optimization | Where | From |
|---|---|---|
| Inlining | every residual cheaper than direct by the grafts of non-recursive words | unfolding, memoizing only at recursion |
| Constant folding | `0 10 *` vanishes from `READ`'s first step | static arithmetic |
| Loop peeling | `READ`'s first iteration moves into `MAIN` | first call static, recursion generalized |
| Unrolling static loops under dynamic control | the Gnome's `b12`: 47 interactions against 109-147 | static recursion unfolds inside a dynamic IF |
| Fusing mutual recursion | `twins`: A and B become one loop; `evenodd` likewise | memoizing on the interpreter's state, not on source words |
| The first projection | `mix(tsk.fs, source)` is the program | all of the above, applied to an interpreter |

Not emergent, because no rule implies them: algebraic identities (`0 +`, `SWAP SWAP`
survive), common subexpressions, anything needing two dynamic values to be equal.

## Open

- `mix` in L0.
- Generalizing structure (`grows.fs`).
- `mix` trusts declared effects: it should only see programs `tsk` accepts. As the subject of
  `mix(tsk.fs, source)` the program is checked anyway, inside `tsk`. Through the toy it is
  not: two of the cases first had effect errors that only `tsk` caught.
- Residual words that would read static input are refused, as are dynamic arms that read
  different amounts of it.
- Nothing in CI runs `run.sh`.

## History

### Step 1 (2026-12-04): the bar, set by hand

*Measured on the stage-1 interpreter, before the `N-CALL` change. Not regenerated by
`run.sh`.* FIB(20) (`fib20.fs`):

| Program | Interactions | × tsk(FIB) | Depth |
|---|---|---|---|
| `fib20.fs` compiled by `boot/tsk.iv` | 350,327 | 1 | 246 |
| `fib20-r2.fs`: the interpreter specialized by hand, stack kept as a run-time list | 6,304,571 | 18 | 383,143 |
| `fib20.fs` run by the rung-1 interpreter (`RUN`), stage 1 | 69,094,443 | 197 | 11,514,491 |

(On the changed interpreter the last row is 82.2M, depth 12.1M.) The stage-1 interpreter's
parse of `fib20.fs` cost 130,157 of its 69.1M. Removing the program text and the dispatch
was worth 11×; the object stack, kept as a list, the other 18× and all the parallelism. The
prediction that splitting the stack fully would leave FIB itself was confirmed in step 2.

### Step 2 (2026-12-04): the toy interpreter

`mix.py` first met the bar on the toy interpreter, with no generalization: `counter` was
refused then ("generalization needed"). The toy's call hands a callee only its declared
inputs, a change later made to `tsk.fs` too. Part 1 above is the same comparison, now with
generalization.

### Step 3 (2026-12-05): generalization and the rung-1 interpreter

As described above. The review (Angel, Gnome) found: stale and overstated text, now fixed
here; `grows.fs`, which did not terminate, now refused; refusals inside the worker thread
were silent, now printed with exit 1; and residuals 1-2 interactions costlier than direct on
`KEY`-heavy programs, which was `run.sh`'s wrapper `MAIN` calling `MAIN-0` (one graft and
one annihilation), now removed by renaming `MAIN-0` to `MAIN`.
