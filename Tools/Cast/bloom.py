"""The Bloom Mother: the municipal gardener of Les Serres, grown into what she tended.
Six legs of twisted root, a cage of pale ribs round a heart that glows, a corolla of petals like skin, a crown of flowering branches through her straw hat.
The face, the hat, the torn green apron and one leather glove are what is left of her. Modelled 2.9 m high; the game scales her to 6.5 m."""
import numpy as np, mh, own
from kit import *
from build import *
import looks

rs0 = np.random.RandomState
def unit(v): v = np.asarray(v, float); return v / max(np.linalg.norm(v), 1e-9)
def smooth(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def polar(phi, r, y, z=0.): a = np.radians(phi); return np.array([np.sin(a) * r, y, np.cos(a) * r + z])   # 0 = front, + = her left

BARK = dict(kind=LEATHER, tex='own_bark', detail=D_CANVAS, dscale=7.); ROOT = dict(kind=LEATHER, tex='own_root', detail=D_CANVAS, dscale=7.); RIB = dict(kind=LEATHER, tex='own_rib', detail=D_LEATHER, dscale=6.)

def root(c, pts, r0, r1, n=40, m=12, seed=0, knots=.12, w=None, bone=None, name='root', col=(1, 1, 1), wob=0., mat=ROOT, tile=2., tip=True, flatten=1., spread=0.):
    """A living root through rough points: swollen, knotted, never round. w(t) gives the bones along it."""
    r = rs0(seed); C = catmull(pts, n); t = np.linspace(0, 1, n); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]; L = d[-1]
    if wob: ph = r.rand(6) * 6.28; C = C + np.stack([np.sin(d * 9 / max(L, .1) + ph[0]) + .5 * np.sin(d * 19 / max(L, .1) + ph[1]), np.sin(d * 8 / max(L, .1) + ph[2]) * .6, np.sin(d * 10 / max(L, .1) + ph[3]) + .5 * np.sin(d * 21 / max(L, .1) + ph[4])], 1) * wob * np.sin(np.pi * np.clip(t * 1.05, 0, 1))[:, None]
    T = np.gradient(C, axis=0); T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9); U = np.zeros_like(C); u = unit(np.cross(T[0], [.31, .22, .92]))
    for i in range(n): u = unit(u - T[i] * (u @ T[i])); U[i] = u
    S = np.cross(T, U); R = (r0 + (r1 - r0) * t ** .8) * (1 + spread * np.exp(-((1 - t) / .10) ** 2) + spread * .8 * np.exp(-(t / .08) ** 2)); ph = r.rand(12) * 6.28; a = np.arange(m) * 2 * np.pi / m; V, Q = [], []
    k = [(r.uniform(.08, .92), r.uniform(0, 6.28), r.uniform(.6, 1.4)) for _ in range(int(3 + L * 5))]
    for i in range(n):
        g = 1 + knots * (.55 * np.sin(a * 2 + ph[0] + d[i] * 7) + .45 * np.sin(a * 3 + ph[1] - d[i] * 11) + .35 * np.sin(a * 5 + ph[2] + d[i] * 5) + .4 * np.sin(d[i] * 23 + ph[3]))
        for kt, ka, kh in k: g = g + knots * 2.2 * kh * np.exp(-((t[i] - kt) * L / (r0 * 1.5)) ** 2) * np.exp(-((np.arctan2(np.sin(a - ka), np.cos(a - ka))) / .8) ** 2)
        rr = R[i] * g; V.append(C[i] + (U[i][None] * np.cos(a)[:, None] + S[i][None] * np.sin(a)[:, None] * flatten) * rr[:, None]); Q.append(np.stack([np.arange(m + 1) / m * max(1, round(2 * np.pi * R[i] * tile * 1.)) if False else np.arange(m + 1) / m * 2 * np.pi * r0 * tile, np.full(m + 1, d[i] * tile)], 1))
    V = np.concatenate(V); Q = np.concatenate(Q); F, FT = [], []
    for i in range(n - 1):
        for j in range(m): F.append([i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j]); FT.append([i * (m + 1) + j, i * (m + 1) + j + 1, (i + 1) * (m + 1) + j + 1, (i + 1) * (m + 1) + j])
    if tip: e = len(V); V = np.vstack([V, C[-1] + T[-1] * R[-1]]); Q = np.vstack([Q, [.1, L * tile]]); F += [[(n - 1) * m + j, (n - 1) * m + (j + 1) % m, e] for j in range(m)]; FT += [[(n - 1) * (m + 1) + j, (n - 1) * (m + 1) + j + 1, len(Q) - 1] for j in range(m)]
    k_ = {**mat}; p = Part(name, V, F, Q, FT, None, bone=bone, frays=False, **k_); p = outward(p, C)
    if w is not None: W = np.concatenate([np.repeat(w(x)[None], m, 0) for x in t] + ([w(1.)[None]] if tip else [])); p.W = W
    p.col = np.clip(np.array(col)[None] * (.86 + .28 * r.rand(len(V)))[:, None], 0, 2); p.line = C; c.parts.append(p); return p

def chainw(idx, total, stops):
    """Weights along a limb: bone idx[i] rules between stops[i] and stops[i+1], blended over the joints."""
    def f(t):
        w = np.zeros(total); s = np.array(stops)
        for i, b in enumerate(idx): a, e = s[i], s[i + 1]; q = .07; w[b] += (smooth(t, a - q, a + q) if i else 1.) * (1 - smooth(t, e - q, e + q) if i < len(idx) - 1 else 1.)
        return w / w.sum()
    return f

def rounded(V, F, before, steps=7):
    """Rims that were not there in `before` (holes, tears) lose their stairs."""
    e0 = {e for e, k in edges(before).items() if k == 1}; e1 = [e for e, k in edges(F).items() if k == 1 and e not in e0]; V = np.array(V, float); nb = {}
    for a, b in e1: nb.setdefault(a, []).append(b); nb.setdefault(b, []).append(a)
    for _ in range(steps):
        X = V.copy()
        for a, q in nb.items():
            if len(q) >= 2: X[a] = V[a] * .35 + V[q].mean(0) * .65
        V = X
    return V

