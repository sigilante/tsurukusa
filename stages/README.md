# Stages: every compiler, kept

Each rung of the ladder (LADDER.md) leaves a compiler behind. Every one is kept here, frozen,
so the line of descent can be rerun at any time. `boot/tsk.iv` and `tsk.fs` at the top level
are the current stage. A stage is frozen when its rung is merged (stage 1 from its merge into
`master`); after that its copies are never edited.

A stage directory holds:

- `tsk.fs`: the compiler's L0 source;
- `tsk.iv`: the compiled compiler, a fixpoint: `tsk.iv` compiles `tsk.fs` to itself;
- `seed.vi`: the Vine seed of that stage, which compiles `tsk.fs` to `tsk.iv`. It is scaffolding
  only; nothing at run time depends on Vine.

| Stage | Rung | From commit | `tsk.iv` | Net names | What it is |
|---|---|---|---|---|---|
| 0 | 0 | 2c2fee2 | 152,659 bytes | `:t::w3` | A one-pass compiler written by hand; checks no stack effects |
| 1 | 1 | branch `rung1` | 249,483 bytes | `tsk:w3` | One evaluator, two domains: the compiler and interpreter in one program; checks effects as the seed does |

Each stage keeps its own seed because the seeds differ: stage 0's names nets `:t::w3` and
writes a net even for a program with errors; stage 1's names them `tsk:w3` and refuses such a
program.

## The line of descent

Each stage's compiler builds the next one. Stage *n* compiles stage *n*+1's source to a
compiler that does the same work but carries stage *n*'s net names. That compiler then compiles
the same source again and yields stage *n*+1's `tsk.iv`, byte for byte. This is the usual
two-step bootstrap, so the seed is needed only once, at stage 0.

`tests/stages.sh` checks, for every stage, that:

1. `tsk.iv` compiles `tsk.fs` to itself (the fixpoint);
2. stage *n* builds stage *n*+1 in two generations (the line of descent);
3. the stage's seed compiles `tsk.fs` to `tsk.iv`. This check runs only if `VINE` is set.

## Adding a stage

When a rung is finished, make `stages/N/` and copy into it `tsk.fs`, `boot/tsk.iv` and
`seed/tsk0.vi` (as `seed.vi`). Add a row to the table and run `tests/stages.sh`.
