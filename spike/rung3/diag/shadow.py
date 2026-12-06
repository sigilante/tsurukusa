# Run the generated compiler with mix.py's model of the residual stack checked at every
# token that carries one: each frame's stack depth must equal the model's, and a slot id
# must hold the same value wherever the model puts it. Reports the first token that breaks
# the model, with where it came from.
# Usage: python3 diag/shadow.py comp.fs prov.pkl 'PROGRAM;'  (from one run of genprov.py)
# FOLLOW=1 or RANGE=a:b print the broken slot's history. Rung 3, step 4b (OFFLINE.md).
import os, sys, pickle
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'l0diff.py')).read().split("def main():")[0])
def short(v, d=0):
    if isinstance(v, int): return str(v)
    if d > 3: return '..'
    return '(' + short(v[0], d+1) + ' ' + short(v[1], d+1) + ')'
def build3(toks):
    pos = 0
    def body(stop):
        nonlocal pos
        items = []
        while pos < len(toks):
            t, pv, rs = toks[pos]; pos += 1
            if t in stop: return items, t
            if t == 'IF':
                th, end = body(('ELSE', 'THEN')); el = []
                if end == 'ELSE': el, _ = body(('THEN',))
                items.append(('if', th, el, pv, rs))
            elif t.startswith('." ') and t.endswith('"'): items.append(('dotq', t[3:-1], pv, rs))
            elif t.isdigit(): items.append(('lit', int(t) & M32, pv, rs))
            elif t in M.PRIMS: items.append(('prim', t, pv, rs))
            else: items.append(('call', t, pv, rs))
        return items, None
    return body(())[0]
class Bad(Exception): pass
LOG = []
FIRST = {}
class SL0(L0):
    def __init__(self, *a, **k):
        super().__init__(*a, **k); self.frames = []; self.last = []
    def run(self, name, st):
        w = self.w[name]
        self.frames.append((name, len(st) - w.ins, {}))
        self.body(w.body, st)
        self.frames.pop()
    def body(self, items, st):
        for it in items:
            self.steps += 1
            if self.steps > self.limit: raise Stop('step limit')
            k = it[0]; rs = it[-1] if len(it) >= 4 else None
            if rs is not None and self.frames:
                name, base, sh = self.frames[-1]
                depth = len(st) - base
                if depth != len(rs):
                    raise Bad(f'depth {depth}, model {len(rs)}', name, it, st[base:], rs)
                for i, sid in enumerate(rs):
                    v = st[base + i]
                    if not isinstance(sid, int): continue
                    if sid in sh and sh[sid] != v:
                        raise Bad(f'slot {sid} at {i}: holds {short(v)}, earlier {short(sh[sid])}', name, it, st[base:], rs)
                    if sid not in sh: FIRST[sid] = len(LOG)
                    sh[sid] = v
            LOG.append((it[1] if k != 'if' else 'IF', ' > '.join((it[-2] or ())[-3:]) if len(it) >= 4 else '', rs, [short(x) for x in st[self.frames[-1][1]:]] if self.frames else []))
            self.last.append((self.frames[-1][0] if self.frames else '?', it[1] if k != 'if' else 'IF', it[-2] if len(it) >= 4 else None))
            if len(self.last) > 60: del self.last[:20]
            if k == 'lit': st.append(it[1])
            elif k == 'call': self.run(it[1], st)
            elif k == 'if':
                f = st.pop()
                if not isinstance(f, int): raise Stop('IF on a pair')
                self.body(it[1] if f else it[2], st)
            elif k == 'dotq': self.out.extend(it[1])
            else: self.prim(it[1], st)
def main():
    comp_src, pkl, prog = sys.argv[1:4]
    names, defs, shapes = pickle.load(open(pkl, 'rb'))
    cw = M.parse(open(comp_src).read() + '\n: MAIN ( -- ) MAIN-0 ;\n')
    for n, (i, o, toks) in defs.items(): cw[n] = M.Word(n, i, o, build3(toks))
    c = SL0(cw, prog)
    try:
        c.run('MAIN', [])
        print('finished, model held; output:', repr(''.join(c.out))[:300], file=sys.stderr)
    except Bad as e:
        msg, name, it, frame, rs = e.args
        print(f'MODEL BROKEN in {name} at token {it[1] if it[0] != "if" else "IF"} from {" > ".join(it[-2] or ())}: {msg}', file=sys.stderr)
        print('  model res:', rs[-12:], file=sys.stderr)
        sid = int(msg.split()[1])
        if os.environ.get('RANGE'):
            a, b = map(int, os.environ['RANGE'].split(':'))
            for k, row in enumerate(LOG[FIRST[sid] + a:FIRST[sid] + b]):
                tok, pv, mr, stk = row
                m = ' '.join(('*' if x == sid else '') + (str(x)[-3:] if isinstance(x, int) else 'L') for x in mr[-8:]) if mr else ''
                print(f'   R {a+k:5d} {tok:>14} {pv[:45]:45} [{m}]', file=sys.stderr)
                print(f'   R {"":5} {"":14} stack {stk[-8:]}', file=sys.stderr)
            return
        if os.environ.get('FOLLOW'):
            prev = None
            for k, row in enumerate(LOG[FIRST[sid]:]):
                tok, pv, mr, stk = row
                if not mr: continue
                if sid in mr:
                    i = mr.index(sid); val = stk[i] if i < len(stk) else '?'
                    st = (i, val, len(mr))
                else:
                    st = ('gone', None, len(mr))
                if st != prev:
                    print(f'   FOLLOW {k:6d} {tok:>12} {pv[:55]:55} idx {st[0]} of {st[2]} = {str(st[1])[:50]}', file=sys.stderr)
                prev = st
            return
        for row in LOG[FIRST[sid]-3:]:
            tok, pv, mr, stk = row
            print(f'   {tok:>14} {pv[:60]:60} ' + ('model ' + str([x if isinstance(x, int) else 'L' for x in mr]) if mr else ''), file=sys.stderr)
            print(f'   {"":14} stack {stk[-9:]}', file=sys.stderr)
        print('  stack    :', [short(x) for x in frame[-12:]], file=sys.stderr)
        for x in c.last[-25:]:
            print('  before:', x[0], x[1], ' > '.join((x[2] or ())[-4:]), file=sys.stderr)
    except Stop as e:
        print('stopped:', e, file=sys.stderr)
sys.setrecursionlimit(2_000_000)
import threading; threading.stack_size(1 << 29)
t = threading.Thread(target=main); t.start(); t.join()
