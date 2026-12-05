# Run mix.py; at the first call of WORD (default PL-ONE) whose argument ARG (default 1) is not
# a tagged inner value (a static pair ( tag . payload )), print the unfolding stack: each
# open word with its arguments' skeletons in brief. Rung 3, step 4: where an untagged value
# reaches placement.  Usage: python3 diag/firstbad.py SOURCE ENTRY NDYN [STATIC-INPUT]
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'rung2'))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mix as M
from keys import summ
WORD = os.environ.get('WORD', 'PL-ONE'); ARG = int(os.environ.get('ARG', '1'))
class F(M.Mix):
    def call(self, name, st):
        if name == WORD and not getattr(self, 'shown', False):
            w = self.words[name]
            a = M.skel(st.ast[len(st.ast) - w.ins:][ARG])
            if not (a[0] == 'P' and a[1][0] == 'S'):
                self.shown = True
                print(f'firstbad: {name} arg {ARG} = {summ(a)[:200]}, dyn {self.dyn}', file=sys.stderr)
                for k, d in self.unfolding[-40:]:
                    args = ' | '.join(summ(x)[:90] for x in k[1] if len(repr(x)) < 400)
                    print(f'  {k[0]}/{d}: {args}', file=sys.stderr)
        return super().call(name, st)
M.Mix = F
sys.setrecursionlimit(1000000)
import threading
threading.stack_size(1 << 29)
t = threading.Thread(target=M.main); t.start(); t.join()
