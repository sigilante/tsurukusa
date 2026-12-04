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

- Nothing depends on Vine: no `vi:` agents, no Vine compiler, no Vine optimizer (DESIGN.md,
  "Dependencies: the IVM, not Vine").
- Net names live in our own namespace, `tsk:`.
- One lowering table, in `tsk.fs`, is the only code that spells IVM agents (`ivm:x`,
  `ivm:y`, …) or the IVM host's extrinsics (`vi:n32:add`, `root:io:print_char`, …).

## Rung 0: written by hand (done)

`seed/tsk0.vi` and `tsk.fs` are two compilers written by hand. They agree byte for byte on
every test, and `boot/tsk.iv` compiles `tsk.fs` back to itself. That shows consistency, not
derivation: one author wrote both to the same algorithm.

## Rung 1: one evaluator, two domains (the hand-written cogen)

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

`mix(mix, mix)` gives `cogen`, and `cogen(I)` gives a compiler. Fed the binding-time-annotated
`mix` it came from, `cogen` reproduces itself: a derivation fixpoint, alongside the bootstrap
fixpoint of rung 0.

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

Rung 1 now. Then the rung-2 spike, and a decision on climbing further.
