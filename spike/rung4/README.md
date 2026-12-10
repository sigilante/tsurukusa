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

Here "`mix.fs`" as an argument is its annotations, from `bta.py` (or `bta.fs`: the same bytes).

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

## The seed

`cog1.fs` is `cog1`, kept in the repository as `boot/tsk.iv` is: generated, 552 KB of L0, not to be edited. With it nothing in the chain
needs Python. `./build.sh` starts from `boot/tsk.iv`, the sources and `cog1.fs`, and takes 3 minutes and 650 MB; CI runs it:

1. `bta.fs` annotates `mix.fs`, and from that `cog1.fs` writes itself, byte for byte;
2. `bta.fs` annotates `tsk.fs`'s interpreter, and from that `cog1.fs` writes a compiler;
3. the compiler makes a `tsk` from `tsk.fs`, and that `tsk` writes `boot/tsk.iv` from `tsk.fs`;
4. that `tsk`, whose source (43 KB) and net (256 KB) are not `tsk.fs`'s or `boot/tsk.iv`, writes its own net from its own source.

After a change to `mix.fs`, `./build.sh seed` makes the new seed from the old one. If the old and the new `mix.fs` are right, that takes at most three steps:
`mix(mix, mix')`, `mix(mix', mix')`, `mix'(mix', mix')`. It was tried with a `mix.fs` that names its words `Y1`, `Y2`, ...: three steps, and the result was,
byte for byte, the `cog1` that Python makes from that `mix.fs`. A wrong `mix.fs` can give a seed that writes itself too, so `./check.sh all` comes after. A change to the form of the annotations, which the old seed could not read, would need Python or a step between.

That a seed writes itself does not show that it came from `mix.fs`: a seed with a fault that it passes on would do so too. `./check.sh cogen` makes `cog1` from `mix.fs` with
Python, without the seed, and compares. CI does not run that. So Python is needed to audit the seed, not to build from it.

## Results (2026-12-09)

