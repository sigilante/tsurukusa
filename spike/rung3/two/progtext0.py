#!/usr/bin/env python3
"""Write a call-free toy program as the text toyra-nc.fs reads (step 6 checks).

    progtext0.py 'n-word source' > CASE.txt

The source is one word's body over the stack ( n -- ... ): numbers, the toy's primitives
(DUP DROP SWAP OVER ROT + - * = < /MOD EMIT) and IF ELSE THEN. Items: (0 . n) literal,
(1 . code) primitive, (3 . (then . else)) IF; a list is its items then N and one C each.
"""
import sys

CODE = {'DUP': 6, 'DROP': 7, 'SWAP': 8, 'OVER': 9, 'ROT': 10, '+': 11, '-': 12, '*': 13,
        '=': 14, '<': 15, '/MOD': 16, 'EMIT': 20}


def items(toks, stop):
    out = []
    while toks:
        t = toks.pop(0)
        if t in stop:
            return out, t
        if t == 'IF':
            th, end = items(toks, ('ELSE', 'THEN'))
            el = items(toks, ('THEN',))[0] if end == 'ELSE' else []
            out.append(f'3 {lst(th)} {lst(el)} P P')
        elif t.isdigit():
            out.append(f'0 {t} P')
        else:
            out.append(f'1 {CODE[t]} P')
    return out, None


def lst(its):
    return ' '.join(its + ['N'] + ['C'] * len(its))


body, _ = items(sys.argv[1].split(), ())
print(f'1 {lst(body)} P N C 0 ;', end='')
