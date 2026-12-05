"""Compare two run.sh logs: residual interactions of one specializer against another.

Usage: python3 compare.py A.log B.log
For each check line present in both, prints the direct cost and both residual costs, then a
summary: how many residuals of B cost more, the same or less than A's, and than direct.
"""
import re
import sys


def parse(path):
    rows = {}
    part = ''
    for line in open(path):
        if line.startswith('== '):
            part = line.split('.')[0][3:] + ':'
        m = re.match(r'^(ok  |FAIL \(\w+\)) (\S+(?: \S+)?)\s*\|(.*)$', line.rstrip('\n'))
        if not m:
            continue
        name, rest = part + m.group(2).strip(), m.group(3)
        cols = {}
        for seg in rest.split('|'):
            k, _, v = seg.strip().partition(': ')
            t = re.search(r'/ ([\d_]+)$', v)
            cols[k] = int(t.group(1).replace('_', '')) if t else None
        rows[name] = (m.group(1).strip(), cols)
    return rows


def main():
    a, b = parse(sys.argv[1]), parse(sys.argv[2])
    tally = {'vs A': [0, 0, 0], 'vs direct': [0, 0, 0]}
    worst = []
    print(f'{"case":24} {"direct":>9} {"A":>9} {"B":>9}  B/A')
    for name in a:
        if name not in b:
            continue
        ca, cb = a[name][1], b[name][1]
        ra, rb, d = ca.get('residual'), cb.get('residual'), ca.get('direct')
        if ra is None or rb is None:
            continue
        print(f'{name:24} {d if d else "":>9} {ra:>9} {rb:>9}  {rb / ra:.3f}  {b[name][0]}')
        for k, base in (('vs A', ra), ('vs direct', d)):
            if base:
                tally[k][(rb > base) - (rb < base) + 1] += 1
        worst.append((rb / ra, name))
    for k, (lt, eq, gt) in tally.items():
        print(f'B {k}: less {lt}, same {eq}, more {gt}')
    import math
    print(f'B/A over {len(worst)} runs: geometric mean {math.exp(sum(math.log(r) for r, _ in worst) / len(worst)):.3f}, '
          f'max {max(r for r, _ in worst):.3f}')
    worst.sort(reverse=True)
    print('largest B/A:', ', '.join(f'{n} {r:.3f}' for r, n in worst[:5]))


if __name__ == '__main__':
    main()
