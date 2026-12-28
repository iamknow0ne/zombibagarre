"""The Bell Warden: the ringer of Saint-Roch, grown round his own bell. Mutant body, cracked bronze, chains and rags.
Modelled at man's height; the game scales him to 4.2 m."""
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mh, own
from kit import *
from build import *
HERE = os.path.dirname(os.path.abspath(__file__)); D = np.load(HERE + '/../dl/mutant.npz')

def _mb(n):
    n = n.replace('Character1_', ''); s = 'L' if n.startswith('Left') else 'R' if n.startswith('Right') else ''; b = n[4 if s == 'L' else 5 if s else 0:]
    m = {'Hips': 'hips', 'Spine': 'spine', 'Spine1': 'chest', 'Spine2': 'upper', 'Neck': 'neck', 'Head': 'head', 'UpLeg': 'thigh', 'Leg': 'shin', 'Foot': 'foot', 'ToeBase': 'toe', 'Shoulder': 'clav', 'Arm': 'arm', 'ForeArm': 'fore', 'Hand': 'hand'}
    if b in m: return m[b] + s
    for f, g in (('Thumb', 'thumb'), ('Index', 'index'), ('Middle', 'mid'), ('Ring', 'ring'), ('Pinky', 'pinky')):
        if b.startswith('Hand' + f): return f'{g}{min(3, int(b[-1]))}{s}'
    l = n.lower()
    if 'spike' in l: return 'upper'
    if 'jaw' in l or 'mouth' in l or 'lip' in l or 'chin' in l: return 'jaw'
    if 'eye' in l and 'brow' not in l and 'lid' not in l: return 'head'
    return 'head'

