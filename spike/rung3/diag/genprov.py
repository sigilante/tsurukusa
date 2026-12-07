# Run mix.py as run-step4.sh second does, save {residual name: memo key} and the output
# shapes, and tag every emitted residual token with where it came from: the
# outer's unfolding stack (word names, innermost last) at emit time, and with mix.py's model
# of the residual stack before it (shadow.py checks that model). Saves, pickled:
# ({name: key}, {name: (ins, outs, [(tok, prov, res)])}, {name: output shape}).
# Usage (as run-step4.sh second, plus MAPOUT): MAPOUT=prov.pkl MIX_DIV=... MIX_JOIN_SHARE=1
#   PYTHONHASHSEED=0 python3 diag/genprov.py out/omix-full.fs MAIN 0 out/s4/static.txt > comp.fs
# (Residual names depend on the hash seed; the pickle and comp.fs must come from one run.)
import os, sys, pickle
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
sys.path.insert(0, R + '/rung2')
import mix as M
OUT = os.environ['MAPOUT']
class Tok(str):
    pass
CUR = [None]
def emit(self, *toks):
    m = CUR[0]
    prov = tuple(k[0] for k, _ in m.unfolding[-12:]) if m else ()
    inside = getattr(self, '_inplace', 0)
    snap = getattr(self, '_entry', None) if inside == 1 else (tuple(self.res) if inside == 0 else None)
    ex = getattr(self, '_excl', 0)
    if inside == 0 and ex and snap is not None:
        snap = snap[:len(snap) - ex] + tuple(('placed', i) for i in range(ex))
    if inside == 0: self._excl = 0
    if inside == 1: self._inplace = 2      # only the first token of a place gets its entry model
    for j, t in enumerate(toks):
        x = Tok(t); x.prov = prov; x.res = snap if j == 0 else None
        self.code.append(x)
M.State.emit = emit
_place = M.State.place
def place(self, *a, **k):
    if getattr(self, '_inplace', 0): return _place(self, *a, **k)
    self._inplace = 1; self._entry = tuple(self.res)
    try:
        n = _place(self, *a, **k); self._excl = n; return n
    finally: self._inplace = 0
M.State.place = place
_copy = M.State.copy
def copy(self):
    c = _copy(self); c._inplace = 0; c._excl = 0; return c
M.State.copy = copy
class F(M.Mix):
    def __init__(self, *a, **k):
        super().__init__(*a, **k); CUR[0] = self
    def run(self, entry, ndyn):
        r = super().run(entry, ndyn)
        defs = {n: (i, o, [(str(t), getattr(t, 'prov', None), getattr(t, 'res', None)) for t in code]) for n, (i, o, code) in self.defs.items()}
        pickle.dump(({n: k for k, n in self.names.items()}, defs, {self.names[k]: v for k, v in self.shapes.items() if k in self.names}), open(OUT, 'wb'))
        return r
M.Mix = F
sys.setrecursionlimit(1000000)
import threading; threading.stack_size(1 << 29)
t = threading.Thread(target=M.main); t.start(); t.join()
