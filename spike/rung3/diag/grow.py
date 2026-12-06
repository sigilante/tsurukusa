# Run mix.py; when it refuses with "nested unfoldings under dynamic control", print which
# fields of the refused word's state-record argument differ between the last nested
# unfolding and the last three at the same program point (field 13) (rung 3, step 4: what grows).
# Usage: python3 diag/grow.py SOURCE ENTRY NDYN [STATIC-INPUT]  (mix.py's arguments)
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'rung2'))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mix as M
M.GROWTH = int(os.environ.get('GROWTH', M.GROWTH))   # refuse sooner (step 5: memory ran out first)
from keys import fields, summ
def where(a, b, path=''):
    """The first place a and b differ, with what each has there."""
    if a == b: return None
    if a[0] == 'P' and b[0] == 'P':
        return where(a[1], b[1], path + 'a') or where(a[2], b[2], path + 'd')
    return f'c[{path}]r: {summ(a)[:80]} vs {summ(b)[:80]}'

class G(M.Mix):
    def call(self, name, st):
        try:
            return super().call(name, st)
        except SystemExit as e:
            if 'nested unfoldings' in str(e) and not getattr(self, 'shown', False):
                self.shown = True
                w = self.words[name]
                key = (name, tuple(M.skel(x) for x in st.ast[len(st.ast) - w.ins:]), st.inp)
                ks = [u for u, _, _ in self.unf_by[(name, key[2])]]
                first = next(i for i, (k, _) in enumerate(self.unfolding) if k[0] == name)
                print('  enclosing:', ' '.join(f'{k[0]}/{d}' for k, d in self.unfolding[max(0, first - 25):first + 1]), file=sys.stderr)
                print('  first args:', [summ(x)[:200] for x in self.unfolding[first][0][1] if len(repr(x)) < 2000], file=sys.stderr)
                print(f'grow: {name}, {len(ks)} open unfoldings; fields of arg 0 that differ', file=sys.stderr)
                if len(ks[-1][1]) == 0 or ks[-1][1][0][0] != 'P':
                    raise
                last = fields(ks[-1][1][0], 20)   # the innermost open unfolding
                if os.environ.get('SHOWFIRST'):
                    f0 = fields(ks[0][1][0], 20)
                    print('   first: args', [summ(x)[:300] for x in ks[0][1][1:]], file=sys.stderr)
                    for j in (0, 1, 5, 9, 13):
                        print(f'   first field {j}:', repr(f0[j])[:600], file=sys.stderr)
                for u in ks[-4:]:
                    print('   other args:', [summ(x)[:200] for x in u[1][1:]], file=sys.stderr)
                same = [u for u in ks[:-1] if fields(u[1][0], 20)[13] == last[13]]
                print('  innermost: wid (field 11)', summ(last[11]), ' items (field 13)', summ(last[13])[:200], file=sys.stderr)
                if os.environ.get('SHOW13'):
                    for u in ks[-12:]:
                        print('   13:', repr(fields(u[1][0], 20)[13])[:300], file=sys.stderr)
                print(f'  {len(same)} ancestors at the same point (field 13)', file=sys.stderr)
                for old in [fields(u[1][0], 20) for u in same[-3:]]:
                    diff = [j for j in range(20) if old[j] != last[j]]
                    print(f'  differ: {diff}', file=sys.stderr)
                    for j in diff:
                        print(f'    {j}: at {where(old[j], last[j])}', file=sys.stderr)
            raise
M.Mix = G
sys.setrecursionlimit(1000000)
import threading
threading.stack_size(1 << 29)
t = threading.Thread(target=M.main); t.start(); t.join()
