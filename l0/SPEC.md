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

A program is a text, read as characters by the rule `KEY` uses (below), and then as *tokens*: runs of characters
other than space, tab, line feed and carriage return. The character that ends a token is read with it.

- `\` as a token skips the rest of its line, unless a line feed ended the token.
- `: NAME ( ins -- outs ) body ;` defines a word. After the name, one token is taken as `(`, whatever it is. Then
  tokens up to `)` are counted, those before `--` as inputs and those after as outputs. The names are not otherwise
  read.
- `DEFER NAME ( ins -- outs )` declares a word, for mutual recursion.
- A word defined again keeps its place. Its new body replaces the old one for every caller, including those defined
  before it. Its effect must be the same as before.
- Any other token outside a definition is an error. The program runs the word `MAIN ( -- )`.
- The token `RUN` ends the program, and what follows it is the program's input, as in `tsk.fs`'s interpreter. (`l0`
  given a file with `RUN` in it reads the rest of the file and then its standard input.)
- Before anything runs, every word that a body calls must have a body. A call to a word only declared by `DEFER` is an
  error even on a path that never runs, because the IVM loads the whole program first.

A body is a sequence of these items:
- a number, written in decimal and taken modulo 2^32;
- one of the fifteen primitives;
- a word's name, which calls it;
- `IF … THEN` or `IF … ELSE … THEN`. As in `tsk.fs`, each of `;`, `ELSE`, `THEN` and the end of the text ends the
  sequence being read, whichever it is. An `IF` arm ended by `ELSE` is followed by a second arm, ended by any of them;
  an arm ended otherwise has no second arm. So `: W ( -- ) 1 IF 65 EMIT ;` is an `IF` with no `ELSE`, and the body
  goes on after it; and a stray `THEN` ends a body as `;` does. (Only the seed refuses these.)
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
| `KEY` | `( -- c )` | the next character of the input (below); 2^32 − 1 at the end |
| `EMIT` | `( c -- )` | writes the character c in UTF-8. A value that is no character is an error |

**Characters.** As the IVM's `read_char`: one byte, and for a byte with 2, 3 or 4 leading ones, one, two or three
more. If the input ends right after that first byte, `KEY` gives the end, 2^32 − 1. If it ends partway, or the first
byte has 1 or 5 or more leading ones, or the bytes are not valid UTF-8 (overlong, a surrogate, above U+10FFFF), it
gives U+FFFD, the bytes read being used up.

An error stops the program. What it has written stays written. (On the IVM an error may let later output through: see
below.)

A call that is the last step of a body (perhaps after jumping past an `ELSE` arm) uses no more space than the body
that makes it, so a loop written as recursion runs in constant space, as on the IVM.

The checks that `tsk.fs` makes before it compiles or runs a program, such as an underflow found in a body, arms of
different depths, or an unknown word, are the compiler's. `l0` makes them as the program runs, and only on the path
that runs.

## Where the IVM's rules show through

**`UNPAIR` of a number.** On the IVM a pair is an `ivm:x` node. A number that meets one is copied to both sides
(`interact.rs`, an external value against a combinator). So `UNPAIR` of n gives n and n, and 0 behaves as the empty
list `( 0 . ( 0 . 0 ) )`. That was never part of L0's design, but `bta.fs` relies on it: analysing `mix.fs` it takes
apart a number twice (`l0 -s` counts these). `l0` therefore follows the IVM here, and L0 now has the rule. The
alternative is to change `bta.fs` so that nothing relies on it, and then to make the rule an error.

**What `l0` refuses, and the IVM does not.** Arithmetic and comparison on a pair are errors in `l0`. On the IVM, a
function on numbers that meets a pair node commutes with it, and so acts on each half: `( 3 . 4 ) 5 -` is
`( 4294967294 . 4294967295 )`. No program here does this, and the rule is not part of L0. `IF` and `EMIT` on a pair
are errors on both.

**Errors, which the IVM finds late.** `l0` stops at the first error. The IVM reduces in no fixed order, and an error
in work whose result is dropped need not stop it first: after `5 0 /MOD DROP DROP`, `66 EMIT` still writes `B` on the
IVM, which then reports the error. When the result is used, both stop where it is needed.

**Not observable, so not part of L0.**
- A copy is lazy on the IVM and immediate in `l0`.
- Memory: a value may nest without limit on either side, and a loop runs in constant space, on both machines.
  `L0_PAIRS`, `L0_DEPTH` and `L0_OUT` let `l0` stop a program that grows without end.
- Independent work may run in parallel on the IVM. Input and output stay in program order, because every word passes
  `IO` along.
- What a program costs: interactions on the IVM, operations in `l0`. The two are not comparable one for one.

**Not checked.** Whether the IVM ever skips work whose result is dropped. A program that loops for ever inside a value
it then drops could stop on one machine and not on the other. No program here does that.
