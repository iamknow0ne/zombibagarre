"""The Dredger: a drowned giant grown into the bucket ladder and the anchor chain of the boat that found him.
Modelled at man's height; the game scales him to about 4 m. Right arm: a steel boom and one great bucket. Left hand: a chain with a grapnel.
Small buckets climb his back and over the right shoulder. A ship's lamp still burns behind his broken ribs: that is where to aim."""
import numpy as np, mh, own
from kit import *
from build import *
import looks
from warden import chain

def smooth(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)
def rigid(p, i, n): p.W = np.zeros((len(p.V), n)); p.W[:, i] = 1; return p

def giant():
    f = {'torso/torso-vshape-incr': .3, 'neck/neck-scale-horiz-incr': 1., 'torso/torso-scale-horiz-incr': .9, 'torso/torso-scale-depth-incr': .8, 'head/head-scale-horiz-decr': .35, 'stomach/stomach-pregnant-incr': .55, 'neck/neck-double-incr': .8}
    c = looks.person('dredger', 97, 'male_mid', None, feat=f, gaunt=.8, gender=1, age=.7, muscle=1., weight=.95, height=.8); looks.lumps(c, 97, dict(tumour=1)); B, P = c.B, c.P; W = mh.weights()
    u, h, nk = P[IDX['upper']], P[IDX['hips']], P[IDX['neck']]; arm = {s: W[:, [i for i, n in enumerate(NAMES) if n[-1] == s and n[:3] in ('arm', 'for', 'han', 'thu', 'ind', 'mid', 'rin', 'pin')]].sum(1) for s in 'LR'}; a = arm['L'] + arm['R']; up = smooth(B[:, 1], h[1] - .05, u[1] - .05) * (1 - smooth(B[:, 1], nk[1] - .01, nk[1] + .07))
    # wide and low: broader from the hips up, deeper through the chest, the head small, sunk and pushed forward
    X = B.copy(); wide = 1 + .26 * up * (1 - a); X[:, 0] = np.where(a > .5, B[:, 0] + np.sign(B[:, 0]) * abs(P[IDX['armL']][0]) * .26, B[:, 0] * wide); m = (a > 0) & (a <= .5); X[m, 0] = B[m, 0] + np.sign(B[m, 0]) * (np.abs(B[m, 0]) * .26 * up[m] * (1 - a[m]) + abs(P[IDX['armL']][0]) * .26 * a[m]); X[:, 2] = h[2] + (B[:, 2] - h[2]) * (1 + .20 * up * (1 - a))
    hd = smooth(B[:, 1], nk[1] - .02, nk[1] + .09) * (1 - a); e = P[IDX['head']]; X = X * (1 - hd)[:, None] + (e + (X - e) * .90 + [0, -.085, .085]) * hd[:, None]
    leg = W[:, [IDX[n + s] for n in ('thigh', 'shin') for s in 'LR']].sum(1); N = mh.normals(X, mh.base()[2]); X += N * (leg * .022 + arm['L'] * .030 + arm['R'] * .022 * (1 - 0))[:, None] * (1 - W[:, [i for i, n in enumerate(NAMES) if n[:4] in ('hand', 'thum', 'inde', 'mid1', 'mid2', 'mid3', 'ring', 'pink')]].sum(1) * .6)[:, None]
    # short heavy legs, set apart
    y0 = B[:13380, 1].min(); H0 = h[1] - y0; y = X[:, 1] - y0; X[:, 1] = y0 + np.where(y < H0, np.where(y < .12, y, .12 + (y - .12) * (.80 * H0 - .12) / (H0 - .12)), y - .20 * H0); X[:, 0] += np.sign(X[:, 0]) * .030 * leg * (1 - a); u = u - [0, .20 * H0, 0]; h = h - [0, .20 * H0, 0]
    # the ribs stand open over a hollow, left of the middle
    q = np.array([.075, u[1] - .115, 0]); front = X[(np.hypot(X[:, 0] - q[0], X[:, 1] - q[1]) < .03) & (np.arange(len(X)) < 13380) & (X[:, 2] > h[2])]; q[2] = front[:, 2].max(); d = np.linalg.norm((X - q) * [1, .85, .8], axis=1); X[:, 2] -= .115 * np.clip(1 - (d / .155) ** 2, 0, 1) ** .8 * (X[:, 2] > h[2]); c.heart = q
    c.B = X; c.P, c.tail = mh.joints(X)
    # the right forearm is steel now, and half as long again; the shoulder joint sits lower than the left
    E, H = c.P[IDX['foreR']].copy(), c.P[IDX['handR']].copy(); L = (H - E) * .85
    for n in NAMES:
        if n[-1] == 'R' and n[:-2] in mh.FING or n == 'handR': c.P[IDX[n]] = c.P[IDX[n]] + L
    c.P[IDX['foreTR']] = (E + c.P[IDX['handR']]) / 2
    for k in c.tail:
        if k[-1] == 'R' and k[:-2] in mh.FING: c.tail[k] = c.tail[k] + L
    c.Q = mh.bindrot(c.P, c.tail); return c

