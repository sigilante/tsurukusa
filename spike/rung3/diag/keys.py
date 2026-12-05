# Decode the memo keys that `MIX_TRACE=1 python3 mix.py ...` prints (trace:   new key ...):
# for each key, what added it (repeat, msg, gen_struct) and, for an argument that is one of
# mix.fs's state records S, which of its 20 fields are static, partly static, or dynamic (V).
# Usage: python3 diag/keys.py comp.err
import sys, ast, re
def fields(v, n):
    out = []
    for _ in range(n - 1):
        if v[0] != 'P': out.append(v); return out + ['?'] * 0
        out.append(v[1]); v = v[2]
    out.append(v); return out
def summ(v, d=0):
    if v == ('V',): return 'V'
    if v[0] == 'S': return str(v[1])
    if v[0] == 'C': return 'c' + str(v[1])
    if d > 2: return '..' if 'V' not in repr(v) else '..V'
    return '(' + summ(v[1], d + 1) + ' . ' + summ(v[2], d + 1) + ')'
for line in open(sys.argv[1]):
    m = re.match(r'trace:   new key \((\S+)\) (\S+) inp (\d+) args (.*)$', line.rstrip())
    if not m: continue
    why, name, args = m.group(1), m.group(2), ast.literal_eval(m.group(4))
    print(name, why)
    for i, a in enumerate(args):
        if a[0] == 'P' and len(repr(a)) > 300:   # an S record: show its 20 fields
            fs = fields(a, 20)
            print(f'  arg{i}: S-like, fields:', ' '.join(f'{j}:{summ(f)}' for j, f in enumerate(fs)))
        else:
            print(f'  arg{i}:', summ(a))
