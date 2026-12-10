# l0: the ladder without the net

`l0.c` is a second machine for L0. It runs L0 source directly, in C, and shares no code with the IVM, Vine or
`tsk.fs`. `SPEC.md` gives the semantics it implements, and where they differ from the IVM's.

    cc -O2 -o l0 l0.c
    ./l0 [-s] PROGRAM.fs < input      run MAIN
    ./l0 [-s] < source                the program up to RUN, then its input, as tsk.fs's interpreter reads them

`./check.sh` runs every L0 tool of the ladder on `l0`: the tests, `tsk.fs` compiling each of them and itself,
`bta.fs`, `cog1.fs` writing itself from `mix.fs`, the compiler cog1 makes from `tsk.fs`'s interpreter and the `tsk`
that compiler makes, and rung 5's Turing machine and WHILE cases. Alone it takes about 15 seconds. With `IVM` set it
also runs each step on the IVM, and each output must be the same byte for byte, the compiled rung 5 programs' runs
included, and prints how many outputs it compared. That takes about 4.5 minutes, nearly all of it the IVM's. Without
`IVM` it says that nothing is compared.

On 2026-12-10 every step agreed, on master `d750d2d`:
- `tsk.fs` on `l0` writes `boot/tsk.iv` byte for byte, in 56.8M operations and 0.1 s;
- `cog1.fs` writes itself from `mix.fs`'s annotations, in 538M operations;
- the `tsk` made by the generated compiler (3.5G operations to make) writes `boot/tsk.iv`;
- every rung 5 case that ends prints its `want:`, its compiled program prints what the subject prints, and the
  compiled program prints the same on the IVM (the two that run for ever are compiled, not run).

So these results are the language's, not the net's. What stays the IVM's: the bootstrap net itself, the
seed (`seed/tsk0.vi`, in Vine), and every cost given in interactions.

The comparison found one rule that came from the net and was never written down. `UNPAIR` of a number gives the
number twice. `bta.fs` relies on it twice when it analyses `mix.fs` (SPEC.md, "Where the IVM's rules show through").
