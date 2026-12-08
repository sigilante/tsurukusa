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

## Step 5 plan: a second subject, the toy interpreter (2026-12-06)

Neal, 2026-12-06: "We need to climb the ladder with care. I endorse #1 as our next step"
(a second small subject before rung 3's own test on tsk.fs's interpreter). The subject is
`toyr.fs` (rung 2's toy interpreter with a reader; step 3 could not self-apply it online).

1. `toyra.fs`, made from `toyr.fs` by `mktoyra.py` (checked edits, as `mkomix.py`): the
   reader of the program text (`RNUM`, `RP`, `MAIN`'s first key) reads with `SKEY`; `RP`
   stops at `;` or at the end of the input. n is still read with `KEY`.
2. First projection (`run-step5.sh first`): `omix.fs` on `toyra.fs` gives `mix.fs`'s residual
   on `toyr.fs`, for rung 2's toy cases, with the points `CALL EVAL READ`.
3. Second projection (`run-step5.sh second`): `mix.py(omix.fs, toyra.fs)` with the division;
   each stop logged here with its cause and fix, as in step 4.
4. Check (`run-step5.sh check`): the compiler's output against `omix.fs`'s on each case, and
   the compiled programs against the direct compile (rung 2's `CASE-read.fs`) on n.

## Step 5 log

- 2026-12-06: `toyra.fs` (mktoyra.py) and `run-step5.sh`. First projection: `omix.fs` refused
  every case with error 6 (tag 5 placed): the toy pushes literals taken from its static
  program (tag 5), and `omix.fs` cannot tell a raw number from a raw pair. A second problem
  behind it: the toy's object stack, built by PAIR of raw static values, became tag 5 too,
  and joins trust tag 5 to be the same on every path, which the toy's computed stack is not.
- Fix, opacity by annotation only: PAIR is `mix.fs`'s precise pairing (tag 4) unless both
  parts are already tag 5; the subject marks its static structure with `SRAW ( x -- x )`
  (STRIP: tags removed, tag 5) and the point where a value from it becomes a number with
  `SNUM ( x -- x )` (tag 5 to tag 0). micro2a: `SRAW` on PROG's list; toyra: `SRAW` on the
  reader's stack, `SNUM` where STEP pushes a literal. G field 9 holds the three ids.
  `run-step4.sh first`: still 340 same, at 739.3M interactions (688.8M before: STRIP walks
  the program at every character). micro2's `second`/`check` not yet rerun.
- Toy first projection now: `fib` runs out of memory on the IVM (`omix.fs` has no depth
  refusals, so a loop runs). A Python trace found `RP` (the reader, word 39) unfolding once
  per token, which may be its legitimate depth; the trace that would tell (3,000 frames) was
  run without memcap and took the machine down. Next: the same trace under memcap and
  gtimeout, with a smaller program first (a case shorter than fib).
- 2026-12-06 (after the crash; every run since under memcap and gtimeout): the toy's control
  state was also built fresh (`RUN`'s NIL, tag 4) and compared with the program's (tag 5);
  `toyra` now marks it with `SRAW` too (one representation for one kind of data). That was
  not the loop, though. `counter` looped because `GSKEL` (memo keys) turned tag 5 into a
  dynamic wildcard: every residual `EVAL` had the program dynamic. Fixed (`GSKEL` keeps tag
  5); `counter` then finishes in ~30M steps (Python interpreter).
- `fib` still loops: the toy's `CONCAT` recurses on a list whose cell tag is dynamic, the
  output of a residual `EVAL` whose shape joined `FIB` (one result) with `.` (none). Cause:
  memo lookup compares keys with `SK=`, which trusts any two tag-5 values to be equal, so
  `EVAL`'s keys for different callee bodies collide. The trust (step 4's "offline rule") is
  tolerable at a join, where the values reach one point by different paths; in a memo table,
  which compares values from different points, it is wrong. Opaque values need a real
  equality, and L0 cannot tell a pair from a number. Options: (1) a self-describing raw
  encoding (STRIP writes a number as (0 . n), a pair as (1 . (a . b))), so that a structural
  RAW= exists and the trust goes away everywhere; (2) a fingerprint (a hash computed by
  STRIP) compared in place of the value (collisions possible).
- Neal, 2026-12-06: option (1), "it's cleaner". Opaque payloads are self-describing: STRIP
  writes a number as (0 . n) and a pair as (1 . (a . b)); PAIR of two opaque values wraps
  as (1 . ...); UNPAIR unwraps; NUMVAL decodes a number for arithmetic, IF and SNUM;
  `RAW=` compares two encodings structurally, and SK= uses it for tag 5 (joins and memo
  keys alike), so there is no trust rule left. An opaque number is placed as a literal; only
  an opaque pair in residual code is refused (6). micro2: 340 same as `mix.fs`, 742.6M
  interactions summed. Toy (Python interpreter): `counter` and `fib` both finish.
- Toy first projection with the encoding: 6 of 8; `evenodd` and `keepjoin` gave residuals
  that do not compile (`MAIN` leaves 4 items). Cause, step 4b's SETTLE: inside an unfolded
  callee, field 7 holds the caller's slots held below, and KEEP already includes them; HOLD
  added keep to field 7, and PLACE-K placed with field 7 still set, so a kept slot that was
  also held looked live and was copied, not moved. Fix: HOLD replaces field 7 (keep is a
  superset), and PLACE-K0 places with field 7 empty. Toy first projection: 8 of 8 the same as
  `mix.fs` byte for byte (1,981.5M interactions summed against 1,962.2M).
- micro2 again: its compiler generation went past 4 GB (memcap) recursing in PL-ONE on a
  value whose tag the outer did not know: `PROG` returned the empty program as the plain NIL
  (tag 4) and any other as opaque (tag 5), and the outer joined them. micro2a now applies
  SRAW on PROG's entry (one representation for one kind of data). Then: first 340 same
  (744.5M); second 54 s, 24 passes, 60 memo keys, peak 2.0 GB; check 380 of 380, compiler
  13,493,001 interactions against omix.fs's 862,575,140.
- Toy second projection (memcap, 4 GB): killed at 4.4 GB in pass 3, about 2 min in. With
  `diag/grow.py` refusing early (GROWTH=60, new env override): the inner unfolds the toy's
  `TAKE-N` (word 26; the DEFER of EVAL is word 28) level after level under dynamic control.
  `TAKE-N` recurses on a callee's `ins`, a number from the program, so dynamic to the outer,
  and moves items off the toy's object stack, a list of inner values whose length the program
  decides: the recursive partially static type of option (c), met on the toy before tsk.fs.
  The ast, slot list, residual code and held slots all differ between levels, so no repeat.
  With MIX_GEN_STRUCT=20: pass 5 (54 memo keys), then killed at 4 GB at 188 s. Stopped here
  to decide with Neal.
- Neal, 2026-12-06: approach (2), divisions on omix's own dispatch words. First, memory: a
  rerun with mix.py's identity caches (`_skel`, `_norm`, `_shape`) cleared periodically held
  at 2.4 GB peak through 8 passes and 128M calls (an hour, then the time cap), against the
  kill at 4 GB in 3 minutes before. The caches keep every value they have seen alive; mix.py
  now clears each at MIX_CACHE_MAX entries (default 200,000). But the run did not converge:
  341 memo keys by pass 8, 186 of them PL-ONE (one per value shape placed), then CONSUME (39),
  GC-L (38) and SEQ (18). Next: `PL-ONE:1` in the division, so that placement of a value the
  outer cannot see becomes one residual routine.
- `PL-ONE:1` alone made it worse (791 keys by pass 5, 349 PL-ONE): the PL-ONE keys differed
  not in the value but in S's static fields that placement never reads: ast (0), pending (9),
  wid (11), items (13, up to 193 nodes) and G (15, up to 1,722). The outer made one PL-ONE
  per static context. Fix, a binding-time improvement in the inner rather than a division:
  STASH swaps the fields placement and GC do not read (3, 5, 10-19) for constants around the
  loops PL-LOOP, PL-SLOTS, GC, GC-L, CONSUME and INST-ALL, and UNSTASH puts them back (G's
  stand-in is a record with err 0; an error set there is copied to the real G). First
  projections unchanged: toy 8 of 8 (2,049.4M interactions), micro2 340 of 340 (1,074.9M,
  up from 744.5M: STASH runs at every placement). Toy second projection (GEN_STRUCT=20, no
  PL-ONE:1): PL-ONE keys 349 -> 26; 149 keys at pass 8 when the 30 min cap hit, peak 3.1 GB;
  now INST (92, the same story; INST-ALL stashed next) and SEQ (87: items, ast and G's memo
  and defs vary, the inner's own bookkeeping).
- 2026-12-07. INST-ALL stashed too: INST keys 92 -> 34; at pass 9, 304 keys, still growing
  (SEQ 80; the run sat paused while the machine slept). mix.py: the caches bounded
  (MIX_CACHE_MAX; rung 2 regressions pass, 141 residuals byte-identical), and MIX_DIV entries
  may name a path, WORD:i.f.g (field g of field f of argument i).
- Division SEQ:0.15.0,SEQ:0.15.1 (the inner's memo table and defs dynamic in SEQ's keys):
  killed at 4 GB in pass 2 (115 keys). With MLOOK, MSH, MKEY, MSET and SK= divided as well,
  grow.py stops in REVONTO under CALL-EMIT: the shapes of a residual call's outputs come from
  the memo table, so once the table is dynamic, so are the shapes, and after any residual
  call the inner's whole abstract stack is dynamic. The core tension of an online inner under
  self-application: it decides shapes by a table that a compiler fills only at its own run
  time. Consulting the Poet before choosing.
- The Poet (2026-12-07): the hidden premise is that one table gives a residual call both its
  name and its shape, so the shape is as dynamic as the name. Cheapest test first: a census
  of shapes. From the first-projection residuals: one residual word per object word, with
  that word's stack effect, ( x -- x ), ( x -- ), ( x x -- ), ( x x x -- x x x ) across the 8
  cases. So shapes are dynamic in fact (they are the object program's stack effects) but drawn
  from a small set: counts of dynamic items. Candidates: the Trick on a bounded arity (case on
  the count, 0..k, all-dynamic fallback); one calling convention (the object stack as one
  residual value, losing static values across calls); declared stack effects. Separately:
  names and defs out of G (content-addressed names), which removes key growth at no cost in
  precision but changes the residuals' names. micro2 after STASH and the cache bound: second
  51 keys (60 before), peak 292 MB (2.0 GB before); check 380 of 380.
- Neal, 2026-12-07: the case split on arity ("the Trick"), recommended over one calling
  convention and declared stack effects.
- Neal, 2026-12-07: bounded CPS in mix.py (the Trick needs the caller's continuation copied
  per case, not joined at the callee's return), then the arity-only split. mix.py MIX_CPS=M
  (commit 4b78756): off, rung 2 residuals byte-identical; 4, rung 2 passes, 40 residuals more
  static. Shape census (Python L0, CALL-EMIT's argument on fib and counters): a shape list is
  the object stack as an L0 list spine with dynamic or static-number items over a static nil,
  plus the opaque code. A split on full structure would enumerate ~100 paths per call site;
  Neal chose arity only. omix: residual words' recorded shapes generalized (GEN-SK: dynamic,
  opaque, or a spine of at most 4 cells with dynamic items over the static nil); TRICK-S
  rebuilds a dynamic shape from EL-KIND's number by a chain of IFs, per output, the callee's
  declared outs (kept in the word trie) giving the count. First slip: a spine of static items
  is a tag-4 pair, and GEN-SK made it wholly dynamic, so the inner unfolded the toy's CONCAT
  on it without end (evenodd); CELL? accepts tag 2 or 4. Toy first projection: 7 of 8
  byte-identical, counters differs as intended (X2 returns its two constants at run time), and
  all 8 compile and run as rung 2's direct compile.
- Toy second projection, arity split with MIX_CPS=64: never left pass 1 in 3600 s (peak
  3.3 GB; SEQ 212 keys, INST 53): copying continuations up to 64 leaves per join multiplies
  the inner's SEQ specializations faster than they share. Trying MIX_CPS=4.
- MIX_CPS=4: killed at 4 GB, still in pass 1 (SEQ 100 keys, INST 76). Where SEQ's keys vary
  (scratch keyvar.py over comp.err): S's ast (15 values; the interpreter's positions, finite),
  res (7), code (13: the residual code accumulated so far), and the small counters (fresh,
  pos). code is only appended to and read by the peepholes, which are already dynamic
  (ROLL-C:0, PICK-C:0), so it costs nothing to divide: trying SEQ:0.2.
- MIX_CPS=4 with SEQ:0.2: killed at 4 GB, still in pass 1 (SEQ 83, INST 33). Fewer keys,
  same stop. Pausing the division-by-division climb here to rethink the strategy (Neal,
  2026-12-07: "If it gets stuck then we need to pause and think carefully").

## Strategy review (2026-12-07)

After three stalled runs (MIX_CPS 64 and 4, SEQ:0.2). The record of stops: pass 3 (TAKE-N,
before STASH); pass 8-9 and still growing (after STASH, INST-ALL); pass 1 (arity split with
MIX_CPS). So the newest mechanism made the outer stop earlier, not later.

The Poet: every fix changes how the inner decides, none moves where it decides; the ladder's
"offline, binding times annotated in advance" has been followed on top of an inner that
still decides online. Ideas: (1) a BTA over omix.fs to compute the division (and to show
whether an online inner can be self-applied here at all); (2) a truly offline inner, a
two-level interpreter following hand annotations on toyra, prototyped in Python first;
(3) omix as a one-point specializer plus a dynamic worklist driver; (4) residual calls
shaped by the declared effect only, all outputs dynamic; (5) bisect the subject (no CALL;
fixed-arity CALL; full); (6) a hand-written cogen (breaks rung 3's letter); (7) type
specialization; (8) a hint-driven tracing inner.

The Hobbit: run 5 first (a toy without CALL tells call shapes from the stack in general),
then 4 as a flag (the baseline the arity split must beat); hold 2 for the case that the
stack, not calls, is the cause; cut 1 (the census and the annotations already give its
answer), 3 (a rewrite before the cause is known), 6 (drops the self-application that is the
point of rung 3), 7 and 8 (no concrete case). Back the arity split and CPS out if they do
not converge on the smaller subject, rather than raising MIX_CPS.

Waiting on Neal's choice.
- Neal, 2026-12-07: bisect first. toyra-nc.fs (mktoyra-nc.py: toyra without CALL; a call item
  is skipped, RUN enters the entry body, so TAKE-N and CONCAT never run); run-step5.sh takes
  SUBJ and PTS. Checked on nc1 (call-free, one IF): both toys print 3 and H for n = 3, 7;
  omix.fs's first projection with points READ READ is one reader loop and MAIN with one IF,
  and runs right. Second projection, the division above with SEQ:0.2 and MIX_CPS=4: killed at
  4.5 GB in pass 1 (SEQ 83, INST 46), the same profile as the full toy. So CALL is not the
  cause. Next: the same with MIX_CPS=0, to tell CPS from the online stack.
- The same with MIX_CPS=0: killed at 4.2 GB in pass 2 (SEQ 43, INST 26). So neither CALL nor
  CPS is the cause: a subject with no calls at all, whose residual is one loop and one IF,
  still makes the outer's specializations of the inner's SEQ and INST multiply. micro2 (no
  object stack of computed values, no IF on them) self-applies; the toy without calls does
  not. What is left is the online inner's own decision-making over the abstract object stack
  (the Poet's reading). Pending Neal: the offline inner (the Poet's idea 2), prototyped in
  Python on toyra-nc first.
- Neal, 2026-12-07: diagnose one level deeper. In the call-free run (CPS off), S's items
  (field 13, the subject code the inner walks) is dynamic in 13 of 43 SEQ keys: the outer
  specialized SEQ on unknown code. Source: S-FROM fetched a residual word's body by the word
  id in its memo key, and the memo table is dynamic to the outer. This is the textbook case
  for the Trick on program points (the pending loop of flowchart mix): the id is one of a
  static set, a point's callee or MAIN for residual 0. omix (mkomix.py, 54 edits): SPEC-W
  tries each in turn and specializes with the match static (SPEC-C), each arm running SEQ and
  END-SPEC whole; MAIN's id joins G field 9. Toy first projection unchanged (7 of 8, counters
  as intended); nc1 unchanged.
- With the driver Trick (call-free toy, CPS off): killed at 4.3 GB in pass 1 (INST 109,
  SEQ 65). The Trick did its part: in every SEQ key items (13) and wid (11) are static now.
  The stop moved to the abstract stack (field 0): wholly dynamic, (V . (V . V)), in 20 of 65
  SEQ keys, and in many partial shapes in the rest; INST's keys vary in the shapes it
  instantiates. Same cause on the input side: S-FROM rebuilds a residual word's abstract
  arguments from its memo key (UNPACK-KEY, INST-ALL), so their shape is as dynamic as the
  table. The arity split covered outputs only. Stopped here for Neal (his rule: when stuck,
  pause and think).
- Neal, 2026-12-07: the arity split on inputs. omix (59 edits): KEY-OF generalizes a call's
  arguments to the closed family (GEN-SH; KEY-OF moved below it), CALL-EMIT lifts the actual
  arguments by the same skeletons, S-FROM parks the key's arguments in field 18, and SPEC-C,
  with the word static, rebuilds them by kind (SH-TRICK on the word's ins) before INST-ALL.
  Toy first projection: still 7 of 8 byte-identical (counters as before), all 8 run as rung
  2's direct compile; nc1 unchanged. So on these cases the generalization of inputs loses
  nothing.
- With the input split (call-free toy, CPS off): killed at 4.2 GB in pass 1 (INST 104,
  SEQ 48). SEQ improved: the abstract stack is never wholly dynamic now, and its keys fell
  from 65 to 48. INST's keys vary in S's code (field 2, the residual code so far, static in
  INST's keys; SEQ:0.2 covers only SEQ), res (1) and dead (4). INST-ALL's STASH leaves 0, 1,
  2, 4, 6-9 in place. Stopped for Neal.
- Neal, 2026-12-07: stash INST's unread fields. INST-ALL now uses STASH-I, which also hides
  code (2), dead (4), held (7), placed (8) and pending (9); INST reads only fresh (6) and res
  (1) and pushes on the ast (0). Toy first projection unchanged (7 of 8, all 8 run right);
  nc1 unchanged.
- With STASH-I (call-free toy, CPS off): killed at 4.1 GB in pass 1 after 531 s, 194 keys
  (INST 52, was 104; SEQ 42). INST's keys now vary only in the ast (0) and res (1), which it
  writes. Keys come at one per restart, steadily (80 at 132 s, 150 at 253 s, 194 at 531 s;
  restarts slow as memory fills). The keys are small (7.7 KB on average, 1.5 MB in all), so the 4
  GB is mix.py's own state (its caches, bounded at 200,000 entries, and the residual defs),
  not the key set. Not yet known: whether the set is finite. Stopped for Neal.
- Neal, 2026-12-07: find whether the keys are finite. Rerun with MIX_CACHE_MAX=20000 and a
  60-minute cap.
- Caches at 20,000: the same stop (4.1 GB, 195 keys, 549 s), so not the caches. The set is not
  finite: the last 24 new keys are all INST, each with S's ast (field 0) a static spine one
  cell longer than the last (24, 25, ... 49 cells over nil) and the skeleton argument wholly
  dynamic. So the outer unrolls an INST-ALL0 loop over a list of unknown length, one
  instantiated value pushed per turn. INST-ALL has three callers: MERGE (the join of two
  arms, on SHAPES of their outputs), CALL-EMIT (TRICK-S, a static count) and SPEC-C
  (SH-TRICK, a static count); MERGE is the likely one, not yet confirmed. Stopped for Neal.
- Diagnostic (OMIX_DIAG=1 in mkomix.py: MERGE and CALL-EMIT get their own copies of INST):
  the growing keys alternate INST (SPEC-C, the driver) and INST-C (CALL-EMIT), 52 each; MERGE
  never appears. So not the join. The counts both use (the word's ins and outs) come from
  the word trie, which is wholly static in every SEQ, PASS-LOOP and DRIVE key. What is
  dynamic is the skeleton each INST gets: the Trick's IF chains (EL-TRICK) build static
  skeletons per arm, but with MIX_CPS=0 the outer joins the arms right after the chain, and
  the join generalizes the skeleton to dynamic. Likely reading: the arity split needs the
  caller's continuation copied per arm (CPS), as Neal's choice assumed, and the CPS=4/64 runs
  that blew up came before the driver Trick, the input split and STASH-I. Stopped for Neal.
- Neal, 2026-12-07: retry MIX_CPS=4 on top of the driver Trick, the input split and STASH-I
  (call-free toy).
- MIX_CPS=4 on top of the three fixes: the same stop (4.1 GB, pass 1, 144 keys at 513 s); INST
  keys again each one cell deeper (49 ... 56) with a dynamic skeleton. So bounded continuation
  copying does not keep the split's skeletons static either; CPS is not the missing piece.
  Stopped for Neal.

## Step 6 plan: an offline inner (2026-12-07)

Neal, 2026-12-07: "Offline inner", after the online route's stops kept moving (step 5 log).
The design is the ladder's own ("offline, with binding times annotated in advance") and the
Poet's idea 2. Smallest step first: the call-free toy (toyra-nc.fs), prototyped in Python.

1. **A binding-time analysis, `two/bta.py`.** Values are S (static) or D (dynamic); no
   partially static structure yet (the toy's object stack is D: a run-time list in the
   residual, correct but slower; precision later). Polyvariant by cloning: each (word, input
   signature) reached from MAIN is a variant with its own name, so PUSH on the static program
   and PUSH on the dynamic object stack are different words. A fixpoint gives each variant's
   output signature. Words named as memo points (`READ`) become residual words, with all
   outputs D. SKEY reads S, KEY reads D. A prim with a D operand is D, its S operands lifted.
   At a THEN, the arms' signatures are joined (S with D is D, lifted in the S arm). The
   analysis ignores control dependence: a static value set under a dynamic IF stays static,
   and the specializer checks that both arms agree on it (the offline rule, as tag 5 had it).
   Output: the annotated, cloned subject.
2. **A two-level specializer, `two/tlmix.py`, that follows the annotations only.** Static
   items run on plain values; dynamic items are emitted. The residual stack holds exactly the
   D entries, in order, so a shuffle (DUP DROP SWAP OVER ROT) emits the residual shuffle of
   its D entries (found by a small search), and a D prim lifts its S operands first. A static
   IF picks an arm; a dynamic IF emits IF ELSE THEN and specializes both arms, which must end
   with equal static values (else an error). A memo call emits a call to the residual word for
   (variant, static inputs), made once, from a pending list. No tags, no shapes from the memo
   table, no abstract-stack joins: every shape comes from the annotations.
3. **Checks.** First projection on nc1 and a few more call-free programs: the residual runs
   as toyra-nc.fs runs the program. Then the same specializer in L0 (only once the Python one
   is settled), and the second projection with mix.py, the driver dispatching on the finite
   set of memo variants (the step 5 Trick).

## Step 6 log

- 2026-12-07: `two/bta.py` (polyvariant by cloning) and `two/tlmix.py` (follows the
  annotations only), in Python. On toyra-nc.fs with memo point READ: the program C is S
  throughout, the object stack D, EVAL is SD -> SD. `two/check1.sh`: six call-free programs
  (`two/cases/`, written by `two/progtext0.py`: nested IFs, shuffles, /MOD, arms that leave
  different values), each first-projected and run against toyra-nc.fs on n = 0, 3, 7, 12:
  24 of 24 right. The residuals carry the object stack as a run-time list (PAIR, UNPAIR),
  as the plan expected: correct, not yet tight.
- Full toy (toyra.fs, CALL included), memo points READ, EVAL and CONCAT (CONCAT recurses on
  the dynamic object stack, so it must be a residual word; after a residual EVAL the toy drops
  the callee's C, so its being D costs nothing). `two/check2.sh`: the 8 rung-2 cases on 3 or 4
  values of n each, 28 of 28 right. (tlmix.py runs in a thread with a large stack: the reader's
  static recursion is one level per token.) Residuals are 20-47 words, the object stack a
  run-time list. Next: the specializer in L0, then self-application.
- The residual shuffles move into bta.py: with binding times known at every point, each
  shuffle, D primitive, IF arm's end and residual word's end gets a plan (which entries to
  lift, then a fixed DUP/SWAP/ROT/OVER/DROP sequence). tlmix.py now only lifts static values
  and emits fixed tokens, as the L0 version will. check1 24/24, check2 28/28.
- `two/tl.fs`: the offline inner in L0 (standalone; about 250 lines). It reads bta.py's
  annotations (`bta.py PROGRAM MEMO --enc`: numbers, N C P, as the toy's program text), then
  the subject's input. The state is one record Z; static values are tagged ( 0 . n ) or
  ( 1 . ( a . b ) ); the driver finds a pending word's variant among the memo variants (the
  step 5 Trick, over a static list the encoding carries). One bug on the way: SVALS tested the
  payload instead of the tag after UNPAIR. `two/check3.sh`: on all 14 cases (6 call-free, 8
  full toy) tl.fs's residual is tlmix.py's, words renamed (tlmix.py now takes pending words last
  in, first out, as tl.fs does), and the residuals run right on 52 of 52 inputs; tl.fs took
  6.6G interactions for the 14.
- First second projection with the offline inner: mix.py(tl.fs, MAIN, 0, the call-free toy's
  annotations), no division. Timed out at 1800 s in pass 1 with only 8 memo keys (SPEC 3,
  LIFT 2, ITEM 2, MAIN): not key growth, but code doubling. The subject's static IFs test
  values the compiler has only at its run time, so each is a dynamic IF to the outer, and
  mix.py specializes each arm with the rest of the body: the outer's dynamic-IF depth reached
  43. With the annotations the arms agree on everything static at THEN (the plans make the
  abstract stacks match), so mix.py's MIX_JOIN_THEN=1 should apply. Rerunning with it.
- MIX_JOIN_THEN=1: the same stop (1800 s, 8 keys, dynamic-IF depth 43). The depth is nesting,
  not sequence: the inner's walk of the toy's reader recurses once per program token inside
  static-IF arms, and the outer cannot fold SPEC because its keys never repeat: in SPEC, ITEM
  and LIFT keys Z's residual code (field 1: 10, then 16 tokens), memo table (2), pending list
  (3) and next rid (4) are static and growing. Those are the compiler's run-time data, the
  standard division for an offline mix: MIX_DIV makes Z's fields 1, 2, 3, 4 and 8 dynamic at
  SPEC, ITEM and LIFT. (A key parser for these deep keys: scratch kparse.py; Python's own
  parser overflows on them.)
- With Z's bookkeeping divided: 19 s, then refused in REVONTO (static data grows under dynamic
  control). With REVONTO:0 as well: 899 s, pass 1, 288 SPEC keys, but at only 37 distinct
  program points (the annotated toy has 538 item suffixes). At one point 35 keys differed in
  the abstract stack: the outer kept the structure of the inner's static values (the reader's
  token list, a static value, grows with the program). Those values are the compiler's run-time
  data; their binding-time tags are not. Binding-time improvement in tl.fs: the abstract stack
  becomes two lists of the same length, tags (field 0) and values (field 9, new), so a division
  by field can make the values dynamic and keep the tags static. check3: 14 of 14 residuals
  still tlmix.py's, 52 of 52 runs right (12.1G interactions, from 6.6G). Second projection now
  with fields 1-5, 8 and 9 divided at SPEC, ITEM and LIFT, and REVONTO:0.
- Split stack, values divided: 1800 s, pass 1, 236 SPEC keys at 45 points; the values never
  vary now, but the tags (field 0: the whole stack, callers' entries included) and the depth of
  dynamic IFs (field 6) do, and both grow with the object program's IF nesting. tl.fs: frame-
  local unfolding (HIDE, UNHIDE, as omix had): an unfolded callee sees only its inputs, the rest
  waits on the inner's own stack. Field 6 is used only to refuse SKEY under a dynamic IF, so it
  is divided too. check3: 14 of 14, 52 of 52 (13.9G interactions).
- **The second projection works on the call-free toy.** mix.py(tl.fs, MAIN, 0, the call-free
  toy's annotations), MIX_DIV fields 1-6, 8 and 9 of Z at SPEC, ITEM and LIFT, and REVONTO:0:
  12 passes, 103 memo keys, 0 generalizations, 397 s, peak 435 MB; the compiler is 1.2 MB of
  L0 (4.7 MB of IVM net, compiled by tsk in 22 s). On the 6 call-free cases its output is
  byte-identical to tl.fs's first projection, and the compiled programs run right on 24 of
  24 inputs; on 4 programs it had not seen (`two/cases-x/`: deeper IF nesting, all the
  primitives) byte-identical again, and the runs agree with the toy on 24 of 24 (x2 on n = 0
  and 1 crashes the same way in both, emitting an invalid character, so the harness counted 2
  as wrong on the panic text). The compiler took 4.9M interactions for the 6 cases where tl.fs
  took 2.4G, about 490 times fewer. Next: the full toy (CALL), then the comparison with tsk.fs.
- **The second projection works on the full toy (CALL).** Same division, annotations for
  memo points READ, EVAL and CONCAT: 17 passes, 91 memo keys, 0 generalizations, 257 s, peak
  444 MB; compiler 1.16 MB. On rung 2's 8 cases its output is byte-identical to tl.fs's first
  projection, and the compiled programs run as the toy runs them on 28 of 28 inputs. The
  compiler took 72M interactions for the 8 where tl.fs took 11.5G (160 times fewer).
- Rung 3's test, a first look: the compiled programs beside omix's residuals and rung 2's
  direct compiles (tsk on the L0 source), on n (20, 7 or 1): 3-7 KB against 0.3-1.5 KB, and
  13-39 times the work (fib: 13.0M interactions, direct 0.35M). Cause: with S/D only, the
  object stack is a run-time list, every program position a residual EVAL word, and CONCAT a
  residual loop. The next precision step is the one bta.py set aside: a partially static object
  stack (a static spine of D items, as omix had), so the compiled code keeps values on the stack.
- Reviews (2026-12-07), the Angel (docs against code) and the Gnome (probes). Fixed:
  - tlmix.py swallowed every refusal: its sys.exit ran in the worker thread, which ignores it,
    so a refusal exited 0 with no output (the Gnome). Now the thread hands the refusal back and
    the main thread exits 1 with it; check1-3 report it.
  - tl.fs signalled a refusal with a "// n" line and then printed a wrong partial residual (the
    Gnome). Now it prints "// error n" alone. And it did not refuse SKEY inside a residual word,
    which tlmix.py does (the Angel): field 6 now starts at 1 there.
  - The second projection had no committed command (the Angel): `two/check4.sh nc|full` runs
    it, with the division written out, compiles the compiler, and checks it on every program.
    The cases' sources are in `two/cases.txt` (`two/mkcases.sh` writes them; it regenerates
    the committed files byte for byte).
  - Corrections to this log: tl.fs is 293 lines with its comments, not "about 250". The
    unseen-programs entry ran n = 0, 1, 3, 5, 7, 12 on 4 programs, 24 runs: 22 printed the
    same and 2 (x2 on n = 0, 1) crashed the same way in both, which check4.sh now counts as
    agreeing (thread ids aside). The 490- and 160-fold figures came from summing the IVM's
    totals by hand; check4.sh now prints both sums.
  - Headers of bta.py, tlmix.py, tl.fs and the check scripts brought up to date (entry point,
    encoding pointer, search limits, refusals, pending order, the thread and its stack,
    frame-local unfolding, the split stack, prerequisites and running times).
  Not changed: check3 runs only tl.fs's residuals (tlmix.py's are covered by the byte
  comparison, so a bug common to both would be caught only by the runs).
- After the fixes, all checks on the final code: check1 24/24; check2 28/28; check3 14 of 14
  residuals tlmix.py's, 52/52 runs (13.9G interactions); check4 nc: 367 s, 12 passes, 103
  keys, the compiler's output tl.fs's on 10 of 10, 60/60 runs, compiler 15.4M against tl.fs
  5.85G interactions (381 times fewer; the 490 above was the 6 first cases alone); check4 full:
  235 s, 16 passes, 92 keys, 8 of 8, 28/28 runs, 72.2M against 11.5G (160 times fewer).

## Step 7 plan: the object stack on the real stack (2026-12-07)

Neal, 2026-12-07: "Proceed on the partially static object stack. Then the tsk.fs interpreter."

A list with a static spine has a length the object program decides, so the BTA could no longer
plan the residual shuffles, and a residual call's result would take its shape from the memo
table: step 5's failure again. The Poet: do not count the items. The object stack is single-
threaded, so it can be the residual stack itself, below the working values: a third binding
time, R (a row). This is NOT a partially static list: items pushed are always dynamic
(a literal becomes a residual literal; no folding across the object stack), and the subject
must say which words are its stack's. It is what a direct compile does.

- Layout: R at the bottom, then the D entries in abstract order, wherever R is abstractly.
- The subject's stack words are annotated, as SKEY is: open, push, pop, close. Pop exposes R's
  top item, push gives the lowest D entry to R; each emits only a planned shuffle.
- R may not be copied, dropped or joined with anything but R. A residual call that takes R may
  have no other D entry outstanding. A word that works on R is cloned by the number of D entries
  its callers hold (they lie between R and its own).
- Only a residual word's header needs the widths: the memo word takes the callee's ins and
  outs as static arguments. They are trusted here and checked by tsk, which refuses a residual
  whose effects are wrong.
- To the inner R is one more entry tagged dynamic, so tl.fs gains no shapes and no joins.

Order: the toy in tlmix.py; tl.fs; self-application; then tsk.fs's interpreter, whose state is
a pair ( stack . ( items . defs ) ), so the BTA will also need pairs of binding times.

Measured first: memo points by call site (bta.py: CALLER>WORD) instead of by word, S/D only:
7 residual words for fib instead of 30, 6.9M interactions instead of 13.0M.

## Step 7 log

- 2026-12-07 (branch rung3d; PR #6 is steps 3c to 6). bta.py rewritten with R and with pairs of
  binding times (PAIRS=k), which it flattens: each leaf is an entry of the inner's stack, PAIR
  and UNPAIR of such a pair are nothing, a shuffle moves leaves. Without ROW and PAIRS the
  residuals of step 6 are unchanged (9 compared, byte for byte). The inner gains two items, a
  general permutation and a general emit, and header widths: tlmix.py, tl.fs.
- The toy: `two/toys.fs` (mktoys.py), its stack words marked, CALLEE the memo point, program
  text with each word's outs (progtext2.py). `two/check5.sh`: 8 cases, 28 of 28 runs right, and
  each residual within 3 interactions of the direct compile (fib on 20: 350,382 against
  350,385; step 6 took 13.0M). The residual is the source program with SWAP SWAP pairs left in,
  so about twice its text. Without PAIRS=1 counters took 444 against 425: the toy's ROT packs a pair.
- Self-application, step 6's division unchanged: 470 s, 12 passes, 111 keys. `check4.sh row`:
  the compiler's output is tl.fs's on 11 of 11 (3, cases-r/, written for this), 46 of 46 compiled
  runs agree with the toy; 40.5M interactions against 13.0G, 322 times fewer.
- tsk.fs's interpreter as the subject: `two/tski.fs` (mktski.py: the reader, parser, checker and
  number-domain evaluator are tsk.fs's; its KEYs in the reader become SKEY, the object stack gets
  its own words, a call goes through CALLEE on the whole stack, IF runs its arm inside the IF;
  158 of 279 words are reached). What it is not: tsk.fs's compiling half, which is cut, and
  IF-N as tsk.fs has it. bta.py takes it with ROW and PAIRS=1: 166 variants, 39 KB.
- `two/check6.sh py`, tlmix.py's first projections: 63 programs (rung 2's 10 cases,
  its 40 review programs and the 13 of tests/), 198 runs, all right; the residuals' interactions are the
  direct compiles', summed 781,380 both. `grows`, which the online mix refuses, and tests/fib.fs,
  which it would run while specializing, go through like the rest. The err_* tests print tsk's
  messages. A specializer broken on purpose (+ emitted as -) fails all the runs it was given.
- mix.py's MIX_DIV_GO_ON=1 on the row toy: the same 111 keys, a compiler that takes the same
  interactions on all 11 programs with the same output, in 129 s instead of 470 s.
- The second projection on tsk.fs's interpreter: `check6.sh second`, the division of step 6
  unchanged, MIX_DIV_GO_ON=1 and MIX_DEEP=200000 (the inner reads 39 KB of annotations, one
  unfolding a token; the first try stopped at mix.py's 20,000): 16 passes, 282 keys, 0
  generalizations, 1837 s, peak 935 MB. The compiler is 4.1 MB of L0, 20 MB of net.
- Rung 3's test, `check6.sh comp`: the compiler's output is tlmix.py's on 63 of 63 programs
  (words renamed), so its programs run right on the 198 inputs of `py`, at the direct compiles'
  interactions exactly. (A first run gave 60 of 63: the other 3 were compared with residuals
  left by the specializer broken on purpose.) The compiler's own work is 706.7M interactions over the
  63, where tsk takes 17.2M: 41 times tsk's. tl.fs on 4 sampled programs gives the same residuals
  (`l0`; 60.8G interactions for the 4); on fib the compiler is 2,300 times cheaper than tl.fs.
- What the comparison does not say: tsk writes a net, the generated compiler writes L0, which tsk
  then compiles; its work is on top of tsk's. And its output is close to its input, since the
  interpreter interprets L0 in L0: the projection is judged by how little it adds, which is SWAPs.
- `check6.sh self`: the interpreter specialized (tlmix.py, 21 s) to tsk.fs itself is a tsk of
  52.6 KB that writes, for tsk.fs, the net tsk writes, in the same 120,887,277 interactions.
- Not shown: the generated compiler on tsk.fs itself (28 KB). It was stopped at 3000 s with no
  output (840 MB). The largest of the 63 programs is far smaller. Suspected, not measured: a memo
  key holds the whole program (defs), and every lookup compares it with every entry's.
- Scope of the 63 programs: the largest is 683 bytes.
- Regressions after step 7's changes to bta.py, tl.fs and mix.py: check1 24/24, check2 28/28,
  check3 14/14 and 52/52, check4 nc 10/10 and 60/60, full 8/8 and 28/28, row 11/11 and 46/46; rung
  2's run.sh 178 ok, 0 FAIL, 62 of 63 residuals byte for byte those of out-fix. The other, keys, has
  two words' numbers exchanged. Not from these changes: mix.py numbers residual words in the order
  of a Python set, so the numbering depends on the hash seed. With PYTHONHASHSEED 0 to 5, rung3c's
  mix.py and this one agree on each seed, and both give two numberings across them. Open: rung 4's
  test compares text byte for byte, so this must be made deterministic before it.
- Reviewed, 2026-12-08, by the Gnome and the Angel. The Gnome's programs (about 40 by hand, 31
  random) gave no wrong residual and no misuse of the row that went unrefused. Fixed: tlmix.py
  still exited 0, with no output and no message, when bta.py refused; a SPEC naming an undefined
  word was ignored, and is now refused; tlmix.py printed two spaces in an empty word, where tl.fs
  prints one, so check6.sh would have called equal residuals different (none of the 63 has one);
  check5.sh needed the output of rung 2's run.sh, and now makes its own direct compiles. Rerun after
  the fixes: check1, 2, 3, 5; check6 py, comp, self: all as above. Not rerun: the second projections
  (tl.fs changed in its comments only, and the subjects' annotations not at all).
- How the numbers above were taken. tl.fs's 4 sampled programs: ONLY='^(c-fib|p-gnome-b1|t-err_arms|t-sq)$'
  check6.sh l0. "The same" in l0 and comp: the same definitions with the same numbers, the words'
  names and the order of the definitions aside. "Exactly" the direct compiles' interactions: the
  sums are equal and no run costs more (the err_* tests, which have no direct compile, aside). By
  hand, with no script: the 129 s with MIX_DIV_GO_ON=1 (check4.sh row's command with it set), the
  hash seeds, the compiler stopped on tsk.fs, the text's 1.9 times and the net's size.

## Step 8 log: the generated compiler's cost

- 2026-12-08 (branch rung3e). Neal: "Proceed on the compiler speed investigation." Measured first, with
  made-up programs (`two/cost.sh`: n words `: Wi ( n -- n ) DUP i + SWAP DROP ;`, and a MAIN that calls all of
  them or none; one word with a body of 4n `1 +`s; n DEFERs). Step 7's suspicion, the memo lookup, was one of two causes:
  - With every word called instead of none, the compiler took 4.0M, 15.1M, 71.9M and 404M more
    interactions for 5, 10, 20 and 40 words: between quadratic and cubic (n lookups, n entries, each key the
    whole program).
  - With nothing called, one long body cost the interpreter linear work and the compiler nearly quadratic
    (9.7M, 22.7M, 61.3M, 188M as n doubles from 10), all of the excess Copy, Commute and Erase.
- The cause of the second, in tl.fs: `i Z@ ... i FLD!` reads a field of the state by copying the state
  and then overwrites it. A field dynamic to the outer mix is destructured while the old one is still
  live, so the residual copies it (the value stack, the code, the memo table, the pending list) and
  later drops the copy. (That program calls no word, so the memo table has no part in it.) Now `Z>` takes a field out, leaving 0.
- The memo table's entries carry a hash of the key (over every static value in it). A lookup walks
  the table without copying it, and copies and compares the key only where the hashes agree; a hit
  is still decided by the full comparison, so a collision costs time and cannot give a wrong answer.
- Results, the same residuals throughout:

  | interactions | step 7 | step 8 |
  |---|---|---|
  | tl.fs, check3's 14 programs | 14.4G | 0.95G |
  | the row toy's compiler, 11 programs (check4 row) | 40.5M | 7.9M |
  | tsk.fs's interpreter's compiler, 63 programs (check6 comp) | 706.7M, 41 times tsk | 259.8M, 15 times tsk |
  | the same, 40 called words | 473.5M | 42.3M |
  | the same, one body of 320 `1 +`s | 188.2M | 35.3M, linear |

- Making the compiler of tsk.fs's interpreter: 2251 s, 16 passes, 285 keys (step 7: 1837 s, 282; why it is
  slower was not looked into); it is still 4.1 MB.
- The generated compiler on tsk.fs itself, which step 7 could not show (`check6.sh selfc`): 4.36G
  interactions, 36 times tsk's 120.9M for the same source, in 90 s and 1.6 GB; its output is the
  definitions tlmix.py makes.
- What is left, in cost and in size: 95% of the compiler's 797,000 tokens are PAIR, UNPAIR, ROT and
  SWAP, and 88% of its interactions on the 320 `1 +`s are Annihilate. It moves values about: mix.py
  keeps the inner's state in a dozen or so stack slots and reaches a deep one by packing those above
  it. Not attempted here; the place to look is mix.py's placement, not tl.fs.
- mix.py's word numbering no longer depends on the hash seed: the words wanted by a pass are kept in
  the order they were met (a dict, where it was a set).
- Checks with the final tl.fs and mix.py: check1 24/24; check2 28/28; check3 14/14, 52/52; check5 28/28; check4 nc
  10/10, 60/60 (4.1M interactions, step 6: 15.4M) and full 8/8, 28/28 (9.3M, step 6: 72.2M); check6 py
  198/198. check4 row (11/11, 46/46) and check6 second ran before the numbering change, so the
  compiler that comp (63/63) and selfc tested was made by the mix.py before it. selfc's tsk
  writes tsk's net for tsk.fs in tsk's 120,887,277 interactions.
- Hash seeds (PYTHONHASHSEED): rung 2's run.sh with 0 and 1, 178 ok and 0 FAIL in each, its 63
  residuals byte for byte the same; the row toy's compiler (MIX_DIV_GO_ON=1) with 0, 1 and 2, by hand, byte
  for byte the same. Not tried: the compiler of tsk.fs's interpreter under two seeds.
- Reviewed by the Gnome and the Angel: no wrong residual. The Gnome made two keys with one hash, which
  stayed apart and were each found again; put garbage for the 0 that Z> leaves, which changed
  nothing, on error paths too; and compared 12 random programs through the generated compiler and 8 through
  tl.fs. Fixed: wording, the missing script (cost.sh), a warning in check6.sh that comp and selfc
  test the compiler last made. Noted in tl.fs: it refuses SKEY under a dynamic IF where tlmix.py may not.

## Step 9 log: the stack shuffling

- 2026-12-08 (branch rung3f). Neal: "let's fix the stack shuffling." The change is to the outer, `mix.py`,
  behind `MIX_LAYOUT` (0, the default, to 4; each level adds to the one before). tl.fs is not touched.
- Where the shuffles came from, in the row toy's compiler (each token charged to the place in mix.py that
  emitted it): 71% from settling a body or an IF's arm on a fixed order, 21% from placing a call's arguments.
  Both put 8 to 14 slots in order by rolling each up in turn. The Poet asked how much of that state a word
  looks at: the median large word handed back 6 of its slots as it got them.
- The levels, on the row toy's compiler (`GO_ON=1 MIX_LAYOUT=n ./check4.sh row`; 11 programs; every level's outputs
  are tl.fs's, byte for byte):

  | MIX_LAYOUT | | bytes | interactions |
  |---|---|---|---|
  | 0 | each slot rolled up in turn | 1,201,107 | 7.92M |
  | 1 | one permutation of the whole stack: the slots already in order stay, the others move | 499,368 | 5.84M |
  | 2 | also, an IF's arms may meet in the order one of them already has | 342,396 | 5.44M |
  | 3 | also, a slot both arms return unchanged stays where it is | 330,125 | 5.44M |
  | 4 | also the frame rule: a word is not passed a slot it only hands back, or never looks at | 144,973 | 3.69M |

- The frame rule is found by iteration. A word is first taken to use none of its parameters; when it needs one
  it was not passed, it is specialized again with it. A set of unused parameters only shrinks. The first version
  learned one slot per run and forgot them when a Bottom or a Restart cut the run short: the compiler of tsk.fs's
  interpreter was not done in two hours (another session's jobs may have shared the machine for part of it).
  Now one more run, whose code is thrown away, finds them all, and they are remembered. The toy's compiler is
  byte for byte what the first version made.
- The compiler of tsk.fs's interpreter, with MIX_LAYOUT=4 (`check6.sh second`, `comp`, `selfc`):

  | | step 8 | step 9 |
  |---|---|---|
  | size | 4,111,359 bytes, 798,000 tokens | 563,393 bytes, 119,000 tokens |
  | PAIR, UNPAIR, ROT and SWAP, of the tokens | 95% | 71% |
  | 63 programs | 259.8M interactions, 15 times tsk | 94.5M, 5.5 times tsk |
  | tsk.fs itself | 4.36G, 36 times tsk, 1.6 GB | 2.71G, 22 times tsk, 1.3 GB |
  | making it | 2251 s, 16 passes, 285 keys | 4300 s, 27 passes, 248 keys |

  Its output is still tlmix.py's for all 63 and for tsk.fs, and the tsk it makes writes tsk's net for tsk.fs in
  tsk's 120,887,277 interactions.
- Rung 2's suite (`MIX_LAYOUT=4 O=out-lay4 ./run.sh`): 178 ok, 0 FAIL with MIX_LAYOUT=4 and with it off. Off, the 63 residuals are byte for byte
  those of step 8. At 4, 4 of them are smaller and none larger.
- check4.sh and check6.sh now set MIX_LAYOUT=4 (MIX_LAYOUT=0 turns it off); mix.py's own default is off.
  check1 24/24; check2 28/28; check3 14/14, 52/52; check5 28/28; check4 nc 10/10, 60/60 (1.7M interactions, step
  8: 4.1M), full 8/8, 28/28 (5.9M, step 8: 9.3M), row 11/11, 46/46 (3.7M, step 8: 7.9M).
- Hash seeds, at level 4: the row toy's compiler under 0, 1 and 2, and rung 2's 63 residuals under 0 and 1, byte
  for byte the same. Not tried: the compiler of tsk.fs's interpreter under two seeds.
- By hand, with scripts not kept in the repository: the charging of tokens, the pass-through count, the seeds.
- What this does not do: the layout is mix.py's. Of rung 4's chain (LADDER.md) only the first compiler
  generator is made by mix.py; what that one makes is laid out by the specializer in L0, which has none of this.
- Reviewed by the Gnome and the Angel. The Gnome compared about 2,500 groups (a random program and a choice of
  mix.py's switches) at every level with the direct compile and with master's mix.py, and found one defect: at level
  4 the entry word was not passed an input it never uses, so its caller, which passes all, broke (31 of 157 groups
  whose entry may ignore an input; not the compilers here, whose entry takes none). The entry is now passed
  everything; rung 2's run.sh has the case (part 5, so 180 ok). After the fix: those 157 groups, and 559
  from new seeds, with no wrong output; rung 2's 63 residuals at 0 and at 4, and the row toy's compiler at 4, byte for
  byte as before it. The compiler of tsk.fs's interpreter was not made again after the review's changes to mix.py.
  Also fixed: an empty MIX_LAYOUT crashed mix.py, and is now 0; comments the Angel found loose or out of date.
- Left: a level can be worse than 0 on a small program. The worst seen: 1.34 times the text (level 2) and 1.31
  (level 4), and 1.05 times the interactions. Each choice is the cheapest for its own placement, not for the program.
- Not tested: random programs with a static input file, or with MIX_DIV (those timed out at every level, master's included).
