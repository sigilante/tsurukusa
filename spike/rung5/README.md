# Rung 5: cogen on other languages

Rung 4's compiler generator `cog1` was made by and for this project's own interpreters. Here it is given interpreters for
languages from the literature, to see whether it makes compilers of them with no more help than memo points. Turing
machines come first, then Jones's WHILE language.

`go.sh subject.fs [case]` takes a subject through the whole route:
1. `bta.fs` annotates the subject, and its annotations must be `bta.py`'s.
2. `cog1` makes the compiler.
3. The compiler compiles the case's static input.
4. `tsk` compiles that, and the result runs on the case's dynamic input.

Its output must be the subject's, run directly on both inputs, and the case's `want:` line if it has one. `check.sh` runs
every case, the padding test and the scaling test, in about 2.5 minutes. It needs `IVM` (the ivm binary), `memcap`, `gtimeout`
and python3; `MEMCAP=` runs without memcap, and `TIMEOUT=timeout` uses GNU timeout by its Linux name, as CI does.

## Turing machines

`tm/tm.fs` is the interpreter of *Partial Evaluation* (Jones, Gomard and Sestoft), chapter 4. Its instructions are
`R`, `L`, `Wa` (write a), `Gn` (goto n) and `Ian` (if a goto n), where n is one character, the instruction's index plus 48.
The program is static, read by SKEY, and the tape is dynamic, read by KEY. The tape is two dynamic lists, left of the head
and from it on, as in the book; it is not a row. The memo points are `READ` and `WALK`, the tape's reading and printing,
and `RUN`, the step, whose static key is the program and the pc. Halting prints the tape from the head on, as the book's
machine gives it: blanks (`B`) written are printed, but moving or testing past the end does not add one.

`tm/list.fs` was the first step: a dynamic list built with tagged pairs and walked with an IF on the tag.

