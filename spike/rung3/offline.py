"""mix.py with its specialization points fixed in advance.

Same arguments and output as spike/rung2/mix.py. The difference: at the interpreter's
callee entry (`N-RUN`'s call of `EVAL` in tsk.fs, `CALL`'s in the toy), one of the call
points that step 1 found mix.py deciding both ways (trace-tsk.txt, trace-toy.txt), a call
always becomes a residual word, keyed on its static arguments, and is never unfolded. (The
evaluator's tail call, another such point, is not fixed: fixing it makes a residual word of
every item of the source, since one textual point serves them all.) Numbers computed under a dynamic IF are made
dynamic in those words' keys (see gen_c). Everything else is
decided online, as in mix.py, including generalization and the static or dynamic arithmetic
of the interpreted program. This measures what an offline annotation of those points costs,
one variable at a time.

Override the points with OFFLINE_POINTS="WORD:path,..." (empty: none, i.e. mix.py itself).
"""
import os
import sys
import threading

sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'rung2'))
sys.path.insert(0, os.path.dirname(__file__))
import mix as M  # noqa: E402
from trace import label_items  # noqa: E402

# More forced residual words than this (each restarts the run) means static data growing in
# structure. (The most any case in run.sh needs is reported by the sweep; see README.)
FORCED = 64
POINTS = {'N-RUN:7', 'CALL:14'}   # tsk.fs, the toy: the interpreter runs a callee
# With OFFLINE_UNDER_DYN=1, a call is forced only under dynamic control (inside a residual
# IF), as Similix-style offline specializers memoize at dynamic conditionals; elsewhere it is
# unfolded. Without it, every call at the points is forced, static ones included.
UNDER_DYN = bool(os.environ.get('OFFLINE_UNDER_DYN'))
if 'OFFLINE_POINTS' in os.environ:
    POINTS = {p for p in os.environ['OFFLINE_POINTS'].split(',') if p}


def gen_c(sk):
    if sk[0] == 'C':
        return M.VSK
    if sk[0] == 'P':
        return ('P', gen_c(sk[1]), gen_c(sk[2]))
    return sk


class Offline(M.Mix):
    def __init__(self, words, inp=''):
        super().__init__(words, inp)
        self.labels = label_items(words)
        self.item = None
        self.forced = 0

    def note(self, it, st):
        self.item = it

    def call(self, name, st):
        it, self.item = self.item, None
        if it is not None and self.labels.get(id(it)) in POINTS and (self.dyn or not UNDER_DYN):
            w = self.words[name]
            args = st.ast[len(st.ast) - w.ins:]
            key = (name, tuple(M.skel(x) for x in args), st.inp)
            if self.find_memo(key) is None:
                # A number computed under a dynamic IF (tag C) is made dynamic in the key, as
                # an offline analysis would mark it. Without this the forced word pre-empts
                # mix.py's generalization (which acts only on unfolding), and a static
                # counter makes a new word for every value (counter.fs, without end).
                self.memo.add(M.norm_key((name, tuple(map(gen_c, key[1])), key[2])))
                self.forced += 1
                if self.forced > FORCED:        # the forced words' counterpart of mix.py's guard
                    raise SystemExit(f'{name}: more than {FORCED} forced residual words: '
                                     'static data grows in structure, and generalizing '
                                     'structure is not implemented')
                raise M.Restart()
        return super().call(name, st)


if __name__ == '__main__':
    M.Mix = Offline
    sys.setrecursionlimit(1000000)
    threading.stack_size(1 << 29)
    status = []

    def run():
        try:
            M.main()
            status.append(0)
        except SystemExit as e:
            if e.code not in (None, 0):
                print(f'mix: {e.code}', file=sys.stderr)
            status.append(1 if e.code not in (None, 0) else 0)
    t = threading.Thread(target=run)
    t.start()
    t.join()
    sys.exit(status[0] if status else 1)