class Warden(Char):
    def __init__(s):
        s.id = 'warden'; s.parts = []; s.hidden = set(); s.meta = {}; s.extra = []; s.jaw = 16; P = np.zeros((len(NAMES), 3)); H = {str(n): own.Z2Y @ h for n, h in zip(D['bone_names'], D['bone_head'])}; s.H = H; tail = {}
        for n, h in H.items():
            b = _mb(n)
            if n.startswith('Character1') and not n[-1] == '4' and b in IDX: P[IDX[b]] = h
        hd = P[IDX['head']]; jaws = [n for n in H if 'jaw' in n.lower()]; P[IDX['jaw']] = H[jaws[0]] if jaws else hd + [0, .01, .04]
        for g, x in (('L', 1), ('R', -1)):
            P[IDX['armT' + g]] = P[IDX['arm' + g]]; P[IDX['foreT' + g]] = (P[IDX['fore' + g]] + P[IDX['hand' + g]]) / 2; P[IDX['eye' + g]] = hd + [.03 * x, .07, .09]; tail['toe' + g] = P[IDX['toe' + g]] + [0, 0, .08]
            for f, F in zip(mh.FING, ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky')): tail[f'{f}3{g}'] = H[f'Character1_{"Left" if g == "L" else "Right"}Hand{F}4']
        s.P = P; s.tail = tail; s.Q = mh.bindrot(P, tail)
    def body(s):
        for n in [str(x) for x in D['names']]:
            if n.startswith('spike'): continue
            V = D[n + '_v'] @ own.Z2Y.T; g = [str(x) for x in D[n + '_g']]; w = D[n + '_w']; sp = w[:, [i for i, x in enumerate(g) if 'spike' in x.lower()]].sum(1) if any('spike' in x.lower() for x in g) else np.zeros(len(V)); W = np.zeros((len(V), len(NAMES)))
            for j, x in enumerate(g): W[:, IDX[_mb(x)]] += w[:, j]
            W /= np.maximum(W.sum(1, keepdims=True), 1e-9); F, T, FT = [], [], []
            for f, t in zip(D[n + '_f'], D[n + '_t']):
                f = [int(i) for i in f if i >= 0]
                if sp[f].max() > .35: continue
                F.append(f); FT.append(list(range(len(T), len(T) + len(f)))); T += list(t[:len(f)])
            if not F: continue
            T, inv = np.unique(np.round(np.array(T), 5), axis=0, return_inverse=True); inv = inv.ravel(); FT = [[int(inv[i]) for i in f] for f in FT]
            if n.startswith('body'):   # heavier than the starved creature it was: swell trunk, arms and thighs
                N = mh.normals(V, F); m = W[:, [IDX[k] for k in ('chest', 'upper', 'clavL', 'clavR')]].sum(1) * .040 + W[:, [IDX[k] for k in ('armL', 'armR', 'foreL', 'foreR')]].sum(1) * .026 + W[:, [IDX[k] for k in ('thighL', 'thighR', 'shinL', 'shinR')]].sum(1) * .024 + W[:, [IDX['hips'], IDX['spine']]].sum(1) * .034 + W[:, IDX['neck']] * .022; nb = [set() for _ in V]
                for f in F:
                    for i in f: nb[i].update(f)
                nb = [np.array(sorted(x)) if x else np.array([0]) for x in nb]; X = V + N * m[:, None]
                for _ in range(2): X = np.array([X[j].mean(0) for j in nb]) * .5 + X * .5
                V = X; s.B = V
            s.parts.append(Part('body' if n.startswith('body') else n, V, F, T, FT, W, kind=EYE if n.startswith('eye') else FLESH if n.startswith(('teeth', 'nail')) else SKIN, tex='own_mutant', detail=D_PORES, dscale=34., frays=False))

def bell(c, at, R, r=.40, h=.62, seed=7):
    """Cast bronze, open below, split from lip to crown; the lost piece shows the meat that grew inside."""
    n, rs = 72, np.random.RandomState(seed); prof = [(1.0, .0), (1.045, .015), (1.05, .035), (1.0, .055), (.935, .10), (.86, .17), (.79, .26), (.735, .36), (.695, .46), (.67, .56), (.655, .66), (.64, .75), (.60, .83), (.52, .90), (.38, .955), (.18, .985), (.0, .99)]; Vo, F = [], []; m = len(prof); a0 = 1.15
    def crack(y): return a0 + .10 * np.sin(y * 9) + .06 * np.sin(y * 23 + 1)
    for i, (x, y) in enumerate(prof):
        for j in range(n): a = j / n * 2 * np.pi; band = .010 * sum(np.exp(-((y - k) / .010) ** 2) for k in (.12, .145, .60, .63, .80)); Vo.append((np.cos(a) * r * (x + band), y * h, np.sin(a) * r * (x + band)))
    Vo = np.array(Vo); Vi = Vo.copy(); Vi[:, [0, 2]] *= .90; Vi[:, 1] = np.minimum(Vi[:, 1], h * .93)
    for i in range(m - 1):
        for j in range(n):
            a = (j + .5) / n * 2 * np.pi; y = (prof[i][1] + prof[i + 1][1]) / 2; w = .055 + .22 * max(0, 1 - y / .42) ** 1.5 if y < .78 else 0; d = abs((a - crack(y) + np.pi) % (2 * np.pi) - np.pi)
            if d < w: continue
            j2 = (j + 1) % n; q = [i * n + j, (i + 1) * n + j, (i + 1) * n + j2, i * n + j2]; F.append(q); F.append([x + len(Vo) for x in q[::-1]])
    # close every open edge between the outer and inner skins
    out = [f for f in F if f[0] < len(Vo)]; dirs = {frozenset((x, y)): (x, y) for f in out for x, y in zip(f, f[1:] + f[:1])}
    for e, k in edges(out).items():
        if k == 1: x, y = dirs[frozenset(e)]; F.append([y, x, x + len(Vo), y + len(Vo)])
    V = np.vstack([Vo, Vi]); T = np.stack([np.tile(np.arange(n) / n * 2.4, 2 * m), np.concatenate([np.repeat([p[1] * h for p in prof], n)] * 2)], 1); p = Part('bell', V @ R.T + at, F, T, None, None, kind=METAL, tex='own_bronze', detail=D_LEATHER, dscale=3., bone='upper', frays=False); return p

def chain(c, path, link=.030, wire=.0062, name='chain', W=None, bone='upper', col=(.30, .24, .19)):
    """Real links, each turned a quarter from the last."""
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]; step = link * 1.45; n = int(d[-1] / step); V, F, T, B_ = [], [], [], []; o = 0; m, k = 12, 5
    for i in range(n):
        s = (i + .5) * step; p = np.array([np.interp(s, d, path[:, j]) for j in range(3)]); q = np.array([np.interp(min(s + .01, d[-1]), d, path[:, j]) for j in range(3)]) - np.array([np.interp(max(s - .01, 0), d, path[:, j]) for j in range(3)]); t = q / max(np.linalg.norm(q), 1e-9); u = np.cross(t, [.31, .22, .92]); u /= np.linalg.norm(u); w = np.cross(t, u)
        if i % 2: u, w = w, -u
        a = np.arange(m) * 2 * np.pi / m; C = np.stack([np.cos(a) * link * .52, np.sign(np.sin(a)) * np.abs(np.sin(a)) ** .8 * link], 1)
        for x, y in C:
            cen = p + u * x + t * y; r_ = u * x / (link * .52) + t * y / link; r_ /= max(np.linalg.norm(r_), 1e-9)
            for b in range(k): f = b / k * 2 * np.pi; V.append(cen + (r_ * np.cos(f) + w * np.sin(f)) * wire); T.append((f * .01, y)); B_.append(s)
        for x in range(m):
            for b in range(k): F.append([o + x * k + b, o + x * k + (b + 1) % k, o + ((x + 1) % m) * k + (b + 1) % k, o + ((x + 1) % m) * k + b])
        o += m * k
    p = Part(name, V, F, T, None, W, kind=METAL, tex='own_iron', detail=D_LEATHER, dscale=6., bone=bone, col=col, frays=False); t_ = mh.tris(p.F); nn = np.cross(p.V[t_[:, 1]] - p.V[t_[:, 0]], p.V[t_[:, 2]] - p.V[t_[:, 0]]); p.s = np.array(B_); return p

