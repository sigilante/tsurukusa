# Step 4 plan: a first offline pass (2026-12-06)

Neal, 2026-12-06: "Let's do a first pass as offline then evaluate the standing." The outer
`mix` may be offline (a division of the inner, from the inner's text), and the inner follows
annotations on the subject. Goal: `mix.py(omix.fs, micro2a)` gives a compiler for micro2
programs of any length, with no `MIX_DYN_LEN`.

Why (step 3c, README): with the length unknown, (1) the outer unfolds `READ-ALL` without end;
(2) the inner's `M-KEY` is static while input lasts and residual after, so the outer loses the
value's tag at the join; (3) static pairs are tag-4 trees whose depth the program decides;
(4) counters (depth, dd, pos) grow with the program. Consultation: the Poet (ideas 1-8) and
the Hobbit (cut to: lazy or divided input, frame locality only if measured, smallest test).

## The inner, `omix.fs` (a copy of `mix.fs`; `mix.fs` and its results stay as they are)

1. **Static input by annotation.** The subject calls `SKEY` (defined in the subject as `KEY`)
   where it reads static input. The inner treats a call to `SKEY` as a static read (end of
   input: -1, static) and every `KEY` as residual. No tag depends on the input's length.
2. **No position in keys.** `pos` stays 0: static input is read only under static control,
   and residual words never read it (checked by the annotation, not by the key).
3. **No depth refusals.** `DEPTH+`/`DD+` counters are not kept (an offline mix loops on bad
   annotations instead of refusing).
4. **Opaque static structure.** A pair of static values made by the subject is tag 5: a raw
   L0 pair, its parts untagged. `UNPAIR` of tag 5 gives two tag-5 values. Joins trust that a
   tag-5 value is the same in both arms (the offline rule: a static value is the same on
   every path to a point, or the annotation is wrong). A tag-5 value in a memo key or lifted
   into residual code is refused (not needed for micro2; needs a typed equality later).

## The outer, `mix.py` with a division (`MIX_DIV`)

A list of `WORD:ARG` (and `WORD:ARG.FIELD` for a field of a state record): at every call of
WORD under dynamic control, that argument (or field) is made dynamic and the call is memoized. First entry:
`READ-ALL:0` (the input list). Further entries only as runs show them needed, each recorded
with the evidence.

## Checks

- First projection: `omix.fs` on `micro2a` (micro2 with `SKEY` in `PROG`) gives the same
  residual as `mix.fs` on `micro2`, for all 340 programs of 1-4 letters (run-step4.sh).
- Second projection: the compiler, with no length mode, on all 340 programs plus random
  programs of 5-10 letters: same output as `omix.fs`, and the compiled programs agree with
  `micro2` on n = 0, 3, 12.

## Log

- 2026-12-06: plan written.
- 2026-12-06: `omix.fs` (mkomix.py, 22 edits at the time) matches `mix.fs` on all 340 programs (first
  projection, run-step4.sh first), at 2% more interactions (617.8M against 604.3M, summed).
- 2026-12-06: first self-application, `MIX_DIV=READ-ALL:0`: the outer folds `READ-ALL`
  (key `READ-ALL (V)`) and then unfolds micro2's `PROG` 20,000 deep under static control
  ("unfolding too deep"). In pass 0 the residual `READ-ALL`'s shape is unknown, so its arm
  is dead and the input looks like the static `\n` after `RUN`; `PROG` stopped only at
  `;`, never at EOF. Fixed in the subject: `micro2a`'s `PROG` ends at `;` or EOF (`END?`).
- 2026-12-06: next stops, each a loop over the unknown input or over what is built from it:
  `REVONTO` (READ-ALL's final `REV`, under dynamic control: `REVONTO:0,REVONTO:1`); then in
  pass 1 the inner's unfolding of `PROG`, refused at 1,000 nested `SEQ`s. `diag/grow.py`
  (the Poet's idea 3 as a measurement) shows, against the 200 ancestors at the same item,
  that only field 0 (the abstract stack) differs, and there only the payload of `PROG`'s
  list, a tag-5 value: raw to the inner, but a pair that deepens per character to the
  outer. No counter differs. Division: `MK-5:0` (a tag-5 payload built under dynamic control
  is dynamic).
- 2026-12-06: with `MK-5:0` the outer folds `PROG` (a `SEQ` key marked repeat, the list
  `(5 . V)`), and in pass 2 is refused at 1,000 nested `SEQ`s again: `diag/grow.py` shows
  fields 0 (one more entry each level) and 12 (base: 121, 122, 123 against 124), `RUNP`'s
  non-tail recursion leaving a character below each call. Frame-local unfolding (the Poet's
  idea 3, now measured): `HIDE`/`UNHIDE` in `UNFOLD`, field 7 holding the held slots for
  `LIVE` and `KEEP`. First projection still 340 same as `mix.fs`; cost now 684.9M against
  604.3M (+13%, mostly `LIVE`'s append).
- 2026-12-06: with frame-local unfolding the outer passes `RUNP` and reaches pass 3, then
  `ROLL-T` (placement, depth dynamic since slot numbers now depend on the program) grows
  the residual code before its recursive call: `ROLL-T:0.2,PICK-T:0.2` (residual code is
  dynamic). Pass 13: `PL-ONE` recursing on a wholly dynamic value. Cause: the `REVONTO`
  division was too broad (the inner reverses its own value lists with it, under dynamic
  control, and lost their tags). `READ-ALL` now reverses with its own `REVONTO-IN`, and the
  division names that.
- 2026-12-06: still `PL-ONE`. `diag/firstbad.py` shows the first untagged value reaching
  placement comes after `STEP` is handed `V` as its item: the items to walk (field 13) had
  become dynamic. Cause: under dynamic control `mix.py` reuses a generalized residual word
  for static data. `APPEND` had become a residual word with key `(V, V)` (from the lists
  of slots and code, dynamic in the compiler), and `PREPEND`/`FORK`'s splicing of a static
  arm into the body matched it. Offline fix, by duplication: the item lists use their own
  `APPEND-S`; the new code (`LIVE`, `KEEP`, `HIDE`, `UNHIDE`) uses `APPEND-D`/`SPLITN-D`.
- 2026-12-06: through pass 6, then `REVONTO` grows: `RENUM` (step 3b's slot renaming)
  reverses the residual stack's slot list, which a join had left as `(1 . (V . V))` (one
  cell known, the rest of unknown length). Slot lists are untagged numbers, so `RENUM` now
  reverses with its own `REVONTO-D`, and the division names it (`REVONTO-D:0,1`).
- 2026-12-06: pass 18, `PL-ONE` again. `diag/firstbad.py`: at `MAIN`'s end `SETTLE` places
  the kept slots (`KD` of `keep`) followed by the outputs, joined by `APPEND`; `keep` has
  unknown length in the compiler (the residual stack's slot list is `(1 . (V . V))` after a
  join), so the list of values to place is `V`, tags and all. This is the recursive
  partially static type (a list of unknown length of tagged values) that `mix.py`'s shapes
  cannot express; no division entry removes it. First pass stopped here to evaluate
  (`run-step4.sh second` reproduced it then: 93 s, pass 18; the script now runs step 4b).

## Evaluation of the first pass (2026-12-06)

(Superseded: option (b) below was taken and worked; see Step 4b.)

What it established:
- The inner can be made offline where it matters, at small cost to the first projection:
  `omix.fs` gives `mix.fs`'s residual on all 340 programs, at 13% more interactions.
  Annotation by a subject word (`SKEY`) needs no change to L0 or tsk.
- Each stop of the outer was diagnosable to one field or one value (`diag/grow.py`,
  `diag/firstbad.py`), and every stop so far is one of three kinds:
  1. a loop over data the program decides (input, the raw program list, residual code,
     slot lists): a division entry, each tag-free;
  2. a non-tail recursion in the subject (`RUNP`): frame-local unfolding;
  3. a generalized residual word reused for static data under dynamic control (`APPEND`
     on items): duplication by binding time (`APPEND-S`, `-D`).
- The outer now folds micro2's `PROG` and `RUNP` loops and reaches pass 18.

What stops it: lists of unknown length whose elements carry static tags (the residual
stack's slots, as values to place). An online outer with first-order shapes cannot type
them; generalizing them loses the tags, and the inner's placement then has nothing to go
on. Three ways forward, in increasing cost:
- (a) Keep residual stack depths static: find why the slot list's length differs between
  joined paths (a join of the EOF path with the character path, or a GC difference), and
  remove that difference in `omix`. Cheapest; may only move the problem.
- (b) Make the placement lists tag-free: `KEEP`/`SETTLE` deal in slot numbers and lift to
  values only at the top (`KD` inside `PL-DYN`), so that what has unknown length is a list
  of numbers, which a division can name.
- (c) Give the outer recursive shapes ("a list of tagged values"): the partially static
  list of step 1, in `mix.py`. The general answer, and the most work.

## Step 4b: option (b), tag-free placement lists (2026-12-06)

Neal, 2026-12-06: "Let's start with (b) now."

- `SETTLE` no longer builds `KD(keep) ++ vals`. The kept slots stay slot numbers: `HOLD`
  adds them to field 7 (which `LIVE` counts) while `SETTLE` collects garbage and, when the
  residual stack is already `keep`, places `vals` (`PLACE-HELD`); otherwise `PLACE-K` places
  the slots one by one (`PL-SLOTS`, each made a value only as it is placed) and then `vals`,
  pending meanwhile. First projection: 340 same as `mix.fs`.
- A bug in the check, fixed: with `ivm` not on the path, `run-step4.sh first` reported 340
  same (two empty files compare equal). It now stops without `ivm` and counts an empty
  output as a difference. (Every earlier "340 same" in this log was from runs with `ivm`
  on the path; the summed interactions printed with them show that.)
- Self-application (30-min cap): past the old `PL-ONE` stop at pass 18, to pass 27, no
  refusal, memo still growing: 63 of 105 keys were `ROLL-T`/`PICK-T`, which took the whole
  state for the code they write. They now take the code list (`ROLL-C`, `PICK-C`), and the
  division names that list (`ROLL-C:0,PICK-C:0` in place of `ROLL-T:0.2,PICK-T:0.2`).
- Next run: 45 keys by pass 15 (24 s), then a pass did not finish in 29 minutes: `PL-ONE`
  and `PL-PAIR` unfolding under ever deeper dynamic control (an IF on the tag at each level),
  placing an IF condition whose tag the outer did not know. The inner's ast at `PROG`'s call
  of `SKEY` held a bare 0 instead of a tagged value. Cause (kind 3 again): `UNHIDE` put the
  held ast back with `APPEND-D`, the word for slot numbers, which the outer had generalized.
  The ast now has its own `APPEND-A` and `SPLITN-A` (`SPLITN-D` renamed: only `HIDE` used it).
  First projection: 340 same.
- With `APPEND-A`, the self-application reaches a fixpoint: 21 passes, 92 s, a 446 KB
  compiler, no length mode. The compiler ran out of memory on the IVM on every program
  (`run-step4.sh check`, new: the compiler's output against `omix.fs`'s, then compiled
  against micro2 on n = 0, 3, 12, for the 340 programs and 40 random ones of 5-10 letters).
- The investigation (Neal: "Let's start on the investigation"), with new tools (an L0
  interpreter in Python; residual tokens tagged by `mix.py` with the inner word they came
  from and with `mix.py`'s model of the residual stack):
  1. A differential trace: every call the compiler makes to a residual word, rebuilt into
     full `omix` arguments (memo key + passed values), against `omix`'s own calls. The
     first difference: the residual stack's slot list `[1]` where `omix` has `[11]`, at the
     join of `READ`'s dynamic IF.
  2. Each residual word checked alone (its outputs against `omix`'s word on the same full
     arguments): all 164 checkable calls agree, so the fault is in inline code.
  3. `mix.py`'s model checked token by token (stack depth, and each slot holding one value):
     the first break is just after a join. Cause, in `mix.py` (rung 2's `place`, not step 4):
     copying a still-wanted slot from depth 2 or more moves it up and DUPs it (`ROT DUP`);
     when `settle` places an arm's outputs, a slot of `keep` (which must stay at the bottom,
     in order) can be that slot, and the move put it above other kept slots. The join builds
     its state on the `keep` layout, so the code after it read the wrong slots. `settle`'s
     assertion checked only the length. Fix: no move for a slot of `keep` (and the cost
     estimate likewise); the assertion now checks the layout too.
  4. After the fix, on `i;`: the model holds to the end, and the compiler prints a program.
- Result (2026-12-06): `run-step4.sh second` makes the compiler in 45 s (21 passes, 57 memo
  keys, no length mode); `run-step4.sh check`: 380 programs (all 340 of 1-4 letters, 40
  random of 5-10), the compiler's output the same as `omix.fs`'s byte for byte, and the
  compiled programs right on n = 0, 3, 12. Interactions summed: compiler 13,715,589 against
  `omix.fs` 796,464,848. Regression with the `mix.py` fix: rung 2's `run.sh` passes, and
  step 3b (L = 1-4) gives compilers of the same sizes and the same interaction counts as
  README's table (sizes compared, not bytes). Tools kept in `diag/` (genprov, l0diff, shadow,
  wordcheck).
- Scope: one subject (micro2a), programs over i d s x only; the compiler is not yet compared
  with `tsk.fs` (rung 3's test), nor reviewed.
- Reviews (2026-12-06): the Angel (docs against code and logs: stale step 4 statements, the
  omix.fs header, script prerequisites; fixed), the Hobbit (each omix addition traces to a
  measured stop; asked whether all eight division entries are still needed). Leave-one-out
  over the eight: without READ-ALL:0, MK-5:0, ROLL-C:0 or PICK-C:0 mix.py refuses ("more than
  1000 nested unfoldings"); without REVONTO-IN:0 or REVONTO-D:0 it does not finish in 10 min;
  without REVONTO-IN:1 or REVONTO-D:1 (the lists being reversed) it still reaches a fixpoint.
  Without both: a fixpoint in 50 s (22 passes, 61 memo keys), and `check` passes on all 380
  programs, 13,628,281 interactions summed (against 13,715,589 with eight). The division is
  now those six entries.
- `run-step4.sh first` summed every `o-*.st` in out/s4, which `check` adds to (the random
  programs): it now sums its own 340 only (688,839,449, as before).
- The Gnome (behaviour of the mix.py changes): reproduced the miscompile independently (a
  dynamic IF whose arms copy slots that lie beneath it: old mix.py prints `3 2 1` where the
  direct compile prints `4 2 1`; fixed mix.py agrees), found no regression or assertion trip
  in ~1,300 generated programs (old and new residuals byte-identical except the repro), and
  noted that no check in the repo would have caught the bug. Now one does: rung 2's
  `cases/keepjoin.fs` (the repro, its inputs made from n) fails with the old mix.py and
  passes with the fixed one; it is exempt from rung 2's cost rule (NOCOST, with the reason:
  the fix copies a kept slot with PAIR/UNPAIR, 88 interactions against the direct 87). Also
  from the Gnome: `check` remade nothing when a reference was stale (now remade unless newer
  than out/omix.iv) and printed "same" even with no program passing (now "k of n").
