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
   sub-language (numbers, arithmetic, `IF`, calls) and run `mix.py(mix.fs, toyi.fs)`. This is
   the cheapest experiment that is honestly the second projection. Build the inner `mix` two
   ways and compare them on two measures: how much tag dispatch the generated compiler keeps,
   and how good the residuals it writes are.
   - **Online.** Glück calls an outer specializer applied to an inner online one *quasi
     self-application* ("Is There a Fourth Futamura Projection?", PEPM 2009, §4.3, eq. 27).
     It keeps the online specializer's residual quality. Its cost is tag tests left in the
     compiler. Step 1 suggests those tests would be confined to the ten points that vary, and
     those are exactly where online beats offline: constant folding in the interpreted
     program, and inlining at the call points.
   - **Offline**, following the recorded annotations.
3. **Scale the inner `mix` to `tsk.fs`**, the toy's language extended to the full one
   (Glück §7.3: a compiler generator for a small language helps build one for a larger). Add partly known pairs, the residual stack and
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

## Step 1 (2026-12-05): recorded annotations

`trace.py` subclasses `mix.py`'s `Mix` (through a no-op hook, `note`, called before each
item) and records, in each run's final pass, what `mix` decided at each program point of
the subject: whether each call is unfolded or becomes a residual word, whether each `IF`'s
flag is static, and whether each arithmetic, `UNPAIR`, `EMIT` and `KEY` is computed now or
left in the residual. It then joins the records over all runs.

```
cd spike/rung2
DECISIONS_ONLY=1 python3 ../rung3/trace.py GO 1 out/*-toy.fs                  # the toy
DECISIONS_ONLY=1 python3 ../rung3/trace.py MAIN 0 ../../tsk.fs::out/X-static.txt ...
```

(After `run.sh`, which writes `out/`. For `tsk.fs` the runs are the 52 sources of parts 2-4:
`out/*-static.txt` without `grows`. Without `DECISIONS_ONLY`, the argument binding times are
compared too.) The reports are `trace-toy.txt` and `trace-tsk.txt`.

**The decisions are almost all monovariant.** On `tsk.fs`, over 52 sources, 765 program
points are reached and 755 get the same decision in every context of every run. On the toy,
301 of 305. The ten exceptions in `tsk.fs` are of two kinds, and both are where the
*interpreted* program reaches into the interpreter:

- **Its values (7 points).** The number domain's arithmetic (`ARITH`, five ops), its `/MOD`
  (`NP-B`) and the flag of its `IF` (`IF-N`) are static when the interpreted program computes
  on constants and dynamic when it computes on input. Annotating them needs polyvariance in
  the binding times of the object stack's entries: one variant of `ARITH` for static
  operands and one for dynamic ones. A monovariant join makes them dynamic and gives up
  constant folding in the interpreted program, which rung 2's residuals use (`READ`'s first
  step, `b12`).
- **Its calls (3 points).** At `N-RUN` (the interpreter running a callee), the tail call to
  `EVAL` in `EVAL-ITEM`, and `RUN-MAIN`'s `EVAL`, `mix` unfolds or makes a residual word
  depending on whether the interpreted call recurses. That is the classic *specialization
  point*. Offline, these become residual words always. The residual then has a word for
  each word of the interpreted program, as a direct compile does, and loses the inlining
  that made rung 2's residuals cheaper than direct.

Everything else is static or dynamic regardless of the source: the parser, the checker, the
dictionary, the dispatch on items and the object stack's spine.

**The binding-time types vary.** Comparing argument binding times too, 107 points vary. Almost
all of them are calls that carry the object stack, a static spine with dynamic leaves, at
different lengths: `(S . (D . S))`, `(S . (D . (S . (D . S))))`, and so on. An offline analysis
therefore needs a recursive binding-time type, "a list whose cells are static and whose
heads are dynamic", rather than one fixed tree per point. This is the partially static
list of the partial-evaluation literature. The analysis has to compute it, because
recording cannot supply it.

**What this says about the plan.** An offline `mix` for `tsk.fs` is not in trouble. The
annotations are congruent apart from two well-understood kinds of point. Step 2 (an inner
`mix` in L0, on the toy) can follow annotations of this form: the recorded decisions, made
polyvariant over operand binding times at the value points, with the call points always
residual. What the call-point choice costs in residual interactions is not measured yet.
Measuring it is the first thing to do with an offline mode in `mix.py`.

## Step 1b (2026-12-05): what fixing the specialization points costs

