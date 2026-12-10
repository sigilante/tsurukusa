# The Futamura ladder, climbed in L0

*Plan, 2026-12-04. Background: the Futamura projections (FUTAMURA.md in english-ivy) and
spikes S2 and S2b in DESIGN.md. Rung 0 is where the project stands; each later rung names its
test and what it costs.*

## Why

A *specializer* (`mix`) takes a program and part of its input and returns the program with
that input built in. The three projections:

1. `mix(interpreter, source) = executable`;
2. `mix(mix, interpreter) = compiler`;
3. `mix(mix, mix) = compiler generator`.

S2 and S2b tested the first projection with a tool we already had, Vine's optimizer, which
reduces a net that still has open ports. Where control is static, it removed an interpreter
completely. Where an `IF` depends on run-time data and words recurse, it did nothing. Going
further needs a specializer that makes one specialized copy of each word and reuses it: a
*polyvariant* specializer. That is the machinery that kept the second and third projections
in research.

The ladder climbs the projections one rung at a time, in L0, on the IVM. Every rung keeps
the bootstrap fixpoint.

## Constraints

- Nothing depends on Vine's language: no `vi:` agents, no Vine compiler at run time, no Vine
  optimizer (DESIGN.md, "Dependencies: the IVM, not Vine"). What remains is the machine: the
  `ivm` binary, built from VineLang/vine, and its host extrinsics, whose names carry Vine
  prefixes (`vi:n32:add`, `root:io:print_char`). The Vine seed is scaffolding, needed once.
- Net names live in our own namespace, `tsk:`.
- One lowering table, in `tsk.fs`, is the only code that spells IVM agents (`ivm:x`,
  `ivm:y`, …) and the prefixes of the IVM host's extrinsics (`vi:n32:`, `root:io:…`). The op
  suffixes (`add`, `rem`, `ne`, …) and the entry point `iv:main` are still spelled where they
  are used.
- Every rung's compiler is kept in `stages/N/` (source, compiled fixpoint, seed), and each
  stage must build the next (`tests/stages.sh`, stages/README.md).

## Rung 0: written by hand (done)

`seed/tsk0.vi` and `tsk.fs` are two compilers written by hand. They agree byte for byte on
every test, and `boot/tsk.iv` compiles `tsk.fs` back to itself. That shows consistency, not
derivation: one author wrote both to the same algorithm.

## Rung 1: one evaluator, two domains (the hand-written cogen) — done, 2026-12-04

`tsk.fs` becomes a parser and one evaluator, `EVAL`, which walks a word's body and calls a
*domain* at the three points where interpreting and compiling differ:

| At | Number domain: the interpreter | Wire domain: the compiler |
|---|---|---|
| a primitive | compute it on values | write its equation; push the output wire |
| `IF` | run the arm the flag picks, then the rest | write an `ivm:branch`; compile **both** arms and the rest as fragments |
| a call | run the callee's body | write a graft; never enter the body |

Those three rows are exactly the decisions a specializer's binding-time analysis would make,
made here by hand once. Values are dynamic, control at an `IF` is dynamic, and a call is left
in the output, with one copy per word. In the terms of partial evaluation, the wire domain is
the program's *generating extension* (Birkedal and Welinder, "hand-writing program generator
generators", 1994).

Changes:

- **Parse first.** The whole program is read into a dictionary of bodies. Each body is a list
  of items: literal, primitive, call (resolved to an id), `IF` (a then-list and an else-list),
  and `."` text. The rest of the list after an `IF` is its continuation. An interpreter runs
  words more than once, so it cannot evaluate from a stream it reads once.
- **A mode flag stands in for the domain.** L0 has no quotations, so the domain is a mode
  tested at each of the three points: the domain is *defunctionalized*.
- **Two levels of I/O.** In the number domain, `EMIT` prints. In the wire domain, it writes a
  `print_char` equation and threads the object program's `IO` as a wire.
- **`tsk:` names and the lowering table.** Nets are named `tsk:w3`, `tsk:w3::t5`. The seed is
  updated to match.
- **Interpreter mode is selected by a `RUN` token** at the top level of the source.

Tests:

- **Compiler mode still reaches the fixpoint.** It must also equal the seed's output on every
  test program.
- **Interpreter mode matches the compiled program.** On every test program, its output must
  equal the output of the compiled program run on `ivm`.

The second test is the differential check, interpreter against compiler. It is the trust
oracle that rung 0 lacked.

Cost: days.

### Rung 1: results (branch `rung1`)

`tsk.fs` (about 460 lines of L0) parses the source into bodies, then runs one `EVAL`.
`EVAL` takes the next item and, according to a mode, calls the number domain or the wire
domain at each primitive, `IF` and call. The walk is shared; what differs is whether a
primitive computes or writes its equation, whether an `IF` takes one arm or compiles both and
the continuation, and whether a call runs the body or writes a graft. Net names are in
`tsk:`, and a lowering table of eleven words is the only code that spells IVM agents or the
host extrinsics' prefixes. The seed was changed to `tsk:` names to match.

