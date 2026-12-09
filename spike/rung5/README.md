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
every case and the padding test. It needs `IVM` (the ivm binary), `memcap`, `gtimeout` and python3, and it takes about a minute.

## Turing machines

`tm/tm.fs` is the interpreter of *Partial Evaluation* (Jones, Gomard and Sestoft), chapter 4. Its instructions are
`R`, `L`, `Wa` (write a), `Gn` (goto n) and `Ian` (if a goto n), where n is one character, the instruction's index plus 48.
The program is static, read by SKEY, and the tape is dynamic, read by KEY. The tape is two dynamic lists, left of the head
and from it on, as in the book; it is not a row. The memo points are `READ` and `WALK`, the tape's reading and printing,
and `RUN`, the step, whose static key is the program and the pc. Halting prints the tape from the head on, blanks
(`B`) that were visited included.

`tm/list.fs` was the first step: a dynamic list built with tagged pairs and walked with an IF on the tag.

| case | output | compiled | interpreted |
|---|---|---|---|
| `straight` (write and move right, three times) | `c` | 221 | 2,493 |
| `left` | `xc` | 211 | 1,936 |
| `first0` (the book's example, section 4.2) | `1101` | 366 | 3,111 |
| `first0-pad` (20 unreachable instructions added) | `1101` | 369 | 9,125 |
| `incr` (binary increment) | `100B` | 645 | 12,737 |
| `carry` (increment with a carry past the left end) | `1000B` | 663 | 14,105 |
| `forever` (never halts) | compiled, not run | | |

The counts are interactions. The compiled program for `first0` has one word for each instruction, as in the book's
compiled example: `if 0 goto 3` tests the scanned symbol and calls the word for 3 or for the next instruction, and
`goto 0` is a call. No lookup of the program is left. Padding the program triples the interpreter's work but not
the compiled program's: the 3 interactions more are the jump over the padding.

The interpreter must call `RUN` in each arm of the dynamic `if`, not once after it, because the arms leave different
static pcs (`// error 5` otherwise).
