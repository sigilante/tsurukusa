# For each call the generated compiler makes to a residual word W-n (on input PROG), rebuild
# the full omix arguments (memo key + passed leaves) and the full outputs (output shape +
# returned leaves), run omix's W on those arguments, and report the first W-n whose outputs
# differ: a residual definition that does not compute what the word it specializes computes.
# Usage: python3 diag/wordcheck.py out/omix-full.fs comp.fs prov.pkl 'PROGRAM;'
# Rung 3, step 4b (OFFLINE.md).
import os, sys, pickle
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'l0diff.py')).read().split("def main():")[0])
def short(v, d=0):
    if isinstance(v, int): return str(v)
    if d > 4: return '..'
    return '(' + short(v[0], d+1) + ' ' + short(v[1], d+1) + ')'
class L0P(L0):
    def run(self, name, st):
        w = self.w[name]
        pre = self.hook(name, st) if self.hook else None
        self.body(w.body, st)
        if pre: pre(st)
def main():
    omix_src, comp_src, pkl, prog = sys.argv[1:5]
    names, defs, shapes = pickle.load(open(pkl, 'rb'))
    ow = M.parse(open(omix_src).read())
    cw = M.parse(open(comp_src).read() + '\n: MAIN ( -- ) MAIN-0 ;\n')
    for n, (i, o, toks) in defs.items(): cw[n] = M.Word(n, i, o, build(toks))
    checked = [0]; skipped = [0]
    def hook(name, st):
        if name not in names or name not in shapes: return None
        key = names[name]; w = cw[name]
        vals = list(st[len(st) - w.ins:]) if w.ins else []
        full = rebuild(key[1], vals)
        def post(st2):
            outs = list(st2[len(st2) - w.outs:]) if w.outs else []
            got = rebuild(shapes[name], outs)
            ref = L0(ow, '', None, limit=20_000_000)
            rs = list(full)
            try:
                ref.run(key[0], rs)
            except Stop as e:
                skipped[0] += 1; return
            if ref.i > 0: skipped[0] += 1; return       # reads input: not checked alone
            want = rs[len(rs) - len(shapes[name]):] if shapes[name] else []
            checked[0] += 1
            if want != got:
                print(f'MISMATCH in {name} (= {key[0]}), call {checked[0]}', file=sys.stderr)
                for i, a in enumerate(full): print(f'  in{i}: {short(a)[:400]}', file=sys.stderr)
                for i, (a, b) in enumerate(zip(want, got)):
                    print(f'  out{i}: omix {short(a)[:300]}', file=sys.stderr)
                    if a != b: print(f'        comp {short(b)[:300]}', file=sys.stderr)
                print('  shape:', repr(shapes[name])[:400], file=sys.stderr)
                print('  key:', repr(key[1])[:400], file=sys.stderr)
                raise Stop('mismatch')
        return post
    c = L0P(cw, prog, hook)
    try:
        c.run('MAIN', [])
        print('compiler finished;', checked[0], 'calls checked,', skipped[0], 'skipped', file=sys.stderr)
    except Stop as e:
        print('stopped:', e, ';', checked[0], 'calls checked,', skipped[0], 'skipped', file=sys.stderr)
sys.setrecursionlimit(2_000_000)
import threading; threading.stack_size(1 << 29)
t = threading.Thread(target=main); t.start(); t.join()