Rung 1 also gave `tsk.fs` the seed's checking, which stage 0 lacked (review, 2026-12-04): a
pass over each parsed body reports underflow, unequal `IF` arms, a wrong effect, unknown words,
tokens outside a definition and a missing `MAIN`; for those six kinds its messages are exactly
the seed's. Errors of broken structure (a missing effect, an `IF` arm ended by `;`, a stray
`ELSE` or `THEN`) are still reported only by the seed; DESIGN.md, "Checking and refusal", lists
them. A program with errors is refused by both compilers: errors only, no net; and the
interpreter does not run it.

What `tests/boot.sh` checks, and all of it holds:

- **Fixpoint.** The seed compiles `tsk.fs` to `boot/tsk.iv`, and `boot/tsk.iv` compiles
  `tsk.fs` back to itself byte for byte.
- **Agreement with the seed.** On every test program, compiler mode writes exactly the
  seed's output.
- **Interpreter against compiler.** On every test program, interpreter mode prints exactly
  what the compiled program prints. This is the trust oracle that rung 0 lacked.
- **Refusal.** On every program the seed refuses, except those marked seed-only, `boot/tsk.iv`
  writes exactly the seed's output, and interpreter mode runs nothing.

Two further checks, run by hand rather than in CI:

- The interpreter, running the compiler on the compiler's own source, writes `boot/tsk.iv`
  byte for byte (commit 032935e, which has the checking pass; its `tsk.fs` and `boot/tsk.iv`
  are stage 1's, `stages/1`). That took 206.5 billion interactions in 81.7 minutes at 42M a second,
  with a 2.3 MB heap. So the interpreted compiler, too, sits at the fixpoint. Before the
  checking pass (commit e99189d) the same run took about 126 billion interactions.
- The interpreter, running the compiler (`tsk.fs`) on `fib.fs`, writes the seed's output
  (740M interactions, 10.8 s). This was run at e99189d, before the checking pass, and not
  rerun since.

Self-compilation by stage 1's `boot/tsk.iv` costs 114.2M interactions and 1.7 s (`ivm run -d`), with
depth 19.0M and breadth 6. That is 1.7× less than rung 0's 196M. Without the checking pass it
was 79.8M (2.5× less); checking costs about 40%.

Getting there took three fixes, all one mistake: `DUP` copies a structure in full and at
once.

- **Bodies kept only in the list of definitions.** At first, dictionary entries carried the
  parsed bodies. Every lookup copied the dictionary, so it copied every body in the program
  (13.4 billion interactions).
- **Getters that copy one field.** They copy the field they read, not the whole record.
- **`NIL?` tests the tag.** As `DUP SPLIT NIP 0=`, it copied the whole remaining list, so
  every list walk was quadratic. This was the one that mattered: 2.1 billion became 79.8
  million. Rung 0 paid it too, in its dictionary scans.

The interpreter has the same kind of fix: a call copies only the callee's body, not all of
`defs`.

What rung 1 is and is not. The compiler is still written by hand, but it is now the
interpreter with a different value domain, and the two are checked against each other.
That is the hand-written cogen. No specializer derived anything; that is rung 2.

## Rung 2: a specializer for L0, written in L0 (the first projection, mechanical)

`mix(program, static inputs)` returns a residual L0 program, which `tsk` then compiles.

- **Binding-time analysis.** Stack effects are static, so every word's stack shape is known.
  Analysis marks each slot static or dynamic and propagates the marks through words. This is
  far simpler than for a language with dynamic stacks.
- **Polyvariant calls.** Each call is specialized for its word and the values of its static
  arguments. The specializations are memoized and emitted as new words.
- **Generalization.** A static value that grows without bound (a counter) is made dynamic,
  or specialization would not terminate. This is the heuristic, hard part.

Test: `mix(I, p)`, where I is rung 1's interpreter written as L0 and p is a program.
Measured against *Jones optimality*: specializing a self-interpreter to p should give a
program essentially as good as p. Concretely, the residual's interaction count should be
within a stated factor of `tsk(p)`'s.

A spike first: `mix` for a sub-language with only numbers, arithmetic, `IF` and calls,
specializing the interpreter to FIB. The spike shows whether binding-time analysis and
memoization stay manageable in L0.

Cost: weeks, mostly in generalization.

## Rung 3: the second projection

`mix(mix, I)` gives a compiler. The hard part is *self-application*: `mix` must be written in
the part of L0 that `mix` handles well. In practice that means offline, with binding times
annotated in advance, as Jones, Sestoft and Søndergaard did in 1985.

Test: the generated compiler beside `tsk.fs`, compared on output, size and work per program.

## Rung 4: the third projection, and a second fixpoint

`mix(mix, mix)` gives `cogen`, and `cogen(I)` gives a compiler. Fed the `mix` it came from,
`cogen` reproduces itself: `cogen(mix) = cogen`. That fixpoint is not an extra achievement.
Every compiler generator made by the third projection has it, by construction (Glück, "Is
There a Fourth Futamura Projection?", PEPM 2009, Theorem 1). It serves two other purposes:

- **A correctness test** (Glück §5.4). If the regenerated `cogen` differs textually from the
  original, `mix` has a bug. That is the same discipline as rung 0's bootstrap fixpoint.
- **A speed measure.** The ratio of the two ways of producing `cogen`, by double
  self-application and by `cogen` applied to `mix`, measures how efficient `cogen` is.

**A cheaper route than double self-application** (Glück §5, eq. 42; the language rule of
Fig. 5). Write `cog_ijk = s_i(s_j, s_k)`. Then `cog_011 = mix.py(mix.fs, mix.fs)` already
behaves like `cog_111 = mix.fs(mix.fs, mix.fs)`, and `cog_011(mix.fs)` *is* `cog_111`. A
compiler generator takes its languages from the specializer it is applied to, so `cog_111`
is an L0 program even though `mix.py` is Python. The chain is:

1. `cog_011 = mix.py(mix.fs, mix.fs)`;
2. `cog_111 = cog_011(mix.fs)`;
3. the test: `cog_111(mix.fs)` equals `cog_111` byte for byte.

Double self-application multiplies the costs of the levels of interpretation, and the chain
adds them. That matters on a machine where one level of interpreted self-compilation cost
436 billion interactions. The chain does not excuse a weak `mix.fs`, though. It gives the
same `cog_111` as double self-application, so a poor `mix.fs` gives a poor `cogen` either
way.

## A parallel track: `mix` on nets

S2 showed that reducing a net with open ports already performs the first projection wherever
control is static. To go further, the reducer would leave a graft whose branch depends on
run-time data as a named net, keyed on its static context, and reuse it. Net reduction would
then be a polyvariant `mix`.

The open question is whether a net's sharing can provide that reuse. Optimal reduction shares
the reduction of identical subterms, which is close to the memoization a polyvariant
specializer needs.

This track changes a reducer (Vine's Rust engine, or `inets`), so it is an experiment, not
the main line.

## Order

Rung 1 is done (stage 1). Next: the rung-2 spike, then a decision on climbing further.

Status, 2026-12-04: rung-2 steps 1 and 2 done on branch `rung2` (spike/rung2/README.md). A
prototype `mix`, in Python, specializes a toy interpreter to FIB with a residual equal to FIB
(350,330 interactions, as compiled directly). Open: generalization, `mix` in L0, and the
rung-1 interpreter as the subject.
Status, 2026-12-05: generalization added to the prototype; the rung-1 interpreter (`tsk.fs`,
its number domain now passing a callee only its declared inputs) specializes to its source:
`mix(tsk.fs, fib source)` is FIB, 350,378 interactions against 350,385 compiled directly.
Next: `mix` in L0.
Status, 2026-12-05 (after review by the Angel and the Gnome): branch `rung2` changes `tsk.fs`
(stage 2 in progress): the interpreter's `N-CALL` passes a callee only its declared inputs.
Self-compilation now costs 120.9M interactions; the interpreted self-compilation is being
rerun on it. The rung-1 figures above are stage 1's. `spike/rung2/run.sh` now checks outputs
and fails on a mismatch; the fib residual is 350,376 interactions (the 350,378 above included
a wrapper call in the harness). `mix` refuses static data that grows in structure.
Status, 2026-12-05 (self-interpretation rerun): on branch `rung2`'s `tsk.fs` (the slicing
`N-CALL`), the interpreter running the compiler on the compiler's own source writes
`boot/tsk.iv` byte for byte: the fixpoint holds through the interpreter. 435.9 billion
interactions in 124 minutes (`ivm run -d`), heap 2.8 MB; stage 1's same run took 206.5
billion. The slicing costs the interpreter about 2.1× here, against 1.19× on `fib.fs`
(83.0M against 69.8M interactions). Where the extra cost goes has not yet been measured.
Status, 2026-12-05 (rung 3 begun): PR #3 (`rung2`) open. On branch `rung3`,
spike/rung3/README.md is the prefatory note: the second projection needs only the inner
`mix` in L0; an online inner `mix` would leave its tag dispatch in the compiler, so the
inner `mix` follows annotations. First step: record those annotations from `mix.py`'s runs
and test whether they are congruent.
Status, 2026-12-05 (rung 3, step 1): recorded from `mix.py`'s runs over 52 sources, 755 of
765 program points of `tsk.fs` get one decision in every run. The ten exceptions are the
interpreted program's arithmetic and `IF` flag (static or dynamic with its data) and three
call points (the specialization points). Offline annotations look feasible; they need a
recursive binding-time type for the object stack (spike/rung3/README.md).
Status, 2026-12-05: rung 4 restated after Glück (PEPM 2009). The self-reproduction of
`cogen` is a structural property of the third projection, used here as a correctness test.
A three-step bootstrap from `mix.py` reaches the same `cogen` more cheaply. Rung 3, step 2
now compares an online inner `mix` (Glück's quasi self-application) with an offline one.
Status, 2026-12-05 (rung 3, step 1b): with the interpreter's callee entry fixed as a
specialization point and memoizing only under dynamic control (`spike/rung3/offline.py`),
171 of 172 checks pass. Residuals cost 1.06× the online `mix`'s on average (worst 1.21×),
and at most one interaction more than the direct compile.
Status, 2026-12-05 (rung 3, step 2): `mix` written in L0 (`spike/rung3/mix.fs`, run on the
IVM) specializes the toy interpreter to each of spike/rung2's seven toy programs, with
residuals correct and cheaper than the direct compile. For fib the residual is FIB (350,369
interactions against 350,385). This is the first projection in L0. Next: `tsk.fs` as its
subject.
Status, 2026-12-05 (rung 3, step 2, continued): `mix.fs` applied to `tsk.fs` and the FIB
source returns FIB (350,369 interactions against 350,385 compiled directly). This is the
first projection on the rung-1 interpreter, by a specializer written in L0. The run cost 6.6
billion interactions, mostly in simulating `tsk`'s parser.
Status, 2026-12-05 (rung 3, step 2 reviewed): the Angel, the Gnome and the Golem reviewed
`mix.fs`. They found no wrong residual among about 40 programs, but several ways it failed
open (aliased word ids past 1024, misspelled points, undefined words, limits that gave a
partial residual, hangs on a missing point). Each is now refused with a `// error: mix:`
line. All 15 checks (7 toy, 8 through `tsk.fs`) pass in 11.6 minutes
(`spike/rung3/results-step2.log`). Next: step 3, self-application on the toy.

Status, 2026-12-06 (rung 3, step 3, first attempt): `mix.py(mix.fs, I)`, the online Python
`mix` specializing the online L0 one, did not produce a compiler: on the toy interpreter it
was still going at 30 minutes, and on `micro.fs`, a 15-line subject, it ran out of 4 GB. The inner `mix`
decides by tags, and the tags of values derived from the program text are lost at the outer
`mix`'s joins; four generalization heuristics each moved the failure without removing it.
The attempt found two `mix.py` bugs, a generalized memo key reused under static control
(fixing it makes 44 rung-2 residuals cheaper, none costlier) and a placement miscompile
(`ROT DUP =`, on master too; branch `fix-place`), and made `mix.py` about nine times faster.
Next: an inner `mix` that follows annotations, so that its decisions come from the
subject's text, which the outer `mix` knows (`spike/rung3/README.md`, step 3).

Status, 2026-12-06 (rung 3, step 3b): the second projection works on a small subject, for
programs of a known length. `mix.py(mix.fs, micro2.fs)` with the program's letters dynamic
gives an L0 compiler whose output is byte for byte `mix.fs`'s, on all 340 programs of 1 to
4 letters over `i d s x`, in about a hundredth of `mix.fs`'s interactions; the compiled
programs agree with `micro2.fs`. It took three changes to `mix.fs` (a static IF walks its
arm, canonical slot names, printing without reversing: residuals unchanged on step 2's
checks, at 0.6 to 3.4% more interactions) and two opt-in modes of `mix.py` (the program's
length and letter range: `MIX_DYN_LEN`, `MIX_DYN_CHARS`, `MIX_DYN_TAIL`; sharing at joins:
`MIX_JOIN_SHARE`). The annotation-following inner `mix` planned above was not needed for
this; it remains the plan for programs of unknown length. Open: unknown length; `toyr.fs`;
whether the length mode can be replaced by what an offline outer would know
(`spike/rung3/README.md`, step 3b).

Status 2026-12-06 (rung 3, steps 3c and 4, branch rung3c): net reduction with an open port
(inets) compiles micro with n free, 245 interactions, and does nothing with the program free
(spike/rung3/netpe). With the length unknown, the online pair fails twice over: the outer
cannot fold mix.fs's READ-ALL, and the inner cannot specialize PROG (step 3c). A first
offline pass (Neal: offline outer allowed for a first pass): omix.fs, generated from mix.fs,
follows an SKEY annotation, has frame-local unfolding and an opaque static tag, and matches
mix.fs on all 340 first projections; mix.py gains a division (MIX_DIV). Self-applied with no
length mode, the outer folds micro2's PROG and RUNP and stops in pass 18 on lists of unknown
length of tagged values, which its first-order shapes cannot express. No compiler yet;
three ways past it in spike/rung3/OFFLINE.md.

Status 2026-12-06 (rung 3, step 4b, branch rung3c): the offline route gives a working compiler for micro2 with no length mode. omix.fs keeps kept slots as slot numbers (SETTLE, option (b)), rolls and picks take the code list, and the ast has its own list words; mix.py(omix.fs, micro2a) reaches a fixpoint in 45 s, and the compiler agrees with omix.fs on 380 programs of 1-10 letters (13.7M interactions against 796M). Found on the way, with a differential trace and a token-level check of mix.py's stack model: a bug in mix.py's place (a kept slot moved by ROT DUP during settle), fixed; rung 2 and step 3b unchanged by the fix. Open: comparison with tsk.fs, review.

Status, 2026-12-07 (rung 3, steps 5 and 6, branch rung3c): the toy interpreter (`toyr.fs`) self-applies, by an offline inner. Step 5 kept the online inner (omix.fs) and grew the outer's division one stop at a time (stashing unread state, an arity-only case split with bounded continuation copying in mix.py, the Trick on the driver, the split on inputs); every fix moved the stop and none ended it, also on the toy without CALL (OFFLINE.md, step 5 log and strategy review). Step 6 (Neal: "Offline inner"): a binding-time analysis for L0, polyvariant by cloning, which also plans every residual stack shuffle (`spike/rung3/two/bta.py`), and a specializer that follows its annotations only, prototyped in Python (`tlmix.py`) and written in L0 (`tl.fs`, 293 lines with comments). With three binding-time improvements in tl.fs (the abstract stack kept as tags and values, frame-local unfolding, the Trick on the driver) and one division (the inner's bookkeeping dynamic), `mix.py(tl.fs, annotated toy)` reaches a fixpoint in 257 s; the compiler's output is byte-identical to tl.fs's on rung 2's 8 toy cases, the compiled programs run right on 28 of 28 inputs, and compiling costs 160 times fewer interactions than specializing (the call-free toy: 10 programs, 4 unseen, 381 times; `two/check4.sh` reruns both). Open: precision. With values only static or dynamic, the toy's object stack is a run-time list, and the compiled programs take 13 to 39 times the work of tsk's direct compiles (fib: 13.0M interactions against 0.35M); next, a partially static object stack. Reviewed by the Angel and the Gnome; their findings fixed (OFFLINE.md).

Status, 2026-12-07 (rung 3, step 7, branch rung3d): rung 3's test on `tsk.fs`'s interpreter passes, with the compiler itself still dear. The object stack of the interpreted program is now the residual stack: a binding time of its own (R, "row") in `two/bta.py`, for a stack the subject marks and never copies, instead of a partially static list, whose length the analysis could not know. On the toy the compiled programs fall from 13-39 times a direct compile's work to the same work (within 3 interactions), and it self-applies. `two/tski.fs` is `tsk.fs`'s interpreter with its reader and stack marked (its compiling half cut, IF and call restated; `mktski.py` lists the edits). `mix.py(tl.fs, annotated tski.fs)` reaches a fixpoint in 31 minutes (282 keys); on 63 programs (rung 2's cases and review programs, `tests/`) the compiler writes what the specializer writes, and the programs run right on 198 inputs at exactly the interactions of `tsk`'s direct compiles. The interpreter specialized to `tsk.fs` itself is a `tsk` that reproduces `tsk`'s net for `tsk.fs`. Against `tsk.fs`: output, equal in behaviour and work; text, 1.9 times the sources, summed (SWAP SWAP pairs); the compiler, 41 times `tsk`'s interactions and 4.1 MB of L0 against 28 KB, and it writes L0, not nets. Not shown: that compiler on `tsk.fs` itself, stopped after 50 minutes (the specialization to `tsk.fs` above is the Python prototype's). Open: the compiler's size and cost; review; rung 4. (`spike/rung3/OFFLINE.md`, step 7; `two/check5.sh`, `two/check6.sh`, `two/check4.sh row`.)

Status, 2026-12-08 (rung 3, step 7): reviewed by the Gnome and the Angel; no wrong residual found, their findings in the tools and docs fixed (OFFLINE.md). PR #6 (steps 3c to 6) is merged. Paused here. Next, in order: measure why the generated compiler is dear (suspected: memo keys that hold the whole program) and try it on `tsk.fs` again; make mix.py's word numbering independent of the hash seed; rung 4.

Status, 2026-12-08 (rung 3, step 8, branch rung3e): the compiler generated from `tsk.fs`'s interpreter now compiles `tsk.fs` itself, in 90 s: the definitions the Python specializer makes, and a `tsk` that writes `tsk`'s net for `tsk.fs` in the same interactions (`two/check6.sh selfc`). Step 7's was stopped after 50 minutes. Two causes, both in `tl.fs`: it copied each state field it was about to replace, and a memo lookup copied the table and compared whole programs. The compiler's work falls from 41 to 15 times `tsk`'s on the 63 programs, and is 36 times on `tsk.fs`. Its size does not fall (4.1 MB): 95% of its tokens are stack shuffles, from `mix.py`'s placement. `mix.py`'s word numbering no longer depends on the hash seed (tested on rung 2's suite and the toy's compiler). Reviewed by the Gnome and the Angel. Paused before rung 4.

Status, 2026-12-08 (rung 3, step 9, branch rung3f): the generated compiler's stack shuffling. `mix.py` can now arrange a whole stack at once, let an IF's arms meet in an order one of them already has, and keep from a residual word the slots it only hands back (`MIX_LAYOUT=4`; off by default, on in `two/check4.sh` and `two/check6.sh`). The compiler generated from `tsk.fs`'s interpreter falls from 4.1 MB to 563 KB, and its work from 15 to 5.5 times `tsk`'s on the 63 programs and from 36 to 22 times on `tsk.fs`, with the same output. Making it takes 72 minutes, where it took 38. The layout is `mix.py`'s only: it does not reach what a generated compiler generator makes at rung 4. Paused before rung 4. (`spike/rung3/OFFLINE.md`, step 9.)

Status, 2026-12-08 (rung 4, branch rung4): the third projection works, and the fixpoint holds. `spike/rung4/mix.fs` is rung 3's offline specializer with a state that holds nothing the annotations determine; `bta.py`, unchanged, can then annotate it, and the chain above runs with the offline `tlmix.py` as its outer instead of `mix.py`, in seconds. `cog1`, a compiler generator in L0 (552 KB), reproduces itself byte for byte from `mix.fs`'s annotations (1.61G interactions). From `tsk.fs`'s interpreter it writes a compiler in 40 s whose output is that of rung 3's on the 63 programs and on `tsk.fs`, at 7.3 and 24 times `tsk`'s work (rung 3's: 5.5 and 22). Open: review. The binding-time analysis is still Python. (`spike/rung4/README.md`, `check.sh`.)

Status, 2026-12-08 (rung 4, reviewed): the Angel and the Gnome found no wrong residual on well-typed programs (about 900 random ones, three small interpreters), but a hole in the tests: a `mix.fs` with one branch wrong passed all of them, the fixpoint included. `check.sh small` (16 subjects) now catches it, and `mutate.py` says what the tests see: of 208 mutants that force an IF, 200; by reading, the other 8 change no output. The speed measure above, on the toy's compiler rather than on `cogen`: 66.9G interactions without a generated `cogen` (with `tl.fs` outermost; `mix.fs` there runs out of memory), 87.5M with it, the same bytes. Open: that measure on `cogen` itself; the binding-time analysis in L0. (`spike/rung4/README.md`.)

Status, 2026-12-08 (rung 4, the analysis in L0, branch rung4b): `spike/rung4/bta.fs` is `bta.py` for static and dynamic values only, but for some long shuffles. That is enough for `mix.fs`: its annotations come out byte for byte `bta.py`'s in 167M interactions, and `cog1` reproduces itself from them. Given the nets of `bta.fs` and `cog1`, that step needs no Python; the first `cog1` is still made with `tlmix.py`. Found on the way: `bta.py` silently dropped an IF's arm that never returns (it now refuses). Open: review; the row and pairs kept apart, which the row toy and `tsk.fs`'s interpreter need; shuffles that need PAIR. (`spike/rung4/README.md`, `check.sh bta`.)

Status, 2026-12-09 (rung 4, the analysis in L0, reviewed): the Angel and the Gnome. On 1,190 programs, most of them random, `bta.fs` and `bta.py` never gave different annotations, though each takes some programs the other refuses (README). Fixed: `bta.fs` annotated programs whose SKEY or MAIN has another effect, wrongly, and printed nothing on RUN; `bta.py` confused MAIN with a call of MAIN. `check.sh bta` now has 14 programs and 14 to refuse; they see 193 of 210 mutants of the analysis (`mutate.py bta`); that the other 17 are harmless is not proved. Open: the row and pairs kept apart, first for the row toy, then for `tsk.fs`'s interpreter; shuffles that need PAIR; the cost on long chains of calls (about the cube of their length).

Status, 2026-12-09 (rung 4, rows and pairs in the analysis, branch rung4c): `bta.fs` now has the row and pairs kept apart to depth 1. It writes `bta.py`'s annotations, byte for byte, of the row toy (29M interactions), of `tsk.fs`'s interpreter (317M), of `mix.fs` (249M) and of itself (4.95G). Given the nets of `bta.fs` and `cog1`, the step from the interpreter's source to its compiler needs no Python; Python still makes the first `cog1` and the program texts the compilers read. Found on the way: with `PAIRS`, `bta.py` could record one value for a word that left two, and the residual was wrong (fixed; no annotation in use changed). Reviewed by the Angel and the Gnome: no wrong residual on about 1,700 programs of the Gnome's. `check.sh bta` has 26 programs and 35 to refuse, and sees 393 of 420 mutants. Open: `CALLER>WORD` and deeper pairs; shuffles of more than 6 steps; a warning for a dynamic recursion with no memo point; the cost on programs of many words; the first `cog1` without Python. (`spike/rung4/README.md`, `check.sh bta`.)

Status, 2026-12-09 (rung 4, the seed, branch rung4-seed): the chain runs without Python. `cog1` is now kept in the repository (`spike/rung4/cog1.fs`), as `boot/tsk.iv` is. From those two and the sources, `spike/rung4/build.sh` has `cog1` write itself and a compiler from `tsk.fs`'s interpreter, whose `tsk` writes `boot/tsk.iv`: 3 minutes, also in CI. After a change to `mix.fs`, `build.sh seed` makes the new seed from the old one (tried on one change: three steps, and byte for byte what Python makes). Python remains the audit: `check.sh cogen` makes `cog1` without the seed and compares. Corrected: the compiler of `tsk.fs`'s interpreter reads plain source; only the toy's needs Python to prepare its programs. Reviewed by the Smith: every fault put into the seed, the sources, `boot/tsk.iv` or the output of `ivm` made `build.sh` fail. Open: the rest as above.

Status, 2026-12-09 (rung 4, missing memo points, branch rung4-memo): both analyses, `bta.py` and `bta.fs`, now refuse a loop that the specializer would unfold for ever because nothing static can end it, and name a word on it. The rule is a least fixpoint over the annotated bodies: a memo call ends, a dynamic IF ends if both arms do, a static one if either can. Taking away the memo points of `points.sh` one at a time, it names 14 of the 18, each the word taken away; the other 4 are `BODY` and the two `CALLEE`s (loops with a static exit, an interpreter unfolding a recursive program; not found) and `MKZ` (not needed to end). Adding the named word until none is named gives `mix.fs`'s 13 from none, and 80 for `bta.fs` itself, whose check now uses them (3.42G interactions, 4.95G with none). It costs 2% on `mix.fs`. Reviewed by the Gnome: on 700 random programs the two analyses never differ, and every refusal is a real runaway or a loop the static values never reach (refused, documented). Open: loops with a static exit (size-change), memo points with ever new static values; the rest as above.

Status, 2026-12-09 (rung 4, loops with a static exit, branch rung4-descent): a prototype in Python, `spike/rung3/two/descent.py`, of size-change termination on the annotated variants, for the loops `endless()` lets pass. It finds the loops through `BODY` (`mix.fs`) and both `CALLEE`s when they are not memo points, and flags nothing on `mix.fs`, the row toy and both `toyra`s with their memo points, nor on 654 random programs; of 12 small loops it flags the 6 that run away and one that counts up to a bound. Not in the checks or in `bta.fs`; it would be a warning. Not reviewed. (`spike/rung4/README.md`, "Loops with a static exit"; `spike/rung4/descent/check.sh`.)

Status, 2026-12-09 (rung 4, loops with a static exit, branch rung4-descent): `descent.py` no longer flags `tsk.fs`'s interpreter with its memo points (sizes may now be bounds on parts of parameters, built pairs are remembered, and the fixpoint is rerun from nothing with its folds known), and still flags it without `CALLEE`; the rest unchanged (12 small loops, 654 random programs, `mix.fs` without `MKZ`: no false flags but the counter that counts up). Not reviewed.

Status, 2026-12-09 (rung 4, branch rung4-descent, reviewed): a Gnome review found `descent.py` passing a loop that runs away (`joined-bound.fs`: a join of alternatives kept "equal to parameter i" where only "no larger" held, so a test of i vouched for it); joins now say "no larger". `descent/check.sh` now also runs `toyra.fs`, `toyra-nc.fs` and `mix.fs` without `MKZ`, and tells a runaway from another error. Still a warning, not a refusal.

Status, 2026-12-09 (rung 5 begun, branch rung5-languages): #15 and #16 merged. Neal chose the next rung: cogen on two new languages, Turing machines first (Jones, Gomard and Sestoft, ch. 4), then Jones's WHILE. Design under discussion with the Poet.

Status, 2026-12-09 (rung 5, Turing machines, branch rung5-languages): `cog1` makes a compiler from `spike/rung5/tm/tm.fs` (the interpreter of Partial Evaluation, ch. 4; memo points READ, WALK, RUN). Its compiled programs have one word per instruction, as in the book, and pass 7 cases (`spike/rung5/check.sh`), 8 to 22 times fewer interactions than interpreting; padding with unreachable instructions does not change them. Not reviewed. Next: WHILE.

Status, 2026-12-09 (rung 5, WHILE, branch rung5-languages): `cog1` makes a compiler from `spike/rung5/while/while.fs` (Jones's WHILE without =?; store a dynamic tuple, variables static indices). 5 cases pass. Reads copy only the part selected, a loop test copies nothing, and a self-assignment moves its variable, so cost is linear in the data: per element 155 interactions compiled against 1,930 interpreted (Turing machine: 72 against 762; after the review, with mixed elements, 201 against 1,987 and 72 against 770). `check.sh` gates the linearity, and fails on the first, quadratic version. Added to CI. Not reviewed.

Status, 2026-12-09 (rung 5 merged, PR #17): Turing machine and WHILE compilers from cog1, in CI. Next candidates: our own reducer for the IVM subset (self-bootstrapping), deriving tski.fs without mktski.py (the one Python step in the line of descent), a SKIlark back end (working in scratch).

Status, 2026-12-10 (PR #19, merged): `tski.fs` without Python. L0 now lets a word be defined again: it keeps its id, so the new body replaces the old for every caller, earlier ones too (late binding, as Forth's IS), and its effect must be the same, or the program is refused (tsk.fs and bta.fs; tests `redef`, `err_redef`, which the seed does not know: `.tskonly`). `tsk.fs`'s interpreter is now `cat tsk.fs spike/rung4/tski.fs`, 22 later definitions, and rung 4 uses it, so no Python remains between the sources and `boot/tsk.iv` (rung 3's `mktski.py` and its copy stay as rung 3's record). bta.fs skips the unreached compiler words: its annotations of the concatenation were those of `mktski.py`'s copy, byte for byte, before the new check was added. Costs: tsk compiles itself in 143M interactions (was 127M); bta.fs on the interpreter 490M (was 325M). All checks pass (tests, stages, rung 4 all, descent, rung 5). Reviewed by the Gnome (no case where compiled and interpreted differ; caveats in DESIGN.md) and Smith: `build.sh` now refuses a `tski.fs` word that is neither `tsk.fs`'s nor named new, so a rename in `tsk.fs` cannot leave an override unused; rung 3's copy regenerated by its `mktski.py`.

Status, 2026-12-10 (branch rung5-joy): a SKIlark back end. `spike/rung5/joy/l0joy.py` translates the compiled L0 programs to Joy (the words a table of quotations on top of the stack, a call `dup k at i`), and `joy/check.sh` runs them on SKIlark against each case's want, with an empty final stack. Every Turing machine case and `while-reverse`, `while-reverse-pad` pass (1.4M to 5.5M SKIlark steps); `while-append` and `while-times` did not finish in 30 minutes. Slow, and not in CI. Reviewed by Smith and the Angel.

Status, 2026-12-10 (branch rung5-steps): SKIlark gives at most 5M contractions to each reduction call (a stretch between two I/O stops, say), with no flag to raise it (filed as SKIlark#40); at that budget `while-append` and `while-times` both failed, after roughly 32 and 38 minutes. `joy/steps.py` raises the budget, and `STEPS=n joy/check.sh` uses it. With `STEPS=50000000` and a 4-hour cap, `while-append` passes in 17,134,061 SKIlark steps (about two hours); `while-times` was stopped at four hours without output, and with Avon copying terms it did not finish in 500M. With Avon sharing terms (`SKIJACK_REDUCER=avon SKIJACK_AVON_STRATEGY=share`, `STEPS=500000000`) every case that ends passes, ten in about 154 s, `while-times` in 9,145,965 steps. Its compiled program is no costlier on ivm than `while-append`'s, so copying, apparently a `dup` of unreduced work compounding in its nested loop, is what made it slow (README). Reviewed by Smith and the Angel.

Status, 2026-12-10 (branch l0-spec): the ladder without the net. `l0/l0.c`, a C machine that runs L0 source directly and shares no code with the IVM, runs every L0 tool of the ladder, and each step writes what it writes on the IVM, byte for byte (`IVM=ivm l0/check.sh`; in CI): `tsk.fs` writes `boot/tsk.iv` (56.8M operations, 0.1 s), `cog1.fs` writes itself from `mix.fs`, the generated compiler makes a `tsk` that writes `boot/tsk.iv`, and every rung 5 case passes. So the projections and their fixpoints are the language's results; the bootstrap net, the seed and the costs in interactions stay the IVM's. `l0/SPEC.md` states L0 without nets. One rule came from the net unwritten: `UNPAIR` of a number gives it twice, and `bta.fs` relies on it twice on `mix.fs`.
Status, 2026-12-10 (branch l0-spec): what the fixpoint sees (`spike/rung4/mirror.py`, on `l0`). Of the 208 one-branch mutants of `mix.fs`, 26 still have a compiler generator that writes itself; the small cases show 20 of those 26 to be wrong. So `cogen(mix) = cogen` caught most wrong specializers (182 have no such generator, within the limits it sets), but not 20. `l0` reviewed by the Gnome (no reference-count fault; the differences it found fixed to follow `tsk.fs` and the IVM: tail calls in constant space, deep values freed without recursion, `IF` arms ended by `;`, `DEFER` with no body refused at load, the IVM's UTF-8 reading, tokens of any length) and Smith (the check now says when it compares nothing, compares the rung 5 programs' runs too, and counts its comparisons: 70).

Status, 2026-12-11 (the seam, branch seam): PR #21 (l0) merged. The compiler as rungs 2 and 4 left it frozen as stage 2 (overdue). `tsk.fs` reordered into two parts, the language (reader, checker, number domain, evaluator; no IVM name) and the IVM target (the wire domain), joined by five `DEFER`red contract words: `W-TAKE`, `W-STEP`, `W-IF`, `W-END`, `COMPILE-ALL` (DESIGN.md, "Where the IVM begins"). Word ids changed, so the fixpoint was re-earned as stage 3: stage 2 builds it in two generations, the seed writes it, and it writes the same net as stage 2 for the 15 tests, `mix.fs`, `bta.fs` and both rung 5 interpreters. `tests/seam.sh` (in CI) checks that no IVM name appears in Part 1's code, that the contract is declared and defined, that Part 2 redefines none of Part 1's words, and that Part 1 with a five-word stub target interprets every test as `tsk.fs` does; planted faults of each kind make it fail. Reviewed by the Smith and the Angel: the contract is what Part 1 calls, not all Part 2 uses (documented), and the gate now builds the current `tsk.fs` and refuses shadowing. All checks pass (tests, boot, stages 0-3, rung 4 build, rung 5, l0 with 70 outputs compared). Not yet tried: a second target.

Status, 2026-12-11: PR #22 (the seam) merged, ed9c90c; stage 3 is the current compiler. Next: a second target (a net dialect overriding only the five contract words), to test where the seam lies.
