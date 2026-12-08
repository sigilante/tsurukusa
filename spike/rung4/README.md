# Rung 4: the third projection, and the fixpoint

A specializer written in L0, applied to itself, gives a compiler generator in L0 (`cogen`). Given an annotated
interpreter, `cogen` writes a compiler; given the specializer it was made from, it writes itself, byte for byte.

## How it got this short

LADDER.md planned `cog_011 = mix.py(mix.fs, mix.fs)`, with the online `mix.py` as the outer. Rung 3 made
compilers that way, and the one for `tsk.fs`'s interpreter took 72 minutes. The plan took `two/tl.fs` for
`mix.fs`, and `tl.fs` had a state of ten fields, some static and some dynamic, which only an online outer could
keep apart.

`mix.fs` is `tl.fs` with a state that holds nothing the annotations determine:

- the annotated program is passed beside the state, not in it;
- the abstract stack has no binding-time tags, since each item says what the binding times are.

Then everything from the annotations is static, the state is dynamic as a whole, and it is one stack slot.
`two/bta.py` annotates `mix.fs` with that division, as it stood, and the offline specializers apply it to itself.
`mix.py` is no longer needed as the outer (`bta.py` still uses its parser), nor is its division or its stack
layout (`MIX_DIV`, `MIX_LAYOUT`).

Two more changes matter. `BODY` is a memo point, so a generated compiler has a word for each variant of its
interpreter. And `PICKS` takes an entry out of the frame at its last use instead of copying the frame, which holds the
whole interpreted program: that alone took the compiler below from 25.2G to 2.9G interactions on `tsk.fs`.

## The chain

Here "`mix.fs`" as an argument is its annotations, from `bta.py`.

1. `cog0 = tlmix.py(mix.fs, mix.fs)`: the outer is rung 3's Python version of `tl.fs`. It takes seconds.
2. `cog1 = cog0(mix.fs)`, run on the IVM: the same definitions as `cog0`, with the names `mix.fs` gives.
3. The test: `cog1(mix.fs)` equals `cog1`, byte for byte. It does.

In LADDER.md's notation `cog0` is `cog_011`, with `tlmix.py` as `s_0`, and `cog1` is `cog_111`, which is also what
`mix.fs(mix.fs, mix.fs)` gives, if `tlmix.py` and `mix.fs` do the same on this input. That they do is supported by `cog0` and
`cog1` having the same definitions. (In general they differ in one refusal: `SKEY` under a dynamic IF; see `tl.fs`.)

The fixpoint holds by construction when the specializer is right (Glück, PEPM 2009), so it is a test, not a
discovery. It can fail: with one token of `cog1` changed, the output differs (`check.sh cogen` tries this). It does not by itself show
that `cogen`'s compilers are right: a `mix.fs` that moved a pair's entry where it should copy it gave a `cogen` that reproduced
itself and compilers that lost a value (found in review). Comparing outputs is what shows it, on the programs tried: the table and the next section.

## Results (2026-12-08)