def scoop(at, R, L, nk=22, nw=9, name='bucket', col=(.36, .27, .20), wall=.032, wide=1.02, **k):
    """A dredging bucket, L long. R's columns: along the arm to the lip, out of the mouth, across."""
    prof = catmull([(.0, .33), (-.035, .15), (.00, -.06), (.12, -.25), (.34, -.36), (.60, -.355), (.82, -.22), (.95, .03), (1.0, .32)], nk); t = np.linspace(0, 1, nk); chord = prof[0] + (prof[-1] - prof[0]) * t[:, None]; V, T = [], []; side = np.array([0, .34, .68]); s_ = np.r_[0, np.cumsum(np.linalg.norm(np.diff(prof, axis=0), axis=1))]
    J = nw + 2 * len(side)
    for i in range(nk):
        hw = .5 * wide * (.86 + .14 * abs(2 * t[i] - 1) ** 1.5); row = [(*(chord[i] + (prof[i] - chord[i]) * f), -hw * (1.05 - .05 * f)) for f in side] + [(*prof[i], w * hw) for w in np.linspace(-1, 1, nw)] + [(*(chord[i] + (prof[i] - chord[i]) * f), hw * (1.05 - .05 * f)) for f in side[::-1]]; row = np.array(row) * L; V += list(row); T += list(np.stack([np.r_[0, np.cumsum(np.linalg.norm(np.diff(row, axis=0), axis=1))], np.full(J, s_[i] * L)], 1))
    V = np.array(V); F = [[i * J + j, i * J + j + 1, (i + 1) * J + j + 1, (i + 1) * J + j] for i in range(nk - 1) for j in range(J - 1)]; F = [f for f in F if np.linalg.norm(np.cross(V[f[2]] - V[f[0]], V[f[3]] - V[f[1]])) > 1e-9]
    n = mh.normals(V, F); mid = np.array([.5, .25, 0]) * L
    if (n * (V - mid)).sum() < 0: F = [f[::-1] for f in F]; n = -n
    m = len(V); dirs = {frozenset((x, y)): (x, y) for f in F for x, y in zip(f, f[1:] + f[:1])}; rim = [dirs[frozenset(e)] for e, q in edges(F).items() if q == 1]; Vi = V - n * wall * L; F = F + [[v + m for v in f[::-1]] for f in F] + [[y, x, x + m, y + m] for x, y in rim]
    dent = .012 * L * np.sin(V @ [31 / L * .3, 17 / L * .3, 23 / L * .3])[:, None] * n; V = np.vstack([V + dent, Vi + dent]); c_ = np.tile(np.array(col), (2 * m, 1)); c_[m:] *= .38; return Part(name, V @ R.T + at, F, np.vstack([T, T]), None, None, kind=METAL, tex='own_iron', detail=D_LEATHER, dscale=4., col=c_, frays=False, **k), prof * L

def bar(a, b, w, t, up, **k):
    a, b = np.asarray(a, float), np.asarray(b, float); y = unit(b - a); z = np.asarray(up, float); z = unit(z - y * (z @ y)); return box((a + b) / 2, np.stack([np.cross(y, z), y, z], 1), (w, np.linalg.norm(b - a), t), seg=4, e=.12, **k)
def tube(pts, r, n=30, k=8, **o): C = catmull(pts, n); U = np.repeat([[.13, .2, .97]], n, 0); return sweep(C, U, disc(r, k), **o)
def drum(at, ax, r, w, **k):
    ax = unit(ax); u = unit(np.cross(ax, [.2, .9, .3])); v = np.cross(ax, u); a = np.arange(18) * 2 * np.pi / 18; pr = [(-.5, 0), (-.5, .8), (-.46, 1), (.46, 1), (.5, .8), (.5, 0)]; V = [at + ax * x * w + (u * np.cos(q) + v * np.sin(q)) * r * y for x, y in pr for q in a]; F = [[j * 18 + i, j * 18 + (i + 1) % 18, (j + 1) * 18 + (i + 1) % 18, (j + 1) * 18 + i] for j in range(5) for i in range(18)]; k = {**dict(kind=METAL, tex='own_iron', detail=D_LEATHER, dscale=5., col=(.34, .28, .23), frays=False), **k}; return outward(Part('drum', np.array(V), F, np.array([(q * r, x * w + y * r) for x, y in pr for q in a]), None, None, **k), np.array([at + ax * x * w for x in (-.3, 0, .3)]))