`offline.py` is `mix.py` with its call points fixed in advance. At the interpreter's callee
entry (`N-RUN`'s `EVAL` in `tsk.fs`, `CALL`'s in the toy), a call always becomes a residual
word and is never unfolded. Everything else is still decided online, so this measures one
variable. `run.sh` now takes `MIX` and an output directory `O`, and `compare.py` compares
two of its logs:

```
cd spike/rung2
MIX=../rung3/offline.py O=out-offline ./run.sh > off.log
python3 ../rung3/compare.py out/run.log off.log
```

What the first attempts showed:

- **Fixing every point step 1 found fails.** Fixing the evaluator's tail call as well
  (`EVAL-ITEM`) makes a residual word of every item of the source, because that one textual
  point serves them all. Correct, but a graft per item. The callee entry alone is the right
  point.
- **A forced word pre-empts generalization**, which `mix.py` does only when unfolding. A
  static counter then makes a new word for each of its values, without end (`counter`). So
  in a forced word's key, numbers computed under a dynamic `IF` are made dynamic, which is
  the decision an offline analysis would make for them.
- **Growing structure needs its own guard.** `mix.py`'s guard counts nested unfoldings, and
  forced words do not nest. More than 64 forced words now means "grows in structure". The
  most any case needs is 31.

The results, over all 172 runs (160 of them have a residual under both specializers to
compare):

| Variant | Checks passed | Against online: less / same / more | Geometric mean, worst | Against direct: less / same / more |
|---|---|---|---|---|
| Every call at the point is a residual word | 163 | 28 / 24 / 108 | 1.10×, 11.2× | 133 / 13 / 9 |
| Only calls under dynamic control (inside a residual `IF`) | 171 | 4 / 33 / 123 | 1.06×, 1.21× | 106 / 48 / 1 |

- **The first variant** gives static programs a chain of empty residual words. For example,
  `tests/defer.fs` costs 62 interactions against 8, and `strings` costs 123 against 11.
- **The second variant** memoizes only under dynamic control, the usual offline rule
  (Similix). It never costs more than 1.21× online, and is cheaper than or equal to direct
  on all but one run: `gnome-h2` on input `0` costs 60 interactions against 59. There,
  online folded `READ`'s first step into `MAIN`, and offline leaves it as a call.

So an offline specialization point costs about 6% on average against the online `mix`, and
at most 21%. It stays at or below the direct compile almost everywhere, because inlining is
lost only where control is dynamic. Whether a call is under dynamic control depends on the
binding times of the `IF` flags, which are among the value points of step 1 (`IF-N`). An
analysis must compute them per variant.

## Step 2 (2026-12-05): `mix` in L0

`mix.fs` is a specializer for L0, written in L0, about 560 lines. `build.sh` puts `tsk.fs`'s
front end in front of it (the lexer, the parser into bodies, the dictionary, the checker: the
part before "Compiling everything"), so `mix.fs` reads and checks its subject as `tsk` does,
and compiles it with `boot/tsk.iv` to `out/mix.iv`.

```
(echo 'CALL EVAL READ READ ;'; cat subject.fs; echo RUN; cat static-input) | ivm run out/mix.iv
```

The first line lists the specialization points, as caller-callee pairs. `mix.fs` writes the
residual program as L0 source, which `tsk` then compiles.

It follows step 1b's algorithm, not `mix.py`'s, because that removes the hardest part to
write in L0: the restarts.

- **Calls.** Every call is unfolded, except a call at a listed point made under dynamic
  control, which becomes a residual word. Its key is the callee, the static input position,
  and the static parts of its arguments; numbers computed under dynamic control become
  dynamic in the key.
- **Output shapes** of residual words are iterated to a fixpoint. A call whose callee's shape
  is not known yet kills the rest of its path (Bottom, a flag, since L0 has no exceptions),
  and that pass is redone.
- **A dynamic IF** forks the state. Each arm runs with the rest of the word's body, and the
  arms are joined at the word's end.
- **The residual stack** is tracked slot by slot, as in `mix.py`, without its cheaper operand
  ordering.
- **One record** `S` is threaded through every word, the globals (memo table, definitions,
  flags) included. Each arm of a fork hands the globals on to the next.
- **Values are tagged** (static number, number computed under dynamic control, pair,
  dynamic slot), static ones included. L0 cannot tell a number from a pair at run time, and
  memo keys are compared structurally.