def petal(c, at, out, up, L, wd, bones, total, seed, droop=.5, cup=.35, col=(1, 1, 1), nu=17, nv=19, torn=0.):
    """One petal: a fleshy tongue, cupped, its rim wavy and bitten. Two bones: base and tip."""
    r = rs0(seed); out = unit(out); up = unit(np.asarray(up) - out * (np.asarray(up) @ out)); s = np.cross(up, out); V, T, W = [], [], []; ph = r.rand(6) * 6.28; p = np.array(at, float); prev = p.copy(); a = 0
    for j in range(nv):
        t = j / (nv - 1); ang = -droop * 1.9 * t ** 1.7 + .25 * droop * np.sin(t * 3); d = out * np.cos(ang) + up * np.sin(ang); u_ = up * np.cos(ang) - out * np.sin(ang)
        if j: p = p + d * L / (nv - 1)
        half = wd * .5 * (np.sin(np.pi * min(1, .10 + .80 * t ** .85)) ** .75) * (1 - .15 * t) * (1.0 if t < .97 else .55)
        for i in range(nu):
            x = i / (nu - 1) * 2 - 1; e = abs(x) ** 2.2; ruf = .030 * wd / .3 * e * np.sin(t * 13 + ph[0] + x * 2) + .018 * e * np.sin(t * 27 + ph[1]); notch = 1 - .10 * e * max(0, np.sin(t * 19 + ph[2] + x)) ; V.append(p + s * x * half * notch + u_ * (cup * half * e * (1 - .5 * t) + ruf * t - .02 * (1 - abs(x)) * np.sin(t * 3.1))); T.append((.5 + x * .49, .01 + t * .98)); w = np.zeros(total); k = smooth(t, .30, .75); w[bones[0]] = 1 - k; w[bones[1]] = k; W.append(w)
    F = [[j * nu + i, j * nu + i + 1, (j + 1) * nu + i + 1, (j + 1) * nu + i] for j in range(nv - 1) for i in range(nu - 1)]; cut = set(); F0 = F
    if torn > r.rand():   # split from the rim inwards along the veins, or a corner bitten off
        for _ in range(r.randint(1, 3)):
            i0 = r.randint(2, nu - 3); d_ = r.randint(3, 8)
            for k in range(d_): cut.add((nv - 2 - k, i0)); cut |= {(nv - 2 - k, i0 + q_) for q_ in range(1 + (k < d_ * .5))}
        if r.rand() < .7: g = r.choice([0, nu - 2]); R_ = r.uniform(2.5, 5); cut |= {(nv - 2 - a_, abs(g - b_)) for a_ in range(6) for b_ in range(6) if np.hypot(a_, b_) < R_}
    F = [f for n_, f in enumerate(F) if (n_ // (nu - 1), n_ % (nu - 1)) not in cut]; V = rounded(V, F, F0) if cut else V; sg_ = r.choice([-1, 1]); T = [((.5 + (a_ - .5) * sg_), b_) for a_, b_ in T]; q = Part('petal', np.array(V), F, np.array(T), None, np.array(W), kind=SKIN, tex='own_petal', detail=D_PORES, dscale=5., col=col, frays=False); c.parts.append(q); return q

def cards(c, name, spots, normals, size, cell, W, seed, tex='own_leaf', col=(1, 1, 1), hang=0., kind=CLOTH):
    """Small flat pieces: a leaf or a blossom each. cell = which quarter of the sheet."""
    r = rs0(seed); V, F, T, WW, CC = [], [], [], [], []
    for i, (p, n) in enumerate(zip(spots, normals)):
        n = unit(n + r.randn(3) * .35); x = unit(np.cross(n, r.randn(3))); y = np.cross(n, x)
        if hang: y = unit(-np.array([0, 1., 0]) + r.randn(3) * (1 - hang)); x = unit(np.cross(y, n)); 
        s = size * r.uniform(.7, 1.35); k = cell[r.randint(len(cell))]; u0, v0 = (k % 2) * .5, (k // 2) * .5; b = len(V); f = .22 * s
        for a, q in ((-1, 0), (0, 0), (1, 0), (-1, 1), (0, 1), (1, 1)): V.append(p + x * a * s * .5 + y * q * s + n * (f * (1 - abs(a)) * .5 - f * .5 * (q - .5) ** 2)); T.append((u0 + .01 + (a + 1) * .24, v0 + .01 + q * .48)); WW.append(W[i]); CC.append(np.array(col) * r.uniform(.7, 1.2))
        F += [[b, b + 1, b + 4, b + 3], [b + 1, b + 2, b + 5, b + 4]]
    p = Part(name, np.array(V), F, np.array(T), None, np.array(WW), kind=kind, tex=tex, detail=D_LINEN, dscale=3., col=np.array(CC), frays=False); c.parts.append(p); return p

class Bloom(Char):
    def __init__(s):
        s.id = 'bloom'; s.parts = []; s.hidden = set(); s.meta = {}; s.extra = []; s.jaw = 8; h = looks.person('bloom_face', 311, 'female_old', None, gaunt=1., gender=0, age=.93, muscle=.35, weight=.38, height=.5, cup=.5, feat={'mouth/mouth-angles-down': 1., 'eyes/l-eye-height1-incr': .35, 'eyes/l-eye-height2-incr': .35, 'eyes/l-eye-height3-incr': .35, 'eyes/l-eye-push1-in': 0., 'eyes/l-eye-bag-incr': .2, 'eyes/r-eye-height2-decr': .8}); s.h = h; P = np.zeros((len(NAMES), 3)); s.tail = {}
        f = lambda n, *x: P.__setitem__(IDX[n], x); f('hips', 0, 1.02, 0); f('spine', 0, 1.14, 0); f('chest', 0, 1.42, -.03); f('upper', 0, 1.86, -.05); f('neck', 0, 2.02, .0)
        s.k = 1.42; s.at = np.array([0, 2.12, .055]); s.T = lambda X: (np.asarray(X) - h.P[IDX['head']]) * s.k + s.at
        for n in ('head', 'jaw', 'eyeL', 'eyeR'): P[IDX[n]] = s.T(h.P[IDX[n]])
        s.tail['head'] = P[IDX['head']] + [0, .2, 0]
        for g, x in (('L', 1), ('R', -1)):
            f('clav' + g, .07 * x, 1.90, -.04); f('arm' + g, .19 * x, 1.90, -.05); f('armT' + g, .19 * x, 1.90, -.05); f('fore' + g, .58 * x, 1.66, .02); H = np.array([.83 * x, 1.16, .16]); f('hand' + g, *H); P[IDX['foreT' + g]] = (P[IDX['fore' + g]] + H) / 2; d = unit(H - P[IDX['fore' + g]])
            for i, m in enumerate(mh.FING):
                a = (i - 2) * .34 if i else -1.05; b = unit(d + np.array([0, 0, 1.]) * -np.sin(a) * 1.0 + np.array([x, 0, 0]) * .12 * (i % 2)); q = H + d * .045 + b * .035; l = (.10, .12, .13, .12, .10)[i]
                for j in (1, 2, 3): P[IDX[f'{m}{j}{g}']] = q; q = q + unit(b + np.array([-x * .25, -.35, .1]) * (j - 1) * .5) * l * (1.1 - .15 * j)
                s.tail[f'{m}3{g}'] = q
            f('thigh' + g, .05 * x, .97, 0); f('shin' + g, .05 * x, .55, 0); f('foot' + g, .05 * x, .12, 0); f('toe' + g, .05 * x, .05, .08); s.tail['toe' + g] = P[IDX['toe' + g]] + [0, 0, .06]
        s.P = P; s.Q = mh.bindrot(P, s.tail)
    def bone(s, name, parent, at): s.extra.append((name, parent, np.array(at, float))); return len(NAMES) + len(s.extra) - 1

# ---- the look in one place: change a number, run build.py bloom ----
LOOK = dict(branch=.68, twig=.62, back=.62, blossoms=2, hat='a58d64', ribbon='5c6650', apron='24392a', sleeve='6d6858', glove='3f2c1c', torn=.55, moss=(.46, .47, .34), petal=(1.0, .96, .92))
LEGS = (32, -32, 88, -88, 146, -146)          # where the six legs leave the body
def bloom_look():
    import wear; from heroes import lin
    c = Bloom(); P = c.P; r = rs0(5); add = lambda p: (c.parts.append(p), p)[1]; HE = np.array([0, 1.47, .03]); up = np.array([0, 1., 0])
    # ---- bones first, so that every part knows how many there are ----
    leg = []
    for k, a in enumerate(LEGS):
        q = [polar(a, .10, 1.00), polar(a, .37, 1.05), polar(a + (4 if a > 0 else -4), .71, .70), polar(a, .90, .20)]; b = [c.bone(f'leg{k}{j}', 'hips' if j == 0 else f'leg{k}{j - 1}', q[j]) for j in range(4)]; leg.append((a, q, b))
    ribs = [0, 26, -26, 52, -52, 78, -78, 102, -102, 125, -125, 146, -146, 170, -170]; hinge = {}
    for i, a in enumerate(ribs[:9]): hinge[a] = (c.bone(f'cage{i}', 'spine', polar(a, .125, 1.09)), c.bone(f'cagetip{i}', f'cage{i}', polar(a, .335, 1.47)))
    heart = c.bone('heart', 'chest', HE)
    big = [(66, .66), (-66, .66), (104, .74), (-104, .70), (140, .70), (-140, .74), (180, .66)]; low = [(48, .40), (-48, .42), (92, .46), (-92, .44), (138, .44), (-138, .42)]; pet = []
    for i, (a, L) in enumerate(big): b0 = polar(a, .13, 1.93, -.04); o = unit(polar(a, 1, .42)); pet.append((a, L, b0, o, c.bone(f'petal{i}', 'upper', b0), c.bone(f'petaltip{i}', f'petal{i}', b0 + o * L * .5), .50))
    for i, (a, L) in enumerate(low): b0 = polar(a, .17, 1.10); o = unit(polar(a, 1, -.10)); j = i + len(big); pet.append((a, L, b0, o, c.bone(f'petal{j}', 'hips', b0), c.bone(f'petaltip{j}', f'petal{j}', b0 + o * L * .5), .34))
    vine = []
    for k in range(6): a = k * 60 + 30; vine.append((a, c.bone(f'vine{k}0', 'hips', polar(a, .13, .92)), c.bone(f'vine{k}1', f'vine{k}0', polar(a, .13, .66))))
    apr = [c.bone('vine60', 'hips', (0, 1.03, .21)), c.bone('vine61', 'vine60', (0, .82, .24)), c.bone('vine62', 'vine61', (0, .62, .25))]
    N = len(NAMES) + len(c.extra); one = lambda i: (lambda w: (w.__setitem__(i, 1.), w)[1])(np.zeros(N)); B = lambda n: one(IDX[n]); mixw = lambda *q: sum(k * B(n) for n, k in q)
    # ---- legs: a trunk root, three that wind round it, and toes that grip the ground ----
    for k, (a, q, b) in enumerate(leg):
        end = polar(a, .99, .03); pts = [polar(a, .02, .98), q[0], (q[0] + q[1]) / 2 + [0, .055, 0], q[1], (q[1] + q[2]) / 2 + [0, .035, 0] + polar(a, .03, 0), q[2], (q[2] + q[3]) / 2 + polar(a, .02, 0), q[3], end]
        L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(catmull(pts, 60), axis=0), axis=1))]; CC = catmull(pts, 60); st = [0] + [L[np.linalg.norm(CC - x, axis=1).argmin()] / L[-1] for x in q[1:]] + [1.]; w = chainw(b, N, st)
        m = root(c, pts, .072, .026, 46, 12, 10 + k, .20, w, name='leg', wob=.026, mat=BARK, spread=.35); line = m.line; T = np.gradient(line, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); U = np.cross(T, up); U /= np.linalg.norm(U, axis=1, keepdims=True); S = np.cross(U, T); n = len(line); t = np.linspace(0, 1, n); rad = (.072 + (.026 - .072) * t ** .8)
        for j in range(8):
            ph = r.rand() * 6.28; tw = r.uniform(1.5, 6) * (1 if j % 2 else -1); i0, i1 = (0, n) if j < 4 else (r.randint(0, 16), r.randint(28, n)); lift = r.uniform(1.0, 1.45); an = ph + tw * t; o = line + (U * np.cos(an)[:, None] + S * np.sin(an)[:, None]) * (rad * lift * (1.02 + .28 * np.sin(t * r.uniform(5, 13) + ph) * (t < .9)))[:, None]; seg = o[i0:i1:4]; t0, t1 = t[i0], t[i1 - 1]
            root(c, seg, r.uniform(.016, .036), .008, 30, 6, 100 + k * 9 + j, .20, (lambda w, t0, t1: lambda x: w(t0 + (t1 - t0) * x))(w, t0, t1), name='wind', wob=.010, mat=ROOT if j % 2 else BARK)
        for j in range(9):   # rootlets that let go and hang
            i = r.randint(4, 40); p0 = line[i] + S[i] * -rad[i] * .8 + U[i] * rad[i] * r.uniform(-1, 1); Lh = min(p0[1] - .02, r.uniform(.05, .26)); root(c, [p0, p0 + [r.uniform(-.02, .02), -Lh * .5, r.uniform(-.02, .02)], p0 + [r.uniform(-.05, .05), -Lh, r.uniform(-.05, .05)]], r.uniform(.004, .008), .0015, 9, 4, 350 + k * 9 + j, .1, lambda x, w=w, tt=t[i]: w(tt), name='hang', wob=.008, mat=ROOT, col=(.7, .64, .55))
        for j in range(7):   # toes
            aa = a + (j - 3) * 31 + r.uniform(-11, 11); f = end + [0, .045, 0]; g = f + polar(aa, r.uniform(.14, .34), -.02); root(c, [f - polar(a, .05, -.07), f, (f + g) / 2 + [0, r.uniform(.0, .03), 0], g + [0, -.045, 0]], .030, .006, 14, 6, 200 + k * 9 + j, .14, lambda x, w=w: w(1.), name='toe', mat=BARK if j % 2 else ROOT, wob=.010)
        if k in (1, 2, 4):  # broken side shoots
            i = r.randint(14, 30); d = unit(S[i] + U[i] * r.uniform(-1, 1)); root(c, [line[i], line[i] + d * .10, line[i] + d * .17 + [0, .05, 0]], .022, .006, 12, 6, 300 + k, .15, lambda x, w=w, tt=t[i]: w(tt), name='shoot', mat=BARK)
    # ---- the crown the legs grow from, and what hangs under it ----
    knot = add(box((0, 1.00, -.005), np.eye(3), (.46, .28, .43), 'knot', 1., 17, 0, .030, 7, bone='hips', **BARK)); knot.T = knot.T * 2.
    for i in range(26): a = r.uniform(0, 360); root(c, [polar(a, .10, 1.08), polar(a + r.uniform(-25, 25), .235, 1.02), polar(a + r.uniform(-40, 40), .20, .90), polar(a + r.uniform(-50, 50), .10, .86)], r.uniform(.016, .034), .010, 16, 7, 400 + i, .18, bone='hips', name='knotroot', mat=ROOT if i % 3 else BARK)
    for i in range(46):
        a = r.uniform(0, 360); k = int(((a - 30) % 360 + 30) // 60) % 6; v0, v1 = vine[k][1:]; L = r.uniform(.22, .62); q0 = polar(a, r.uniform(.03, .19), .93); pts = [q0, q0 + [r.uniform(-.02, .02), -L * .35, r.uniform(-.02, .02)], q0 + [r.uniform(-.05, .05), -L * .7, r.uniform(-.05, .05)], q0 + [r.uniform(-.07, .07), -L, r.uniform(-.07, .07)]]
        root(c, pts, r.uniform(.005, .013), .002, 16, 5, 500 + i, .10, lambda x, L=L, v0=v0, v1=v1: (lambda g: one(v0) * (1 - g) + one(v1) * g)(smooth(x * L, .16, .38)), name='hang', wob=.012, mat=ROOT, col=(.75, .70, .62))
    # ---- the cage ----
    def ribpath(a, i):
        ph = i * 1.7; out = []
        for t in np.linspace(0, 1, 12): s = np.sin(np.pi * (.10 + .84 * t)) ** .72; R_ = .335 * s * (1 + .03 * np.sin(t * 9 + ph)); y = 1.06 + .92 * t; aa = a + 7 * np.sin(t * 5 + ph) * (1 - abs(t - .5)); out.append(polar(aa, R_, y, -.02 * t))
        return out
    for i, a in enumerate(ribs):
        pts = ribpath(a, i); front = a in hinge
        if front: h0, h1 = hinge[a]; w = lambda x, h0=h0, h1=h1: (lambda g: one(h0) * (1 - g) + one(h1) * g)(smooth(x, .34, .58)); pts = pts[:-1] + [pts[-1] * [.55, 1, .55] + [0, -.015, 0]]
        else: w = lambda x: (lambda g: B('spine') * (1 - g) + B('chest') * g)(smooth(x, .1, .5)) if x < .6 else (lambda g: B('chest') * (1 - g) + B('upper') * g)(smooth(x, .6, .95))
        root(c, pts, .034 if front else .040, .013 if front else .026, 40, 9, 600 + i, .13, w, name='rib', mat=RIB, col=(1.05, 1.0, .92), flatten=.72)
        if front:   # a thinner one that forks off, so the bars are not all alike
            j = 3 + i % 4; g = 1 if i % 2 else -1; root(c, [pts[j], pts[j + 1] + polar(a + 90 * g, .035, 0), pts[min(j + 3, 10)] + polar(a + 90 * g, .055, 0), pts[min(j + 5, 11)] + polar(a + 90 * g, .02, 0)], .016, .005, 22, 6, 640 + i, .13, lambda x, w=w, j=j: w(j / 11 + x * .4), name='fork', mat=RIB)
    V, F, T, W = [], [], [], []; nu, nv = 25, 20      # the back is closed: a shell of bark, dark and wet inside
    for j in range(nv):
        t = .02 + .96 * j / (nv - 1); s = np.sin(np.pi * (.10 + .84 * t)) ** .72
        for i in range(nu): a = 96 + 168 * i / (nu - 1); g = .300 * s * (1 + .05 * np.sin(a * .19 + t * 11) + .04 * np.sin(a * .33 - t * 17)); edge = (1 if i in (0, nu - 1) else 0) * .04 * np.sin(t * 23); V.append(polar(a, g + edge, 1.06 + .92 * t, -.02 * t)); T.append((a / 57.3 * .33 * 2, t * .92 * 2)); q = smooth(t, .1, .5); q2 = smooth(t, .6, .95); W.append((B('spine') * (1 - q) + B('chest') * q) * (1 - q2) + B('upper') * q2)
    F = [[j * nu + i, j * nu + i + 1, (j + 1) * nu + i + 1, (j + 1) * nu + i] for j in range(nv - 1) for i in range(nu - 1)]; p = outward(Part('shell', V, F, np.array(T), None, np.array(W), frays=False, **BARK), np.array([[0, y, 0] for y in (1.1, 1.3, 1.5, 1.7, 1.9)])); add(p)
    q = Part('lining', p.V * [.955, 1, .955], [f[::-1] for f in p.F], p.T * .9, None, p.W, kind=FLESH, tex='own_heart', detail=D_PORES, dscale=8., col=(.42, .22, .18), frays=False); add(q)
    # ---- the heart ----
    n, m = 52, 36; V, T = [], []; ph = r.rand(8) * 6.28; lobes = [(unit(r.randn(3) * [1, .7, 1]), r.uniform(.5, .8), r.uniform(.10, .20)) for _ in range(9)]
    def beat(d):   # chambers pressed against each other, narrowing to a point below
        g = 1 + .05 * np.sin(d @ [5, 3, 4] + ph[0]) + .025 * np.sin(d @ [11, 7, 9] + ph[3])
        for l, s_, k in lobes: g += k * np.exp(-((1 - d @ l) / (.18 * s_)) ** 1.4)
        g -= .16 * np.exp(-((d[0] - .22 * d[1] + .05) / .07) ** 2) * smooth(d[1], -.75, .2); return HE + d * np.array([.150, .185, .138]) * g * (1 - .22 * smooth(-d[1], .1, 1.) * (1 - .6 * abs(d[1]))) + [.02 * d[1], 0, 0]
    for j in range(m + 1):
        b = np.pi * j / m
        for i in range(n + 1): a = 2 * np.pi * i / n; V.append(beat(np.array([np.sin(b) * np.sin(a), np.cos(b), np.sin(b) * np.cos(a)]))); T.append((i / n * 1.6, j / m * .9))
    F = [[j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i] for j in range(m) for i in range(n)]; p = outward(Part('heart', V, F, np.array(T), None, None, kind=EYE, tex='own_heart', detail=D_PORES, dscale=8., col=(1.02, .74, .60), frays=False), HE[None]); p.W = np.repeat(one(heart)[None], len(p.V), 0); add(p)
    for i in range(16):   # vessels that run over it and divide
        a = i * 137.5; d = polar(a, 1, 0); d0 = unit(d * .35 + [0, .94, 0]); pts = []
        for t in np.linspace(0, 1, 7): q = unit(polar(a + 38 * np.sin(t * 4 + i), np.sin(.35 + t * 2.0), np.cos(.35 + t * 2.0))); pts.append(beat(q) + q * .003)
        k = 5 + i % 3; root(c, pts[:k], r.uniform(.007, .013), .002, 26, 6, 730 + i, .20, lambda x: one(heart), name='vessel', mat=dict(kind=FLESH, tex='own_heart', detail=D_PORES, dscale=8.), col=(.52, .16, .10), flatten=.8)
    for i in range(13):   # veins that hold it, thick at the heart, lost among the ribs
        d = unit(r.randn(3) * [1, 1.2, .8] + [0, .15 if i % 2 else -.25, -.45]); a0 = HE + d * [.13, .165, .12]; e = HE + d * [.31, .40, .28]; e[1] = np.clip(e[1], 1.12, 1.92); root(c, [a0 - d * .02, a0 + d * .03 + r.randn(3) * .012, (a0 + e) / 2 + r.randn(3) * .03, e], r.uniform(.016, .026), .007, 18, 7, 700 + i, .16, lambda x: (lambda g: one(heart) * (1 - g) + B('chest') * g)(smooth(x, .15, .8)), name='vein', mat=dict(kind=FLESH, tex='own_heart', detail=D_PORES, dscale=8.), col=(.75, .42, .34))
    # ---- shoulders, neck, and the curtain of roots that was her hair ----
    for i in range(22): a = i * 360 / 22 + r.uniform(-6, 6); root(c, [polar(a, .15, 1.80, -.03), polar(a + 14, .145, 1.93, -.04), polar(a + 34, .085, 2.03, -.02), polar(a + 50, .062, 2.13, .0)], r.uniform(.022, .036), .014, 18, 7, 800 + i, .16, lambda x: (lambda g: B('upper') * (1 - g) + B('neck') * g)(smooth(x, .3, .8)), name='neck', mat=BARK if i % 2 else ROOT)
    # ---- her face, her hat ----
    h = c.h; T0 = mh.base()[1]; F_, FT_ = mh.body_faces(('body',)); keep = [i for i, f in enumerate(F_) if mh.weights()[f][:, [IDX['head'], IDX['jaw'], IDX['neck']]].sum(1).mean() > .55 and h.B[f][:, 1].mean() > h.P[IDX['neck']][1] - .01]; u0, v0, du, dv = HEADBOX; Wh = np.zeros((len(h.B), len(NAMES))); Wh[:, :] = mh.weights(); keepb = [IDX[n] for n in ('head', 'jaw', 'neck')]; X = np.zeros_like(Wh); X[:, keepb] = Wh[:, keepb]; X[:, IDX['neck']] += 1 - X.sum(1); X[:, IDX['jaw']] = Wh[:, IDX['jaw']]
    hb = c.T(h.B); face = Part('head', hb, [F_[i] for i in keep], (T0 - [u0, v0]) / [du, dv], [FT_[i] for i in keep], X, kind=SKIN, tex='skin_h_female_old', detail=D_PORES, dscale=26., frays=False); add(face)
    g = mh.find('high-poly'); W = eyeskin(g, h.B); ev = g.fit(h.B); em = [ev[ev[:, 0] > 0].mean(0), ev[ev[:, 0] <= 0].mean(0)]; ev = np.array([(q - em[0 if q[0] > 0 else 1]) * 1.05 + em[0 if q[0] > 0 else 1] + [0, 0, .0022] for q in ev]); ed = np.array([np.linalg.norm((q - em[0 if q[0] > 0 else 1])[:2]) if q[2] > em[0][2] else 9 for q in ev]) / .0062; ec = np.array([.58, .57, .49]) * np.ones((len(ev), 1)); ec = np.where((ed < 1.0)[:, None], [.27, .33, .34], ec); ec = np.where((ed < .45)[:, None], [.50, .55, .53], ec); add(Part('eyes', c.T(ev), g.F, g.T, g.FT, W, kind=EYE, tex='own_milk', detail=D_PORES, dscale=1., col=ec, frays=False))
    e = (P[IDX['eyeL']] + P[IDX['eyeR']]) / 2; hd = hb[np.unique([v for i in keep for v in F_[i]])]; sk = Skin(c, [face]); cen = np.array([0, e[1] + .02, hd[:, 2].mean()])
    for i in range(18):   # bark climbs over the temples, the brow and the jaw
        g = 1 if i % 2 else -1; pts = []; a0 = r.uniform(60, 120) * g; a1 = r.uniform(14, 48) * g; y0 = r.uniform(-.16, .03); y1 = y0 + r.uniform(-.02, .13)
        for t in np.linspace(0, 1, 6): a = a0 + (a1 - a0) * t + 5 * np.sin(t * 7 + i); ax = cen + [0, y0 + (y1 - y0) * t, 0]; s, d = sk.out(ax + polar(a, .4, 0), ax, .022); pts.append(s + d * .004)
        root(c, pts, r.uniform(.010, .018), .003, 20, 6, 900 + i, .18, bone='head', name='creep', mat=BARK if i % 3 else ROOT)
    ey = P[IDX['eyeR']]; 
    for i in range(9):   # over the right eye: a plait of roots, and caps that found the socket
        a_ = r.uniform(-1, 1); y0 = r.uniform(-.030, .030); pts = []
        for t in np.linspace(0, 1, 6): x_ = ey[0] - .055 + .105 * t; ax = np.array([x_ * .5, ey[1] + y0 * (1 - .3 * t) + .012 * np.sin(t * 5 + i * 2) + a_ * .018 * (t - .5), cen[2]]); s_, d_ = sk.out(np.array([x_, ax[1], ey[2] + .3]), ax, .016); pts.append(s_ + d_ * (.003 + .003 * (i % 3)))
        root(c, pts, r.uniform(.006, .011), .003, 18, 6, 940 + i, .20, bone='head', name='creep', mat=ROOT if i % 3 else BARK)
    n = 72; top = hd[hd[:, 1] > e[1] + .03]; hc = np.array([0, e[1] + .068, top[:, 2].mean()]); tilt = mh.turn(np.array([0, 1., 0]), np.array([.05, 1., -.10])); V, T, C_ = [], [], []; prof = [(1.0, .010, 0), (1.03, .0, 0), (1.45, -.012, .3), (1.95, -.030, .7), (2.45, -.052, 1), (2.50, -.056, 1), (2.44, -.044, 1), (1.95, -.020, .7), (1.45, -.002, .3), (1.10, .010, 0), (1.07, .055, 0), (1.02, .100, 0), (.84, .124, 0), (.45, .134, 0), (.0, .137, 0)]
    for j, (k, y, b_) in enumerate(prof):
        for i in range(n): a = i / n * 2 * np.pi; d = np.array([np.sin(a), 0, np.cos(a)]); R_ = min(.118, ((top - hc) @ d).max() + .010); bite = 1 - .20 * b_ * np.exp(-((np.degrees(a) - 292) / 13) ** 2) - .13 * b_ * np.exp(-((np.degrees(a) - 128) / 8) ** 2); V.append(hc + tilt @ (d * R_ * (1 + (k - 1) * bite * (1 + .03 * np.sin(a * 23))) + [0, y + b_ * (.022 * np.sin(a * 2 + 1) + .012 * np.sin(a * 5)), 0])); T.append((a * .12 * 3, (k + abs(y) * 6) * .30)); C_.append(np.array([1.0, .82, .50]) * (1 - .35 * b_ * (abs(np.sin(a * 24)) > .93)) * (.75 if j < 4 else 1))
    F = [[j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i] for j in range(len(prof) - 1) for i in range(n)]; V = np.array(V); HC = np.array(lin(LOOK['hat'])); C_ = np.array([HC * q[0] for q in C_]); rot = np.zeros(len(V))
    for k in range(13): q = V[r.randint(len(V))]; rot = np.maximum(rot, np.exp(-(np.linalg.norm(V - q, axis=1) / r.uniform(.03, .08)) ** 2))
    C_ = C_ * (1 - .72 * rot)[:, None] + np.array([.05, .06, .025]) * (.6 * rot)[:, None]; hat = outward(Part('hat', V, F, np.array(T), None, None, kind=CLOTH, tex='own_weave', detail=D_LINEN, dscale=5., col=C_, bone='head', frays=False), hc[None] + [[0, .06, 0]]); add(hat)
    for i in range(150):   # straws that have come out of the rim
        k = 4 * n + r.randint(n); q = V[k]; o = unit((q - hc) * [1, 0, 1]); e_ = unit(o + np.cross(o, up) * r.uniform(-1.3, 1.3) + [0, r.uniform(-.7, .25), 0]); L = r.uniform(.012, .060); root(c, [q - o * .012, q + e_ * L * .5, q + e_ * L + [0, -L * .25, 0]], r.uniform(.0011, .0022), .0008, 4, 3, 1110 + i, .05, bone='head', name='straw', mat=dict(kind=CLOTH, tex='own_weave', detail=D_LINEN, dscale=5.), col=HC * r.uniform(.45, 1.05), tip=False)
    hn = mh.normals(hat.V, hat.F); mk = np.maximum(np.exp(-(np.linalg.norm(V - V[13 * n + 20], axis=1) / .085) ** 2), np.exp(-(np.linalg.norm(V - V[7 * n + 47], axis=1) / .075) ** 2)); k = [i for i, f in enumerate(hat.F) if mk[f].min() > .30 and i // n > 5]; v = hat.V + hn * .006; add(Part('moss', v, [hat.F[i] for i in k], np.stack([v[:, 0], v[:, 2] + v[:, 1]], 1) * 5, None, None, kind=CLOTH, tex='own_moss', detail=D_FLEECE, dscale=9., col=LOOK['moss'], bone='head', frays=False))
    a = np.arange(90) * 2 * np.pi / 90; m = 6; V, T = [], []; RB = np.array(lin(LOOK['ribbon']))   # the ribbon: creased, slack, faded in bands, one end loose
    for i, x in enumerate(a):
        for j in range(m): y = j / (m - 1); sl = .010 * np.sin(x * 2 + 1); V.append(hc + tilt @ (np.array([np.sin(x), 0, np.cos(x)]) * (.1245 + .0035 * np.sin(y * 9 + np.sin(x * 5) * 2.5) + .002 * np.sin(x * 23 + y * 4)) + [0, .012 + sl + y * (.036 + .006 * np.sin(x * 3)), 0])); T.append((x * .125, y * .04))
    F = [[i * m + j, ((i + 1) % 90) * m + j, ((i + 1) % 90) * m + j + 1, i * m + j + 1] for i in range(90) for j in range(m - 1)]; p = outward(Part('ribbon', V, F, np.array(T), None, None, kind=CLOTH, tex='own_canvas', detail=D_LINEN, dscale=8., bone='head', frays=False), hc[None]); p.col = wear.worn(p.V, p.F, RB, .5) * (.8 + .35 * np.sin(np.repeat(a, m) * 3 + 2))[:, None].clip(.5, 1.2); add(p)
    q = hc + tilt @ (np.array([np.sin(2.5), 0, np.cos(2.5)]) * .128 + [0, .03, 0]); o = unit((q - hc) * [1, 0, 1]); Z = catmull([q, q + o * .05 + [0, -.03, 0], q + o * .13 + [.01, -.05, 0], q + o * .19 + [.03, -.12, 0], q + o * .20 + [.02, -.20, .01]], 22); p = sweep(Z, np.repeat([[.2, 1, .1]], 22, 0) + np.sin(np.arange(22) * .8)[:, None] * [.3, 0, .3], flat(.030, .002), name='ribbon', kind=CLOTH, tex='own_canvas', detail=D_LINEN, dscale=8., col=RB * .8, bone='head'); add(p)
    for i in range(58):   # root hair, from under the brim, behind and beside the face
        a = r.uniform(62, 298); L = r.uniform(.28, .62); q0 = cen + polar(a, .098, .035); o = polar(a, 1, 0); pts = [q0, q0 + o * .035 + [0, -L * .30, 0], q0 + o * r.uniform(.03, .10) + [0, -L * .65, 0], q0 + o * r.uniform(.03, .13) + [r.uniform(-.03, .03), -L, r.uniform(-.03, .03)]]; root(c, pts, r.uniform(.006, .012), .002, 16, 5, 1000 + i, .12, lambda x: (lambda g: B('head') * (1 - g) + B('upper') * g)(smooth(x, .35, .9)), name='hair', wob=.014, mat=ROOT, col=(.62, .56, .48))
    for i in range(40):   # strands from the corolla and the branches, as wet as everything else
        a, L, b0, o, b1, b2, _ = pet[r.randint(len(big))]; x = r.uniform(.35, .95); p0 = b0 + o * L * x * .86 - [0, .10 * x * x + .02, 0] + polar(a + 90, r.uniform(-.13, .13), 0); Lh = r.uniform(.10, .46); root(c, [p0, p0 + [r.uniform(-.02, .02), -Lh * .5, r.uniform(-.02, .02)], p0 + [r.uniform(-.04, .04), -Lh, r.uniform(-.04, .04)]], r.uniform(.003, .007), .0015, 10, 4, 1060 + i, .1, lambda t, b=b1 if x < .5 else b2: one(b), name='hang', wob=.010, mat=ROOT, col=(.60, .60, .42))
    # ---- the branches that broke through the hat ----
    tips, tipn = [], []
    def branch(q0, d, L, r0, depth, seed):
        x = rs0(seed); d = unit(d); pts = [q0]; p = np.array(q0, float)
        for k in range(4): d = unit(d + x.randn(3) * .24 + [0, .03, 0]); p = p + d * L / 4; pts.append(p.copy())
        root(c, pts, r0 * (LOOK['twig'] if depth == 0 else 1), r0 * .30, 8 + 5 * depth, 5 + depth * 2, seed, .16, bone='head', name='branch', mat=RIB if depth < 2 else BARK, tile=2.5); C = np.array(pts)
        if depth == 0: tips.append(p.copy()); tipn.append(d); return
        for k in range(3 + (depth > 1)): i = x.randint(1, 5) if k else 4; side = unit(np.cross(d, x.randn(3))); branch(C[i], unit(d * .60 + side * .80 * [1, .55, 1] + [0, .06, -.10]), L * x.uniform(.50, .68), r0 * (.62 if i < 4 else .5), depth - 1, seed * 7 % 99991 + k + 1)
    K_, BK_ = LOOK['branch'], LOOK['back']
    for g in (-1, 1):
        f0, f1 = hc + np.array([.10 * g, .15 * K_ + .03, -.09 - .05 * BK_]), hc + np.array([.055 * g, .10, -.055]); root(c, [hc + [.03 * g, .02, -.03], f1, f0], .036, .026, 16, 9, 1100 + g, .16, bone='head', name='branch', mat=BARK, tip=False)
        branch(f0, [1.0 * g, .16, -BK_ * .9], .50 * K_, .026, 2, 1200 + g * 7); branch((f0 + f1) / 2, [.42 * g, .42, -BK_ * 1.5], .36 * K_, .018, 1, 1300 + g * 5); branch(f0 * .7 + f1 * .3, [1.0 * g, .10, -.05], .30 * K_, .014, 1, 1400 + g * 5)
    tips, tipn = np.array(tips), np.array(tipn); hw = np.repeat(B('head')[None], 400, 0); s_ = np.concatenate([tips + r.randn(*tips.shape) * .012 for _ in range(LOOK['blossoms'])]); cards(c, 'blossom', s_, np.concatenate([tipn] * LOOK['blossoms']) + [0, .4, .1], .052, (3,), hw, 21, kind=SKIN, col=(1.05, 1.0, .95)); s_ = np.concatenate([tips + r.randn(*tips.shape) * .035 for _ in range(2)]); cards(c, 'leaf', s_, r.randn(len(s_), 3), .055, (0, 1), hw, 22, hang=.55)
    print('tips', len(tips))
    # ---- arms: root on root, a glove on the left, a sleeve on the right ----
    for g, x in (('L', 1), ('R', -1)):
        S_, A, E, H = P[IDX['clav' + g]], P[IDX['arm' + g]], P[IDX['fore' + g]], P[IDX['hand' + g]]; pts = [S_, A, (A + E) / 2 + [0, .025, -.015], E, (E + H) / 2 + [.022 * x, .0, .01], H, H + unit(H - E) * .05]; CC = catmull(pts, 60); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(CC, axis=0), axis=1))]; at = lambda q: L[np.linalg.norm(CC - q, axis=1).argmin()] / L[-1]; w = chainw([IDX[n + g] for n in ('clav', 'arm', 'fore', 'foreT', 'hand')], N, [0, at(A), at(E), at((E + H) / 2), at(H), 1.])
        m = root(c, pts, .058, .040, 40, 12, 1500 + x, .16, w, name='arm', wob=.008, mat=BARK, spread=.25); line = m.line; T = np.gradient(line, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); U = np.cross(T, [0, 0, 1.]); U /= np.linalg.norm(U, axis=1, keepdims=True); S = np.cross(U, T); t = np.linspace(0, 1, len(line))
        for j in range(5): ph = r.rand() * 6.28; an = ph + r.uniform(4, 8) * (1 if j % 2 else -1) * t; o = line + (U * np.cos(an)[:, None] + S * np.sin(an)[:, None]) * (.056 - .016 * t)[:, None]; root(c, o[::4], r.uniform(.016, .026), .010, 34, 7, 1520 + j + 9 * x, .16, w, name='wind', mat=ROOT if j % 2 else BARK)
        for i, f in enumerate(mh.FING):   # claws
            q = [P[IDX[f'{f}{j}{g}']] for j in (1, 2, 3)] + [c.tail[f'{f}3{g}']]; pts = [H + unit(H - E) * .01, *q[:3], q[3] + unit(q[3] - q[2]) * .02]; fw = chainw([IDX['hand' + g]] + [IDX[f'{f}{j}{g}'] for j in (1, 2, 3)], N, [0, .16, .44, .74, 1.]); root(c, pts, .023, .004, 24, 7, 1600 + i + 7 * x, .20, fw, name='claw', mat=ROOT, col=(.85, .80, .72))
            root(c, [pts[0], q[0] + [.008, .010, 0], q[1] - [.006, .004, .006], q[2]], .013, .005, 18, 6, 1620 + i + 7 * x, .20, fw, name='claw', mat=BARK)
    def cloth(line, w, r0, r1, col, tex, detail, kind, seed, name, ragged=.03, m=44, holes=0, mud=.6):
        """Pushed up and wrung: folds that run round the arm and cross each other, holes, dried mud."""
        x = rs0(seed); n = len(line); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(line, axis=0), axis=1))]; T = np.gradient(line, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); U = np.cross(T, [0, 0, 1.]); U /= np.linalg.norm(U, axis=1, keepdims=True); S = np.cross(U, T); ph = x.rand(9) * 6.28; V, Q, W = [], [], []; h_ = [(x.uniform(.12, .8), x.uniform(0, 6.28), x.uniform(.018, .042)) for _ in range(holes)]; out = np.zeros(n * (m + 1), bool)
        for i in range(n):
            t = i / (n - 1)
            for j in range(m + 1):
                a = j / m * 2 * np.pi; u = d[i] / r0; f = .085 * np.abs(np.sin(u * 2.6 + 1.1 * np.sin(a + ph[0]) + ph[1])) ** .6 + .055 * np.sin(u * 4.3 - a * 2 + ph[2]) + .05 * np.sin(u * 1.7 + a * 3 + ph[3]) + .03 * np.sin(u * 9 + a * 2 + ph[4]) * np.sin(a * 2 + ph[5]); rr = (r0 + (r1 - r0) * t) * (.96 + f); tear = ragged * (np.sin(a * 5 + ph[6]) + .7 * np.sin(a * 11 + ph[7]) + .5 * np.sin(a * 23 + ph[8])) * smooth(t, .72, 1.); V.append(line[i] + T[i] * tear + (U[i] * np.cos(a) + S[i] * np.sin(a)) * rr + np.array([0, -1, 0]) * .016 * max(0, np.sin(np.pi * t)) * (1 if S[i][1] * np.sin(a) + U[i][1] * np.cos(a) < 0 else 0)); Q.append((a * r0, d[i])); W.append(w(t))
                for ht, ha, hr in h_: out[len(V) - 1] |= np.hypot((t - ht) * d[-1], np.arctan2(np.sin(a - ha), np.cos(a - ha)) * r0 * .6) < hr * (1 + .3 * np.sin(a * 9 + t * 30))
        V = np.array(V); F = [[i * (m + 1) + j, i * (m + 1) + j + 1, (i + 1) * (m + 1) + j + 1, (i + 1) * (m + 1) + j] for i in range(n - 1) for j in range(m)]; F1 = F; F = [f for f in F if not out[f].any()]; V = rounded(V, F, F1, 9); p = outward(Part(name, V, F, np.array(Q), None, np.array(W), kind=kind, tex=tex, detail=detail, dscale=7., frays=False), line); p.col = wear.worn(p.V, p.F, col, .55); y = V[:, 1]; mk = np.clip(smooth(np.sin(V @ [31, 17, 23] + ph[0]) + .7 * np.sin(V @ [57, -41, 29] + ph[1]) + 1.2 * np.linspace(0, 1, n).repeat(m + 1), .5, 1.7), 0, 1) * mud; p.col = p.col * (1 - mk)[:, None] + np.array([.085, .060, .038]) * mk[:, None]; return add(p)
    A, E, H = P[IDX['armR']], P[IDX['foreR']], P[IDX['handR']]; ln = catmull([A + (E - A) * .02, (A + E) / 2 + [0, .02, -.01], E, E + (H - E) * .18], 46); cloth(ln, chainw([IDX['armR'], IDX['foreR']], N, [0, .78, 1.]), .100, .078, lin(LOOK['sleeve']), 'own_canvas', D_LINEN, CLOTH, 31, 'sleeve', .030, holes=6)
    E, H = P[IDX['foreL']], P[IDX['handL']]; d = unit(H - E); ln = catmull([H - d * .20, H - d * .10, H - d * .01, H + d * .055], 24); cloth(ln, chainw([IDX['foreTL'], IDX['handL']], N, [0, .78, 1.]), .090, .062, lin(LOOK['glove']), 'own_leather', D_LEATHER, LEATHER, 32, 'glove', .012, m=28, mud=.4)
    # ---- petals ----
    for i, (a, L, b0, o, b1, b2, wd) in enumerate(pet): petal(c, b0, o, up, L, wd, (b1, b2), N, 40 + i, droop=.62 if i < len(big) else .75, torn=LOOK['torn'], col=np.array(LOOK['petal']) * (1 if i < len(big) else .82))
    # ---- the apron, its pocket, a trowel; a watering can the roots have taken along ----
    V, T, W = [], [], []; nx, ny = 15, 22; w_ = lambda y: (lambda g1, g2: one(apr[0]) * (1 - g1) + one(apr[1]) * g1 * (1 - g2) + one(apr[2]) * g1 * g2)(smooth(y, .12, .30), smooth(y, .34, .52))
    for j in range(ny):
        t = j / (ny - 1)
        for i in range(nx): x = i / (nx - 1) * 2 - 1; half = np.interp(t, [0, .15, 1], [.15, .19, .235]); L = .66 * (1 - .30 * max(0, np.sin(x * 3.1 + 1)) ** 2 - .05 * np.sin(x * 9 + 2) - .16 * np.exp(-((x + .42) / .06) ** 2) - .22 * np.exp(-((x - .55) / .05) ** 2)); V.append([x * half, 1.075 - t * L, .245 - .10 * x * x * (1 - t * .5) + .020 * np.sin(x * 7 + 1) * (t + .2) + .02 * t]); T.append((x * half * 1.5, t * L * 1.5)); W.append(w_(t * L))
    F = [[j * nx + i, j * nx + i + 1, (j + 1) * nx + i + 1, (j + 1) * nx + i] for j in range(ny - 1) for i in range(nx - 1)]; p = Part('apron', np.array(V), F, np.array(T), None, np.array(W), kind=CLOTH, tex='own_canvas', detail=D_CANVAS, dscale=4., frays=True); n_ = mh.normals(p.V, p.F)
    if n_[:, 2].mean() < 0: p.F = [f[::-1] for f in p.F]; p.FT = p.F
    p.col = wear.worn(p.V, p.F, lin(LOOK['apron']), .45); add(p); sa = Skin(c, [p]); q = patch_(sa, (.02, .885, .4), .17, .12, .012, col=lin('2c4a33')); add(q)
    wt = sa.w(np.array([[.05, .90, .26]]), 4)[0]
    for q in (box((.055, .985, .285), frame((0, .1, 1.), (.15, 1, 0)), (.020, .085, .020), 'handle', .9, 6, kind=CLOTH, tex='own_wood', detail=D_CANVAS, dscale=2., col=lin('7a4a2a')), box((.045, .915, .283), frame((0, .1, 1.), (.15, 1, 0)), (.034, .07, .008), 'trowel', .6, 6, kind=METAL, tex='own_iron', detail=D_LEATHER, col=(.4, .36, .32))): q.W = np.repeat(wt[None], len(q.V), 0); add(q)
    a, q, b = leg[4]; K = q[1] + (q[2] - q[1]) * .35 + polar(a + 90, .10, -.04); Rr = np.stack([unit([.9, -.35, .2]), unit([.3, .9, .1]), np.cross(unit([.9, -.35, .2]), unit([.3, .9, .1]))], 1); IR = dict(kind=METAL, tex='own_iron', detail=D_LEATHER, col=(.62, .66, .64)); yy = Rr[:, 1]; xx = Rr[:, 0]
    from dredger import drum
    for q_ in (drum(K, yy, .062, .115, **IR), ring(K + yy * .075, np.stack([xx, yy, np.cross(xx, yy)], 1), .055, .0055, 18, name='can', **IR), sweep(catmull([K + xx * .055 - yy * .03, K + xx * .12 + yy * .01, K + xx * .19 + yy * .085], 10), np.repeat([yy], 10, 0), disc(.012, 8), name='can', **IR), dome(K + xx * .19 + yy * .085, frame(unit(xx + yy * .6)), .030, .010, 12, 3, name='can', **IR)): q_.W = np.repeat(one(b[1])[None], len(q_.V), 0); add(q_)
    for j in range(3): t = np.linspace(0, 1, 9); root(c, [K + (xx * np.cos(s * 7 + j * 2) + np.cross(xx, yy) * np.sin(s * 7 + j * 2)) * .072 + yy * (.08 * (s - .5) * 1.6) for s in t], .010, .006, 30, 6, 1700 + j, .15, lambda x, i=b[1]: one(i), name='wind', mat=ROOT)
    # ---- moss on what faces the rain, shelf fungus, small caps, ivy ----
    st = [p for p in c.parts if p.name in ('leg', 'knot', 'arm', 'shell', 'neck', 'wind', 'knotroot')]; 
    V, F, T, W, C_ = [], [], [], [], []; o = 0
    for p in [p for p in c.parts if p.name in ('leg', 'knot', 'arm', 'shell')]:
        n_ = mh.normals(p.V, p.F); k = [i for i, f in enumerate(p.F) if n_[f][:, 1].mean() > .22 and p.V[f][:, 1].mean() > .12]
        if not k: continue
        v = p.V + n_ * .010; V.append(v); W.append(np.pad(p.W, ((0, 0), (0, N - p.W.shape[1])))); T.append(np.stack([v[:, 0] + v[:, 1] * .3, v[:, 2] + v[:, 1] * .5], 1) * 2.2); F += [[x + o for x in p.F[i]] for i in k]; o += len(v)
    V = np.concatenate(V); add(Part('moss', V, F, np.concatenate(T), None, np.concatenate(W), kind=CLOTH, tex='own_moss', detail=D_FLEECE, dscale=9., col=LOOK['moss'], frays=False))
    Vs = np.concatenate([p.V for p in st]); Ns = np.concatenate([mh.normals(p.V, p.F) for p in st]); Ws = np.concatenate([np.pad(p.W, ((0, 0), (0, N - p.W.shape[1]))) for p in st]); fl = 1 - np.abs(Ns[:, 1]); pk = fl ** 2 * (Vs[:, 1] > .25) * (np.hypot(Vs[:, 0], Vs[:, 2]) > .12)
    V, F, T, W, C_ = [], [], [], [], []; o = 0
    for i in r.choice(len(Vs), 14, False, pk / pk.sum()):
        for j in range(r.randint(2, 5)):   # shelves, one above the other
            q = Vs[i] + [r.uniform(-.03, .03), j * .038 - .04, r.uniform(-.03, .03)]; d = unit(Ns[i] * [1, 0, 1] + 1e-6); s = np.cross(d, up); R_ = r.uniform(.030, .062); base = len(V); nn, mm = 11, 4
            for top_ in (1, 0):
                for a_ in range(nn): a = np.pi * (a_ / (nn - 1) - .5); 
                for a_ in range(nn):
                    a = np.pi * (a_ / (nn - 1) - .5)
                    for b_ in range(mm): f = b_ / (mm - 1); V.append(q - d * .012 + (d * np.cos(a) + s * np.sin(a)) * R_ * f * (1 + .06 * np.sin(a * 5 + i)) + up * ((.016 * (1 - f * f) if top_ else -.004 * (1 - f)) + .006 * f)); T.append((a_ / (nn - 1), f * .48 + (.0 if top_ else .5))); W.append(Ws[i]); C_.append(np.array([1, 1, 1]) * r.uniform(.85, 1.1))
            for tt in range(2):
                for a_ in range(nn - 1):
                    for b_ in range(mm - 1): z = base + tt * nn * mm + a_ * mm + b_; f = [z, z + 1, z + mm + 1, z + mm]; F.append(f if tt == 0 else f[::-1])
    p = Part('shelf', np.array(V), F, np.array(T), None, np.array(W), kind=SKIN, tex='own_fungus', detail=D_PORES, dscale=6., col=np.array(C_), frays=False); f = p.F[4]; 
    n_ = np.cross(p.V[f[1]] - p.V[f[0]], p.V[f[2]] - p.V[f[0]])
    if n_[1] < 0: p.F = [f[::-1] for f in p.F]; p.FT = p.F
    add(p); pk = np.clip(Ns[:, 1], 0, 1) * (Vs[:, 1] > .5); V, F, T, W = [], [], [], []
    for i in r.choice(len(Vs), 13, False, pk / pk.sum()):
        for j in range(r.randint(3, 8)):
            q = Vs[i] + r.randn(3) * [.028, .006, .028]; d = unit(up + Ns[i] * .5 + r.randn(3) * .25); s = unit(np.cross(d, [.3, .1, .9])); u_ = np.cross(d, s); L = r.uniform(.025, .065); R_ = r.uniform(.009, .021); base = len(V); pr = [(.22, 0, .98), (.18, .8, .98), (.9, .74, .55), (1, .80, .30), (.75, 1.0, .15), (0, 1.12, .02)]
            for k, yh, v in pr:
                for a_ in range(7): a = a_ / 7 * 2 * np.pi; V.append(q + d * L * yh + (s * np.cos(a) + u_ * np.sin(a)) * R_ * k); T.append((a_ / 7, v * .48)); W.append(Ws[i])
            F += [[base + k * 7 + a_, base + k * 7 + (a_ + 1) % 7, base + (k + 1) * 7 + (a_ + 1) % 7, base + (k + 1) * 7 + a_] for k in range(len(pr) - 1) for a_ in range(7)]
    p = Part('caps', np.array(V), F, np.array(T), None, np.array(W), kind=SKIN, tex='own_fungus', detail=D_PORES, dscale=6., col=(1.05, .98, .88), frays=False); f = p.F[0]; n_ = np.cross(p.V[f[1]] - p.V[f[0]], p.V[f[2]] - p.V[f[0]]); cc = p.V[:7].mean(0)
    if n_ @ (p.V[f].mean(0) - cc) < 0: p.F = [f[::-1] for f in p.F]; p.FT = p.F
    add(p); pk = np.clip(Ns[:, 1] + .3, 0, 1) * (Vs[:, 1] > .45); i = r.choice(len(Vs), 230, True, pk / pk.sum()); cards(c, 'ivy', Vs[i] + Ns[i] * .012, Ns[i], .060, (0, 0, 1, 2), Ws[i], 23, hang=.35)
    c.meta['set'] = 'bloom'; c.ground = 0.; c.limbs = {'leg': 8, 'cage': 3, 'cagetip': 3, 'heart': 2, 'petal': 3, 'petaltip': 3, 'vine': 3}; print('heart', HE); return c

