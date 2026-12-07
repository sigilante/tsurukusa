#!/usr/bin/env python3
"""progtext2.py CASE.fs ENTRY: write an L0 program as the text toys.fs reads (step 7): as
../progtext.py's, but an entry is ( ins . ( outs . body ) )."""
import os
import sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'rung2'))
from mix import parse  # noqa: E402
CODES = {'DUP': 6, 'DROP': 7, 'SWAP': 8, 'OVER': 9, 'ROT': 10, '+': 11, '-': 12, '*': 13,
         '=': 14, '<': 15, '/MOD': 16, 'EMIT': 20}       # as ../../rung2/quote.py's
words = parse(open(sys.argv[1]).read())
ids = {name: i for i, name in enumerate(words)}


def lst(xs):
    return ' '.join(xs + ['N'] + ['C'] * len(xs))


def item(it):
    k = it[0]
    if k == 'lit':
        return f'0 {it[1]} P'
    if k == 'prim' and it[1] in CODES:
        return f'1 {CODES[it[1]]} P'
    if k == 'call':
        return f'2 {ids[it[1]]} P'
    if k == 'if':
        return f'3 {lst([item(i) for i in it[1]])} {lst([item(i) for i in it[2]])} P P'
    raise SystemExit(f'the toy cannot run {it}')


print(lst([f'{w.ins} {w.outs} {lst([item(i) for i in w.body])} P P' for w in words.values()]), ids[sys.argv[2]], ';', end='')