`tsk`'s checker caught the stack-effect errors as the file was written. It cannot catch an
argument order mistake that keeps the depth right, and one of those cost a debugging session:
`SET-SHAPE` was handed the shape list as if it were the state.

**Results.** `run-l0.sh` (after spike/rung2/run.sh, which writes the cases to
`spike/rung2/out/`) runs two routes. `TSK=1 ./run-l0.sh` adds the second; the log of the run
below is `results-step2.log`.

- **The toy route:** spike/rung2's toy interpreter running each program, with `MAIN` reading
  n from the input, specialized with the points `CALL EVAL READ READ`.
- **The `tsk.fs` route:** the rung-1 interpreter, `tsk.fs`, with the case's source and `RUN`
  as static input, specialized with the point `N-RUN EVAL`.

In both, the residual is compiled by `tsk` and run on n, against the case compiled directly.

| Case | Compiled directly | Residual, both routes | `mix.fs` run: toy | `mix.fs` run: `tsk.fs` |
|---|---|---|---|---|
| fib | 350,385 | **350,369** | 91.4M | 6.48G |
| evenodd | 698 | **682** | 118.0M | 9.46G |
| sumsq | 605 | **589** | 143.3M | 9.66G |
| rotover | 139 | **112** | 89.4M | 6.45G |
| counter | 194 | **183** | 44.7M | 4.48G |
| counters | 425 | **407** | 201.3M | 14.03G |
| twins | 155 | **143** | 51.2M | 5.64G |
| keys | 143 | **119** | (not in the toy's language) | 7.10G |

Every residual prints what the direct compile prints and costs less, and the two routes give
the same residual. For fib, the residual is the source program:

- `X2` is FIB token for token, apart from a `SWAP SWAP` (free in a net);
- `X3` is `.`;
- `X1` is `READ`, also with a `SWAP SWAP`;
- `READ`'s first step is unrolled into `MAIN`, leaving a `0 +`.

This is the first Futamura projection, performed by a specializer written in L0 and running
on the IVM, on both a toy interpreter and the rung-1 interpreter. The whole run took 11.6
minutes on one core.

Almost all of a `tsk.fs`-route run is `mix.fs` simulating `tsk`'s parser and checker on the
source: a simulated step costs about 5K interactions. Two changes made the route affordable:

- **The subject's words are indexed.** They were a list, walked twice per call: about 250K
  interactions per simulated call in `tsk.fs`. They are now a binary trie on the word id,
  sized to the subject.
- **A fully static pair has its own tag** (4), so walks for slots, skeletons and keys skip
  it whole. The globals are not copied when a dynamic IF forks the state, and the full
  collection of dead slots runs only at forks and at the end of a body.

**Review** (Angel, Gnome, Golem; 2026-12-05).

- **No wrong output.** The Gnome ran about 40 programs and 90 inputs through `mix.fs` (the
  review programs of spike/rung2/progs, tests/*.fs, and its own probes), and found no case
  whose residual printed anything other than the direct compile did.
- **But `mix.fs` failed open.** Several inputs gave a wrong residual or no answer, with exit
  0. These are now fixed, each refusing with a `// error: mix:` line in place of the residual
  (the form of `tsk`'s own errors, which `build.sh` and `run-l0.sh` check for):
  - **Word ids of 1024 and up aliased** lower ones in the trie, which then had 10 levels.
    The trie is now as deep as the subject needs.
  - **A misspelled point name became word 0.** It is now refused, as is a point list that is
    not pairs ending with `;`. Before, an empty input hung.
  - **A call to a word declared but never defined** became the literal 0. It is now refused.
  - **The depth limit made an arm dead,** and the other arm was adopted: a wrong residual,
    caught only by `tsk`'s check of the result. It is now refused.
  - **"No fixpoint" was a comment** before an empty or partial residual. It is now refused.
  - **A missing specialization point hung.** A recursive word reached inside a residual IF,
    not listed as a point, was unfolded without end. An exponential tree was explored before
    the depth limit, then unwound slowly after it. More than 200 nested unfoldings under
    dynamic control are now refused; after a refusal nothing more is explored (a second
    arm is skipped, both arms of a join are dead). FIB with its point missing is refused in
    6.5 s; it hung for more than 15 minutes before.
  - **Static data that grows** under dynamic control made a new residual word at every call,
    so the first pass never ended. More than 256 residual words are now refused.

**Limits and failure modes** (of the version above):

- **Specialization points are given by hand.** A missing one is refused (more than 200
  nested unfoldings under dynamic control), not inferred.
- **More than 2000 nested unfoldings** are refused (static recursion that does not end).
- **No fixpoint after 30 passes** is refused.
- **More than 256 residual words** are refused.
- **Exit status.** The exit status is 0 whatever happens (L0 has no way to set it); a
  refusal or a checker error is a `//` line on stdout.
- **`RUN` is optional.** Without it there is no static input.
- **Two arms reading different amounts of static input are not checked for.** The Gnome
  found they cannot arise: a dynamic flag exists only once the static input is used up.
- **Residual code doubles with each dynamic IF that follows another in one word,** as in
  `mix.py`. The Golem measured 102 KB of residual for 12 such IFs in a row; nothing caps it.
- **`mix.py`'s cheaper placement of operands is not ported.** The Gnome found residuals
  costlier than the direct compile: the Witchhunter's `four.fs`, 460 interactions against
  305, and gnome-h2, 170,800 against 165,172 on one input. The cases of `run-l0.sh` are all
  cheaper.
- **Copying.** Every memo lookup copies the whole memo table, and every residual word copies
  the static input once per pass.

## Step 3 (2026-12-05/06): first self-application, online outer on online inner

The plan was `mix.py(mix.fs, I)`: the Python `mix` specializing the L0 `mix` to an
interpreter `I`, with the program text dynamic. The result would be a compiler for `I`'s
language, written in L0. With the program's length unknown it has not been produced (step
3b produces it for a known length, after changes this attempt pointed to). The outer
`mix.py` runs out of time on the toy interpreter and out of memory on a smaller subject,
`micro.fs`, for the reason "Why an online `mix` is not enough" gives, in a stronger form:
with an online outer as well, the outer `mix` does not even finish. Along the way the
attempt found two bugs in `mix.py`, one a miscompile, and made it about nine times faster
(in calls per second).

**Subjects.**

- `toyr.fs`: the toy interpreter (`spike/rung2/toyi.fs`) with a reader, so that it takes
  its program as text (`progtext.py` writes the text for a case). `mix.fs` specializes it
  to the text of `fib` and returns FIB (187M interactions on the IVM, 2026-12-05).
- `micro.fs`: about 15 lines. A program is a string of `i`, `d`, `s` and other letters
  (add 1, double, square, subtract 1) ending in `;`. It runs on `n`, read afterwards.
  `mix.fs` specializes it to `iids;` and returns `1 + 1 + 2 * DUP SWAP *` (2.16M
  interactions; 2.29M with step 3b's `mix.fs`). The program is kept as one number, five
  codes per digit, so at most 13 operations; the first version kept a list, and failed the
  same way after a slower start (below). With the length known, a list works: step 3b's
  `micro2.fs`.

`run-step3.sh` is the check for when a compiler exists. On nine programs it compares the
compiler's output, character for character, with what `mix.fs` prints for the program,
and runs the compiled programs against `micro.fs`. It has not yet had a compiler to check.

**Bugs found in `mix.py`** (both fixed; the rung-2 sweep, `spike/rung2/run.sh`, gives 176
ok):

- **A generalized memo key reused under static control.** `find_memo` matched any memo key
  that generalizes the call, even a call made with every argument static. Here the
  parser's `REV` of its last token matched the `REVONTO` key generalized for `READ-ALL`
  (the program text, dynamic). The token became dynamic, and so did every dictionary
  lookup after it. A call under static control now takes only an exact key. On the rung-2
  sweep, 44 residuals are cheaper, none costlier, and the residual code is 4% larger.
- **A miscompile in placement.** When one operand was already in place on top and the
  other, still wanted afterwards, was at depth 2, the `ROT DUP` shortcut lifted the second
  above the first, and the operation took it twice: `ROT DUP =` compared a value with
  itself. The cost model crashed on the same pattern. `diag/check.py`, which checks after
  every operation that each dynamic value has its slot, found it.
  `spike/rung2/progs/place-fixed.fs` reproduces it. The bug is on master too (rung 2,
  6106bfd); branch `fix-place` carries the fix.

**Speed.** `leaves` no longer walks values that are wholly static. The unfolding stack is
indexed by word and input position, and `find_memo` skips hashing when no key has the
word's name. In 150 s of cProfile on the toy baseline, the new version completes 8.9 times
as many calls and 11.5 times as many primitive steps as the old one (2026-12-06, load
about 3; the memo fix changes the path slightly, so the work is not identical). The speed
changes leave rung 2's residuals unchanged (the memo fix is what changes 44 of them).

**Measurements.** With the program static as well (`MIX_STATIC_EOF=1`: the static input
is the whole input), `mix.py` merely evaluates `mix.fs`:

| Subject | `mix.fs` on the IVM | `mix.py` evaluating `mix.fs` |
|---|---|---|
| `toyr.fs` with `fib` | 187M interactions, seconds | about 18 minutes per fixpoint pass; the second pass had not finished at 30 minutes |
| `micro.fs` with `iids;` | 2.16M interactions | 2 s, 2 passes |

The second projection does at least this work, and more: it explores both arms of every
test on the program text.

**What stops it.** On `toyr.fs`, after the memo fix, the outer `mix` follows the inner
`mix`'s `DRIVE` loop under static control, unfolding about one frame a second, and was
still going at 30 minutes. On `micro.fs` it fails in under 5 minutes, at 4 GB:

1. **The program as a list.** The inner `mix` holds micro's program as a static list
   whose length the text decides. The outer `mix` cannot describe "a list of unknown
   length whose cells are tagged static". Generalizing the list makes the tags of its
   values unknown.
2. **The program as a number** removes that list, and the failure moves. The inner `KEY`
   returns a static character while the program text lasts and a dynamic one after.
   The outer `mix` cannot know which, and where it joins the two cases (at the end of a
   residual word) the inner value's tag is lost. The inner `mix`'s own operations on such
   a value (`PLACE`'s `PL-ONE`, which tells a number from a pair by its tag) then recurse
   over structure the outer `mix` cannot bound, forking at every level.
3. **Generalizing structure** (`MIX_GEN_STRUCT=n`: after `n` nested unfoldings of one
   word under dynamic control, generalize against an ancestor) did not stop it. Against
   the outermost ancestor it generalized `SEQ`'s `items`, the inner `mix`'s place in the
   subject's code, and with it everything the inner `mix` knows. Against the nearest
   ancestor, against an embedded one (a homeomorphic-embedding whistle), and against one
   whose program numbers agree, the same field went, or `READ-ALL`'s list never did:
   in L0 data a list that grew differs from its ancestor in a tag number, just as a
   different program does. Each variant moved the failure; none removed it.

Joining at `THEN` (`MIX_JOIN_THEN=1`, when both arms agree on everything static) avoids
duplicating the rest of a body after every dynamic `IF`. On the rung-2 sweep it changes
nothing (176 ok, a log identical to the default's, 2026-12-06). In step 3 it was tried, and did not help; step 3b does not use it.

**What this says.** The online inner `mix` decides by looking at tags, and the tags of
values derived from the program text are unknown to the outer `mix`. An online outer
cannot recover them, since it too decides by looking. Glück's quasi self-application
(eq. 27) pairs an online inner with an outer that need not look: offline. The plan's other
branch removes the looking from the inner instead: an inner `mix` that follows annotations
(step 1 recorded them; 755 of 765 points of `tsk.fs` were decided one way on every run)
makes its decisions from the subject's text alone, which the outer `mix` knows. That was
the plan for the next step; step 3b took another route first, changing the online inner
`mix` where the outer lost what it knew, and that route reached a compiler for programs of
a known length. The annotation-following inner `mix` remains the plan for unknown length.

**Opt-in modes added to `mix.py`** (all off by default; the defaults are unchanged apart
from the two fixes): `MIX_GEN_STRUCT=n`, `MIX_JOIN_THEN=1`, `MIX_STATIC_EOF=1`, and
`MIX_TRACE=1`, which prints progress, every new memo key with what added it, and the
unfolding stack each minute. `diag/` holds the tools used: `check.py` (the slot
invariant), `keys.py` (decodes the trace's keys, field by field of `mix.fs`'s state
record), `why.py` (the stack at each restart) and `prof.py`.

## Step 3b (2026-12-06): the second projection, for programs of a known length

`mix.py(mix.fs, micro2.fs)`, with the program's letters dynamic and its length known, gives
a compiler: an L0 program that reads a program's letters and prints, byte for byte, the
residual `mix.fs` prints for it. `run-step3b.sh L` makes the compiler for programs of `L`
letters and checks it on every program of `L` letters over `i d s x`:

| L | compiler made in | compiler size | programs | output same as `mix.fs`'s | compiled runs right (n = 0, 3, 12) | interactions summed over the programs, compiler / `mix.fs` |
|---|---|---|---|---|---|---|
| 1 | 5 s | 126 KB | 4 | 4 | 4 | 32,925 / 5,575,745 |
| 2 | 7 s | 219 KB | 16 | 16 | 16 | 189,891 / 24,559,088 |
| 3 | 9 s | 444 KB | 64 | 64 | 64 | 1,087,273 / 107,393,104 |
| 4 | 13 s | 777 KB | 256 | 256 | 256 | 6,019,507 / 466,728,704 |

(`results-step3b.log` holds the runs.) The outer `mix` makes 4 memo keys and no
generalizations.

**The compiler's contract.** It reads exactly `L` characters, none of them `;`, and
prints what `mix.fs` prints for those characters followed by `;`. `MIX_DYN_CHARS=97,122`
asserted that each is a lowercase letter, but the only comparison it decides is the
subject's `59 =`, so any character but `;` works: the review checked 120 random pairs over
`a` to `z`, and `A`, `0`, space, `{` and a backtick. Nothing checks the contract: given `;`,
fewer characters or more, the compiler prints a wrong program, or ignores the rest.
`MIX_DYN_LEN` also makes the end of input static after the tail, as `MIX_STATIC_EOF` does. The compiler dispatches on each
letter (`DUP 105 = IF ...`) and emits the residual's text; it does the work of `mix.fs` in
about a hundredth of the interactions (0.6% at L = 1, rising to 1.3% at L = 4).

**What made it work.** Each step below removed one way the outer `mix` lost what the inner
one knows; each was found by the stack and the keys at the point of failure (`diag/`):

1. **The program's length, and its letters' range** (`mix.py`: `MIX_DYN_LEN=L`,
   `MIX_DYN_CHARS=97,122`, `MIX_DYN_TAIL=';'`). `mix.fs` reads its whole input into a list
   before it starts; with the length unknown that list is unknown too, and every `EOF?`
   test on it dynamic. With the length known, and each letter known not to be EOF or `;`,
   the list's shape is static and only the letters are dynamic. The compiler is then one
   for programs of `L` letters. (Without the range, `micro2.fs`'s `59 =` test on a letter
   is dynamic, and the parse loop of the subject unfolds without bound.)
2. **A static `IF` walks to the end of the body** (`mix.fs`: `M-IF` calls `WALK`).
   `mix.fs` took a static `IF` by prepending the chosen arm to the items still to walk,
   and returning. When the test is on a letter, the outer `mix` explores both arms, and at
   its join the two states held different items: the inner `mix`'s place in the program
   became dynamic, and with it everything after. `WALK` prepends the arm as before, then
   walks the items to the end of the body before returning, so both arms reach the join
   with none left. (A first version walked only the arm and restored the items after it;
   that cut short the continuation of a dynamic `IF` inside the arm, and the Gnome's
   review found residuals up to 50% costlier and a subject that ran out of memory.)
3. **Canonical slot names** (`mix.fs`: `WALK` ends with `RENUM`). `mix.fs` names residual
   slots from a counter, so an arm that emits `1 +` and one that emits `2 *` leave the same
   stack layout under different names, and the join made them dynamic; looking a slot up
   by name was then a dynamic search. The slots an arm made are now renamed from the
   counter's value at its start, bottom up, and the counter set after them. Older slots keep
   their names, so the joins of `mix.fs`'s own dynamic `IF`s are unaffected.
4. **Sharing at joins** (`mix.py`: `MIX_JOIN_SHARE=1`). `mix.py`'s join made each differing
   position a new dynamic value, so a slot number kept both on the inner stack and in the
   inner list of slots became two unrelated values. Positions holding the same pair of
   values in the two arms now become one value (anti-unification), and a value compared
   with itself (`=`, `<`, `-` of one slot) is decided.
5. **Printing without reversing** (`mix.fs`: `.RCODE`). The residual code, a list whose
   length the program decides, was reversed into an accumulator before printing: a loop
   over growing static data. It is now printed by recursion, oldest first, which the outer
   `mix` folds as an exact repeat.
6. **`n` dynamic on every path** (`micro2.fs`). In `micro.fs`, `READ` finding no digit
   leaves a static 0; in that branch, `OP` applied to an unknown letter gives a number known
   to the inner `mix` but not to the outer one, and printing it (`.`, a loop on its digits)
   does not terminate. `micro2.fs` reads n's first digit with `KEY`. This one changes the
   subject, not `mix`.

Changes 2, 3 and 5 are in `mix.fs`. On the step-2 checks (`run-l0.sh`, with `TSK=1`) its
residuals are unchanged (15 ok, every residual column identical) and it costs 0.6 to 3.4%
more interactions, the renaming's cost: `WALK` renames on every static `IF`, in the first
projection too. On the review's 595 random subjects (static and dynamic `IF`s nested two
or three deep, shuffles, pairs, `/MOD`, `KEY`), every residual costs what the old `mix.fs`'s
did and prints what the direct compile prints. Changes 1 and 4 are opt-in modes of `mix.py`; with them off, the rung-2
sweep is unchanged (176 ok, the same log).

**Tried and dropped** (not kept as modes):
folding only under homeomorphic embedding instead of shape equality (the inner `mix`'s
place was already dynamic: the join, not the whistle, lost it); never generalizing a
number computed under dynamic control (nothing folded: the inner `mix`'s recursion on the
program is a compile-time loop the outer must fold); generalizing all but named fields of
`mix.fs`'s state (same cause as the first); `MIX_GEN_STRUCT` on the printing loop (it also
fired on the inner `mix`'s own list reversal, which shares the word).

**What it does not show.** The compiler is for one length at a time; a program of unknown
length is still out of reach, since `mix.fs` reads its input into a list first, and the
list's length is then the program's. `micro2.fs` is small and has no loops in the
subject's program. Changes 1 and 4 tell the outer `mix` facts it could not find itself (the
length, the letters' range); 4 is general, 1 is a stand-in for what an offline outer would
know from a binding-time analysis of `mix.fs`. `toyr.fs` (the toy interpreter) is untried
with these changes.

## Step 3c (2026-12-06): the second projection with the length unknown

`unk/run.sh` (log: `unk/results.log`) runs `mix.py` on `mix.fs` and `micro2.fs` as step 3b
does, but with no `MIX_DYN_LEN`: every character after the subject is dynamic, so the
program's length is unknown. All three runs reach their time caps with no output.

| Run | Cap | Where it was |
|---|---|---|
| a: `MIX_JOIN_SHARE` | 20 min | `READ-ALL` unfolded 878 levels deep under dynamic control, one memo key |
| b: and `MIX_GEN_STRUCT=1` | 10 min | the same, 589 levels; no generalization |
| c: and `MIX_GEN_STRUCT=20` | 15 min | `READ-ALL` and `REVONTO` generalized; then 2,900 levels deep in the inner `mix`'s own unfolding of micro2's `PROG`, under static control |

- **a.** `READ-ALL` (`mix.fs`) reads all of `mix.fs`'s input into a list before it
  specializes anything. With the length unknown, each step's end-of-input test is
  dynamic, and the outer `mix` unfolds the next step without folding.
- **b.** Generalization needs an ancestor whose program numbers agree (`strict`), and a
  grown L0 list differs from its ancestor in a cell's tag (`CONS` 1, `NIL` 0). The
  fallback, any ancestor, starts only past 4 × 200 levels, which the outer reaches at
  about one level a second.
- **c.** With the threshold at 20, `READ-ALL`'s list is generalized and the outer `mix` gets
  past it. It then follows the inner `mix` under static control, through a repeating
  frame (`M-CALL UNFOLD … M-IF DYN-IF ARM2`), the inner unfolding micro2's `PROG` under a
  test that is dynamic to it.
- **The inner alone.** `mix.fs` on `micro2.fs` with no program at all refuses after 216M
  interactions: "more than 200 nested unfoldings under dynamic control". `PROG` builds a
  list of unknown length under a dynamic test, and the online inner `mix` does not
  generalize.

So the length mode was doing two jobs: it bounded the outer's loop over the input, and it
made every inner `KEY` static or dynamic by its position. Both point to binding times
fixed by the subject's text, which step 4 (`OFFLINE.md`) takes up: the inner follows
annotations, and the outer is given a division of the inner.

## Step 4 (2026-12-06): a first offline pass

Plan, log and evaluation: `OFFLINE.md`. Neal: "Let's do a first pass as offline then
evaluate the standing." The inner, `omix.fs`, is generated from `mix.fs` by `mkomix.py` (30
checked edits then; 33 after step 4b): static input by annotation (a subject word `SKEY`), no depth counters, an
opaque tag for static structure (5), frame-local unfolding, and separate copies of list
words by binding time. The outer is `mix.py` with a division (`MIX_DIV`, new, off by
default): named arguments or state fields made dynamic at calls under dynamic control.

`run-step4.sh first`: `omix.fs` on `micro2a.fs` gives `mix.fs`'s residual on `micro2.fs` for
all 340 programs (684.8M interactions summed, against 604.3M). `run-step4.sh second`: with
no length mode and an eight-entry division, the outer folds micro2's loops and stops in
pass 18 (93 s): the residual stack's slots, a list of unknown length of tagged values, are
beyond `mix.py`'s first-order shapes. No compiler yet. `OFFLINE.md` lists the three kinds of
stop met and fixed, and three ways past this one. (Superseded by step 4b, below: the script
now runs step 4b's `omix.fs` and division.)

## Step 4b (2026-12-06): tag-free placement lists, and a working compiler

Log: `OFFLINE.md`, "Step 4b"; results: `results-step4b.log`. Option (b) of step 4's
evaluation: `SETTLE` keeps the kept slots as slot numbers, and makes each a value only as it
places it. Two more stops of the third kind followed (rolls and picks took the whole state;
the ast shared its list words with slot lists), then a fixpoint: `run-step4.sh second` makes
a compiler in 45 s (21 passes, 57 memo keys) with no length mode. That compiler ran out of
memory on every program: a bug in `mix.py`'s `place` (a slot of `keep` moved by `ROT DUP`
while `settle` laid out an arm, so the code after a join read the wrong slots), found with
the tools now in `diag/` (`genprov`, `l0diff`, `wordcheck`, `shadow`) and fixed. With the
fix, `run-step4.sh check`: on 380 programs (all 340 of 1-4 letters, 40 random of 5-10), the
compiler's output is `omix.fs`'s byte for byte, and the compiled programs are right on
n = 0, 3, 12; 13.7M interactions summed against `omix.fs`'s 796M. `omix.fs`'s first
projection now costs 688.8M interactions summed against `mix.fs`'s 604.3M (+14%). Rung 2's
`run.sh` passes with the fix, and step 3b (L = 1-4) gives compilers of the same sizes and
the same interaction counts as the table above. After review, the division has six entries
(leave-one-out: each is needed; `OFFLINE.md`): 50 s, 22 passes, and 13.6M interactions
summed over the 380 programs. Not yet rung 3: one subject (micro2), and no comparison with
`tsk.fs`.

## Net reduction with an open port (2026-12-06)

The Poet's idea 8 (no `mix` at all): reduce the interpreter's net with the program fixed
and n left as a free port, and read the normal form as the compiled program. Files:
`netpe/` (`run.sh`, `openport.py`, `micro3.fs`, `results.log`).

**The IVM itself cannot.** `ivm run` refuses a net with an unconnected wire
(`DisconnectedWire`), and it prints nothing of the net it ends with. The test therefore
uses `inets`, which follows the IVM's rules (inets' own tests hold it to `ivm run`'s output
and interaction counts on thirteen programs; inets README), accepts free ports and prints the final net.

**The subject.** `micro3.fs` is `micro2.fs` with the program `iids` built as a literal list
instead of read with `KEY` (`inets` has no `read_char`), and words that take n on the stack.

**Results**, each a normal form with nothing left to reduce:
- `SPEC` (`P RUNP`) with n free: 245 interactions, leaving `out = (n + 1 + 1) * 2`, then
  duplicated and squared. No trace of the interpreter is left: this is the first
  projection, by plain reduction.
- `SPECP` (`P RUNP .`) with n free: 248 interactions. The same arithmetic, then the first
  comparison in `.` (`n < 10`) waits on n, leaving a branch whose arms are references to
  `.`'s own continuation nets. Code after a test on a free value stays unspecialized.
- `RUNP` with the program and n free: 4 interactions. It stops at the first test of the
  list's tag. With the program free, every branch of the interpreter waits on it, so
  reduction does nothing toward the second projection.

**What it shows.** Where the interpreter's control depends only on the program, reducing
its net with the run-time input open is a complete first projection for micro, at a
cost of a few hundred interactions. It confirms S2's finding from the other side: what
reduction lacks is a residual for code after a dynamic test, and it lacks it most
for the second projection, where nearly everything is a dynamic test. The residual is a
net, not L0 text, so it has no object language to feed back to `mix` or to `tsk`. It does
not show what happens when the interpreted program loops on run-time data (micro's
programs cannot), where the arms would refer to the interpreter's own words.
