# tsurukusa

A Forth that compiles to nets: each word becomes a net for the
[IVM](https://github.com/VineLang/vine), written in Hedera, so the data stack disappears at
compile time and independent work runs in parallel without being scheduled.

State: the seed compiler for L0, the kernel language, works. The self-hosting compiler is
next. See [`DESIGN.md`](DESIGN.md).

```sh
vine run seed/tsk0.vi --no-stats < tests/fib.fs > fib.iv   # L0 to ivm: Hedera
ivm run fib.iv                                             # 0 1 55 6765
VINE=vine IVM=ivm tests/run.sh                             # the golden tests
```

Needs `vine` and `ivm` built from VineLang/vine (tested at `cf0c325`).