IRON = dict(kind=METAL, tex='own_iron', detail=D_LEATHER, col=(.36, .29, .24))

def dredger_look():
    from heroes import lin, HIDE; import wear
    c = giant(); c.extra = []; P = c.P; B0 = len(NAMES); u, h = P[IDX['upper']], P[IDX['hips']]; W = mh.weights(); add = lambda p: (c.parts.append(p), p)[1]; OIL = lin('8d6a1e')
    # waders, boots, and what the harbour left of the oilskin
    own.man_item('Pants', c, tex='own_man_down3_grey', kind=RUBBER, detail=D_CANVAS, dscale=9., col=lin('2e3a30'), girth=1.55, clear=.012, frays=True); own.man_item('Shoes', c, tex='own_man_down3_grey', kind=RUBBER, detail=D_LEATHER, dscale=6., col=lin('23261f'), girth=1.38, clear=.006, frays=False)
    j = own.man_item('Jacket', c, tex='own_man_up1_grey', kind=RUBBER, detail=D_CANVAS, dscale=8., col=OIL, girth=1.25, clear=.012); rs = np.random.RandomState(4); q = c.heart; keep = []
    for i, f in enumerate(j.F):
        m = j.V[f].mean(0); jag = .035 * np.sin(m[1] * 37 + m[0] * 21) + .025 * np.sin(m[0] * 63 + m[2] * 41); r = np.linalg.norm((m - q) * [1, .8, .6]); open_ = m[2] > h[2] and m[0] < .02 + .55 * max(0, m[1] - h[1]) + jag and m[1] < u[1] + .05
        if r < .20 + jag or open_ or m[0] < P[IDX['armR']][0] * .55 + jag or (m[0] > P[IDX['armL']][0] and np.linalg.norm(m - P[IDX['armL']]) > .26 + jag): continue
        keep.append(i)
    j.FT = [j.FT[i] for i in keep]; j.F = [j.F[i] for i in keep]; j.frays = True
    gone = set(np.flatnonzero(W[:, [i for i, n in enumerate(NAMES) if n[-1] == 'R' and (n[:4] == 'fore' or n == 'handR' or n[:-2] in mh.FING)]].sum(1) > .55)); y = c.B[:, 1]; low = set(np.flatnonzero((W[:, [IDX[n + s] for n in ('thigh', 'shin', 'foot', 'toe') for s in 'LR']].sum(1) > .75)))
    c.nude(hide=gone | low); c.eyes('eye_dead'); c.parts = [p for p in c.parts if p.name != 'teeth']; flesh = Skin(c, [p for p in c.parts if p.name in ('body', 'head')]); sk = Skin(c, [p for p in c.parts if p.name in ('body', 'Pants', 'Jacket')], True)
    # ---- the hollow, the ribs, the lamp ----
    up_ = np.array([0, 1., 0]); back = q + [0, 0, -.098]; add(box(back, frame((0, .1, 1)), (.25, .27, .06), 'hollow', .9, 11, 0, .016, 3, bone='upper', kind=FLESH, detail=D_PORES))
    for g in (-1, 1):
        for i in range(4):
            y0 = .098 - i * .064; a0 = q + [g * .150, y0 + .012, -.075]; reach = [.62, .95, .80, .50][i] if g < 0 else [.85, .60, .92, .70][i]; C = [a0, q + [g * .142, y0 + .004, -.005], q + [g * (.142 - .085 * reach), y0 - .008, .050 + .012 * i % 2], q + [g * (.142 - .150 * reach), y0 - .030 * reach, .072 - .02 * reach]]
            p = add(tube(C, .0125, 18, 7, name='rib', kind=FLESH, detail=D_PORES, col=(.12, .12, .12), taper=np.linspace(1.15, .55, 18) * (1 + .08 * np.sin(np.arange(18) * 1.7)))); p.W = np.zeros((len(p.V), len(NAMES))); p.W[:, IDX['upper']] = .5; p.W[:, IDX['chest']] = .5
    out = unit([-.10, .42, 1.]); R = frame(out); la = back + [0, .0, .045]; add(drum(la + out * .004, out, .066, .050, col=(.62, .45, .20), bone='upper')); add(dome(la + out * .028, R, .054, .092, 18, 7, name='lamp', kind=EYE, tex='own_glass', detail=D_POPLIN, col=(1., .56, .17), bone='upper'))
    for i in range(4): a = i * np.pi / 4 + .3; s_ = R[:, 0] * np.cos(a) + R[:, 1] * np.sin(a); add(tube([la + out * .025 + s_ * .064, la + out * .075 + s_ * .062, la + out * .122, la + out * .075 - s_ * .062, la + out * .025 - s_ * .064], .0042, 26, 6, name='cage', bone='upper', **{**IRON, 'col': (.40, .32, .22)}))
    add(ring(la + out * .062, R, .064, .0042, 20, name='cage', bone='upper', **IRON)); c.lamp = la + out * .07
    # ---- the boom ----
    A, E, H = P[IDX['armR']], P[IDX['foreR']], P[IDX['handR']]; QF, QH = c.Q[IDX['foreR']], c.Q[IDX['handR']]; ax = unit(H - E); f_up = QF @ [0, 1., 0]; f_z = QF @ [0, 0, 1.]; K = dict(bone='foreR', **IRON)
    for g in (-1, 1): add(bar(E - ax * .06 + f_up * g * .085, H + ax * .02 + f_up * g * .070, .030, .072, f_z, name='beam', **K)); add(bar(A + (E - A) * .22 + f_up * g * .098, E + unit(E - A) * .02 + f_up * g * .092, .022, .062, f_z, name='brace', bone='armR', **IRON))
    n = 6
    for i in range(n):
        a, b = E + (H - E) * (i / n + .02), E + (H - E) * ((i + 1) / n - .02); g = 1 if i % 2 else -1; add(bar(a + f_up * g * .080 + f_z * .024, b - f_up * g * .076 + f_z * .024, .020, .012, f_z, name='lace', **K)); add(bar(a - f_up * g * .080 - f_z * .024, b + f_up * g * .076 - f_z * .024, .020, .012, f_z, name='lace', **K))
    for x, r_, w_ in ((E, .072, .235), (H, .055, .200)): add(drum(x, f_up, r_, w_, bone='foreR'))
    for i, s_ in enumerate((0, 2.1, 4.2)):   # sinew that climbed along the steel
        C = [E - ax * .10 + (f_up * np.cos(s_) + f_z * np.sin(s_)) * .05] + [E + (H - E) * t + (f_up * np.cos(s_ + t * 4) + f_z * np.sin(s_ + t * 4)) * (.052 - .012 * t) for t in (.1, .3, .5, .7, .9)]; add(tube(C, .024 - .004 * i, 34, 7, name='sinew', bone='foreR', kind=FLESH, detail=D_PORES, taper=np.linspace(1.5, .5, 34) * (1 + .15 * np.sin(np.arange(34) * .9 + i))))
    add(box(E - ax * .035, frame(f_z, -ax), (.17, .20, .17), 'stump', .9, 11, .01, .016, 8, bone='armR', kind=FLESH, detail=D_PORES))
    C = [E + (H - E) * t + f_z * (.060 + .008 * np.sin(t * 9)) for t in np.linspace(-.05, .98, 24)]; add(chain(c, np.array(C), .040, .0085, bone='foreR'))
    # ---- the great bucket ----
    M = QH @ np.array([[-1., 0, 0], [0, 0, 1.], [0, 1., 0]]).T; L = .74; M = np.stack([M[:, 0], M[:, 1], M[:, 2]], 1); at = H + M @ np.array([.10, -.02, 0]); b, prof = scoop(at, M, L, 26, 11, bone='handR'); add(b); BK = dict(bone='handR', **IRON); G = lambda d, m, w: at + M @ np.array([d, m, w])
    lip = prof[-1]; hw = .5 * 1.02 * L
    add(bar(G(lip[0], lip[1] - .01, -hw * 1.02), G(lip[0], lip[1] - .01, hw * 1.02), .045, .070, M[:, 0], name='lip', **{**BK, 'col': (.46, .42, .38)}))
    for w in np.linspace(-.84, .84, 5) * hw: add(box(G(lip[0] + .045, lip[1] + .045, w), np.stack([M[:, 2], unit(M[:, 0] * .55 + M[:, 1] * .84), unit(np.cross(M[:, 2], unit(M[:, 0] * .55 + M[:, 1] * .84)))], 1), (.070, .165, .040), 'tooth', .5, 7, 0, .003, 5, **{**BK, 'col': (.55, .50, .45)}))
    for w in (-.62, .62):
        C = np.array([G(d, m, w * hw) for d, m in prof * [1.0, 1.0]]); mid = G(.5 * L, .25 * L, w * hw); U = C - mid; U /= np.linalg.norm(U, axis=1, keepdims=True); add(sweep(C + U * .002, U, flat(.060, .020), name='band', **BK))
        add(bar(H - M[:, 0] * .02 + M[:, 2] * w * .16, G(.12 * L, -.20 * L, w * hw * .9), .050, .030, M[:, 1], name='ear', **BK)); add(bar(H - M[:, 0] * .02 + M[:, 2] * w * .16, G(.02 * L, .22 * L, w * hw * .9), .040, .026, M[:, 1], name='ear', **BK))
        for i in range(3, 24, 3): add(dome(C[i] + U[i] * .020, frame(U[i], M[:, 2]), .011, .008, 7, 2, name='rivet', **BK))
    # ---- buckets climbing the spine and over the shoulder ----
    top = P[IDX['armR']]; path = catmull([(.02, h[1] + .02, -.6), (.05, h[1] + .20, -.6), (.03, u[1] - .12, -.6), (-.06, u[1] + .06, -.40), (-.15, u[1] + .24, -.12), (top[0] - .02, top[1] + .30, .04)], 40); ps, ns = [], []
    for p in path: s, d = sk.out(p, np.array([p[0] * .75, min(p[1], u[1] - .02), h[2]]), .06); ps.append(s); ns.append(d)
    ps, ns = np.array(ps), np.array(ns)
    for _ in range(6): ps[1:-1] = ps[1:-1] * .5 + (ps[:-2] + ps[2:]) * .25; ns[1:-1] = ns[1:-1] * .5 + (ns[:-2] + ns[2:]) * .25
    q_ = chain(c, ps + ns * .030, .046, .0095); q_.W = sk.w(q_.V, 6); add(q_)
    for i, k in enumerate(np.linspace(2, 37, 8).astype(int)):
        t_ = unit(ps[min(k + 1, 39)] - ps[k - 1]); n_ = unit(ns[k]); x_ = np.cross(n_, t_); w0 = sk.w(ps[k][None], 24)[0]; host = NAMES[int(np.argmax(w0[:len(NAMES)]))]; idx = B0 + len(c.extra); c.extra.append((f'flap{i}', host, ps[k] + n_ * .02)); s_ = .235 + .045 * np.sin(i / 7 * np.pi); D = unit(n_ * .80 + t_ * .60); M_ = np.stack([D, unit(t_ * .80 - n_ * .60), np.cross(D, unit(t_ * .80 - n_ * .60))], 1); p, _ = scoop(ps[k] + n_ * .020, M_, s_, 11, 5, name='small', wall=.05, wide=1.15, col=np.array((.38, .27, .19)) * (.85 + .3 * rs.rand())); add(rigid(p, idx, len(NAMES) + len(c.extra)))
        for g in (-1, 1): p = add(bar(ps[k] - t_ * .055 + x_ * g * .055 + n_ * .012, ps[k] + t_ * .055 + x_ * g * .055 + n_ * .012, .016, .034, n_, name='link', **IRON)); p.W = np.repeat(w0[None], len(p.V), 0)
    wh = top + np.array([.055, .125, -.035]); a_ = unit([1., .28, .12]); r1 = unit(np.cross(a_, [0, 0, 1.])); r2 = np.cross(a_, r1); Rw = np.stack([r1, r2, a_], 1); KW = dict(bone='clavR', **IRON)   # the tumbler wheel they ran over
    for x in (-.045, .045): add(ring(wh + a_ * x, Rw, .185, .014, 30, name='wheel', **KW))
    add(drum(wh, a_, .050, .17, bone='clavR'))
    for i in range(6): a = i * np.pi / 3; d = r1 * np.cos(a) + r2 * np.sin(a); add(bar(wh + d * .04, wh + d * .182, .030, .060, a_, name='spoke', **KW)); d2 = r1 * np.cos(a + .52) + r2 * np.sin(a + .52); add(bar(wh + d2 * .175, wh + d2 * .235, .045, .075, a_, name='cog', **KW)); add(bar(wh + d * .175, wh + d * .235, .045, .075, a_, name='cog', **KW))
    # ---- the chain in the left hand ----
    fl = Skin(c, [p for p in c.parts if p.name == 'body'], False, ('foreL', 'foreTL')); eL, hL = P[IDX['foreL']], P[IDX['handL']]; ax2 = hL - eL; o1 = unit(np.cross(ax2, [0, 0, 1.])); o2 = np.cross(unit(ax2), o1); C = catmull([eL + ax2 * (.12 + .80 * x) + (o1 * np.cos(x * 21) + o2 * np.sin(x * 21)) * .25 for x in np.linspace(0, 1, 40)], 220); axf = lambda p: eL + ax2 * np.clip((p - eL) @ ax2 / (ax2 @ ax2), 0, 1); C = np.array([(lambda s: s[0] + s[1] * .018)(fl.out(p, axf(p), .05)) for p in C]); p = chain(c, C, .032, .0072); p.W = fl.w(p.V, 6); add(p)
    fist = (P[IDX['mid1L']] + P[IDX['handL']]) / 2 + c.Q[IDX['handL']] @ [0, -.03, .0]; seg, sn = .215, 8; r0 = B0 + len(c.extra)
    for s in range(sn): c.extra.append((f'rope{s}', 'handL' if s == 0 else f'rope{s - 1}', fist + [0, -s * seg, 0]))
    tot = len(NAMES) + len(c.extra); p = chain(c, np.array([fist + [0, .02 - x * (seg * (sn - 1) + .03), 0] for x in np.linspace(0, 1, 60)]), .034, .0078); y_ = np.clip((fist[1] - p.V[:, 1]) / seg, 0, sn - 1.01); p.W = np.zeros((len(p.V), tot)); p.W[np.arange(len(y_)), r0 + y_.astype(int)] = 1; add(p)
    g0 = fist + [0, -seg * (sn - 1) - .02, 0]; last = r0 + sn - 1; GK = {**IRON, 'col': (.34, .25, .19)}   # a grapnel: ring, shank, four flukes
    add(rigid(ring(g0 + [0, .0, 0], np.eye(3), .036, .010, 16, name='hook', **GK), last, tot)); add(rigid(tube([g0 + [0, -.03, 0], g0 + [0, -.15, 0], g0 + [0, -.34, 0]], .021, 12, 9, name='hook', **GK), last, tot))
    for i in range(4):
        a = i * np.pi / 2 + .4; d = np.array([np.cos(a), 0, np.sin(a)]); T_ = [g0 + [0, -.31, 0], g0 + d * .075 + [0, -.365, 0], g0 + d * .165 + [0, -.325, 0], g0 + d * .205 + [0, -.215, 0]]; add(rigid(tube(T_, .020, 18, 8, name='hook', taper=np.linspace(1.1, .62, 18), **GK), last, tot)); f = unit(T_[3] - T_[2]); add(rigid(box(T_[3] - f * .012, np.stack([np.cross(f, unit(np.cross(f, np.cross(up_, d)))), f, unit(np.cross(f, np.cross(up_, d)))], 1), (.075, .105, .020), 'fluke', .5, 6, 0, 0, 0, **GK), last, tot))
    # ---- sou'wester ----
    e = (P[IDX['eyeL']] + P[IDX['eyeR']]) / 2; hd = c.B[:13380]; hd = hd[(hd[:, 1] > e[1] + .02) & (W[:13380, IDX['head']] > .5)]; cen = np.array([0, e[1] + .050, hd[:, 2].mean() - .004]); n = 40; V = []; pr = [(1.0, .045, 0), (1.12, .040, .2), (1.55, .012, 1), (1.60, .004, 1), (1.56, .000, 1), (1.12, .026, .2), (1.02, .032, 0), (1.02, .055, 0), (.98, .082, 0), (.80, .112, 0), (.48, .130, 0), (.0, .134, 0)]
    for k, y0, b_ in pr:
        for i in range(n): a = i / n * 2 * np.pi; d = np.array([np.sin(a), 0, np.cos(a)]); r_ = ((hd - cen) @ d).max() + .012; bk = max(0, -np.cos(a)); V.append(cen + d * r_ * (1 + (k - 1) * (1 + .55 * bk * b_)) + [0, y0 - b_ * (.030 * bk + .012 * np.sin(a * 3 + 1) + .02 * abs(np.sin(a))) + .004 * np.sin(a * 7), 0])
    F = [[j_ * n + i, j_ * n + (i + 1) % n, (j_ + 1) * n + (i + 1) % n, (j_ + 1) * n + i] for j_ in range(len(pr) - 1) for i in range(n)]; V = np.array(V); p = Part('hat', V, F, np.stack([V[:, 0], V[:, 2] + V[:, 1]], 1), None, None, kind=RUBBER, tex='own_canvas', detail=D_CANVAS, dscale=6., bone='head', frays=False); p = outward(p, cen[None] + [[0, .05, 0]]); p.col = wear.worn(p.V, p.F, OIL, .3); add(p)
    # ---- a net over the left shoulder and the back, with its corks ----
    body = [p for p in c.parts if p.name == 'body'][0]; N = mh.normals(body.V, body.F); m = np.array([(lambda v: smooth(v[1], h[1] + .02 + .06 * np.sin(v[0] * 19), h[1] + .05 + .06 * np.sin(v[0] * 19)) * (v[0] > -.10 + .5 * (u[1] - v[1]) * (v[2] > h[2]) + .03 * np.sin(v[1] * 30)) * (np.linalg.norm((v - q) * [1, .9, .5]) > .19) * (v[1] < P[IDX['neck']][1] + .02))(v) for v in body.V]); hold = W[:, [IDX['foreL'], IDX['foreTL'], IDX['handL'], IDX['armR'], IDX['armTR']]].sum(1) < .3; m = m * hold; k = [i for i, f in enumerate(body.F) if all(m[v] > .5 for v in f)]
    jt = cKDTree(j.V[np.unique([v for f in j.F for v in f])]); jd = jt.query(body.V)[0]; V = body.V + N * (.012 + .030 * np.exp(-(jd / .05) ** 2))[:, None]; T = np.stack([np.arctan2(V[:, 0], V[:, 2] - h[2]) * .30, V[:, 1] + .15 * np.abs(V[:, 0])], 1); p = Part('net', V, [body.F[i] for i in k], T, None, body.W, kind=CLOTH, tex='own_net', detail=D_LINEN, dscale=3., col=lin('5c6149'), frays=False); add(p)
    r = rims(p.F); r = r[p.V[r, 1] < u[1]]; all_ = Skin(c, [x for x in c.parts if not x.alpha and x.name not in ('eyes', 'teeth', 'hook', 'lamp', 'cage', 'rib', 'hollow')])
    for v in r[rs.permutation(len(r))[:11]]: add(box(p.V[v] + N[v] * .02, frame(N[v]), (.052, .036, .036), 'cork', .95, 5, sk=all_, kind=CLOTH, tex='own_leather', detail=D_LEATHER, col=lin(rs.choice(['7a4a2a', '8c8273', '6d2f22']))))
    # ---- barnacles in colonies ----
    st = [p for p in c.parts if p.name in ('body', 'bucket', 'beam', 'small', 'Pants', 'Jacket', 'hat', 'head', 'Shoes')]; Vs = np.concatenate([p.V for p in st]); Ns = np.concatenate([mh.normals(p.V, p.F) for p in st]); Ws = np.concatenate([np.pad(p.W, ((0, 0), (0, tot - p.W.shape[1]))) for p in st]); used = np.concatenate([np.isin(np.arange(len(p.V)), np.unique([v for f in p.F for v in f])) for p in st]); weight = np.concatenate([np.full(len(p.V), {'body': 1., 'bucket': 6., 'small': 1.5, 'beam': 3., 'head': .12}.get(p.name, .5) ) for p in st]) * used * (np.linalg.norm(Vs - q, axis=1) > .20); tr = cKDTree(Vs); V, F, C_, WW = [], [], [], []; o = 0; m_ = 6
    for i in rs.choice(len(Vs), 38, False, weight / weight.sum()):
        near = np.array(tr.query_ball_point(Vs[i], .075)); near = near[used[near] & (Ns[near] @ Ns[i] > .3)]
        for k in rs.choice(near, min(len(near), rs.randint(4, 12)), False):
            n_ = unit(Ns[k] + rs.randn(3) * .15); r_ = rs.uniform(.008, .021); x_ = unit(np.cross(n_, [.3, .5, .8])); y_ = np.cross(n_, x_); ph = rs.rand() * 6
            for rad, up__, dk in ((1.05, -.15, .55), (.62, .85, 1.1), (.40, .80, .9), (.30, .25, .10)):
                for a in range(m_): t = ph + a * 2 * np.pi / m_; w_ = 1 + .14 * np.sin(a * 2.4 + ph); V.append(Vs[k] + (x_ * np.cos(t) + y_ * np.sin(t)) * r_ * rad * w_ + n_ * r_ * up__); C_.append(np.array([.80, .76, .66]) * dk * (.8 + .3 * rs.rand())); WW.append(Ws[k])
            for a_1 in range(3):
                for a in range(m_): F.append([o + a_1 * m_ + a, o + a_1 * m_ + (a + 1) % m_, o + (a_1 + 1) * m_ + (a + 1) % m_, o + (a_1 + 1) * m_ + a])
            F.append([o + 3 * m_ + a for a in range(m_)]); o += 4 * m_
    V = np.array(V); p = Part('barnacles', V, F, V[:, :2] * 1., None, np.array(WW), kind=RUBBER, tex='own_leather', detail=D_LEATHER, dscale=12., col=np.array(C_), frays=False)
    f0 = p.F[0]; nn = np.cross(V[f0[1]] - V[f0[0]], V[f0[2]] - V[f0[0]]); c0 = V[:4 * m_].mean(0)
    if nn @ (V[f0].mean(0) - c0) < 0: p.F = [f[::-1] for f in p.F]; p.FT = p.F
    add(p)
    # ---- weed ----
    V, F, T, C_, WW = [], [], [], [], []; o = 0
    def strip(at, n_, w, L_, W_, dk):
        nonlocal o
        s_ = unit(np.cross(n_, [0, 1., 0]) + rs.randn(3) * .25); ph = rs.rand(3) * 6; k = 9
        for i in range(k + 1):
            t = i / k; mid = at + n_ * (.010 + .035 * np.sin(min(1, t * 2.5) * 1.57)) + np.array([0, -1., 0]) * L_ * t + s_ * .025 * np.sin(t * 5 + ph[0]) * t + n_ * .018 * np.sin(t * 8 + ph[1]) * t; ww = w * (.55 + .6 * np.sin(np.pi * min(.97, t * .9 + .1))) * (1 + .25 * np.sin(t * 17 + ph[2]))
            for g in (-1, 1): V.append(mid + s_ * g * ww + n_ * .006 * np.sin(t * 13 + g)); T.append((g * w, t * L_)); C_.append(np.array([.20, .23, .085]) * dk * (.7 + .5 * t)); WW.append(W_)
            if i: F.append([o + i * 2 - 2, o + i * 2 - 1, o + i * 2 + 1, o + i * 2])
        o += 2 * (k + 1)
    pick = weight * np.clip(Ns[:, 1] * .6 + .5, .05, 1) * (Vs[:, 1] > h[1]); 
    for i in rs.choice(len(Vs), 90, False, pick / pick.sum()): strip(Vs[i], unit(Ns[i] * [1, .3, 1] + 1e-4), rs.uniform(.008, .020), rs.uniform(.10, .38), Ws[i], rs.uniform(.6, 1.25))
    jw = P[IDX['jaw']]; hs = Skin(c, [p for p in c.parts if p.name == 'head']); 
    for i in range(20): a = rs.uniform(-1.25, 1.25); d = np.array([np.sin(a), -.25, np.cos(a)]); s, _ = hs.out(np.array([0, e[1] - .105, cen[2] + .01]) + d * .3, np.array([0, e[1] - .105, cen[2] + .01]), .02); w0 = np.zeros(tot); w0[IDX['jaw']] = .6; w0[IDX['head']] = .4; strip(s, unit([np.sin(a), 0, np.cos(a)]), rs.uniform(.007, .015), rs.uniform(.12, .30), w0, rs.uniform(.7, 1.3))
    for i in range(16): s_ = rs.uniform(-.9, .9); strip(G(lip[0] * rs.uniform(.0, .1), .30 * L, s_ * hw) if i % 2 else G(L * rs.uniform(.1, .8), .30 * L, np.sign(s_) * hw), unit(M[:, 1] + rs.randn(3) * .3), rs.uniform(.012, .026), rs.uniform(.12, .34), np.eye(tot)[IDX['handR']], rs.uniform(.6, 1.2))
    add(Part('weed', np.array(V), F, np.array(T), None, np.array(WW), kind=LEATHER, tex='own_leather', detail=D_POPLIN, dscale=5., col=np.array(C_), frays=False))
    c.extra.append(('lamp', 'upper', c.lamp)); c.meta['set'] = 'dredger'; g_ = min(p.V[:, 1].min() for p in c.parts if p.name in ('Shoes', 'Pants'))
    c.ground = float(g_); print('lamp', (c.lamp - [0, g_, 0]).round(3), 'hand', (H - [0, g_, 0]).round(3), 'elbow', (E - [0, g_, 0]).round(3), 'shoulder', (A - [0, g_, 0]).round(3)); return c
