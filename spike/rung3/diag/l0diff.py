# Differential trace: run omix.fs (first projection) and the generated compiler on the same
# program; every call the compiler makes to a residual word W-n is rebuilt into the full
# omix arguments (memo key skeleton + passed leaves) and looked up among omix's own calls.
# Usage: python3 diag/l0diff.py out/omix-full.fs comp.fs prov.pkl out/s4/static.txt 'PROGRAM;'
# (comp.fs and prov.pkl from one run of diag/genprov.py.) Rung 3, step 4b (OFFLINE.md).
import os, sys, pickle
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
sys.path.insert(0, R + '/rung2')
import mix as M
M32 = 0xFFFFFFFF
EOF_ = 4294967295

class Stop(Exception): pass
import collections
RING = None
FR = None
def build(toks):
    # tokens with provenance -> items (as M.parse makes, plus provenance last)
    pos = 0
    def body(stop):
        nonlocal pos
        items = []
        while pos < len(toks):
            t, pv = toks[pos]; pos += 1
            if t in stop: return items, t
            if t == 'IF':
                th, end = body(('ELSE', 'THEN')); el = []
                if end == 'ELSE': el, _ = body(('THEN',))
                items.append(('if', th, el, None, pv))
            elif t.startswith('." ') and t.endswith('"'): items.append(('dotq', t[3:-1], None, pv))
            elif t.isdigit(): items.append(('lit', int(t) & M32, None, pv))
            elif t in M.PRIMS: items.append(('prim', t, None, pv))
            else: items.append(('call', t, None, pv))
        return items, None
    return body(())[0]

