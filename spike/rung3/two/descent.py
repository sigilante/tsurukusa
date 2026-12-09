#!/usr/bin/env python3
"""A prototype: loops of unfolded calls on static data that does not shrink. Size-change termination (Lee, Jones and
Ben-Amram, POPL 2001) on bta.py's annotated variants.

    descent.py PROGRAM.fs SPEC      the words of the suspect loops, or nothing

bta.py's endless() refuses the loops that no static IF can end. This looks at the others. A loop that a static IF can
end does end if, each time round, some measure of the static values shrinks; with none that does, it is suspect. The
measures, for each static parameter i of a variant (its static entries in, numbered as in its signature):
  ('v', i)  its value, as a number: it shrinks when a positive constant no larger than it is known to be is taken from
            it, or it is divided by one greater than 1 (/MOD) when it is known to be at least 1. What it is known to be
            at least comes from the static IFs on i = c (in the ELSE arm, i is at least 1 if c is 0) and i < c.
  ('s', i)  its size, the number of nodes of the pair it is: a value built only from disjoint parts of i, with fewer new
            nodes (PAIRs and numbers) than the nodes of i left out, is smaller.
  'sum'     the sizes of all the static parameters together, measured the same way.
  'in'      the static input, which shrinks when SKEY reads. SKEY reading past the end is trusted not to happen.
An arc says that a measure of the callee's is no larger (=) or smaller (<) than one of the caller's. A memo point's call
ends any loop through it. Then the graphs' closure under composition: a variant with an idempotent graph from itself
to itself and no arc m < m is suspect.

A value in the walk is ( origin . size ):
  origin  None (unknown), ('c', n) a known number, ('p', i, rel, lo) equal to (=), no larger than (<=), or smaller
          (<) in value than parameter i, and at least lo (only an equal value learns lo from a test of i); ('f', test, i, c) the flag of i = c or i < c, for i itself, from which an IF learns lo;
          or ('q', a, b) a pair built in the body from the values a and b, which UNPAIR gives back;
  size    None (unknown), or ( pieces . ( k . exact ) ): parts (i, place) of parameters, place a tuple of 0 and 1 (UNPAIR's
          halves, outermost first; () is i itself). Exact: the value is built from those parts and k new nodes (PAIRs and
          numbers), and UNPAIR can find them in it. Not exact: it has at most as many nodes as those parts and k more (k may
          be less than 0). A part of a value with no exact parts is smaller than the value by at least 1.
Each IF on a static flag that is a known number takes one arm. The walk keeps up to MAX alternatives; a callee's
summary is the alternatives it leaves, in terms of its parameters, found by a fixpoint.
"""
import sys
from itertools import product

