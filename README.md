# つる植物 • つるくさ • “tsurukusa”

A Forth built for the [IVM](https://github.com/VineLang/vine), reducing to Hedera [inets](https://sigilante.github.io/inets).
Each word compiles to a net, so the data stack disappears at compile time and independent work
runs in parallel without being scheduled.

State: L0, the kernel language, is self-hosting. `tsk.fs` is the compiler written in L0;
`boot/tsk.iv` is that compiler as an IVM net, and it compiles `tsk.fs` back to itself byte for
byte. See [`DESIGN.md`](DESIGN.md).

```sh
ivm run --no-stats boot/tsk.iv < tests/fib.fs > fib.iv    # L0 to ivm: Hedera, on the IVM
ivm run --no-stats fib.iv                                 # 0 1 55 6765
ivm run --no-stats boot/tsk.iv < tsk.fs | cmp - boot/tsk.iv   # the fixpoint
VINE=vine IVM=ivm tests/run.sh                            # golden tests (through the seed)
VINE=vine IVM=ivm tests/boot.sh                           # the bootstrap, checked
```

`seed/tsk0.vi`, written in Vine, compiled `tsk.fs` the first time and is kept so that the
bootstrap can be checked. Needs `ivm` (and `vine` for the seed) built from VineLang/vine,
tested at `cf0c325`.
