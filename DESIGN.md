# tsurukusa: a Forth that compiles to nets

*Design draft, 2026-12-04. Nothing is built yet except the hand-run checks marked "run".
Ideas from a Poet consultation are credited where used; the rest are open.*

## The idea

Concatenative code is already a wiring diagram. A Forth word with a fixed stack effect
`( a b -- c )` is a net with two inputs and one output, and writing words side by side wires
one word's outputs to the next word's inputs. So the stack can vanish at compile time:

| Forth | Hedera (the IVM's text for nets) |
|---|---|
| `DUP` | a duplicator, `ivm:y(a b)` |
| `DROP` | an eraser, `ivm:eraser` |
| `SWAP`, `ROT` | crossed wires: no node at all |
| `OVER` | a duplicator and a crossing |
| `+`, `*`, `<` | `ivm:ext:merge[vi:n32:add]`, `…mul`, `…lt` |
| `IF … ELSE … THEN` | `ivm:branch[then, else]` over two named nets |
| `: W … ;` | a named net `:w`; a call is `ivm:graft[:w]`; recursion is a graft |
| `EMIT`, `KEY` | `root:io:print_char`, `root:io:read_char`, with `IO` as a hidden stack value |

Nothing schedules the result. In `a b + c d + *` the two sums do not depend on each other,
so the IVM runs them at once. A Forth interpreter cannot do that, because one stack
serializes everything.

**Run on 2026-12-04** with `ivm` at Vine `cf0c325`:
- **`: SQ DUP * ;` and `7 SQ EMIT`**, compiled by hand, print `1` (ASCII 49) in 7
  interactions, with one copy for the `DUP`.
- **A tree of `ivm:x` nodes is copied lazily by a duplicator.** `x(65 66)`, duplicated and
  then taken apart, printed `AB` in 11 interactions: 2 copies and 1 commute.
- **`ivm:pair` values are linear.** Duplicating one fails with "a linear extrinsic was
  copied". `ivm:list` values are linear in the same way.
- **`read_char` reads piped stdin.** `echo Z | ivm run echo.iv` prints `Z`.
- **`ivm:branch` is an n-way jump.** It takes an index into a vector of named nets (read
  from `ivm/src/host/ext/common.rs`).
- **`ivm run -d` reports depth and breadth,** so a claim about parallelism can be measured.

## The language: a static Forth

Every word must have a stack effect that is known when the word is compiled. That keeps:
- N32 literals;
- arithmetic and comparison;
- `DUP DROP SWAP OVER ROT NIP TUCK`;
- colon definitions and recursion;
- `IF/ELSE/THEN`, with both arms required to have the same effect;
- `EMIT` and `KEY`.

It drops:
- `PICK` and `ROLL` with a runtime index, and `?DUP`;
- raw memory (`@ ! HERE ALLOT`);
- `DOES>` and immediate words;
- the return stack as ANSI uses it.

It is a fork from north (`sigilante/north`), which aims at ANSI Forth.

**Data without memory.** Values are of three kinds:

| Kind | What it is | Can it be copied? |
|---|---|---|
| N32 | a 32-bit number | yes |
| tree | built from `ivm:x` nodes | yes, lazily |
| linear value | `IO`, `ivm:list` and `ivm:pair` values | no; threaded through the program |

`PAIR ( a b -- p )` and `UNPAIR ( p -- a b )` are the trees' CONS and CAR/CDR. Trinitite
(`sigilante/trinitite`) has the same words over nouns. Building a pair costs nothing at run
time (it is a node already in the net), and taking one apart is one annihilation.

The IVM has no runtime type test, so a value whose shape is chosen at run time carries a
tag: `( tag payload )`, dispatched by the n-way `ivm:branch`. Recursive words declare their
stack effects. Other words have their effects inferred.

## Bootstrapping without Python

The question from 2026-12-04: what would it take for this Forth to bootstrap itself onto the
IVM?

Three stages, with a fixpoint at the end:

```mermaid
flowchart LR
    seed["seed<br/>(stage 0)"] -->|runs| c1["tsk.fs on the seed"]
    c1 -->|compiles tsk.fs| iv1["tsk.iv"]
    iv1 -->|"ivm run, compiles tsk.fs"| iv2["tsk.iv again"]
    iv2 --> check{"identical,<br/>up to wire names?"}
```

- **Stage 1, `tsk.fs`.** The compiler is written in static Forth. Its state is one
  linear "world" value threaded through every word, `( W -- W )`. W holds the dictionary,
  the output buffer, a counter for fresh wire names, and `IO`. Static effects stay static
  because anything of variable size stays boxed in W. (Idea from the Poet, after Clean's
  uniqueness types and GHC's `State#`.)
- **Stage 2, `tsk.iv`.** The compiler compiled by itself. It runs directly on `ivm`, reading
  Forth on stdin and writing Hedera on stdout. It is committed to the repository as the boot
  artifact. Unlike a binary stage0, it is text that a person can audit.
- **Fixpoint.** `tsk.iv` compiling `tsk.fs` must reproduce `tsk.iv`, up to the renaming of
  wires.

**Compiling by running** (Poet; Futamura's first projection, tagless-final style). The same
evaluator serves two dictionaries:
- In the *number* dictionary, `+` adds.
- In the *wire* dictionary, values are wire names. `+` writes `ivm:ext:merge[vi:n32:add](a b)`
  and pushes the name of its output, `DUP` writes an `ivm:y`, and `DROP` writes an eraser.

A stack underflow is a compile-time error, so checking stack effects comes free. An
interpreter therefore becomes a compiler by swapping dictionaries, and the seed only needs
to be an *interpreter*.

**The seed.** Three candidates:

1. **A Forth interpreter written by hand in Hedera** (Poet; in the spirit of stage0's
   hex0). The data stack is one `ivm:list` and words are dispatched by an n-way
   `ivm:branch`; source is read with `read_char`. The only thing trusted is `ivm` itself, and
   the seed's text doubles as the last lesson of the Hedera guide (workstream A). Its risk is
   that writing nets by hand may not be bearable at this size.
2. **A seed written in Vine.** It is already built, it is not Python, and it runs on the IVM.
   Its cost is that all of Vine joins the trusted base.
3. **A Python seed thrown away after the fixpoint.** This is the shape of OCaml's `boot/`.
   Ruled out unless 1 and 2 both fail.

Recommendation (revised after S2b): seed 2, written as compile-by-running, in Vine. That is an evaluator whose wire dictionary writes Hedera, with an explicit `ivm:branch` for each `IF` and a named net for each word. The optimizer alone does not compile run-time control (S2b). Candidate 1 stays the stretch goal for a seed that trusts only `ivm`. If both
seeds exist one day, compiling with each and comparing the resulting nets is a diverse double
compile (Wheeler), which is the stronger form of trust.

## Spikes, in order

| | Spike | Kill test | Cost |
|---|---|---|---|
| S0 | The mapping, copying, linearity, stdin (above) | — | done, 2026-12-04 |
| S1 | Compile `FIB` by hand and measure breadth against n with `ivm run -d` | Breadth does not grow with n | **passed**, 2026-12-04 |
| S2 | Read `ivy/src/engine.rs` to see whether Vine's optimizer can evaluate the interpreter applied to constant source (Poet's long shot) | It does not handle extrinsics or branches | **passed**, 2026-12-04 |
| S3 | A Hedera interpreter written by hand: read `2 3 + .` from stdin, with an `ivm:list` stack and n-way dispatch, and print `5` | More than about 300 lines, or misery | 1–2 days |
| S4 | Wire mode on S3: the same interpreter prints a `.iv` for `2 3 + .`, which `ivm` runs to print `5` | The output does not run | 1 day |
| S5 | Choose the seed; write `tsk.fs` up to the fixpoint | — | open |

S1 comes first because it tests the claim that makes the project worth doing.

## Results

### S1: FIB, compiled by hand (`spikes/s1/fib.iv`)

`: FIB DUP 2 < IF ELSE DUP 1 - FIB SWAP 2 - FIB + THEN ;` and a decimal `.` were compiled by
hand to `ivm:` nets: one net per word and one per arm of each `IF`, with the arms chosen by a
2-way `ivm:branch` (index 0 is the ELSE arm, as Vine emits). The results are correct for
n = 0, 1, 2, 10, 20 and 34 (5,702,887). `ivm run -d`:

| n | total interactions | depth | breadth |
|---:|---:|---:|---:|
| 5 | 147 | 49 | 3 |
| 10 | 1,622 | 99 | 16 |
| 15 | 17,803 | 149 | 119 |
| 20 | 197,082 | 199 | 990 |
| 25 | 2,185,145 | 249 | 8,775 |

Depth is exactly 10n − 1, and the total grows by about φ⁵ ≈ 11 per step of 5, so breadth
grows exponentially. The two recursive calls share no wire, and nothing orders them.

Wall clock with real threads (`ivm run -w W`, n = 34, 166M interactions, two runs each, on a
shared machine with load 3 to 5): 1.92 s with 1 worker, 1.29–1.59 s with 4, 0.96–0.99 s with
8, and 0.68–0.82 s with 12. That is a 2.0× speedup at 8 workers and 2.4–2.8× at 12. So
this host's scheduler turns the breadth into only a modest speedup; the breadth itself is
what an interaction-net CPU would use. This is not a clean benchmark.

### S2: Vine's optimizer as the compiler (`spikes/s2/pe.vi`)

`ivy/src/engine.rs` is generic; Vine registers its rules in `vine/src/backend.rs`
(`optimizations`). They are graft expansion, annihilation, commutation, erasure, eta, a
`bool_if` on a constant bool, an enum match on a constant variant, and constant arithmetic.
They run on `vi:` nets, before lowering to `ivm:`. Those are the rules partial evaluation
needs.

The test is a stack-machine interpreter written in Vine (`run`, over an enum program and an
enum stack), built with `vine build --opt-all`:

- When every input is constant (`k`, and `f(7)`), the whole program folds to six constant
  `print_char`s writing `52 14`. Even the decimal formatting is gone.
- When x is read from stdin, `f` runs the constant program `DUP * 3 +` on it. Nothing of the
  interpreter (`run`, `top`, `Prog`, `Stack`) is left. The residual is
  `ivm:y(… ivm:ext:merge[vi:n32:mul](… ivm:ext:merge[vi:n32:add](ivm:n32#3 …)))`, which is
  DUP, `*`, `3 +`: the compiled program. Run on `7` (55), it prints 3028.

So Futamura's first projection works with a tool we already have: **a Forth interpreter
written in Vine, plus Vine's optimizer, is a Forth compiler.** This changes the seed question
(see below).

### S2b: the limits of the optimizer as compiler (`spikes/s2b/`)

1. **Recursive words with run-time control: not specialized** (`rec.vi`). The interpreter
   gains `IF`, `SWAP`, `-`, `<` and calls into a dictionary, and runs FIB with n read at run
   time. It is correct (FIB 9 = 34), and `--opt-all` finishes in 0.21 s. But 58 references
   to `run` remain, and raising `--opt-limit` to 100,000 changes nothing.

   The cause is that a run-time `if` compiles each arm to its own global net, the optimizer
   works one net at a time, and the arm's program reaches that net only at run time. Partial
   evaluation would need one specialized residual function per word (a polyvariant
   specializer), and the engine has none.

   Building both arms as closures where their programs are constant fails to type-check:
   each Vine closure has its own type, so a run-time `if` cannot choose between two of them
   (`rec2.vi`).
2. **Source as text: folds completely** (`text.vi`). The program `"DUP * 3 +"` is parsed from
   a constant string by `pop_front`, string comparison and decimal conversion. After
   `--opt-all`, nothing of `parse`, `digits`, `run` or `top` remains. The compiled program
   matches S2's (the two outputs differ only in what `main` prints), and on `7` it prints
   3028.
3. **Scale: fine** (`scale*.vi`). Repeating `DUP * 3 +` 10, 100 and 1,000 times (up to 4,000
   words) builds in 0.23, 0.23 and 0.39 s. Each output has exactly N multiplies, and each
   result equals a Python check of x ↦ x² + 3 mod 2³² from 55.

**What S2 and S2b settle.** Vine's optimizer compiles away an interpreter wherever control
is static: straight-line words, and parsing constant source. It does not where control
depends on run-time values, which is where every interesting Forth word lives (`IF`,
recursion). So the optimizer is not the compiler. The compiler must emit code for control
explicitly, which is the Poet's "compile by running", with a dictionary whose values are
wires. The optimizer is still useful underneath it: whatever the compiler emits as `vi:`
nets is constant-folded for free.

Caveat: this compiler runs inside the Vine compiler (Rust), not on the IVM. It is a seed, not
the self-hosting stage.

## Tests, without Python

Tests are `tests/*.fs` with golden `*.out` files, run by a shell script that compiles each
file, runs it on `ivm`, and diffs the output. Expected outputs are written by hand or checked
against gforth if that is ever installed (a download needing approval). No reference
implementation is maintained.

## Open questions

- Is there a limit on how many arms an `ivm:branch` may have?
- How slow may stage 1 be while it runs on the seed?
- Lookup in the dictionary: an association list held in W costs O(n) a lookup. The Poet
  suggests compiling the built-in words to a trie of branches instead.
- Whether output should be built as a tree and printed at the end, so that independent
  definitions can be compiled in parallel. Threading `IO` serializes the output.

## Not goals

- ANSI compatibility.
- Memory words.
- New IVM extrinsics as a performance answer: the target is an interaction-net CPU.
