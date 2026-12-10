# tsurukusa: a Forth that compiles to nets

*Design, 2026-12-04. Written as a draft before anything was built; the spikes table and the
Results sections record what has since been built and measured. Numbers in S5b/S5c are stage 0's
(`stages/0/`); rung 1's are in LADDER.md. Ideas from a Poet consultation are credited where
used; the rest are open.*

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

## L0: the kernel

*Settled 2026-12-04 (Neal): the compiler emits `ivm:` nets directly, with no Vine source, no
`vi:` nets and no reliance on Vine's optimizer. The language grows outward from L0, the
smallest Forth in which its own compiler can be written.*

### Primitives (15)

| Group | Word | Effect | Emitted (`a`, `b` are input wires, `c`, `d` outputs) |
|---|---|---|---|
| Stack | `DUP` | `( a -- a a )` | `a = ivm:y(c d)` |
| | `DROP` | `( a -- )` | `a = ivm:eraser` |
| | `SWAP` | `( a b -- b a )` | nothing: the compile-time stack is permuted |
| | `OVER` | `( a b -- a b a )` | `a = ivm:y(c d)` |
| | `ROT` | `( a b c -- b c a )` | nothing |
| Arithmetic | `+ - *` | `( a b -- c )` | `a = ivm:ext:merge[vi:n32:add](b c)` (`sub`, `mul`) |
| | `/MOD` | `( a b -- rem quot )` | `a` and `b` duplicated, then `vi:n32:rem` and `vi:n32:div` |
| | `= <` | `( a b -- flag )` | `vi:n32:eq`, `vi:n32:lt`; the flag is 1 or 0 |
| Data | `PAIR` | `( a b -- p )` | `p = ivm:x(a b)` |
| | `UNPAIR` | `( p -- a b )` | `p = ivm:x(a b)`: the same equation, used the other way |
| I/O | `KEY` | `( -- c )` | `io = ivm:ext:split[root:io:read_char](c io')`; 2³²−1 at end of input |
| | `EMIT` | `( c -- )` | `io = ivm:ext:merge[root:io:print_char](c io')` |

A merge's principal port takes its first operand, so `a b -` is a − b (checked in S1).

### Syntax the compiler recognizes

- `: NAME ( a b -- c ) … ;` defines a word. The effect comment is **required**: the compiler
  counts the names on each side, and from then on it only checks effects, never infers them.
  Recursion is therefore free.
- `DEFER NAME ( a -- b )` declares a word to be defined later, for mutual recursion.
- A word defined again keeps its id, so the new body replaces the old one for every caller, those
  defined before it too (late binding, as `IS` gives a DEFERred word in Forth). The effect must be
  the same as before, since those callers were checked against it; otherwise the program is
  refused. The seed does not know this (tests `redef` and `err_redef`, marked `.tskonly`).
  Unlike Forth, a body that names its own word calls itself, never the earlier body. Each body
  is checked as it is read, so an error in a body later replaced still refuses the program, and
  after a refused redefinition later words are checked against the refused effect (more errors,
  but the program is refused either way). A `DEFER` after a definition changes nothing but must
  give the same effect. A word named like a primitive (`DUP`) is never called: the primitive wins.
- `( … )` inside a body is a comment.
- `IF … ELSE … THEN`, and `IF … THEN`. Any nonzero flag is true. Both arms must leave the
  same depth.
- `." text"` expands to one `EMIT` per character.
- `\` starts a comment that runs to the end of the line.
- Number literals are decimal and become `ivm:n32#k`.
- The program is the word `MAIN ( -- )`.
- `RUN` at the top level (rung 1, `tsk.fs` only) ends the source and interprets `MAIN`
  instead of compiling; the rest of stdin is the program's input.

**Checking and refusal.** Both compilers check every body against the effects: a pop from an
empty stack (underflow), `IF` arms that leave different depths, a word that leaves a depth
other than its effect's outputs, an unknown word, a token outside a definition, and a missing
`MAIN`. Each error is printed as a `// error:` line, and a program with errors is refused:
no net is written (so `ivm run` on the output stops with "missing main"), and in interpreter
mode nothing runs. For those six kinds, `tsk.fs` reports exactly the seed's lines (tested by
`tests/boot.sh` on each kind).