class Prop:
    def __init__(s, id): s.id = id; s.parts = []; s.extra = []; s.meta = {'set': 'bloom'}; s.jaw = 0; s.ground = 0.; s.P = np.zeros((len(NAMES), 3)); s.Q = np.array([np.eye(3)] * len(NAMES)); s.P[IDX['shinL']] = [0, -.2, 0]; s.P[IDX['footL']] = [0, -.4, 0]
def root_look():
    """What erupts under the hero: one great claw of roots and its brood, 1.25 high here, 2.8 m in the game."""
    c = Prop('bloomroot'); r = rs0(77); H = 'hips'
    root(c, [(0, -.55, 0), (.03, -.05, .02), (-.05, .45, -.03), (.06, .90, .05), (.0, 1.26, .0)], .125, .006, 44, 13, 1, .20, bone=H, name='spike', mat=BARK, wob=.03)
    for i in range(9): a = i * 40 + r.uniform(-15, 15); h = r.uniform(.45, 1.02); q = r.uniform(.07, .14); o = polar(a, 1, 0); root(c, [o * q * .4 + [0, -.5, 0], o * q + [0, -.02, 0], o * q * 1.7 + [0, h * .45, 0], o * q * 1.1 + polar(a + 70, .05, 0) + [0, h * .8, 0], o * q * r.uniform(.2, 1.6) + [0, h, 0]], r.uniform(.034, .062), .004, 34, 8, 10 + i, .22, bone=H, name='spike', mat=ROOT if i % 3 else BARK, wob=.02)
    for i in range(16): a = r.uniform(0, 360); o = polar(a, 1, 0); L = r.uniform(.18, .42); root(c, [o * .06 + [0, .10, 0], o * (.10 + L * .4) + [0, r.uniform(.08, .16), 0], o * (.10 + L * .8) + [0, .03, 0], o * (.10 + L) + [0, -.06, 0]], r.uniform(.014, .030), .004, 16, 6, 30 + i, .2, bone=H, name='toe', mat=ROOT)
    n = 22; V, T, F = [], [], []   # the soil it lifts
    for j in range(5):
        for i in range(n): a = i / n * 2 * np.pi; q = (.40, .31, .22, .14, .05)[j] * (1 + .16 * np.sin(a * 5 + j) + .10 * r.randn()); V.append((np.sin(a) * q, (-.05, .05, .13, .17, .18)[j] + .02 * r.randn(), np.cos(a) * q)); T.append((np.sin(a) * q * 3, np.cos(a) * q * 3))
    F = [[j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i] for j in range(4) for i in range(n)]; c.parts.append(outward(Part('soil', V, F, np.array(T), None, None, kind=LEATHER, tex='own_bark', detail=D_FLEECE, dscale=5., col=(.16, .13, .10), bone=H, frays=False), np.array([[0, 0, 0.]]))); return c