| case | output | compiled | interpreted |
|---|---|---|---|
| `straight` (write and move right, three times) | `c` | 221 | 2,493 |
| `left` | `xc` | 211 | 1,936 |
| `first0` (the book's example, section 4.2) | `1101` | 366 | 3,135 |
| `first0-pad` (20 unreachable instructions added) | `1101` | 369 | 9,149 |
| `incr` (binary increment) | `100` | 627 | 12,760 |
| `carry` (increment with a carry past the left end) | `1000` | 645 | 14,128 |
| `forever` (never halts) | compiled, not run | | |

The counts are interactions. The compiled program for `first0` has one word for each instruction, as in the book's
compiled example: `if 0 goto 3` tests the scanned symbol and calls the word for 3 or for the next instruction, and
`goto 0` is a call. No lookup of the program is left. Padding the program triples the interpreter's work but not
the compiled program's: the 3 interactions more are the jump over the padding.

The interpreter must call `RUN` in each arm of the dynamic `if`, not once after it, because the arms leave different
static pcs (`// error 5` otherwise).

## WHILE

`while/while.fs` interprets Jones's WHILE language (*Computability and Complexity*, chapter 2), without `=?`. The program is
static, in prefix: expressions are a variable (a digit), `n`, `c E F`, `h E` and `t E`; commands are `: k E`, `{ C ... }` and
`w E C`; a program is the number of variables, a command and the output variable. Variable 0 holds the input, a dynamic tree
read by KEY in the same prefix form (`n`, or `c` then head and tail). The memo points are `READT`, `PRINT` and `WHILE`; a
while loop's static key is the loop itself.

The store is one dynamic tuple, and variable k, being static, is reached by k UNPAIRs: no names are left in the compiled
program. A first version copied a variable's whole tree at every read, and so a loop over a list cost the square of its
length. The interpreter now uses what it knows statically of the program:
- `h` and `t` applied to a variable copy only the part they select (`GETP`), and a loop's test copies nothing (`GETPN`).
- An assignment `k := E` whose E reads k once takes k's value rather than copying it (`TAKEP`), as k is set after.

| case | output | compiled | interpreted |
|---|---|---|---|
| `reverse` (Y := nil; while X do { Y := cons (hd X) Y; X := tl X }) | `ccnncnn` | 482 | 5,519 |
| `reverse-pad` (the same with 7 unused variables) | `ccnncnn` | 524 | 5,687 |
| `append` (two loops in turn) | `cnccnncnn` | 901 | 12,370 |
| `times` (unary 2 times 3, a loop in a loop) | `cncncncncncnn` | 1,491 | 21,107 |
| `forever` (never ends on its input) | compiled, not run | | |

The compiled loop of `reverse` is one word that calls itself. The unused variables cost 42 interactions in all, to make
them, and nothing in the loop.

## How the cost grows

`check.sh` runs `first0` on tapes of 20, 40 and 80 cells (a 0 at the end), and `reverse` on lists of 20, 40 and 80 (nil and
(nil . nil) in turn, so that the reverse differs), and checks that each 20 more costs the same, within 2%:

| | compiled | interpreted | ratio |
|---|---|---|---|
| Turing machine, each cell | 72 | 770 | 10.7 |
| WHILE, each element | 201 | 1,987 | 9.9 |

## On SKIlark

The compiled programs are plain L0, so they can leave the IVM. `joy/l0joy.py` translates one to Joy for
[SKIlark](https://github.com/sigilante/SKIlark), which reduces Joy to SK combinators. The words become a table of
quotations, kept on top of the stack: each operation runs beneath it with `dip`, and a call is `dup k at i`. Recursion
of any kind therefore needs no recursive definition. The results of `+`, `-` and `*` are reduced mod 2^32, as in L0.
`=` and `<` give 1 or 0, and `IF` (`swap 0 != [..] [..] branch`, the table kept on top) tests for a value other
than 0. `KEY` is `get`, which reads the input as decimal character codes, and `EMIT` is `putch`, which keeps only 8
bits. The translator knows only those words, `DUP DROP SWAP OVER ROT PAIR UNPAIR`, numbers, `IF`, and the program's
own words; anything else (`/MOD`, which no compiled program here uses) is refused.

`joy/check.sh [tm-first0 ...]` translates each case's compiled program, which `go.sh` left in `out/`, runs it on
SKIlark (interpreted, unfuelled) on the case's dynamic input, and compares its whole output with the case's `want:`;
SKIlark's final stack must be empty, as an error shows there. It is slow (minutes per case) and not in CI. It needs a
SKIlark checkout (`SKILARK`, default `~/Code/ski/SKIlark`); `RUNCAP` (default 1800 s), `MEMCAP` and `TIMEOUT` are as
in its header. SKIlark spends at most 5,000,000 contractions in each reduction call (a stretch between two I/O stops,
say) and has no flag to raise that ([SKIlark#40](https://github.com/sigilante/SKIlark/issues/40)); `STEPS=n` runs it
through `joy/steps.py`, which sets the budget to `n`. SKIlark reduces with its own Python reducer by default; with
`AVON` (the path of an [Avon](https://github.com/sigilante/avon) binary, built with `make`) and `SKIJACK_REDUCER=avon`
it uses Avon, and `SKIJACK_AVON_STRATEGY=share` makes Avon share terms rather than copy them. On 2026-12-10 (SKIlark
6d10046, Avon 6720ec6), every case that ends printed its `want:` on SKIlark:

| case | SKIlark steps, default reducer | Avon, share |
|---|---|---|
| `tm-straight` | 1,593,613 | 924,326 |
| `tm-left` | 1,432,725 | 892,378 |
| `tm-first0` | 2,838,445 | 1,570,425 |
| `tm-first0-pad` | 2,851,612 | 1,575,925 |
| `tm-incr` | 5,456,241 | 2,929,883 |
| `tm-carry` | 5,510,478 | 3,040,973 |
| `while-reverse` | 4,498,478 | 2,189,692 |
| `while-reverse-pad` | 5,099,645 | 2,345,365 |
| `while-append` | 17,134,061 | 4,682,545 |
| `while-times` | not finished | 9,145,965 |

The Avon column is

    AVON=/path/to/avon SKIJACK_REDUCER=avon SKIJACK_AVON_STRATEGY=share STEPS=500000000 joy/check.sh

which took 154 s for all ten (timed by hand, not logged), at most 1.8 GB (`while-times`). In the default column,
`while-append` and `while-times` need more than the default budget: with `STEPS=50000000 RUNCAP=14400`,
`while-append` passed in about two hours and `while-times` was stopped after four hours without output. With Avon
copying terms (its default strategy), `while-times` did not finish within 500,000,000 contractions either.

So the slowness of `while-times` comes from SKIlark's copying, not from the program: on ivm its compiled program costs
154,925 interactions against `while-append`'s 141,517. Our reading of why, not isolated by a run: copying makes a `dup`
of an unreduced term do its work twice, and a loop inside a loop compounds that. Sharing also cuts the steps of the
other eight cases by 1.6 to 2.2 times, and `while-append`'s by 3.7. SKIlark's count leaves out the work it does at each I/O
stop, so the steps understate the time.

## Not yet

- The compiled programs still pack and unpack the store at each assignment. Holding each variable in its own stack slot
  (arity raising) would remove that; it needs a deeper `PAIRS` in the analysis.
- No hand-written compiler for either language has been compared with these.
- WHILE has no `=?`, and its input syntax is the tree's prefix form.
- Neither interpreter checks its static program. A variable past the number declared gives some answer, and a
  malformed program (a space in it, say) can make the compiler run out of memory rather than fail with an error.