`./check.sh all` reruns these in about 7 minutes, against rung 3's outputs, which take about 85 minutes to make
(the script's header says how). Interactions are `ivm run`'s totals.

| | size | made by `cog1` in | checked |
|---|---|---|---|
| `mix.fs` itself | | | its residuals are `tl.fs`'s, byte for byte: 11 programs on the row toy |
| `cog1` | 552,336 bytes | 1.61G | reproduces itself |
| the row toy's compiler | 116,018 bytes | 87.5M | its output is `tl.fs`'s on the 11 programs |
| `tsk.fs`'s interpreter's compiler | 460,327 bytes | 1.45G, 40 s | its output is that of rung 3's compiler on the 63 programs and on `tsk.fs`; the `tsk` it makes from `tsk.fs` writes `boot/tsk.iv` |

The compiler of `tsk.fs`'s interpreter beside rung 3's, which `mix.py` made in 72 minutes (`MIX_LAYOUT=4`):

| | rung 3 | rung 4 |
|---|---|---|
| size | 563,393 bytes | 460,327 bytes |
| 63 programs | 94.5M, 5.5 times `tsk` | 125.2M, 7.3 times `tsk` |
| `tsk.fs` | 2.71G, 22 times `tsk` | 2.91G, 24 times `tsk` |

## The analysis in L0

`bta.fs` is `bta.py` in L0, for static and dynamic values only: no row, no pairs kept apart (`ROW=`, `PAIRS=`), no
`CALLER>WORD`. `mix.fs` needs none of these. `bta.fs` writes `bta.py`'s annotations of `mix.fs`, byte for byte, in 167M interactions (2.4 s), and
from them `cog1` writes itself. So, given the nets of `bta.fs` and `cog1`, the step from `mix.fs`'s source to `cog1` has no Python in it.
Python still makes the first `cog1` (the chain above), and `check.sh bta`, which needs `check.sh cogen`'s output, compares with `bta.py`.

- The parser and the effect check are `tsk.fs`'s, so `bta.fs` refuses what `tsk` refuses, also in words that are never called: a word used before
  its definition or DEFER, a missing SKEY. `bta.py` looks only at what MAIN reaches, and takes such programs. What `tsk` lets pass (a `."` or an IF that is not closed, a second `--` in
  an effect), `bta.fs` does too.
- Both refuse a MAIN that is not `( -- )` or is a memo point, a SKEY that is not `( -- c )`, and a call of a word that never returns, even in an arm
  that a constant flag rules out.
- A word may have at most 8 inputs and 8 outputs (`refused/limit-inputs.fs`); `bta.py` has no such limit.
- The table has an entry for each (word, signature). A signature is one number, so an entry is cheap to copy. Every variant is walked in turn until nothing changes.
  That is slow on long chains of calls: 160 words, each calling the one before, take 736M interactions, 320 take 5.5G (about the cube).
- The shuffles are found depth first with a growing bound, which needs no set of states seen and finds the same code as `bta.py`'s
  breadth-first search. It stops at 6 steps and does not use PAIR, so it refuses some programs `bta.py` takes: `refused/limit-lift.fs`, where an IF's arm
  must make dynamic a static value that lies under three dynamic ones, and its own source, if no memo points are given.
- Variants are numbered as they are met, now in `bta.py` too. (They were sorted by name.) That changed `cog1`'s size from 552,318 to 552,336 bytes.

On 1,190 programs of two reviews, most of them random (not in the repository), with any `PAIRS` dropped: 978 gave the same annotations; both refuse 115; `bta.fs` alone refuses
59 that need a shuffle with PAIR or of more than 10 steps, 31 that underflow in a word MAIN does not reach (without those words, the annotations are the same) and 2 with a word used before its definition; it alone takes 5
with malformed text or memo points. No program got two different annotations. Writing it also showed that `bta.py` dropped an IF's arm that never returns, without a word, and so changed what the program did. `bta.py` now refuses such arms, and stack underflow.

## What the tests can see

The toy, the 63 programs and `tsk.fs` all passed with that wrong `mix.fs`. So `check.sh small` runs 17 small
subjects (`cases/`) by four routes: `mix.fs`, `tl.fs`, the compiler `cog1` makes, and, but for the 4 that must be
refused, `tlmix.py`. It also runs 8 of the residuals beside their subjects. `mutate.py` measures what they see: it forces each IF of
`mix.fs` to each side, 208 mutants. The cases see 199, and the toy one more (a row's width). Nothing sees the other 8.
By reading, they cannot change an output: three only cost more (an entry copied that could be moved, twice; memo keys
compared without their hashes), one weakens the hash, one runs an empty plan, and three are cases that do not arise (lists of static values of different
lengths, two variants with one hash and the same values, a memo variant that is not in the program). Other kinds of mistake were not tried this way.

`mutate.py bta` does the same to the analysis part of `bta.fs`, 210 mutants, with the cases without PAIRS, `refused/` and `mix.fs`. They see 193. Of the other 17,
10 are in the shuffle search (what it trims first, its limit of 7 values), where the review's random programs saw nothing either; 3 concern arms not yet known to return, before the
last round; 2 only cost more; one changes which of two errors is printed; one needs an input with no `;` at all. That none of them can change an annotation is not proved.

The review also compared `mix.fs` with `tl.fs` on about 900 random programs, and generated compilers with `mix.fs` on
some of them and on three small interpreters. All agreed, but for ill-typed programs (below).

## Limits

- A subject that goes wrong on static data is not always refused with `// error n`. A static `/MOD` by zero stops
  the run part way through the output, as in `tl.fs`. An IF on a static pair fails in `tl.fs` and the compilers, and in `mix.fs` runs
  out of memory. A subject that reads static input for ever, past its end, is not stopped.

- The row toy and `tsk.fs`'s interpreter need the row and `PAIRS=1`, so their annotations still come from `bta.py`, in Python.
  So does the outer of step 1; `cog1` and all it makes are written by L0 programs.
- Run directly, `mix.fs` takes 5.8 times `tl.fs`'s interactions on the toy. The likely cause is that it copies the
  program at each item; a generated compiler has the program static. The ratio is the toy's: on a pattern matcher
  with a long pattern `mix.fs` is the faster (1.8 s against 61 s at 400 characters), as `tl.fs`'s time there grows faster than the pattern.
- `mix.fs` run directly on itself and the toy's annotations, the third projection's work without a `cogen`, runs out of memory.
  `tl.fs` in its place gives the toy's compiler, byte for byte `cog1`'s, in 66.9G interactions and 25 minutes; `cog1` takes 87.5M, 1.3 s. So the speed ratio
  LADDER.md asks for is about 760 on the toy. For `cog1` itself it is not measured: `tl.fs` on `mix.fs` twice was stopped
  after more than an hour, with 7 hours or more expected from the toy's ratio.
- `cogen` takes what `bta.py` takes: the memo points are given by hand, and a subject marks its static input
  (`SKEY`) and its object stack (a row).
- The compilers write L0, not nets; `tsk` compiles what they write.