`./check.sh all` reruns these in about 9 minutes, against rung 3's outputs, which take about 85 minutes to make
(the script's header says how). Interactions are `ivm run`'s totals.

| | size | made by `cog1` in | checked |
|---|---|---|---|
| `mix.fs` itself | | | its residuals are `tl.fs`'s, byte for byte: 11 programs on the row toy |
| `cog1` | 552,336 bytes | 1.61G | reproduces itself |
| the row toy's compiler | 116,018 bytes | 87.5M | its output is `tl.fs`'s on the 11 programs |
| `tsk.fs`'s interpreter's compiler | 460,329 bytes | 1.44G, 40 s | its output is that of rung 3's compiler on the 63 programs and on `tsk.fs`; the `tsk` it makes from `tsk.fs` writes `boot/tsk.iv` |

The compiler of `tsk.fs`'s interpreter beside rung 3's, which `mix.py` made in 72 minutes (`MIX_LAYOUT=4`):

| | rung 3 | rung 4 |
|---|---|---|
| size | 563,393 bytes | 460,329 bytes |
| 63 programs | 94.5M, 5.5 times `tsk` | 125.2M, 7.3 times `tsk` |
| `tsk.fs` | 2.71G, 22 times `tsk` | 2.91G, 24 times `tsk` |

## The analysis in L0

`bta.fs` is `bta.py` in L0, with the row and with pairs kept apart to depth 1 (`ROW=`, `WORD:i:j`, `PAIRS=1`), but without
`CALLER>WORD` and deeper pairs. Where both take a program they have always written the same bytes; `check.sh bta` compares them on 27, among them

| | interactions |
|---|---|
| `mix.fs` | 255M |
| the row toy (`toys.fs`) | 30M |
| `tsk.fs`'s interpreter (`tsk.fs`, then `tski.fs`) | 490M |
| `bta.fs` itself, with 81 memo points | 3.52G |

So there is no Python between `mix.fs`'s source and `cog1`, nor between the interpreter's source and its compiler ("The seed", above);
`check.sh toy` and `tsk` start from `bta.fs`'s annotations too. Python still makes what the checks compare with, and the program texts the toy's compiler
reads. (The compiler of `tsk.fs`'s interpreter reads the source itself, with `RUN` after it.) `tsk.fs`'s interpreter is `tsk.fs` followed by `tski.fs`, a short file of later definitions (a word defined again replaces its body
for every caller): the reader's `SKEY`, the object stack's words, and the interpreter's call, IF and evaluator restated. `bta.fs`
annotates only what MAIN reaches, so the compiler words left in cost it time (490M interactions, against 325M for rung 3's
`mktski.py` copy, which left them out) but change nothing in its output.

- The parser and the effect check are `tsk.fs`'s, so `bta.fs` refuses what `tsk` refuses, also in words that are never called: a word used before
  its definition or DEFER, a use of SKEY where it is not defined. `bta.py` looks only at what MAIN reaches, and takes such programs. What `tsk` lets pass (a `."` or an IF that is not closed, a second `--` in
  an effect), `bta.fs` does too, where `bta.py` refuses or stops with a Python error.
- Both refuse a MAIN that is not `( -- )` or is a memo point, a SKEY or a word of `ROW=` with another effect than it must have, any use of the row as a value, and a call of a
  word that never returns, even in an arm that a constant flag rules out. `refused/` has a program for each refusal.
- `bta.fs`'s messages do not say in which word the fault is; `bta.py`'s mostly do.
- A word that is called may have at most 8 inputs and 8 outputs (`refused/limit-inputs.fs`); `bta.py` has no such limit.
- The table has an entry for each word, signature and number of slots held over the row. All but the word is one number, so an entry is cheap to copy. Every variant is walked in turn,
  in `bta.py`'s order, until nothing changes. That is slow on programs of many words: a chain of 80 words, each calling the one before, takes about 210M interactions, one of 160 takes 1.3G; 80 words that MAIN calls in turn cost as much as the chain of 80. In the size of one body the cost is linear.
- The shuffles are found depth first with a growing bound, which needs no set of states seen and finds the same code as `bta.py`'s
  breadth-first search. It stops at 6 steps, so it refuses some programs `bta.py` takes (`refused/limit-steps.fs`). PAIR is tried if a pair must be built, or if 4 or more different values must be kept once what both stacks have at the bottom
  is set aside: something must be done to the lowest of them, with at most two above it, so without PAIR one would be lost.
- An IF's arms must agree at the end, and a pair kept apart in one arm may have to be built there. So the text of the first arm is put by until the second has been walked.
- Variants are numbered as they are met, now in `bta.py` too. (They were sorted by name.)

Writing it showed two faults in `bta.py` that no test had seen, since every specializer follows the same annotations:

- it dropped an IF's arm that never returns, without a word. It now refuses such arms;
- with `PAIRS`, a word's result can be static in an early round and a pair in a later one. Their join is dynamic, one value, but the body still left two entries, and the
  residual took the wrong one apart (`cases/shape.fs`). Now the body ends by building the pair. No annotation used in rungs 3 and 4 changed.

Random programs (the generators are not in the repository):

- 1,650 well-typed programs with a row and pairs, each with and without `PAIRS=1`, 3,300 runs: no two annotations differed, and in the 2,832 runs that gave a residual (`mix.fs`'s) it printed what the program
  does, on two inputs. The specializer refused 323 (`// error 5`: the arms of a dynamic IF leave different static values), both analyses 131, and `bta.fs` alone 14, for words with more than 8 inputs or outputs. These programs have no recursion and no static input.
- 1,190 older programs without a row, most of them random, with `PAIRS=1`: 962 gave the same annotations and none different ones. `bta.fs` alone refuses 33, for an underflow in a word MAIN does not reach or a word used before its definition, and alone takes 5 with malformed text or
  points. Here `bta.py`'s search was held to `bta.fs`'s 6 steps, as its own takes too long on some.
- The review's own generators, with recursion, static input, rows and shapes that change between rounds: wherever both analyses were run and took the program (about 1,300 were given to both) the bytes were the same, and
  wherever there was a residual (about 1,700 programs) it did what the program does. Memo points that take the row were hardly among them.

## Missing memo points

A word that calls itself and is not a memo point is unfolded, and if nothing static ends that, the specializer runs out of memory. Both analyses now find
the loops that nothing static can end, and refuse them, naming a word on the loop. The rule asks what the specializer can finish: a body if it can finish each item; a call of a memo point, always;
an IF on a dynamic flag if it can finish both arms; an IF on a static flag if it can finish either. What is not in the least such set is unfolded for ever once it is reached.
In `bta.fs` this adds about 2% to the work on `mix.fs`.

Tried by taking the memo points of `points.sh` away one at a time (`mix.fs`, the row toy, `tsk.fs`'s interpreter: 18 points), with `tlmix.py` to see what happens:

| taken away | the analysis | `tlmix.py` |
|---|---|---|
| 13 of `mix.fs`'s 15, and the toy's `READ` | refuses, and names that word | runs out of stack, memory or time |
| `BODY`, both `CALLEE`s | passes | runs out of stack or time |
| `MKZ` | passes | finishes: it is there for its binding times |

Going the other way, from no points and adding each word named, gives for `mix.fs` those same 13 and no others.

- It does not find a loop that has a static exit that is never taken, as in an interpreter (`BODY`, `CALLEE`) that unfolds a recursive program; nor a memo point with ever new static values.
- Making the named word a memo point is not always enough. It may make a static value dynamic, and another loop is named; that took up to three steps in the review's runs. A word that
  takes the row also needs its widths (`WORD:i:j`), and must be called with no slots held over the row. A memo point may not read static input (`tlmix.py` refuses that). And `MAIN`, named when it calls itself,
  cannot be a memo point (`refused/endless-main.fs`): move its body into a word that can.
- Which word on the loop is named depends on the order the variants are met in; both analyses name the same one.
- It refuses a loop that the static values never reach (`refused/endless-unreached.fs`), which the specializer would finish. Making the named word a memo point gets past that.
- The review's 700 random programs, with static and dynamic IFs, rows and pairs, mutual recursion and several loops each, found no difference between the two analyses, no refused program whose loop the specializer reached
  and finished, and no accepted one that ran away on a loop with no static exit. On 799 random programs of mine, 499 of them with about half their memo points taken away, the two analyses named the same word wherever both got that far. They refused 91 for a loop: 79 ran away, 7 finished, and 5 were refused by the
  specializer for another reason. The 4 of those 7 that were looked at have a loop that the static values never reach. One program ran away that was not refused.

## Loops with a static exit: a prototype

`../rung3/two/descent.py`, in Python only, looks for the loops the check above lets pass: those with a static exit that may never be taken, as in an interpreter
(`BODY`, `CALLEE`) unfolding a recursive program. It is size-change termination (Lee, Jones and Ben-Amram, POPL 2001) on `bta.py`'s annotated variants: a loop
of unfolded calls is suspect unless, each time round, some measure of the static values shrinks. The measures are a number's value (taking a positive constant
it is known to be no smaller than, from a static IF; dividing by more than 1), the size of a pair (built from disjoint parts with fewer new nodes than are left out), the sizes of all
the static values together, and the static input (SKEY). Summaries of the words called carry these, with up to 8 alternatives, and a static IF on a known flag takes one arm.
The file's docstring says more. `descent/check.sh` reruns all but the last row of what follows.

| | flagged |
|---|---|
| `mix.fs`, the row toy, `toyra.fs`, `toyra-nc.fs`, `tsk.fs`'s interpreter, with their memo points; `mix.fs` without `MKZ` | nothing |
| `mix.fs` without `BODY`, the toy and `tsk.fs`'s interpreter without `CALLEE` | the loop through it |
| 13 small loops (`descent/`): 7 that run away, 6 that end | the 7 that run away, and one that ends: it counts up to a bound |
| 654 random programs that both analyses take, with half their memo points taken away (the generator is not kept) | nothing; none ran away |

- It can be wrong both ways, so it would be a warning, not a refusal. It is not in `check.sh`, nor in `bta.fs`.
- `tsk.fs`'s interpreter needed most of the machinery: a definition's lookup rebuilds the list it walks, so a size may be a bound on a part of a parameter; a pair
  built in a body is remembered whole; and the fixpoint is run again from nothing, folding from the start the summaries it had to fold, which otherwise keep what was
  joined into them before their callees' summaries were as precise as they became.
- It trusts that SKEY does not read past the end of its input, and that a static value is a finite pair. A memo point's call ends any loop through it,
  though a memo point given ever new static values is still unfolded for ever (`up-forever.fs` with `L` as its memo point).
- Counting up to a bound is not a measure, nor is anything that depends on the arithmetic of numbers beyond these rules. Seen flagged though they end:
  counting down to a bound other than 0, a counter and its bound as two parameters, Euclid's algorithm, and `1 -` or `2 /MOD` moved into a word of its own.
- A review found it passing a loop that runs away (`joined-bound.fs`): joining alternatives kept "equal to parameter i" where only "no larger" held, so a
  test of i vouched for the join. The join now says only "no larger". Other such holes are not ruled out.
- On `bta.fs` with its 80 points it flags the parser's loops, whose class of a token is static though the token is not: the specializer would refuse that anyway.

## What the tests can see

The toy, the 63 programs and `tsk.fs` all passed with that wrong `mix.fs`. So `check.sh small` runs 23 small
subjects (`cases/`) by four routes: `mix.fs`, `tl.fs`, the compiler `cog1` makes, and, but for the 4 that must be
refused, `tlmix.py`. It also runs 14 of the residuals beside their subjects. `mutate.py` measures what they see: it forces each IF of
`mix.fs` to each side, 208 mutants. The cases see 200. Nothing sees the other 8.
By reading, they cannot change an output: three only cost more (an entry copied that could be moved, twice; memo keys
compared without their hashes), one weakens the hash, one runs an empty plan, and three are cases that do not arise (lists of static values of different
lengths, two variants with one hash and the same values, a memo variant that is not in the program). Other kinds of mistake were not tried this way.

`mirror.py` asks what the fixpoint alone sees. For each of the same 208 mutants of `mix.fs`, `bta.fs` annotates it
and, from `cog1.fs`, each generator runs on those annotations until one writes itself, as `build.sh seed` does. On
2026-12-10 (on `l0`, which writes what the IVM writes at each step of the ladder; `l0/README.md`), 182 mutants had
no generator that writes itself within 5 steps and the limits it sets (15M pairs, 50M characters, 2 minutes a run).
26 did: for them `cogen(mix) = cogen` holds with a wrong `mix`. The cases see 20 of those 26, and nothing sees the
other 6, which are among the 8 above. So the fixpoint caught most wrong specializers, but 20 that are wrong in a way
a small case shows each have a compiler generator that writes itself. A mutant stopped by a limit is counted as
having no fixpoint; with more room a few more might reach one.

`mutate.py bta` does the same to the analysis part of `bta.fs`, 460 mutants, with the cases without `PAIRS=2`, `refused/` and `mix.fs`. They see 430. Of the other 30, 27 are as before
the check for missing memo points: 10 are in the shuffle search (what it trims first, its limit of 7 values, when it tries PAIR), 7 only do work whose result is not used, 2 concern a primitive such as EMIT applied to a whole pair, which goes wrong
anyway, and the rest are cases that no test brings about. 3 are in that check: one runs it after another error, which is kept; one walks an empty list as a list of one end; one notes while the table is being filled, too: calls are not noted then, so this only gives the first variant IFs with empty arms, which change nothing. That none of them can change an annotation is not proved.

The review also compared `mix.fs` with `tl.fs` on about 900 random programs, and generated compilers with `mix.fs` on
some of them and on three small interpreters. All agreed, but for ill-typed programs (below).

## Limits

- A subject that goes wrong on static data is not always refused with `// error n`. A static `/MOD` by zero stops
  the run part way through the output, as in `tl.fs`. An IF on a static pair fails in `tl.fs` and the compilers, and in `mix.fs` runs
  out of memory. A subject that reads static input for ever, past its end, is not stopped.
- An annotated program may still fail later. A loop with a static exit that is never taken is unfolded for ever, and `mix.fs` runs out of memory ("Missing memo points"). A row closed while it has values in it, popped when empty, or given
  wrong widths (`WORD:i:j`) gives a residual that `tsk` refuses.
- Run directly, `mix.fs` takes 5.8 times `tl.fs`'s interactions on the toy. The likely cause is that it copies the
  program at each item; a generated compiler has the program static. The ratio is the toy's: on a pattern matcher
  with a long pattern `mix.fs` is the faster (1.8 s against 61 s at 400 characters), as `tl.fs`'s time there grows faster than the pattern.
- `mix.fs` run directly on itself and the toy's annotations, the third projection's work without a `cogen`, runs out of memory.
  `tl.fs` in its place gives the toy's compiler, byte for byte `cog1`'s, in 66.9G interactions and 25 minutes; `cog1` takes 87.5M, 1.3 s. So the speed ratio
  LADDER.md asks for is about 760 on the toy. For `cog1` itself it is not measured: `tl.fs` on `mix.fs` twice was stopped
  after more than an hour, with 7 hours or more expected from the toy's ratio.
- `cogen` takes what the analysis takes: the memo points are given by hand, and a subject marks its static input
  (`SKEY`) and its object stack (a row).
- The compilers write L0, not nets; `tsk` compiles what they write.