class L0:
    def __init__(self, words, inp, hook=None, limit=50_000_000):
        self.w, self.inp, self.i, self.out = words, inp, 0, []
        self.hook, self.steps, self.limit = hook, 0, limit
    def run(self, name, st):
        w = self.w[name]
        if self.hook: self.hook(name, st[len(st) - w.ins:] if w.ins else [])
        self.body(w.body, st)
    def body(self, items, st):
        for it in items:
            self.steps += 1
            if self.steps > self.limit: raise Stop('step limit')
            k = it[0]
            if RING is not None and len(it) > 3 and it[-1]: RING.append((it[1] if k != 'if' else 'IF', it[-1]))
            if FR is not None and len(it) > 3 and it[-1] and os.environ.get('ALLTOK'):
                def sh(x, d=0):
                    if isinstance(x, int): return str(x)
                    if d > 2: return '..'
                    return '(' + sh(x[0], d+1) + ' ' + sh(x[1], d+1) + ')'
                FR.append((it[1] if k != 'if' else 'IF', it[-1][-3:], [sh(x) for x in st[-4:]]))
            elif FR is not None and len(it) > 3 and it[-1] and it[-1][-1] == 'FRESH': FR.append((it[1] if k != 'if' else 'IF', it[-1][-3:], [x if isinstance(x, int) else '()' for x in st[-3:]]))
            if k == 'lit': st.append(it[1])
            elif k == 'call': self.run(it[1], st)
            elif k == 'if':
                f = st.pop()
                if not isinstance(f, int): raise Stop(f'IF on a pair')
                self.body(it[1] if f else it[2], st)
            elif k == 'dotq': self.out.extend(it[1])
            else: self.prim(it[1], st)
    def prim(self, p, a):
        if p == 'DUP': a.append(a[-1])
        elif p == 'DROP': a.pop()
        elif p == 'SWAP': a[-1], a[-2] = a[-2], a[-1]
        elif p == 'OVER': a.append(a[-2])
        elif p == 'ROT': a.append(a.pop(-3))
        elif p == 'PAIR': y = a.pop(); x = a.pop(); a.append((x, y))
        elif p == 'UNPAIR':
            x = a.pop()
            if not isinstance(x, tuple): raise Stop(f'UNPAIR of number {x}')
            a.extend(x)
        elif p == 'KEY':
            a.append(ord(self.inp[self.i]) if self.i < len(self.inp) else EOF_); self.i += 1
        elif p == 'EMIT': self.out.append(chr(a.pop() & 0xFF))
        else:
            y = a.pop(); x = a.pop()
            if not (isinstance(x, int) and isinstance(y, int)): raise Stop(f'{p} on a pair')
            if p == '/MOD': a.extend([x % y, x // y])
            else: a.append({'+': x + y, '-': x - y, '*': x * y, '=': int(x == y), '<': int(x < y)}[p] & M32)

def rebuild(sks, vals):
    """Full arguments from a memo key's skeletons and the residual word's inputs."""
    fresh = iter(range(10**9))
    args = [M.instantiate(sk, fresh) for sk in sks]
    params = [x for a in args for x in M.leaves(a, [])]
    assert len(params) == len(vals), (len(params), len(vals))
    env = dict(zip(params, vals))
    def sub(v):
        if v[0] in ('S', 'C'): return v[1]
        if v[0] == 'V': return env[v[1]]
        return (sub(v[1]), sub(v[2]))
    return [sub(a) for a in args]

def main():
    omix_src, comp_src, names_pkl, static_txt, prog = sys.argv[1:6]
    global RING, FR
    FR = collections.deque(maxlen=int(os.environ.get('FRN','400')))
    names, defs = pickle.load(open(names_pkl, 'rb'))[:2]
    RING = collections.deque(maxlen=int(os.environ.get('RINGN', '4000')))
    ow = M.parse(open(omix_src).read())
    cw = M.parse(open(comp_src).read() + '\n: MAIN ( -- ) MAIN-0 ;\n')
    for n, (i, o, toks) in defs.items(): cw[n] = M.Word(n, i, o, build([t[:2] for t in toks]))
    want = {k[0] for k in names.values()}
    O = {}      # word -> list of (seq, args)
    seq = [0]
    def ohook(name, args):
        seq[0] += 1
        if name in want: O.setdefault(name, []).append((seq[0], list(args)))
    o = L0(ow, open(static_txt).read() + prog, ohook)
    try:
        o.run('MAIN', [])
        print('omix ran:', o.steps, 'steps; output', len(o.out), 'chars', file=sys.stderr)
    except Stop as e:
        print('omix stopped:', e, file=sys.stderr)
    pos = {w: 0 for w in O}
    ncalls = [0]
    hist = []
    gcur = [0]
    def chook(name, args):
        if name not in names or name == 'MAIN-0' and not args: return
        key = names[name]; w = key[0]
        full = rebuild(key[1], list(args))
        ncalls[0] += 1
        lst = O.get(w, [])
        import bisect
        j = bisect.bisect_right([sq for sq, _ in lst], gcur[0])
        pos[w] = j
        while j < len(lst) and lst[j][1] != full: j += 1
        if j == len(lst):
            anywhere = [sq for sq, a in lst if a == full]
            print('  matches anywhere in omix:', anywhere[:5], file=sys.stderr)
            for h in hist[-int(os.environ.get('HIST','8')):]: print('  matched', h, file=sys.stderr)
            print(f'DIVERGE at compiler call #{ncalls[0]}: {name} = {w}, key inp {key[2]}', file=sys.stderr)
            cand = lst[pos.get(w, 0):pos.get(w, 0) + 3]
            for i, a in enumerate(full):
                print(f'  compiler arg{i}: {repr(a)[:600]}', file=sys.stderr)
            for s, c in cand:
                print(f'  omix call #{s}:', file=sys.stderr)
                for i, (a, b) in enumerate(zip(c, full)):
                    print(f'    arg{i}: {"same" if a == b else repr(a)[:600]}', file=sys.stderr)
            last = None
            out = []
            for tok, pv in RING:
                key = pv[-4:]
                if key != last: out.append([1, key, tok])
                else: out[-1][0] += 1
                last = key
            for n, key, tok in out[-int(os.environ.get('RINGSHOW', '60')):]:
                print(f'  ran {n:4d} from {" > ".join(key)}', file=sys.stderr)
            if os.environ.get('SHOWFR'):
                for x in list(FR)[-int(os.environ['SHOWFR']):]: print('  fresh-code', x, file=sys.stderr)
            raise Stop('diverged')
        pos[w] = j + 1
        gcur[0] = lst[j][0]
        hist.append((ncalls[0], name, lst[j][0]))
    c = L0(cw, prog, chook)
    try:
        c.run('MAIN', [])
        print('compiler ran:', c.steps, 'steps;', ncalls[0], 'residual calls all matched', file=sys.stderr)
        print('outputs equal:', ''.join(c.out) == ''.join(o.out), file=sys.stderr)
    except Stop as e:
        print('compiler stopped:', e, 'after', ncalls[0], 'matched calls', file=sys.stderr)
        if str(e) != 'diverged':
            for x in list(FR)[-int(os.environ.get('SHOWFR', '40')):]: print('  tok', x, file=sys.stderr)

sys.setrecursionlimit(2_000_000)
import threading; threading.stack_size(1 << 29)
t = threading.Thread(target=main); t.start(); t.join()
