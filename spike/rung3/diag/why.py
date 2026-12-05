# Run mix.py, printing the unfolding stack (word/dyn@input position) at each restart.
# Usage: python3 diag/why.py SOURCE ENTRY NDYN [STATIC-INPUT]  (the arguments of mix.py)
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'rung2'))
import mix as M
class W(M.Mix):
    def call(self, name, st):
        try:
            return super().call(name, st)
        except M.Restart as e:
            if not hasattr(e, 'stack'):
                rl = []
                for k, d in self.unfolding:
                    w = (k[0], d, k[2])
                    if rl and rl[-1][0] == w: rl[-1][1] += 1
                    else: rl.append([w, 1])
                e.stack = ' '.join(f'{w}/{d}@{i}' + (f'*{n}' if n > 1 else '') for (w, d, i), n in rl)
                print(f'why: {name} dyn {self.dyn} <- {e.stack[-1500:]}', file=sys.stderr, flush=True)
            raise
M.Mix = W
sys.argv = ['mix.py'] + sys.argv[1:]
import threading
sys.setrecursionlimit(1000000); threading.stack_size(1 << 29)
t = threading.Thread(target=M.main); t.start(); t.join()