LT, EQ, LE = '<', '=', '<='
MAX = 8           # alternatives kept
CHANGES = 3       # a summary that has changed more often is folded into one alternative, so that it settles
DEPTH = 12        # places and remembered pairs deeper than this are not known
KMAX = 16         # nor are sizes with more new nodes
CONST = {'+': lambda a, b: [(a + b) % 2**32], '-': lambda a, b: [(a - b) % 2**32], '*': lambda a, b: [(a * b) % 2**32],
         '=': lambda a, b: [int(a == b)], '<': lambda a, b: [int(a < b)],
         '/MOD': lambda a, b: [a % b, a // b] if b else None}
NUM = (None, (frozenset(), 1, True))
UNKNOWN = (None, None)
SHUF = {'DUP': 1, 'DROP': 1, 'SWAP': 2, 'OVER': 2, 'ROT': 3}


def nest(v):
    o = v[0]
    return 1 + max(nest(o[1]), nest(o[2])) if o and o[0] == 'q' else 0


def disjoint(ps):
    ps = list(ps)
    return len(ps) == len(set(ps)) and not any(
        a != b and ps[a][0] == ps[b][0] and ps[b][1][:len(ps[a][1])] == ps[a][1]
        for a in range(len(ps)) for b in range(len(ps)))


def lost(ps, params):
    """At least how many nodes of the parameters are in none of the disjoint parts ps."""
    n = 0
    for i in params:
        mine = [p for j, p in ps if j == i]
        if () in mine:
            continue
        if not mine:
            n += 1
            continue
        anc = {p[:m] for p in mine for m in range(len(p))}
        n += len(anc) + sum(1 for a in anc for c in (0, 1) if a + (c,) not in anc and a + (c,) not in mine)
    return n


def lost_at(ps, i, root):
    """lost() for the parts of parameter i under root, with root as the whole."""
    n = len(root)
    return lost([(0, w[n:]) for j, w in ps if j == i and w[:n] == root], [0])


def size_rel(z, params):
    """How a value of size z compares with the parameters params together: '<', '=' (no larger) or None."""
    if z is None or not disjoint(z[0]) or any(i not in params for i, _ in z[0]):
        return None
    m = lost(z[0], params)
    return LT if z[1] < m else EQ if z[1] == m else None


def prefix(ws):
    ws = list(ws)
    n = 0
    while ws and all(len(w) > n and w[n] == ws[0][n] for w in ws):
        n += 1
    return ws[0][:n] if ws else ()


def compose(g, h):
    out = {}
    for (i, j), r in g:
        for (j2, k), s in h:
            if j == j2 and out.get((i, k)) != LT:
                out[(i, k)] = LT if LT in (r, s) else EQ
    return frozenset(out.items())


class Walk:
    def __init__(self, variants):
        self.v = variants
        self.summ = {}      # variant -> [ ( outputs . whether it reads ) ]; missing: not known to return yet
        self.edges = []     # ( caller . ( callee . graph ) )

    def statics(self, name):
        return [i for i, b in enumerate(self.v[name].sig) if b == 'S']

    # ---- values

    def ojoin(self, a, b):
        if a == b:
            return a
        if a and b and a[0] == b[0] == 'p' and a[1] == b[1]:
            rel = a[2] if a[2] == b[2] else LE        # two values equal to i, but not to each other, are only no larger
            return ('p', a[1], rel, min(a[3], b[3]))
        if a and b and a[0] == b[0] == 'q':
            j = ('q', self.vjoin(a[1], b[1]), self.vjoin(a[2], b[2]))
            return j if nest((j, None)) <= DEPTH else None
        return None

    def zjoin(self, a, b):
        """A size no smaller than a or b: for each parameter, the part under which all their parts lie."""
        if a == b:
            return a
        if a is None or b is None:
            return None
        if a[0] == b[0]:
            return (a[0], max(a[1], b[1]), a[2] and b[2] and a[1] == b[1])
        roots = {i: prefix(w for z in (a, b) for j, w in z[0] if j == i) for i in {j for z in (a, b) for j, _ in z[0]}}
        if not (disjoint(a[0]) and disjoint(b[0])):
            return None
        k = max(z[1] - sum(lost_at(z[0], i, r) for i, r in roots.items()) for z in (a, b))
        return (frozenset(roots.items()), max(k, -KMAX), False)

    def vjoin(self, x, y):
        return (self.ojoin(x[0], y[0]), self.zjoin(x[1], y[1]))

    def alt_join(self, alts):
        st, rd = alts[0]
        for s2, r2 in alts[1:]:
            st, rd = tuple(self.vjoin(x, y) for x, y in zip(st, s2)), rd and r2
        return (tuple(st), rd)

    def cap(self, alts):
        out = []
        for a in alts:
            if a not in out:
                out.append(a)
        return out if len(out) <= MAX else [self.alt_join(out)]

    def unpair(self, v):
        o, z = v
        if o and o[0] == 'q':
            return [o[1], o[2]]
        if z and z[2] and z[1] == 0 and len(z[0]) == 1:
            (i, w), = z[0]
            if len(w) < DEPTH:
                return [(None, (frozenset([(i, w + (h,))]), 0, True)) for h in (0, 1)]
        if z:
            return [(None, (z[0], max(z[1] - 1, -KMAX), False))] * 2
        return [UNKNOWN, UNKNOWN]

    def pair(self, a, b):
        za, zb = a[1], b[1]
        z = None
        if za and zb and za[1] + zb[1] < KMAX:
            z = (za[0] | zb[0], za[1] + zb[1] + 1, za[2] and zb[2])
            if len(za[0]) + len(zb[0]) != len(z[0]):
                z = None                                    # the same part twice: not counted twice
            elif za[2] and zb[2] and za[1] == zb[1] == 0 and len(za[0]) == len(zb[0]) == 1:
                (i, x), = za[0]
                (j, y), = zb[0]
                if i == j and x[-1:] == (0,) and y == x[:-1] + (1,):
                    z = (frozenset([(i, x[:-1])]), 0, True)   # a pair put back together is what it was
        o = ('q', a, b) if nest(a) + nest(b) < DEPTH else None
        return (o, z)

    def at(self, v, w):
        """The part of the value v at place w, as UNPAIR would give it."""
        for h in w:
            v = self.unpair(v)[h]
        return v

    def sub(self, v, args):
        """A value of a callee's summary, in terms of the caller's: the callee's parameter j is args[j]."""
        o, z = v
        og = None
        if o and o[0] == 'p':
            a = args[o[1]][0]
            if o[2] == EQ:
                og = a
            elif o[2] == LE and a and a[0] == 'p':
                og = ('p', a[1], LT if a[2] == LT else LE, 0)
            elif a and a[0] == 'p':
                og = ('p', a[1], LT, 0)
        elif o and o[0] == 'f':
            a = args[o[2]][0]
            if a and a[0] == 'p' and a[2] == EQ:
                og = ('f', o[1], a[1], o[3])
        elif o and o[0] == 'c':
            og = o
        elif o and o[0] == 'q':
            built = self.pair(self.sub(o[1], args), self.sub(o[2], args))
            if built[1] and built[1][2]:
                return built                    # built again, so that a pair put back together is known
            og = built[0]
        sz = None
        if z is not None:
            ps, k, ex = [], z[1], z[2]
            for j, w in z[0]:
                az = self.at(args[j], w)[1]
                if az is None:
                    ps = None
                    break
                ps += list(az[0])
                k += az[1]
                ex = ex and az[2]
            if ps is not None and disjoint(ps) and k <= KMAX:
                sz = (frozenset(ps), max(k, -KMAX), ex)
        return (og, sz)

    # ---- the walk

    def walk(self, name, record):
        V = self.v[name]
        st = [(('p', i, EQ, 0), (frozenset([(i, ())]), 0, True)) if b == 'S' else UNKNOWN for i, b in enumerate(V.sig)]
        return self.items(V.items, [(st, False)], name, record)

    def items(self, items, alts, name, record):
        """The alternatives ( stack . whether the input has been read ) after items; [] if no path returns."""
        for it in items:
            if not alts:
                return alts
            nxt = []
            if it[0] == 'if':
                _, flag, th, el, _, _ = it
                for st, rd in alts:
                    f, st = st[-1][0], list(st[:-1])
                    if flag == 'S' and f and f[0] == 'c':
                        nxt += self.items(th if f[1] else el, [(st, rd)], name, record)
                    elif flag == 'S' and f and f[0] == 'f':
                        _, test, i, c = f
                        lo_t = c if test == '=' else 0
                        lo_e = (1 if c == 0 else 0) if test == '=' else c
                        nxt += self.items(th, [(self.least(st, i, lo_t), rd)], name, record) + \
                            self.items(el, [(self.least(st, i, lo_e), rd)], name, record)
                    else:
                        nxt += self.items(th, [(st[:], rd)], name, record) + self.items(el, [(st[:], rd)], name, record)
            elif it[0] == 'call' and not it[2]:
                n = len(self.v[it[1]].sig)
                for st, rd in alts:
                    if record:
                        self.graph(name, it[1], st[len(st) - n:], rd)
                    for outs, r2 in self.summ.get(it[1], []):
                        nxt.append((list(st[:len(st) - n]) + [self.sub(v, st[len(st) - n:]) for v in outs], rd or r2))
            else:
                nxt = [self.one(it, list(st), rd) for st, rd in alts]
            alts = self.cap(nxt)
        return alts

    def least(self, st, i, lo):
        """The stack, knowing that parameter i is at least lo."""
        return [((('p', i, EQ, max(o[3], lo)), z) if o and o[0] == 'p' and o[1] == i and o[2] == EQ else (o, z))
                for o, z in st]

    def one(self, it, st, reads):
        k = it[0]
        if k == 'lit':
            st.append((('c', it[1]), (frozenset(), 1, True)))
        elif k in ('shuf', 'perm'):
            n = SHUF[it[1]] if k == 'shuf' else it[1]
            ins = st[len(st) - n:]
            del st[len(st) - n:]
            st.extend(ins[i] for i in it[2])
        elif k == 'op':
            _, p, n, res, nout, _ = it
            ins = st[len(st) - n:]
            del st[len(st) - n:]
            o = [x[0] for x in ins]
            c = o[1] if n == 2 and o[1] and o[1][0] == 'c' else None
            if res != 'S':
                st += [UNKNOWN] * nout
            elif p == 'UNPAIR':
                st += self.unpair(ins[0])
            elif p == 'PAIR':
                st.append(self.pair(*ins))
            elif o[0] and o[0][0] == 'c' and c and CONST[p](o[0][1], c[1]) is not None:
                st += [(('c', x), NUM[1]) for x in CONST[p](o[0][1], c[1])]   # known, for the IFs they decide
            elif p == '-' and o[0] and o[0][0] == 'p' and c and 0 < c[1] <= o[0][3]:
                st.append((('p', o[0][1], LT, o[0][3] - c[1]), NUM[1]))     # known not to wrap
            elif p == '/MOD' and o[0] and o[0][0] == 'p' and c and c[1] > 1 and o[0][3] >= 1:
                st += [NUM, (('p', o[0][1], LT, 0), NUM[1])]
            elif p in ('=', '<') and o[0] and o[0][0] == 'p' and o[0][2] == EQ and c:
                st.append((('f', p, o[0][1], c[1]), NUM[1]))       # a test of parameter i, which IF learns from
            else:
                st += [NUM] * nout
        elif k == 'emitn':
            _, _, n, _, nout = it
            del st[len(st) - n:]
            st += [UNKNOWN] * nout
        elif k == 'skey':
            st.append(NUM)
            reads = True
        elif k == 'key':
            st.append(UNKNOWN)
        elif k == 'emit':
            st.pop()
        elif k == 'call':                     # a memo point's
            C = self.v[it[1]]
            del st[len(st) - len(C.sig):]
            st += [UNKNOWN] * C.nout
        else:
            raise SystemExit(f'descent: unknown item {it}')
        return st, reads

    def graph(self, name, callee, args, reads):
        C, mine = self.v[callee], self.statics(name)
        g = {('in', 'in'): LT if reads else EQ}
        zs = []
        for j, (o, z) in enumerate(args):
            if C.sig[j] != 'S':
                continue
            zs.append(z)
            if o and o[0] == 'p':
                g[(('v', o[1]), ('v', j))] = EQ if o[2] == LE else o[2]
            for i in mine:
                r = size_rel(z, [i])
                if r:
                    g[(('s', i), ('s', j))] = r
        if zs and all(zs):
            ps = [p for z in zs for p in z[0]]
            r = size_rel((frozenset(ps), sum(z[1] for z in zs)), mine) if len(ps) == len(set(ps)) else None
            if r:
                g[('sum', 'sum')] = r
        elif not zs and not mine:
            g[('sum', 'sum')] = EQ
        self.edges.append((name, callee, frozenset(g.items())))

    def run(self):
        """Summaries: each the alternatives its last walk gave, at most MAX. One that once has more, or has changed
        CHANGES times, is folded into one from then on, joined with what it was: as joins only lose information, that
        settles. A summary folded late keeps what was joined into it early, before its callees' summaries were as
        precise as they become; so it is done again, from nothing, folding from the start those that were folded, until
        no more are."""
        before = None
        folded = set()
        while folded != before:
            before = set(folded)
            self.summ = {}
            self.fix(folded)
        for n in self.v:
            self.walk(n, True)

    def fix(self, folded):
        changes = {}
        while True:
            changed = False
            for n in self.v:
                alts = self.walk(n, False)
                if not alts:
                    continue
                new = [(tuple(st), rd) for st, rd in alts]
                if n not in folded and (len(set(new)) > MAX or changes.get(n, 0) > CHANGES):
                    folded.add(n)
                new = [self.alt_join(new + self.summ.get(n, []))] if n in folded else self.cap(new)
                if new != self.summ.get(n):
                    self.summ[n] = new
                    changes[n] = changes.get(n, 0) + 1
                    changed = True
            if not changed:
                break

    def suspects(self):
        """Variants with an idempotent graph from themselves to themselves and no arc m < m."""
        g = {}
        for f, t, gr in self.edges:
            g.setdefault((f, t), set()).add(gr)
        changed = True
        while changed:
            changed = False
            for (f, t), gs in list(g.items()):
                for (t2, u), hs in list(g.items()):
                    if t2 != t:
                        continue
                    for a, b in product(list(gs), list(hs)):
                        c = compose(a, b)
                        if c not in g.setdefault((f, u), set()):
                            g[(f, u)].add(c)
                            changed = True
        return sorted({f for (f, t), gs in g.items() if f == t
                       for gr in gs if compose(gr, gr) == gr and not any(i == j and r == LT for (i, j), r in gr)})


def suspects(variants):
    w = Walk(variants)
    w.run()
    return sorted({variants[n].word for n in w.suspects()})


if __name__ == '__main__':
    sys.setrecursionlimit(10000)
    import bta
    vs = bta.analyze(open(sys.argv[1]).read(), bta.points(sys.argv[2]) if len(sys.argv) > 2 else [])
    print(' '.join(suspects(vs)))