Only the seed diagnoses broken structure, and `tsk.fs` compiles such a program without a
message (open): a definition with no `( … )` effect (`: X DUP ;`, `DEFER X`), a definition with
no name, an `IF` arm that ends with `;` instead of `THEN` (`tests/err_nothen.fs`, marked
seed-only), and `ELSE` or `THEN` outside an `IF`. Neither compiler reports a definition still
open at the end of input (no `;`, an unterminated `( …` or `."`), a second definition of a word
(the last one wins, `MAIN` included), or a `MAIN` whose effect is not `( -- )`.

Known differences between the seed and `tsk.fs`, both open: a literal above 4294967295 is
passed through as text by the seed (and `ivm` then fails on it), and wrapped modulo 2^32 by
`tsk.fs`; and the seed accepts `.""` written without a space, where `tsk.fs` reports an
unknown word.

Everything else is defined in L0, in a prelude: `NIP TUCK 2DUP 0= -ROT`, lists, strings and
association lists.

### Values

- **N32 numbers.**
- **Pairs** of `ivm:x`. They are copyable: `DUP` copies them lazily (S0).
- **`IO`.** It is passed implicitly into and out of every word. Each word costs one more
  wire, and in exchange the order of effects is the order of the program.

A list cell is always `(tag . (head . tail))`, and nil is `(0 . (0 . 0))`. So list words have
fixed effects, though lists vary in length.

### The calling convention

A *bundle* of n stack items and `IO` is `io` when n = 0. When n > 0 it is
`ivm:x(io REST)`, where REST is `s1` when n = 1 and `ivm:x(s1 REST′)` otherwise. `s1` is the
top of the stack. Both sides know n from the effect, so a bundle needs no terminator.

A word `( ins -- outs )` is the net

    :t::wI { ^ = ivm:x(IN OUT) … }

where IN bundles the inputs and the incoming `IO`, and OUT bundles the outputs and the
outgoing `IO`. A call is `ivm:graft[:t::wI] = ivm:x(IN OUT)`, as in S1. The entry point is

    iv:main { ^ = ivm:x(io0 io1)  ivm:graft[:t::main] = ivm:x(io0 io1) }

### IF without buffering: continuations

Hedera nets are separate top-level blocks, and each arm of an `IF` must be a net of its own.
The compiler emits as it reads, so it splits a word into *fragments* in continuation-passing
style. Every fragment has the shape `^ = ivm:x(IN OUT)`, where IN bundles the compile-time
stack at the fragment's start, and OUT is the bundle the whole word must deliver.

