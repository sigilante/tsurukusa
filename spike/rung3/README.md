# Toward rung 3: a self-applicable `mix`

*Prefatory note, 2026-12-05, written before any code. Rung 2's prototype
(`spike/rung2/mix.py`, in Python) performs the first projection on the rung-1 interpreter:
`mix(tsk.fs, source)` is the source program, within the interactions of compiling it
directly, on every case checked (spike/rung2/README.md). This note says what comes next,
why, and how it will be tested.*

## What is left

Rung 2 promised a specializer *for* L0, *written in* L0. The Python prototype delivers the
first half. Rung 3 is the second projection, `mix(mix, I) = compiler`, and it needs the
second half: the `mix` being specialized must be an L0 program. So finishing rung 2 and
starting rung 3 are one job, and it is done with rung 3 in view.

## The second projection, concretely

In `mix(mix, I)` there are two specializers, the outer one and the inner one. The outer
`mix` runs on the *text* of the inner `mix`. The inner `mix`'s inputs are split: `I`, the
interpreter, is known, and `p`, the program to be compiled, is not. Whatever the inner `mix`
does that depends only on `I` happens now; whatever depends on `p` is left in the residual.
That residual takes `p` and returns `mix(I, p)`, the compiled `p`: it is a compiler, derived
rather than written. Rung 1's wire domain is the same kind of object, written by hand, so
rung 3's last test is to put the two side by side.

Futamura's equation asks only that the inner `mix` be an L0 program. The outer one may be
`mix.py`. A fully symmetric `mix(mix, mix)` in L0 is rung 4's business.

## Why an online `mix` is not enough

`mix.py` is *online*: it decides whether each value is known by looking at the value. Inside
`mix(mix, I)`, the values the inner `mix` looks at belong to `p`, which is unknown. So all of
those decisions are unknown, and the outer `mix` can only copy the inner one into the
residual, tag tests and all. That is the textbook failure. The classic answer (Jones, Sestoft
and Søndergaard, 1985) is *offline* specialization. A binding-time analysis first marks
every value of the subject static or dynamic, from the subject's text alone. The specializer
then follows the marks and never looks at a value to decide. Under self-application the marks
depend only on `I`, which is known, so the inner `mix`'s decisions are known too and drop out
of the compiler.

So the L0 `mix` is not a transcription of `mix.py`. It has two parts:

1. **Annotations**: for each word of the subject, which input slots (and which parts of
   partly known pairs) are static, which calls unfold and which become residual words, and
   which numbers are generalized. L0's stack effects are static and checked, which makes this
   tractable.
2. **A specializer** that follows the annotations.

## Order of work

The Poet's consult (2026-12-05) changed the order. The annotations need not be *inferred* at
first: `mix.py` already makes every one of those decisions online, so they can be *recorded*.

1. **Record annotations from `mix.py`'s runs.** At each program point of the subject, log
   what `mix.py` decided (static or dynamic, unfold or memoize, generalize or not) across all
   the cases in `spike/rung2/run.sh`, then join the logs. If one point is decided differently
   on different runs, an offline `mix` for `tsk.fs` is in trouble however it is built. That
   is worth knowing before writing any L0. This takes a day, in Python.
2. **Asymmetric self-application on the toy.** Write a small inner `mix` in L0 for the toy
   sub-language (numbers, arithmetic, `IF`, calls) and run `mix.py(mix.fs, toyi.fs)`. First
   make the inner `mix` online, to measure the expected failure: how much of the tag dispatch
   stays in the generated compiler. Then make it follow recorded annotations, and see how much
   of the dispatch goes away. This is the cheapest experiment that is honestly the second
   projection.
3. **Scale the inner `mix` to `tsk.fs`.** Add partly known pairs, the residual stack and
   generalization. Then check it as in "How it will be tested" below.
4. **Infer, don't record.** Replace the recorded annotations with an analysis, or with a
   binding-time check over hand-written annotations, so that the compiler generator does not
   depend on a corpus.

## What the L0 `mix` must keep

What made `mix.py` work on `tsk.fs`, each item found the hard way:

- **Partly known pairs.** The interpreter's object stack is a known spine with unknown
  leaves, and it must cost nothing in the residual.
- **Leaves flattened right to left**, so that a list's head is on top. This must hold in
  every place that turns a value into residual slots.
- **The residual stack, tracked slot by slot.** Operands are fetched by free `SWAP` or
  `ROT` where possible, in the cheapest order. Dead slots are dropped.
- **Generalization by where a number is computed.** A number computed under a dynamic `IF`
  and reached again through recursion is made dynamic. The program's own literals are not.
- **The refusals**: data that grows in structure, residual words that would read static
  input, and arms that read different amounts of it.

## How it will be tested

- **Recorded annotations against behaviour.** Specializing with the recorded annotations
  gives the same residuals as `mix.py` online, on every case of `spike/rung2/run.sh`.
- **The L0 `mix` against the prototype.** On those cases, `mix.fs` run on `ivm` writes
  residuals that give the same output as the prototype's, at no more interactions.
- **Rung 3 itself.** `mix.py(mix.fs, tsk.fs)` gives a program `comp`. `comp(p)` must give
  the same output as `mix(tsk.fs, p)` on every test program, and do so within a stated
  factor of its work. Then `comp` goes beside rung 1's hand-written wire domain and is
  compared on output, size and work per program.

## What could stop it

- **Recorded annotations may not be congruent.** One point might be static on one run and
  dynamic on another. Generalization is the likely place: `mix.py` decides it online, from
  where a value came from.
- **Offline is weaker than online.** If the annotations must be conservative, rung 2's
  residuals get worse before rung 3 gets anything.
- **Memo lookups in L0.** `DUP` copies a structure in full, so comparing static skeletons
  may be costly. Restarts were already slow in Python: 184 s for twenty words.
- **Self-application cost.** The specializer is a large program, and self-application
  treats its text as data. Rung 1's interpreted self-compilation took 436 billion
  interactions, which is a warning.
