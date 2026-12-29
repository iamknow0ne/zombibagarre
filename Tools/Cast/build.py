"""Puts characters together (body, clothes, hair, kit) and writes them for Unity: Tools/out/<id>.zbm plus the list of texture slices.
  build.py all | <id> ...      looks come from looks.py; CastImport.All() in the editor turns the files into meshes."""
import os, sys, json, struct, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mh
from mh import IDX, NAMES
from scipy.spatial import cKDTree
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = HERE + '/../out/'; os.makedirs(OUT, exist_ok=True)
SKIN, CLOTH, LEATHER, METAL, HAIR, EYE, RUBBER, FLESH = range(8)   # surface kinds, same numbers in ZBCast.hlsl
D_PORES, D_LINEN, D_DENIM, D_JERSEY, D_WOOL, D_LEATHER, D_POPLIN, D_FLEECE, D_CANVAS, D_KNIT = range(10)
HEADBOX = (.63, .13, .37, .70)   # u0 v0 du dv: the part of MakeHuman's skin sheet that gets a slice of its own

def quads(F): return [list(f) for f in F]

class Part:
    def __init__(s, name, V, F, T=None, FT=None, W=None, kind=CLOTH, tex=None, detail=D_LINEN, dscale=8., tint=0, col=(1, 1, 1), alpha=False, frays=True, bone=None):
        s.name = name; s.V = np.asarray(V, float); s.F = quads(F); s.T = np.asarray(T, float) if T is not None else np.zeros((len(s.V), 2)); s.FT = quads(FT) if FT is not None else s.F
        s.kind = kind; s.tex = tex; s.detail = detail; s.dscale = dscale; s.tint = tint; s.col = col; s.alpha = alpha; s.frays = frays; s.edge = None
        if W is None: W = np.zeros((len(s.V), len(NAMES))); W[:, IDX[bone or 'chest']] = 1
        s.W = W
    def moved(s, d): s.V = s.V + d; return s

class Char:
    """One person. targets: MakeHuman sliders; hide: body vertices nobody will see."""
    def __init__(s, id, targets, skin='male_mid', kind='human'):
        s.id = id; s.targets = targets; s.skin = skin; s.B = mh.shape(targets); female = sum(v for k, v in targets.items() if '-female-' in k and k.count('/') == 1) > sum(v for k, v in targets.items() if '-male-' in k and k.count('/') == 1)
        # everyone is a grown adult: nobody shorter than 1.63 m (women) or 1.72 m (men), barefoot
        b = s.B[:13380, 1]; tall = b.max() - b.min(); least, most = (1.63, 1.76) if female else (1.72, 1.88); most = 2.12 if targets.get('torso/torso-scale-horiz-incr') else 1.93 if s.id == 'torque' else most; s.stature = float(np.clip(tall, least, most)); s.B = s.B * (s.stature / tall); s.P, s.tail = mh.joints(s.B); s.Q = mh.bindrot(s.P, s.tail); s.parts = []; s.hidden = set(); s.meta = {}; s.cover = []; s.fixed = None
    # -- layers --
    def wear(s, name, grow=0., tex=None, only=None, **k):
        g = mh.find(name); V = g.fit(s.B); N = mh.normals(V, g.F); V = V + N * grow; W = g.skin(); F, FT = g.F, g.FT
        if only is not None:
            m = [i for i, f in enumerate(F) if only(V[f].mean(0), g.T[FT[i]].mean(0))]; F = [F[i] for i in m]; FT = [FT[i] for i in m]
        k.setdefault('kind', CLOTH); p = Part(name, V, F, g.T, FT, W, tex=tex or name, **k)
        # hide the body under the cloth, but not next to its rims, where tears and collars let it show
        rim = V[rims(p.F)] if len(rims(p.F)) else np.zeros((1, 3)); d = cKDTree(rim).query(s.B)[0]; s.hidden |= {v for v in g.dele if d[v] > .055}
        s.parts.append(p); return p
    def add(s, p): s.parts.append(p); return p
    def nude(s, tint=0, hide=None):
        F, FT = mh.body_faces(('body',), s.hidden | set(hide or ())); T = mh.base()[1]; c = np.array([T[f].mean(0) for f in FT]); u0, v0, du, dv = HEADBOX
        h = (c[:, 0] > u0 + .004) & (c[:, 1] > v0 + .01) & (c[:, 1] < v0 + dv - .01); W = mh.weights()
        for hd in (True, False):
            i = np.flatnonzero(h == hd)
            if not len(i): continue
            t = (T - [u0, v0]) / [du, dv] if hd else T
            s.parts.append(Part('head' if hd else 'body', s.B, [F[k] for k in i], t, [FT[k] for k in i], W, kind=SKIN, tex=('skin_h_' if hd else 'skin_b_') + s.skin, detail=D_PORES, dscale=26. if hd else 60., frays=False, tint=tint))
        return s
    def eyes(s, tex='eye_brown'):
        g = mh.find('high-poly'); s.parts.append(Part('eyes', g.fit(s.B), g.F, g.T, g.FT, eyeskin(g, s.B), kind=EYE, tex=tex, frays=False, dscale=1.))
        g = mh.find('teeth_base'); s.parts.append(Part('teeth', g.fit(s.B), g.F, g.T, g.FT, g.skin(), kind=FLESH, tex='teeth', frays=False, dscale=8.)); return s
    def hair(s, name, tex=None, grow=0., tint=4, only=None, **k):
        p = s.wear(name, grow, tex=tex, only=only, kind=HAIR, alpha=True, tint=tint, detail=0, dscale=1., frays=False, **k); return p

