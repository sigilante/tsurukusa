# つる植物 • つるくさ • “tsurukusa”

A Forth built for the [IVM](https://github.com/VineLang/vine), reducing to Hedera [inets](https://sigilante.github.io/inets).
Each word compiles to a net, so the data stack disappears at compile time and independent work
runs in parallel without being scheduled.

<img width="432" height="266" alt="image" src="https://github.com/user-attachments/assets/ebc86cc8-40fa-408c-8126-490d69c2f899" />

State: L0, the kernel language, is self-hosting. `tsk.fs` is the compiler written in L0;
`boot/tsk.iv` is that compiler as an IVM net, and it compiles `tsk.fs` back to itself byte for
byte. The same program interprets L0 when the source is followed by `RUN`: one evaluator,
two domains, checked against each other. See [`DESIGN.md`](DESIGN.md) and
[`LADDER.md`](LADDER.md) (the Futamura projections, climbed in L0).

```sh
ivm run --no-stats boot/tsk.iv < tests/fib.fs > fib.iv    # L0 to ivm: Hedera, on the IVM
ivm run --no-stats fib.iv                                 # 0 1 55 6765
ivm run --no-stats boot/tsk.iv < tsk.fs | cmp - boot/tsk.iv   # the fixpoint
(cat tests/fib.fs; echo RUN) | ivm run --no-stats boot/tsk.iv  # interpret instead of compile
VINE=vine IVM=ivm tests/run.sh                            # golden tests (through the seed)
VINE=vine IVM=ivm tests/boot.sh                           # the bootstrap, checked
VINE=vine IVM=ivm tests/stages.sh                         # every kept compiler, and each builds the next
```

`seed/tsk0.vi`, written in Vine, compiled `tsk.fs` the first time and is kept so that the
bootstrap can be checked. Needs `ivm` (and `vine` for the seed) built from VineLang/vine,
tested at `cf0c325`.
