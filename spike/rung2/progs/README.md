# Programs from the review

Whole programs (each with its own `MAIN`) that the Gnome and the Witchhunter wrote while
reviewing rung 2, 2026-12-05, kept so that their findings can be rerun. `run.sh` part 4
compiles each directly and as the residual of `mix(tsk.fs, source)`, runs both on every input
(the lines of `NAME.in`, else of `default.in`: `7`, `12`, `AB7`, `0`; `gnome-b6` reads two
numbers, so its inputs are pairs), and fails if the outputs differ or the
residual costs more interactions than the direct compile. Programs `tsk` rejects (the
Gnome's checker probes) and the slowest (`many20`: 184 s of `mix`; larger countdowns) are
left out.

| Program | What it probes |
|---|---|
| `gnome-a1` | `PAIR`/`UNPAIR` of a dynamic and a static value |
| `gnome-b1`, `gnome-b2`, `gnome-h2`, `gnome-i8` | `PAIR`/`UNPAIR` on partly dynamic data: IF arms pairing different statics, a growing static pair counter, pairs inside called words |
| `gnome-b3`, `gnome-i7` | `."` inside dynamic IF arms and inside a called word |
| `gnome-b4`, `gnome-b5` | Dynamic IF arms that leave different static values |
| `gnome-b6` | Words with 7 inputs and deep shuffles |
| `gnome-b7` | A word with 3 outputs |
| `gnome-b8`, `gnome-i3` | Non-tail recursion (deep in interpreter mode) |
| `gnome-b9`, `gnome-h1` | Three-way mutual recursion of same-shaped words with static counters |
| `gnome-b10` | Nested dynamic IFs |
| `gnome-b11`, `gnome-k1`, `gnome-k2` | `KEY` in several places; input past its end |
| `gnome-b12` | A static loop under dynamic control (unrolled in the residual) |
| `gnome-g1`, `gnome-g2`, `gnome-g6` | Counters that stop statically or toggle: generalized, still correct |
| `gnome-g4`, `gnome-h4`, `gnome-h5` | Probes for generalizing program text by mistake |
| `gnome-h3_20` | A literal countdown under a dynamic IF |
| `gnome-i1`, `gnome-i2`, `gnome-i4`, `gnome-i5`, `gnome-i9` | Calls with 0 to 20 inputs, words that use all their inputs, `DEFER` |
| `witch-four`, `witch-four2` | Four dynamic values live across a recursive call: residual cost (fixed: was 531 against 305) |
| `witch-pc` | An interpreter with a numeric program counter: its counter is generalized |
| `witch-div` | A static `/MOD` by zero in an arm never taken (was a Python crash) |
| `witch-sem`, `witch-sem2` | 32-bit wraparound and division by zero, static and dynamic |
| `witch-many10` | Ten independent recursive words: ten restarts (slow) |
| `place-fixed` | An operand already in place on top while the other, still wanted, sits at depth 2 (rung 3, 2026-12-05: `ROT DUP` lifted it above the first, and the operation took it twice; the cost model crashed) |
