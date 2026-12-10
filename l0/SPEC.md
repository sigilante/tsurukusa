# L0, without the net

*What an L0 program means, stated without interaction nets. `l0.c` implements it. DESIGN.md says how `tsk.fs`
compiles the same language to nets for the IVM. Where the two disagree, this file names the difference.*

## Why

The ladder's results are of two kinds. Some belong to the language: the specializer, the binding-time analysis, the
compiler generator, the fixpoints `cogen(mix) = cogen` and the compilers it makes. Others belong to the target: what a
copy costs, which work runs in parallel, the bootstrap net `boot/tsk.iv`. A second machine for L0, one that shares no
code with the IVM, separates the two. `check.sh` runs the whole ladder on it, and each step's output must be what the
same step writes on the IVM.

## Programs

A program is a text. It is read as *tokens*: runs of characters other than space, tab, line feed and carriage return.

- `\` as a token skips the rest of its line, unless a line feed ended the token.
- `: NAME ( ins -- outs ) body ;` defines a word. After the name, one token is taken as `(`, whatever it is. Then
  tokens up to `)` are counted, those before `--` as inputs and those after as outputs. The names are not otherwise
  read.
- `DEFER NAME ( ins -- outs )` declares a word, for mutual recursion.
- A word defined again keeps its place. Its new body replaces the old one for every caller, including those defined
  before it. Its effect must be the same as before.
- Any other token outside a definition is an error. The program runs the word `MAIN ( -- )`.
- When the program is read from the input, as `tsk.fs`'s interpreter reads it, the token `RUN` ends it. The rest of
  the input is the program's input.

A body is a sequence of these items:
- a number, written in decimal and taken modulo 2^32;
- one of the fifteen primitives;
- a word's name, which calls it;
- `IF … THEN` or `IF … ELSE … THEN`;
- `( … )`, a comment that runs to the token `)`;
- `." text"`, which writes the text. The text runs from after the one character that ended the token `."`, up to the
  next `"`.

A primitive's name always means the primitive, even if a word of that name is defined.

## Values

A value is either a *number*, 32 bits without sign, or a *pair* of two values. Values are immutable. Copying one
cannot be observed, only counted.

## Running

There is one stack of values. Each item acts on it in order.
- A number is pushed.
- A call runs the word's body. When the body ends, the stack must have lost the word's inputs and gained its outputs.
- `IF` pops a number, and runs its first arm when the number is not 0, the other arm (or nothing) when it is 0.
- Input and output happen in the order of the program.

| Word | Effect | Meaning |
|---|---|---|
| `DUP` | `( a -- a a )` | |
| `DROP` | `( a -- )` | |
| `SWAP` | `( a b -- b a )` | |
| `OVER` | `( a b -- a b a )` | |
| `ROT` | `( a b c -- b c a )` | |
| `+ - *` | `( a b -- c )` | a + b, a − b, a × b, modulo 2^32 |
| `/MOD` | `( a b -- r q )` | a = q × b + r, with 0 ≤ r < b. Division by 0 is an error |
| `=` `<` | `( a b -- f )` | 1 if a = b (a < b, without sign), else 0 |
| `PAIR` | `( a b -- p )` | the pair of a and b |
| `UNPAIR` | `( p -- a b )` | the halves of p. **For a number n, n and n** (below) |
| `KEY` | `( -- c )` | the next character of the input, as a Unicode code point read from UTF-8; 2^32 − 1 at the end |
| `EMIT` | `( c -- )` | writes the character c in UTF-8. A value that is no character is an error |

An error stops the program. What it has written stays written.

The checks that `tsk.fs` makes before it compiles or runs a program, such as an underflow found in a body, arms of
different depths, or an unknown word, are the compiler's. `l0` makes them as the program runs, and only on the path
that runs.

## Where the IVM's rules show through

**`UNPAIR` of a number.** On the IVM a pair is an `ivm:x` node. A number that meets one is copied to both sides
(`interact.rs`, an external value against a combinator). So `UNPAIR` of n gives n and n, and 0 behaves as the empty
list `( 0 . ( 0 . 0 ) )`. That was never part of L0's design, but `bta.fs` relies on it: analysing `mix.fs` it takes
apart a number twice (`l0 -s` counts these). `l0` therefore follows the IVM here, and L0 now has the rule. The
alternative is to change `bta.fs` so that nothing relies on it, and then to make the rule an error.

**What `l0` refuses, and the IVM does not.** Arithmetic, comparison, `IF` and `EMIT` on a pair are errors in `l0`. On
the IVM, a function on numbers that meets a pair node commutes with it, and so acts on each half. No program here does
this, and the rule is not part of L0.

**Not observable, so not part of L0.**
- A copy is lazy on the IVM and immediate in `l0`.
- Independent work may run in parallel on the IVM. Input and output stay in program order, because every word passes
  `IO` along.
- What a program costs: interactions on the IVM, operations in `l0`. The two are not comparable one for one.

**Not checked.** Whether the IVM ever skips work whose result is dropped. A program that loops for ever inside a value
it then drops could stop on one machine and not on the other. No program here does that.