def rag(sk, c, a, b, L, col, seed, bones):
    """A torn strip of cassock hanging from the belt between angles a and b (degrees)."""
    rs = np.random.RandomState(seed); h = c.P[IDX['hips']]; nx, ny = 11, 16; V, T, F = [], [], []; ph = rs.rand(4) * 6
    for j in range(ny):
        for i in range(nx):
            x = np.radians(a + (b - a) * i / (nx - 1)); d = np.array([np.sin(x), 0, np.cos(x)]); y = h[1] + .10 - L * j / (ny - 1) * (1 - .25 * rs.rand() * (j == ny - 1)); s, _ = sk.out(d * .6 + [0, max(y, h[1] - .06), h[2]], np.array([0, max(y, h[1] - .06), h[2]]), .05); s = s + d * (.012 + .035 * j / ny + .012 * np.sin(i * 1.3 + ph[0]) * j / ny); s[1] = y; V.append(s); T.append(((b - a) / 57 * .25 * i / nx, y))
    for j in range(ny - 1):
        for i in range(nx - 1): q = j * nx + i; F.append([q, q + 1, q + nx + 1, q + nx])
    p = Part('rag', V, F, T, None, None, kind=CLOTH, tex='own_canvas', detail=D_LINEN, dscale=5., col=col); return p