def eyeskin(g, B):
    V = g.fit(B); W = np.zeros((len(V), len(NAMES))); W[V[:, 0] > 0, IDX['eyeL']] = 1; W[V[:, 0] <= 0, IDX['eyeR']] = 1; return W

def edges(F):
    c = {}
    for f in F:
        for a, b in zip(f, list(f[1:]) + [f[0]]):
            k = (a, b) if a < b else (b, a); c[k] = c.get(k, 0) + 1
    return c
def rims(F): return np.array(sorted({v for e, n in edges(F).items() if n == 1 for v in e}), int)

def hems(p):
    """Open edges that hang free: bottoms and cuffs, not waistbands."""
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    r = rims(p.F)
    if not len(r): return r
    E = np.array(list(edges(p.F))); n = len(p.V); _, lab = connected_components(coo_matrix((np.ones(len(E)), (E[:, 0], E[:, 1])), (n, n)), False); cnt = np.bincount(lab); mid = np.bincount(lab, p.V[:, 1]) / np.maximum(cnt, 1); arm = p.W[:, [i for i, m in enumerate(NAMES) if m[:4] in ('arm' + 'L', 'arm' + 'R', 'armT', 'fore', 'hand')]].sum(1)
    return r[(p.V[r, 1] < mid[lab[r]]) | (arm[r] > .5)]

def shade(parts):
    """Ambient occlusion per vertex, by casting rays among the solid parts."""
    import trimesh
    V, T, o = [], [], 0
    for p in parts:
        if p.alpha: continue
        t = mh.tris(p.F); V.append(p.V); T.append(t + o); o += len(p.V)
    m = trimesh.Trimesh(np.concatenate(V), np.concatenate(T), process=False); r = trimesh.ray.ray_pyembree.RayMeshIntersector(m) if hasattr(trimesh.ray, 'ray_pyembree') else m.ray
    rs = np.random.RandomState(1); K = 40; z = np.sqrt((np.arange(K) + .5) / K); a = np.arange(K) * 2.39996; k = np.sqrt(1 - z * z); D = np.stack([k * np.cos(a), k * np.sin(a), z], 1)
    out = []
    for p in parts:
        N = mh.normals(p.V, p.F); u = np.cross(N, [.13, .97, .21]); u /= np.maximum(np.linalg.norm(u, axis=1, keepdims=True), 1e-9); w = np.cross(N, u); ao = np.zeros(len(N))
        for d in D:
            dr = u * d[0] + w * d[1] + N * d[2]; q = p.V + N * .003
            try: loc, ri, _ = r.intersects_location(q, dr, multiple_hits=False); h = np.zeros(len(q)); h[ri] = np.clip(1 - np.linalg.norm(loc - q[ri], axis=1) / .30, 0, 1); ao += h
            except Exception as e: print('ao', e); return [np.ones(len(x.V)) for x in parts]
        out.append(np.clip(1 - ao / K * 1.15, .05, 1))
    return out

