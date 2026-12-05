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
WORD, that argument (or field) is made dynamic and the call is memoized. First entry:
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
- 2026-12-06: `omix.fs` (mkomix.py, 22 edits) matches `mix.fs` on all 340 programs (first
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
  (`run-step4.sh second` reproduces it: 93 s, pass 18).

## Evaluation of the first pass (2026-12-06)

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