def warden_look():
    from heroes import lin; import wear
    c = Warden(); c.body(); sk = Skin(c, [p for p in c.parts if p.name == 'body']); u, h = c.P[IDX['upper']], c.P[IDX['hips']]
    # the bell rides on the back and right shoulder, mouth tipped down and out behind
    up = np.array([-.42, .80, -.42]); up /= np.linalg.norm(up); z = np.cross([1., 0, 0], up); z /= np.linalg.norm(z); R = np.stack([np.cross(up, z), up, z], 1); at = u + np.array([-.10, -.02, -.20]) - up * .20; b = bell(c, at, R); c.parts.append(b)
    # flesh that has crept over the rim and up through the split
    rs = np.random.RandomState(3)
    for i in range(26):
        a = rs.uniform(0, 2 * np.pi) if i < 14 else 1.15 + rs.uniform(-.25, .25); y = rs.uniform(-.05, .02) if i < 14 else rs.uniform(.05, .45); q = at + R @ np.array([np.cos(a) * .36, y * .62, np.sin(a) * .36]); s_ = rs.uniform(.05, .10); g = box(q, mh.turn(np.array([0, 1., 0]), rs.randn(3)), (s_ * 1.5, s_, s_ * 1.2), 'growth', 1., 9, 0, .012, i, sk=None, bone='upper', kind=FLESH, detail=D_PORES); g.tex = None; c.parts.append(g)
    core = box(at + R @ np.array([0, .20, 0]), R, (.52, .50, .52), 'core', 1., 13, 0, .035, 5, bone='upper', kind=FLESH, detail=D_PORES); c.parts.append(core)
    # yoke and headstock of the bell, broken off with him
    c.parts.append(box(at + R @ np.array([0, .655, 0]), R, (.52, .085, .10), 'yoke', .12, 9, 0, .004, 8, bone='upper', kind=CLOTH, tex='own_wood', detail=D_CANVAS, dscale=2., col=lin('4a3a2c'))); 
    for x in (-.17, 0, .17): c.parts.append(ring(at + R @ np.array([x, .630, 0]), np.stack([R[:, 1], R[:, 2], R[:, 0]], 1), .068, .010, 18, name='strapiron', kind=METAL, tex='own_iron', detail=D_LEATHER, col=(.25, .21, .18), bone='upper'))
    # chains: twice round the trunk, over the shoulder, down the right arm to the clapper
    sk = Skin(c, [p for p in c.parts if p.name in ('body', 'bell')], True)
    def wrap(pts, axis, n=120, sk=sk): C = catmull(pts, n); return np.array([(lambda s: s[0] + s[1] * .016)(sk.out(p, axis(p), .05)) for p in C])
    arm = Skin(c, [p for p in c.parts if p.name == 'body'], False, ('foreR', 'foreTR'))
    t = np.linspace(0, 1, 26); P1 = [(np.sin(x * 4 * np.pi) * .5, u[1] + .02 - x * .34 + .05 * np.sin(x * 4 * np.pi + 1), u[2] + np.cos(x * 4 * np.pi) * .5) for x in t]; ax = lambda p: np.array([0, p[1], u[2] - .02]); q = chain(c, wrap(P1, ax, 260), .034, .0072); q.W = sk.w(q.V, 6); c.parts.append(q)
    A, E, H_ = c.P[IDX['armR']], c.P[IDX['foreR']], c.P[IDX['handR']]; ax2 = H_ - E; o1 = np.cross(ax2, [0, 0, 1.]); o1 /= np.linalg.norm(o1); o2 = np.cross(ax2 / np.linalg.norm(ax2), o1); P2 = [E + ax2 * (.20 + .62 * x) + (o1 * np.cos(x * 19) + o2 * np.sin(x * 19)) * .25 for x in np.linspace(0, 1, 40)]; q = chain(c, wrap(P2, lambda p: E + ax2 * np.clip((p - E) @ ax2 / (ax2 @ ax2), 0, 1), 220, arm), .028, .0060); q.W = arm.w(q.V, 6); c.parts.append(q)
    # the clapper hangs from that fist on a length of chain: a wrecking ball
    hand = c.P[IDX['mid1R']]; L = .30; b0 = len(c.extra); 
    for s in range(3): c.extra.append((f'chain{s}', 'handR' if s == 0 else f'chain{s - 1}', hand + [0, -.03 - s * .10, 0]))
    q = chain(c, np.array([hand + [0, -.01 - x * L, 0] for x in np.linspace(0, 1, 20)]), .030, .0068); y = np.clip((hand[1] - q.V[:, 1]) / .10, 0, 2.99); W = np.zeros((len(q.V), len(NAMES) + b0 + 3)); W[np.arange(len(y)), len(NAMES) + b0 + y.astype(int)] = 1; q.W = W; c.parts.append(q); cl = hand + [0, -L - .11, 0]; W1 = np.zeros((1, len(NAMES) + b0 + 3)); W1[0, -1] = 1
    n, prof = 20, [(0, .11), (.022, .108), (.030, .06), (.034, .0), (.050, -.03), (.082, -.06), (.095, -.095), (.090, -.13), (.062, -.165), (.03, -.18), (0, -.185)]; V = [(np.cos(a) * r, y_, np.sin(a) * r) for r, y_ in prof for a in np.arange(n) * 2 * np.pi / n]; F = [[j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n] for j in range(len(prof) - 1) for i in range(n)]; p = Part('clapper', np.array(V) + cl, F, np.array([(x, y_) for x, y_, _ in V]), None, None, kind=METAL, tex='own_iron', detail=D_LEATHER, dscale=5., col=(.34, .29, .25), frays=False); p.W = np.repeat(W1, len(V), 0); c.parts.append(outward(p, np.array([cl + [0, y_, 0] for y_ in np.linspace(.1, -.18, 12)])))
    # loose ends swinging from the bell's rim
    for i, (a, L2) in enumerate(((-.6, .42), (2.5, .34), (3.6, .50))):
        r0 = at + R @ np.array([np.cos(a) * .40, .02, np.sin(a) * .40]); b1 = len(c.extra)
        for s in range(3): c.extra.append((f'chainb{i}{s}', 'upper' if s == 0 else f'chainb{i}{s - 1}', r0 + [0, -s * L2 / 3, 0]))
        q = chain(c, np.array([r0 + [0, -x * L2, 0] for x in np.linspace(0, 1, 20)]), .028, .0058); y = np.clip((r0[1] - q.V[:, 1]) / (L2 / 3), 0, 2.99); W = np.zeros((len(q.V), len(NAMES) + b1 + 3)); W[np.arange(len(y)), len(NAMES) + b1 + y.astype(int)] = 1; q.W = W; c.parts.append(q)
    # what is left of his cassock, a rope belt, a stole
    sk = Skin(c, [p for p in c.parts if p.name == 'body'], True); black = lin('2a2627'); b2 = len(c.extra); angs = (0, 60, 120, 180, 240, 300)
    for k, a in enumerate(angs):
        d = np.array([np.sin(np.radians(a)), 0, np.cos(np.radians(a))])
        for s in range(2): c.extra.append((f'tail{k}{s}', 'hips' if s == 0 else f'tail{k}{s - 1}', h * [1, 0, 1] + d * .15 + [0, h[1] + .06 - s * .22, 0]))
    for i, (a, b_, L3) in enumerate(((-38, 30, .52), (28, 92, .40), (95, 160, .62), (158, 214, .70), (212, 262, .44), (262, 322, .58))):
        p = rag(sk, c, a, b_, L3, black, 40 + i, None); W = np.concatenate([sk.w(p.V, 8), np.zeros((len(p.V), b2 + 12))], 1); t_ = np.clip((h[1] + .06 - p.V[:, 1]) / .22, 0, 1.99); an = np.degrees(np.arctan2(p.V[:, 0] - h[0], p.V[:, 2] - h[2])) % 360; k = np.abs((an[:, None] - np.array(angs) + 180) % 360 - 180).argmin(1); g = np.clip(t_ * 2, 0, .85); W *= (1 - g)[:, None]; W[np.arange(len(k)), len(NAMES) + b2 + k * 2 + t_.astype(int)] += g; p.W = W; c.parts.append(p)
    p, _, _ = strap(sk, [(np.sin(x) * .5, h[1] + .095 + .01 * np.sin(3 * x), h[2] + np.cos(x) * .5) for x in np.arange(12) * 2 * np.pi / 12], lambda q: np.array([0, q[1], h[2]]), .034, .022, 60, closed=True, name='rope', kind=CLOTH, tex='own_canvas', detail=D_CANVAS, col=lin('6d5b40')); c.parts.append(p)
    p, _, _ = strap(sk, [(.05, h[1] - .02, .5), (.075, u[1] - .15, .5), (.10, u[1] + .08, .30), (.10, u[1] + .12, -.05)], lambda q: np.array([q[0] * .6, min(q[1], u[1]), u[2]]), .085, .006, 40, name='stole', kind=CLOTH, tex='own_canvas', detail=D_LINEN, col=lin('5b2536')); p.frays = True; c.parts.append(p)
    c.meta['set'] = 'warden'; return c