class District(dict):
    """The pictures only one district needs. They are counted on from the shared ones, so its people use both and nobody else carries them."""
    def __init__(s, shared, own): dict.__init__(s, own); s.shared = shared
    def setdefault(s, k, _=None): return s.shared[k] if k in s.shared else dict.setdefault(s, k, len(s.shared) + len(s))

def write(c, slices, lookmeta=None):
    """Split vertices at uv seams, mirror x for Unity, save."""
    for p in c.parts:
        used = sorted({v for f in p.F for v in f})   # drop what no face uses
        m = -np.ones(len(p.V), int); m[used] = np.arange(len(used)); p.V = p.V[used]; p.W = p.W[used]; p.col = p.col[used] if np.ndim(p.col) == 2 else p.col; p.F = [[m[v] for v in f] for f in p.F]
        if p.edge is not None: p.edge = p.edge[used]
    extra = getattr(c, 'extra', []); total = len(NAMES) + len(extra)
    for p in c.parts:
        if p.W.shape[1] < total: p.W = np.concatenate([p.W, np.zeros((len(p.V), total - p.W.shape[1]))], 1)
    ao = shade(c.parts); ground = getattr(c, 'ground', None); ground = min(p.V[:, 1].min() for p in c.parts) if ground is None else ground; M = np.array([-1., 1, 1])
    A = {k: [] for k in ('pos', 'nor', 'uv0', 'uv1', 'uv2', 'col', 'bi', 'bw')}; I = [[], []]; base = 0
    limb = np.array([limbof(i) for i in range(len(NAMES))] + [getattr(c, 'limbs', {}).get(n.rstrip('0123456789'), 3 if n[:4] == 'tail' else 1) for n, _, _ in extra])
    for p, a in zip(c.parts, ao):
        N = mh.normals(p.V, p.F); key = {}; vi, ti = [], []; F = []
        for f, t in zip(p.F, p.FT):
            q = []
            for v, u in zip(f, t):
                k = (v, u); j = key.get(k)
                if j is None: j = key[k] = len(vi); vi.append(v); ti.append(u)
                q.append(j)
            for i in range(1, len(q) - 1): F.append((q[0], q[i + 1], q[i]))
        vi = np.array(vi); ti = np.array(ti); n = len(vi); V = p.V[vi]
        r = hems(p) if p.frays else rims(p.F); ed = cKDTree(p.V[r]).query(p.V)[0] if len(r) and p.frays else np.full(len(p.V), 1.)
        if p.edge is not None: ed = p.edge
        elif p.frays: ed = np.where(p.V[:, 1] > c.P[IDX['upper']][1] - .02, 1., ed)   # hems and cuffs fray, collars do not
        W = p.W[vi]; o = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, o, 1); w /= np.maximum(w.sum(1, keepdims=True), 1e-9)
        sl = slices.setdefault(p.tex, len(slices)) if p.tex else -1
        A['pos'].append((V - [0, ground, 0]) * M); A['nor'].append(N[vi] * M); A['uv0'].append(np.concatenate([p.T[ti], np.full((n, 1), sl), np.full((n, 1), p.detail)], 1))
        A['uv1'].append(np.concatenate([(V - [0, ground, 0]) * M, limb[W.argmax(1)][:, None].astype(float)], 1)); A['uv2'].append(np.stack([np.full(n, p.dscale), np.minimum(ed[vi], 1), a[vi], np.full(n, float(p.kind))], 1))
        A['col'].append(np.concatenate([(p.col[vi] if np.ndim(p.col) == 2 else np.tile(p.col, (n, 1))) * .5, np.full((n, 1), p.tint / 8.)], 1)); A['bi'].append(o); A['bw'].append(w); I[1 if p.alpha else 0].append(np.array(F, int) + base); base += n
    P = np.vstack([c.P] + [np.array(e[2])[None] for e in extra]); P = (P - [0, ground, 0]) * M; Fm = np.diag([-1., 1, 1]); Q = np.concatenate([Fm @ c.Q @ Fm, np.tile(np.eye(3), (len(extra), 1, 1))]); ei = {e[0]: len(NAMES) + i for i, e in enumerate(extra)}
    cat = lambda k: np.concatenate(A[k]); tri = [np.concatenate(i).ravel().astype('<i4') if i else np.zeros(0, '<i4') for i in I]
    head = dict(id=c.id, verts=base, tris=[len(t) for t in tri], bones=NAMES, joints=P.ravel().round(6).tolist(), rot=Q.reshape(-1, 9).ravel().round(6).tolist(), height=float(cat('pos')[:, 1].max()), jaw=float(getattr(c, 'jaw', 0)), extraNames=[e[0] for e in extra], extraParents=[ei.get(e[1], IDX.get(e[1], 0)) for e in extra], **c.meta, **(lookmeta or {}))
    h = json.dumps(head).encode()
    with open(OUT + c.id + '.zbm', 'wb') as f:
        f.write(struct.pack('<4si', b'ZBM1', len(h))); f.write(h)
        for k in ('pos', 'nor', 'uv0', 'uv1', 'uv2'): f.write(cat(k).astype('<f4').tobytes())
        f.write((np.clip(cat('col'), 0, 1) * 255).round().astype('u1').tobytes()); f.write(cat('bi').astype('u1').tobytes()); f.write(cat('bw').astype('<f4').tobytes())
        for t in tri: f.write(t.tobytes())
    sys.stdout.flush(); print('%-12s %6d verts %6d tris  body %.2f m' % (c.id, base, sum(len(t) for t in tri) // 3, getattr(c, 'stature', 0))); return head

def limbof(b):  # same as Rig.LimbOf
    n = NAMES[b]; s = n[-1]
    if n in ('hips', 'spine'): return 3
    if n in ('chest', 'upper') or n.startswith('clav'): return 2
    if n in ('neck', 'head', 'jaw', 'eyeL', 'eyeR'): return 1
    l = s == 'L'
    if n[:-1] in ('arm', 'armT'): return 4 if l else 5
    if n[:-1] == 'thigh': return 8 if l else 9
    if n[:-1] in ('shin', 'foot', 'toe'): return 10 if l else 11
    return 6 if l else 7

if __name__ == '__main__':
    import looks
    sf = OUT + 'slices.json'; slices = json.load(open(sf)) if os.path.exists(sf) and '--fresh' not in sys.argv else {}
    want = [a for a in sys.argv[1:] if a[0] != '-']; import heroes
    for n in [w for w in want if w in heroes.HEROES]:   # each survivor has sheets of their own
        want.remove(n); hs = {t: i for i, t in enumerate(heroes.ORDER.get(n, []))}; write(heroes.HEROES[n](), hs); [write(f(), hs) for f in heroes.ALSO.get(n, [])]; json.dump(hs, open(OUT + f'slices_{n}.json', 'w'), indent=0); print(n, len(hs), 'slices')
    if not want: sys.exit()
    import traceback; dists = {}
    def dist(d):
        p = OUT + f'slices_{d}.json'
        if d not in dists: dists[d] = District(slices, json.load(open(p)) if os.path.exists(p) and '--fresh' not in sys.argv else {})
        return dists[d]
    for n, f in looks.LOOKS.items():
        if want != ['all'] and n not in want: continue
        try: c = f(); d = c.meta.get('district'); write(c, slices if not d else dist(d))
        except Exception: print('FAILED', n); traceback.print_exc(limit=-3)
    json.dump(slices, open(sf, 'w'), indent=0); print(len(slices), 'slices')
    for d, x in dists.items(): json.dump(dict(x), open(OUT + f'slices_{d}.json', 'w'), indent=0); print(d, len(x), 'more, from', len(slices))