def pod_look():
    """A seed as big as a fist: pale, ribbed, already splitting, the glow of the heart in the cracks."""
    c = Prop('bloompod'); r = rs0(78); n, m = 24, 18; V, T, C_ = [], [], []
    for j in range(m + 1):
        b = np.pi * j / m
        for i in range(n + 1): a = 2 * np.pi * i / n; g = 1 + .10 * np.cos(a * 6) * np.sin(b) + .03 * np.sin(a * 13 + b * 5); V.append((np.sin(b) * np.sin(a) * .075 * g, np.cos(b) * .105 * (1 + .15 * (b < .6)), np.sin(b) * np.cos(a) * .075 * g)); T.append((i / n * .5, j / m * .3)); C_.append(np.array([1, .9, .72]) * (.55 + .45 * (np.cos(a * 6) > -.6)))
    F = [[j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i] for j in range(m) for i in range(n)]; c.parts.append(outward(Part('pod', V, F, np.array(T), None, None, kind=SKIN, tex='own_rib', detail=D_LEATHER, dscale=6., col=np.array(C_), bone='hips', frays=False), np.zeros((1, 3))))
    V = np.array(V) * .93; c.parts.append(outward(Part('core', V, F, np.array(T) * 2, None, None, kind=EYE, tex='own_heart', detail=D_PORES, dscale=6., col=(1.1, .6, .25), bone='hips', frays=False), np.zeros((1, 3))))
    for i in range(7): a = i * 51; root(c, [polar(a, .02, .10), polar(a, .035, .135), polar(a + 20, .06, .165 + .03 * r.rand())], .007, .002, 9, 5, i, .1, bone='hips', name='tuft', mat=ROOT)
    c.ground = 0.; return c

def patch_(sk, at, w, h, t, col):
    from wear import patch
    return patch(sk, at, (0, 0, 1), w, h, t, name='pocket', kind=CLOTH, tex='own_canvas', detail=D_CANVAS, col=col)
