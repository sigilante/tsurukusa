# Usage: CHECK_FROM=12 python3 diag/check.py SOURCE ENTRY NDYN [STATIC-INPUT]  (found the ROT DUP miscompile)
# Run mix.py with an invariant check: every dynamic leaf of ast is a slot on res.
# Checked after each prim, call and dynamic IF once the memo has CHECK_FROM keys.
import sys, os, threading
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'rung2'))
import mix as M
FROM = int(os.environ.get('CHECK_FROM', '12'))
def bad(st):
    res = set(st.res)
    return [x for v in st.ast for x in M.leaves(v, []) if x not in res]
class C(M.Mix):
    def _chk(self, what, st, before=None):
        if len(self.memo) < FROM or st is None: return
        b = bad(st)
        if b:
            stack = ' '.join(k[0] for k, d in self.unfolding[-40:])
            print(f'VIOLATION after {what}: missing {b[:5]} dyn {self.dyn}\n  stack {stack}\n'
                  f'  res {st.res[-12:]}\n  ast-top {repr(st.ast[-4:])[:600]}\n  before-ok {before}',
                  file=sys.stderr, flush=True)
            os._exit(3)
    def prim(self, p, st):
        ok = not bad(st) if len(self.memo) >= FROM else None
        snap = (list(st.res), repr(st.ast[-2:])[:800], len(st.code), [x for v in st.ast[:-2] for x in M.leaves(v, [])]) if ok else None
        r = super().prim(p, st)
        if ok and bad(st):
            print(f'DETAIL prim {p}: res-before {snap[0][-16:]}\n  operands {snap[1]}\n  code {st.code[snap[2]:]}\n  res-after {st.res[-16:]}\n  leaves-below-operands {snap[3][-20:]}', file=sys.stderr, flush=True)
        self._chk(f'prim {p}', st, ok); return r
    def call(self, name, st):
        r = super().call(name, st); self._chk(f'call {name} (return)', st); return r
    def dyn_if(self, then, els, st, base, outs, then_join=False):
        ok = not bad(st) if len(self.memo) >= FROM else None
        r = super().dyn_if(then, els, st, base, outs, then_join)
        self._chk(f'dyn_if join={then_join} base={base}', r, ok); return r
    def settle(self, st, keep, reqs):
        r = super().settle(st, keep, reqs); return r
M.Mix = C
sys.argv = ['mix.py'] + sys.argv[1:]
sys.setrecursionlimit(1000000); threading.stack_size(1 << 29)
t = threading.Thread(target=M.main); t.start(); t.join()