- **At `IF`,** with flag `f` on top of a stack R of known depth, the compiler allocates three
  names: the THEN arm `T`, the ELSE arm `E`, and the continuation `K`. It closes the current
  fragment with

      f = ivm:ext:merge[vi:n32:ne](ivm:n32#0 i)
      i = ivm:ext:merge[ivm:branch](ivm:branch[E, T] ivm:x(bundle(R) OUT))

  Index 0 is the ELSE arm, as Vine emits.
- **The THEN arm** is compiled as a fragment that ends at `ELSE` with
  `ivm:graft[K] = ivm:x(bundle(R′) OUT)`.
- **The ELSE arm** is compiled the same way and ends at `THEN`. Both arms must reach the same
  depth R′.
- **`K` continues** the word. It ends however the enclosing fragment would have ended: at `;`
  it wires its stack into OUT, and inside an outer arm it grafts the outer continuation.

Nested `IF`s nest naturally. The output is written strictly in order and nothing is held in
memory. The compiler threads only a counter for fresh names, the dictionary, and a stack of
pending fragment endings. Vine's own output has this shape (`main#4`, `main#5`).

### Dependencies: the IVM, not Vine

*Neal, 2026-12-04: like vine-aviary's `ski:` system, tsurukusa builds its own namespace on
top of `iv:`/`ivm:`, and does not rely on Vine, which evolves independently.*

What the compiled output depends on today:

| Dependency | Where it comes from | Status |
|---|---|---|
| `ivm:x`, `ivm:y`, `ivm:eraser`, `ivm:graft`, `ivm:branch`, `ivm:ext:merge/split` | the IVM's own agents | intended |
| `iv:main` as the entry point | `ivm run` | intended |
| `vi:n32:add` etc., `root:io:print_char`, `root:io:read_char` | extrinsics the IVM host registers, under Vine-flavoured names | done in rung 1: the prefixes are spelled only in the lowering table (the op suffixes `add`, `rem`, `ne`, … and `iv:main` are spelled where they are used) |
| net names `tsk:w3` | our namespace (`ivm` accepts `tsk:sq`; checked 2026-12-04) | done in rung 1 (stage 0 used `:t::w3`) |
| `seed/tsk0.vi` | Vine | scaffolding only; `boot/tsk.iv` no longer needs it |
| the `ivm` binary | built from VineLang/vine | remains: it is the machine |
| Vine's optimizer (S2) | Vine | an experiment, not a dependency |

The plan, folded into rung 1: the compiler's wire domain writes nets of a `tsk:` interaction
system (`tsk:dup`, `tsk:drop`, `tsk:add`, `tsk:if[...]`, `tsk:call[...]`, …) with net names in
`tsk:`. One table lowers `tsk:` to `ivm:`, as `ski:` lowers, and it is the only place that
names IVM host extrinsics. A Vine rename then costs one table edit, and `tsk:` nets stay
readable, and runnable by `inets`, on their own.

### Where the IVM begins

*Neal, 2026-12-11: the L0 layer and the IVM layer kept apart, the IVM a target of its own.*

`tsk.fs` is in two parts, in this order:

| Part | Sections | What it is |
|---|---|---|
| 1. The language | stack and logic, lists, output, reading tokens, the dictionary, the global A, the number domain, the target contract, the evaluator, classifying, parsing, checking, definitions, running `MAIN` | L0 itself: a reader, a checker and an interpreter. No IVM name appears in its code; its errors go out as lines starting `//`, which a reader of nets takes as comments. |
| 2. The IVM target | wire output, lowering, fresh wires, the fragment record C, fragments, the wire domain (primitives, then `IF`), compiling everything | the wire domain: nets for the IVM, in Hedera text |

They meet at the *target contract*, five words that Part 1 declares with `DEFER` and calls, and
Part 2 defines:

| Word | Effect | Called by | Does |
|---|---|---|---|
| `W-TAKE` | `( C -- C item f )` | the evaluator | the next item of the fragment being compiled |
| `W-STEP` | `( C item -- C )` | the evaluator | compile a literal, a primitive, a call or a `."` |
| `W-IF` | `( C TE -- C )` | the evaluator | compile an `IF`, its arms and the rest |
| `W-END` | `( C -- C )` | the evaluator | close the fragment |
| `COMPILE-ALL` | `( defs A -- )` | `GO` | compile every definition and write `iv:main` |

A call in L0 binds when it is parsed, so Part 1 cannot name a word of Part 2 except through
these five. Any other is parsed as an unknown word, which the checker reports, and `tsk.fs` is
refused. The record `C` belongs to the target; the language sees it only as the `S` the
evaluator passes along, and it reserves mode 1 of the evaluator for the target. The one thing of
the target's that Part 1 holds is the first field of `A`, the next wire number, which it starts
at 0 and never reads.

The five words are all that Part 1 calls of Part 2, not all that Part 2 takes from Part 1. A
target also uses `EVAL` (to compile a fragment's items), the encodings of items (`( 0 . n )` to
`( 5 . tok )`, `tsk.fs`'s header), of dictionary entries (`ID-OF`, `INS-OF`, `BODY-OF`, `FIND-ID`)
and of `A` and `defs`, and Part 1's list and record words. Some of those words (`LEN`, `RANGE`,
`SP`, `INS-OF`, `FIND-ID`, the deeper getters) only the target calls; they stay in Part 1
because moving them would change word ids for nothing.

Two things the compiler checks, and one it does not. A contract word defined with another effect
than its `DEFER` is refused (`` `W-END` is defined again with another effect``). A word of Part 1
defined again in Part 2 would replace its body for every caller, silently; `tests/seam.sh`
refuses that. A contract word left with no body is not refused by `tsk.fs` (it compiles to an
empty body), though `l0` refuses it when it loads; `tests/seam.sh` checks that Part 2 defines all
five.

`tests/seam.sh` checks the split: no IVM name appears literally in Part 1's code; the contract
is declared and defined; Part 2 defines none of Part 1's words; and Part 1 with a target that
compiles nothing (five stub words) is an L0 interpreter that prints what `tsk.fs`'s own
interpreter prints on every test, writes nothing for a program `tsk.fs` compiles, and writes the
same errors for one it refuses. The name check is lexical: it would not see an IVM name spelled
in character codes. A second target would be a new Part 2 that defines the five words. Not yet tried: a
second net dialect, which should need new lowering words and nothing else; if it needs more, the
contract belongs lower down.

The split changed word ids, so it is a new fixpoint: stage 3 (`stages/README.md`).

## Bootstrapping without Python

The question from 2026-12-04: what would it take for this Forth to bootstrap itself onto the
IVM?

Three stages, with a fixpoint at the end:

```mermaid
flowchart LR
    seed["seed<br/>(stage 0)"] -->|runs| c1["tsk.fs on the seed"]
    c1 -->|compiles tsk.fs| iv1["tsk.iv"]
    iv1 -->|"ivm run, compiles tsk.fs"| iv2["tsk.iv again"]
    iv2 --> check{"identical,<br/>byte for byte?"}
```

- **Stage 1, `tsk.fs`.** The compiler is written in static Forth. Its state is one
  linear "world" value threaded through every word, `( W -- W )`. W holds the dictionary,
  the output buffer, a counter for fresh wire names, and `IO`. Static effects stay static
  because anything of variable size stays boxed in W. (Idea from the Poet, after Clean's
  uniqueness types and GHC's `State#`.)
- **Stage 2, `tsk.iv`.** The compiler compiled by itself. It runs directly on `ivm`, reading
  Forth on stdin and writing Hedera on stdout. It is committed to the repository as the boot
  artifact. Unlike a binary stage0, it is text that a person can audit.
- **Fixpoint.** `tsk.iv` compiling `tsk.fs` must reproduce `tsk.iv`. (Planned as "up to the
  renaming of wires"; it holds byte for byte.)

**Compiling by running** (Poet; Futamura's first projection, tagless-final style). The same
evaluator serves two dictionaries:
- In the *number* dictionary, `+` adds.
- In the *wire* dictionary, values are wire names. `+` writes `ivm:ext:merge[vi:n32:add](a b)`
  and pushes the name of its output, `DUP` writes an `ivm:y`, and `DROP` writes an eraser.

In the wire dictionary a stack underflow is found at compile time, so checking stack effects
is cheap. (As built, `tsk.fs` checks in a separate pass over each parsed body; see "Checking
and refusal".) An interpreter therefore becomes a compiler by swapping dictionaries, and the seed only needs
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
| S5a | The seed: compiles exactly L0 to `ivm:` Hedera. Golden tests: `SQ`, `FIB`, `.`, `cat`, nested `IF`, string equality on lists | A golden test fails | **done**, 2026-12-04 |
| S5b | `tsk.fs`, the compiler in L0 (about 300 lines) | — | **done**, 2026-12-04 |
| S5c | Fixpoint: seed → `tsk1.iv`; `tsk1` on `tsk.fs` → `tsk2.iv`; `tsk2` on `tsk.fs` → `tsk3.iv`; require `tsk2.iv` = `tsk3.iv` byte for byte | They differ | **reached**, 2026-12-04 |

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

### S5b and S5c: the compiler in L0, and the fixpoint (stage 0, now `stages/0/`)

*Everything in this section describes stage 0 (commit 2c2fee2), kept as `stages/0/`. Rung 1
replaced `tsk.fs` and `boot/tsk.iv` at the top level; see LADDER.md. Stage 0 did not check
stack effects: on a bad program it wrote a net without a message, except for unknown words.*

`tsk.fs` is the L0 compiler written in L0: about 330 lines and 150 words, with no other
language involved. It reads source with `KEY` and writes Hedera with `EMIT`, emitting as it
reads.

Its state is two pair-records threaded on the stack:
- **A**, the globals: the next wire number, and the dictionary as an association list.
- **C**, the fragment being compiled: the compile-time stack, the `IO` wire, the output
  wire, its name, and how it ends.

Each `IF` closes the current fragment and compiles its arms and continuation as new
fragments, as specified above. The compiler's own recursion is mutual (FRAG → LOOP → C-IF →
ARM → FRAG), so L0 gained `DEFER`.

It is written to produce exactly the seed's output: the same wire numbers, net names and
layout. That made differential testing possible before the fixpoint, and the fixpoint
immediate.

One fix to the seed was needed. An arm's stack wires were allocated inline in the argument
list of the recursive call (`frag(…, wires(&fresh, d), …)`). The way Vine threads `&fresh`
there numbers them *after* everything the call allocates. The output was valid, but no
compiler that emits as it reads can reproduce that order. The seed now takes them in a
statement of their own before the call.

`tests/boot.sh` checks the bootstrap, and all of it holds:

1. The seed compiles `tsk.fs` to `boot/tsk.iv` (at stage 0: 152,659 bytes, 154 named words
   plus their fragments).
2. **`boot/tsk.iv` compiling `tsk.fs` reproduces itself byte for byte.** So the seed's output
   equals stage 2, and stage 2 equals stage 3: the fixpoint.
3. On every test program, `boot/tsk.iv` writes exactly what the seed writes.

One self-compilation (`ivm run -d`) takes 195,798,612 interactions with a heap of 283 KB, and
about 2 s of wall clock. Its depth is 6,264,031 and its breadth 31. The compiler is close to
sequential: every token passes through the single `IO` chain, and each fragment's text must
follow the last.

From here the seed is not needed. Vine stays in use only as the source of the `ivm` binary
that runs `boot/tsk.iv`.

### S5a: the seed (`seed/tsk0.vi`, `tests/`)

`seed/tsk0.vi` is about 380 lines of Vine. It reads L0 on stdin and writes `ivm:` Hedera on
stdout, as specified in "L0: the kernel". Vine is only its host language: it emits no `vi:`
nets and does not use Vine's optimizer.

`tests/run.sh` checks two kinds of test. All pass at Vine `cf0c325`.

Programs that must run, with their output checked against golden files:
- `sq`;
- `fib`: FIB and a recursive decimal `.`;
- `cat`: stdin to stdout, using `KEY`/`EMIT` and the end-of-input value;
- `nested`: `IF`s nested in both arms, and an `IF` without `ELSE`;
- `strings`: lists built from `PAIR`, a recursive `STR=`, and `."`;
- `defer`: mutual recursion through `DEFER`.

Programs the seed must refuse, each with its message:
- the wrong stack effect;
- unequal `IF` arms;
- an unknown word;
- stack underflow;
- a token outside a definition, and no `MAIN` (added in rung 1);
- an `IF` arm ended by `;` (added in rung 1; seed only).

Compiled FIB against the hand-written one of S1 (`ivm run -d`):

| n | total | depth | breadth | total, compiled ÷ by hand |
|---:|---:|---:|---:|---:|
| 10 | 2,867 | 124 | 23 | 1.77 |
| 20 | 350,327 | 246 | 1,424 | 1.78 |
| 25 | 3,884,649 | 307 | 12,653 | 1.78 |

Threading `IO` through every word costs no parallelism. FIB does no I/O, so its `IO` is
only a wire through each call, and the two recursive calls still run at once. Depth grows
about 12 per step of n, against 10 by hand. The 1.78× overhead comes from:
- the bundles at each call;
- the fragments of each `IF`;
- the `ne 0` before each branch;
- passing `IO`.

Cutting it (passing `IO` only through words that use it, keeping a flag that is already 0/1
as it is) is later work, not part of the kernel.

Vine quirks met on the way: `loop` does not repeat without `continue` (use `while true`);
there is no `else if` (use `when`); `\{` escapes a brace in a string; lists have no
`pop_back`.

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
