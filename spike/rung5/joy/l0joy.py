"""Translate a compiled L0 program (the output of cog1's compilers) to Joy for SKIlark.

The words become a table T of quotations, kept on top of the stack. Each operation runs under it with dip, and a call
is `dup k at i`, so recursion of any kind (mutual, not in tail position) needs no recursive DEFINE. Numbers are kept
in 0 .. 2^32-1 as L0's are; = and < give 1 or 0; IF tests for not 0. KEY is `get` (the input: numbers), EMIT `putch`.
Usage: l0joy.py program.fs > program.joy
"""
import re
import sys

W = 4294967296
OPS = {'DUP': 'dup', 'DROP': 'pop', 'SWAP': 'swap', 'OVER': 'over', 'ROT': 'rolldown',
       '+': f'+ {W} rem', '-': f'- {W} + {W} rem', '*': f'* {W} rem',
       '=': '= [1] [0] branch', '<': '< [1] [0] branch',
       'PAIR': '[] cons cons', 'UNPAIR': 'uncons first', 'KEY': 'get', 'EMIT': 'putch'}


def translate(text):
    text = re.sub(r'\\ [^\n]*', '', text)
    defs = re.findall(r':\s+(\S+)\s+\([^)]*\)(.*?)\s;', text, re.S)
    idx = {name: i for i, (name, _) in enumerate(defs)}

    def block(toks, i, ends):
        out = []
        while i < len(toks) and toks[i] not in ends:
            t = toks[i]
            if t == 'IF':
                a, i = block(toks, i + 1, ('ELSE', 'THEN'))
                b = ''
                if toks[i] == 'ELSE':
                    b, i = block(toks, i + 1, ('THEN',))
                out.append(f'swap 0 != [{a}] [{b}] branch')
            elif re.fullmatch(r'\d+', t):
                out.append(f'[{t}] dip')
            elif t in OPS:
                out.append(f'[{OPS[t]}] dip')
            elif t in idx:
                out.append(f'dup {idx[t]} at i')
            else:
                raise SystemExit(f'l0joy: no translation for {t}')
            i += 1
        return ' '.join(out), i

    table = []
    for name, body in defs:
        code, _ = block(body.split(), 0, ())
        table.append(f'[{code}]')
    return '[' + ' '.join(table) + f'] dup {idx["MAIN"]} at i pop'


if __name__ == '__main__':
    print(translate(open(sys.argv[1]).read()))
