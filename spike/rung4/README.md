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
`two/bta.py`, unchanged, annotates `mix.fs` with that division, and the offline specializers apply it to itself.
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

`./check.sh all` reruns these in about 6 minutes, against rung 3's outputs, which take about 85 minutes to make
(the script's header says how). Interactions are `ivm run`'s totals.

| | size | made by `cog1` in | checked |
|---|---|---|---|
| `mix.fs` itself | | | its residuals are `tl.fs`'s, byte for byte: 11 programs on the row toy |
| `cog1` | 552,318 bytes | 1.61G | reproduces itself |
| the row toy's compiler | 116,018 bytes | 87.5M | its output is `tl.fs`'s on the 11 programs |
| `tsk.fs`'s interpreter's compiler | 460,327 bytes | 1.45G, 40 s | its output is that of rung 3's compiler on the 63 programs and on `tsk.fs`; the `tsk` it makes from `tsk.fs` writes `boot/tsk.iv` |

The compiler of `tsk.fs`'s interpreter beside rung 3's, which `mix.py` made in 72 minutes (`MIX_LAYOUT=4`):

| | rung 3 | rung 4 |
|---|---|---|
| size | 563,393 bytes | 460,327 bytes |
| 63 programs | 94.5M, 5.5 times `tsk` | 125.2M, 7.3 times `tsk` |
| `tsk.fs` | 2.71G, 22 times `tsk` | 2.91G, 24 times `tsk` |

## What the tests can see

The toy, the 63 programs and `tsk.fs` all passed with that wrong `mix.fs`. So `check.sh small` runs 16 small
subjects (`cases/`) by four routes: `mix.fs`, `tl.fs`, the compiler `cog1` makes, and, but for the 4 that must be
refused, `tlmix.py`. It also runs 7 of the residuals beside their subjects. `mutate.py` measures what they see: it forces each IF of
`mix.fs` to each side, 208 mutants. The cases see 199, and the toy one more (a row's width). Nothing sees the other 8.
By reading, they cannot change an output: three only cost more (an entry copied that could be moved, twice; memo keys
compared without their hashes), one weakens the hash, one runs an empty plan, and three are cases that do not arise (lists of static values of different
lengths, two variants with one hash and the same values, a memo variant that is not in the program). Other kinds of mistake were not tried this way.

The review also compared `mix.fs` with `tl.fs` on about 900 random programs, and generated compilers with `mix.fs` on
some of them and on three small interpreters. All agreed, but for ill-typed programs (below).

## Limits

- A subject that goes wrong on static data is not always refused with `// error n`. A static `/MOD` by zero stops
  the run part way through the output, as in `tl.fs`. An IF on a static pair fails in `tl.fs` and the compilers, and in `mix.fs` runs
  out of memory. A subject that reads static input for ever, past its end, is not stopped.

- The annotations come from `bta.py`, in Python, and so do the shuffles in them. The analysis is not
  in L0, and neither is the outer of step 1; `cog1` and all it makes are written by L0 programs.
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
