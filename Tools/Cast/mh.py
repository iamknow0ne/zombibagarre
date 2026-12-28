"""MakeHuman (CC0) in plain numpy: shape a body from targets, fit clothes to it, skin it to our own skeleton.
Positions here are in metres, y up, facing +z, x+ = the character's LEFT. The exporter mirrors x for Unity."""
import os, json, re, glob, functools, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); DL = os.path.join(HERE, '../dl/mh'); DATA = DL + '/makehuman/makehuman/data'

# ---------- our skeleton: every bone rests unrotated in a T-pose, so one motion fits everybody ----------
FING = ('thumb', 'index', 'mid', 'ring', 'pinky')
BONES = [('hips', None), ('spine', 'hips'), ('chest', 'spine'), ('upper', 'chest'), ('neck', 'upper'), ('head', 'neck'), ('jaw', 'head'), ('eyeL', 'head'), ('eyeR', 'head')]
for s in 'LR':
    BONES += [('clav' + s, 'upper'), ('arm' + s, 'clav' + s), ('armT' + s, 'clav' + s), ('fore' + s, 'arm' + s), ('foreT' + s, 'fore' + s), ('hand' + s, 'fore' + s)]
    for f in FING: BONES += [(f'{f}{i}{s}', f'{f}{i-1}{s}' if i > 1 else 'hand' + s) for i in (1, 2, 3)]
for s in 'LR': BONES += [('thigh' + s, 'hips'), ('shin' + s, 'thigh' + s), ('foot' + s, 'shin' + s), ('toe' + s, 'foot' + s)]
NAMES = [b[0] for b in BONES]; IDX = {n: i for i, n in enumerate(NAMES)}; PAR = [IDX[p] if p else -1 for _, p in BONES]

def _bone_of(n):  # MakeHuman's 163 bones -> ours
    s = n[-1] if n[-2:] in ('.L', '.R') else ''; b = n[:-2] if s else n
    if b in ('root', 'pelvis', 'spine05'): return 'hips'
    if b == 'spine04' or b == 'spine03': return 'spine'
    if b in ('spine02', 'breast'): return 'chest'
    if b == 'spine01': return 'upper'
    if b.startswith('neck'): return 'neck'
    if b in ('clavicle', 'shoulder01'): return 'clav' + s
    if b == 'upperarm01': return 'armT' + s
    if b == 'upperarm02': return 'arm' + s
    if b == 'lowerarm01': return 'fore' + s
    if b == 'lowerarm02': return 'foreT' + s
    if b == 'wrist' or b.startswith('metacarpal'): return 'hand' + s
    m = re.match(r'finger(\d)-(\d)', b)
    if m: return f'{FING[int(m[1]) - 1]}{m[2]}{s}'
    if b.startswith('upperleg'): return 'thigh' + s
    if b.startswith('lowerleg'): return 'shin' + s
    if b == 'foot': return 'foot' + s
    if b.startswith('toe'): return 'toe' + s
    if b == 'eye': return 'eye' + s
    if b in ('jaw', 'special04') or b.startswith('tongue') or b in ('oris05', 'oris06', 'oris07') and False: return 'jaw'
    if b in ('oris01', 'oris02') : return 'jaw'
    if b in ('oris06', 'oris07') and s: return 'jaw'
    return 'head'

def read_obj(path):
    V, T, F, FT, G, g = [], [], [], [], [], ''
    for l in open(path, errors='replace'):
        if l.startswith('v '): V.append([float(x) for x in l.split()[1:4]])
        elif l.startswith('vt '): T.append([float(x) for x in l.split()[1:3]])
        elif l.startswith('g '): g = l.split()[1] if len(l.split()) > 1 else ''
        elif l.startswith('f '):
            p = [q.split('/') for q in l.split()[1:]]; F.append([int(q[0]) - 1 for q in p]); FT.append([int(q[1]) - 1 if len(q) > 1 and q[1] else 0 for q in p]); G.append(g)
    return np.array(V), np.array(T) if T else np.zeros((1, 2)), F, FT, G

@functools.lru_cache(None)
def base(): return read_obj(DATA + '/3dobjs/base.obj')

@functools.lru_cache(None)
def target(name):
    p = name if name.startswith('/') else DATA + '/targets/' + name + '.target'
    i, d = [], []
    for l in open(p, errors='replace'):
        if l[:1] == '#' or not l.strip(): continue
        q = l.split(); i.append(int(q[0])); d.append([float(x) for x in q[1:4]])
    return np.array(i, int), np.array(d).reshape(-1, 3)

@functools.lru_cache(None)
def weights():
    w = json.load(open(DATA + '/rigs/default_weights.mhw'))['weights']; W = np.zeros((len(base()[0]), len(BONES)))
    for b, l in w.items():
        a = np.array(l); np.add.at(W[:, IDX[_bone_of(b)]], a[:, 0].astype(int), a[:, 1])
    s = W.sum(1); W[s < 1e-6, IDX['head']] = 1; W /= np.maximum(W.sum(1, keepdims=True), 1e-9); return W

@functools.lru_cache(None)
def rigdef(): return json.load(open(DATA + '/rigs/default.mhskel'))

# ---------- the body ----------
def macro(gender=1., age=.5, muscle=.5, weight=.5, height=.5, african=0., asian=0., caucasian=1., proportions=.5, cup=.5, firm=.5):
    """The same blend MakeHuman does with its big sliders. gender 1 = male. age .5 = 25 years, 1 = 90."""
    out = {}
    def add(n, v):
        if v > 1e-4 and os.path.exists(DATA + '/targets/' + n + '.target'): out[n] = out.get(n, 0) + v
    G = {'male': gender, 'female': 1 - gender}
    A = {'child': 0, 'young': 1 - max(0, age - .5) * 2, 'old': max(0, age - .5) * 2}
    M = {'minmuscle': max(0, 1 - muscle * 2), 'averagemuscle': 1 - abs(muscle - .5) * 2, 'maxmuscle': max(0, muscle * 2 - 1)}
    W = {'minweight': max(0, 1 - weight * 2), 'averageweight': 1 - abs(weight - .5) * 2, 'maxweight': max(0, weight * 2 - 1)}
    H = {'minheight': max(0, 1 - height * 2), 'maxheight': max(0, height * 2 - 1)}
    P = {'uncommonproportions': max(0, 1 - proportions * 2), 'idealproportions': max(0, proportions * 2 - 1)}
    R = {'african': african, 'asian': asian, 'caucasian': caucasian}; t = sum(R.values())
    for g, gv in G.items():
        for a, av in A.items():
            for r, rv in R.items(): add(f'macrodetails/{r}-{g}-{a}', gv * av * rv / t)
            for m, mv in M.items():
                for w, wv in W.items():
                    k = gv * av * mv * wv; add(f'macrodetails/universal-{g}-{a}-{m}-{w}', k)
                    for h, hv in H.items(): add(f'macrodetails/height/{g}-{a}-{m}-{w}-{h}', k * hv)
                    for p, pv in P.items(): add(f'macrodetails/proportions/{g}-{a}-{m}-{w}-{p}', k * pv)
                    if g == 'female':
                        c = 'maxcup' if cup > .5 else 'mincup'; f = 'maxfirmness' if firm > .5 else 'minfirmness'
                        add(f'breast/{g}-{a}-{m}-{w}-{c}-averagefirmness', k * abs(cup - .5) * 2)
    return out

def shape(targets):
    V = base()[0].copy()
    for n, k in targets.items():
        i, d = target(n); V[i] += d * k
    return V * .1

def joints(V):
    """Joint positions of our skeleton on this body, feet at y = 0."""
    R = rigdef(); J = R['joints']; B = R['bones']
    at = lambda b, e='head': V[J[B[b][e]]].mean(0)
    P = np.zeros((len(BONES), 3)); m = dict(hips='spine05', spine='spine04', chest='spine02', upper='spine01', neck='neck01', head='head', jaw='jaw')
    for k, v in m.items(): P[IDX[k]] = at(v)
    P[IDX['hips']] = (at('upperleg01.L') + at('upperleg01.R')) / 2 + [0, .045, 0]
    tail = {'head': at('head', 'tail')}
    for s in 'LR':
        e = '.' + s
        P[IDX['eye' + s]] = at('eye' + e); P[IDX['clav' + s]] = at('clavicle' + e); P[IDX['arm' + s]] = P[IDX['armT' + s]] = at('upperarm01' + e)
        P[IDX['fore' + s]] = at('lowerarm01' + e); P[IDX['hand' + s]] = at('wrist' + e); P[IDX['foreT' + s]] = (at('lowerarm01' + e) + at('wrist' + e)) / 2
        for f, n in enumerate(FING):
            for i in (1, 2, 3): P[IDX[f'{n}{i}{s}']] = at(f'finger{f+1}-{i}{e}')
            tail[f'{n}3{s}'] = at(f'finger{f+1}-3{e}', 'tail')
        P[IDX['thigh' + s]] = at('upperleg01' + e); P[IDX['shin' + s]] = at('lowerleg01' + e); P[IDX['foot' + s]] = at('foot' + e)
        P[IDX['toe' + s]] = (at('toe2-1' + e) + at('toe3-1' + e)) / 2; tail['toe' + s] = at('toe2-3' + e, 'tail')
    return P, tail

def turn(a, b):
    """Shortest rotation taking direction a onto b."""
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); v = np.cross(a, b); c = a @ b
    if c < -.9999: return np.diag([-1., -1, 1])
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)

def bindrot(P, tail):
    """How far each bone of the modelled A-pose is turned away from our T-pose."""
    Q = np.array([np.eye(3)] * len(BONES))
    for s, sx in (('L', 1.), ('R', -1.)):
        X = np.array([sx, 0, 0]); g = lambda n: P[IDX[n + s]]
        q = turn(X, g('fore') - g('arm')); Q[IDX['arm' + s]] = Q[IDX['armT' + s]] = q
        q2 = turn(q @ X, g('hand') - g('fore')) @ q; Q[IDX['fore' + s]] = Q[IDX['foreT' + s]] = q2
        # the hand keeps its palm down in the T-pose: aim along the middle finger, roll by the knuckle line
        x = g('mid1') - g('hand'); x /= np.linalg.norm(x); k = g('index1') - g('pinky1'); z = k - x * (k @ x); z /= np.linalg.norm(z); y = np.cross(z, x * sx)
        H = np.stack([x * sx, y, z], 1); Q[IDX['hand' + s]] = H
        for f in FING[1:]:
            q = H
            for i in (1, 2, 3):
                a = g(f'{f}{i}'); b = g(f'{f}{i+1}') if i < 3 else tail[f'{f}3{s}']; q = turn(q @ X, b - a) @ q; Q[IDX[f'{f}{i}{s}']] = q
        T0 = np.array([sx * .60, -.33, .73]); T0 /= np.linalg.norm(T0); q = H
        for i in (1, 2, 3):
            a = g(f'thumb{i}'); b = g(f'thumb{i+1}') if i < 3 else tail[f'thumb3{s}']; q = turn(q @ T0, b - a) @ q; Q[IDX[f'thumb{i}{s}']] = q
        D = np.array([0., -1, 0]); q = turn(D, g('shin') - g('thigh')); Q[IDX['thigh' + s]] = q; Q[IDX['shin' + s]] = turn(q @ D, g('foot') - g('shin')) @ q
    return Q

# ---------- clothes ----------
class Garment:
    """A .mhclo item: its own mesh, and for each vertex three body vertices and an offset."""
    def __init__(s, path):
        s.path = path; s.dir = os.path.dirname(path); s.name = os.path.basename(path)[:-6]; s.dele = []; s.scale = {}; s.mat = None; v = []; mode = ''
        for l in open(path, errors='replace'):
            q = l.split()
            if not q or q[0][0] == '#': continue
            if q[0] in ('x_scale', 'y_scale', 'z_scale'): s.scale['xyz'.index(q[0][0])] = (int(q[1]), int(q[2]), float(q[3])); continue
            if q[0] == 'verts': mode = 'v'; continue
            if q[0] == 'delete_verts': mode = 'd'; continue
            if q[0] == 'obj_file': s.obj = os.path.join(s.dir, q[1]); continue
            if q[0] == 'material': s.mat = os.path.join(s.dir, ' '.join(q[1:])); continue
            if re.match(r'^[a-zA-Z_]', q[0]): mode = '' if mode == 'v' and v else mode
            if mode == 'v' and re.match(r'^-?\d', q[0]):
                v.append([int(q[0]), 0, 0, 1, 0, 0, 0, 0, 0] if len(q) < 9 else [int(q[0]), int(q[1]), int(q[2])] + [float(x) for x in q[3:9]])
            elif mode == 'd' and re.match(r'^\d', q[0]):
                k = 0
                while k < len(q):
                    if k + 2 < len(q) and q[k + 1] == '-': s.dele += list(range(int(q[k]), int(q[k + 2]) + 1)); k += 3
                    else: s.dele.append(int(q[k])); k += 1
        v = np.array(v, float); s.ref = v[:, :3].astype(int); s.w = v[:, 3:6]; s.off = v[:, 6:9]
        s.V0, s.T, s.F, s.FT, _ = read_obj(s.obj)
    def fit(s, B):
        sc = np.array([abs(B[s.scale[i][0], i] - B[s.scale[i][1], i]) / s.scale[i][2] if i in s.scale else .1 for i in range(3)])
        return (B[s.ref] * s.w[:, :, None]).sum(1) + s.off * sc
    def skin(s, W=None):
        W = weights() if W is None else W; w = (W[s.ref] * np.abs(s.w)[:, :, None]).sum(1); return w / np.maximum(w.sum(1, keepdims=True), 1e-9)
    def tex(s):
        r = {}
        if s.mat and os.path.exists(s.mat):
            for l in open(s.mat, errors='replace'):
                q = l.split()
                if len(q) > 1 and q[0] in ('diffuseTexture', 'normalmapTexture', 'aomapTexture', 'transparencymapTexture', 'bumpmapTexture', 'specularmapTexture'):
                    f = os.path.join(os.path.dirname(s.mat), ' '.join(q[1:]))
                    if os.path.exists(f): r[q[0][:-7]] = f
        return r

@functools.lru_cache(None)
def find(name):
    for p in glob.glob(DL + '/x/*/*/' + name + '/*.mhclo') + glob.glob(DL + '/x/*/*/*/' + name + '.mhclo'): return Garment(p)
    raise KeyError(name)

def tris(F): return np.array([(f[0], f[i], f[i + 1]) for f in F for i in range(1, len(f) - 1)], int)

def body_faces(keep_groups=('body',), hide=()):
    _, _, F, FT, G = base(); h = set(hide)
    k = [i for i in range(len(F)) if G[i] in keep_groups and not all(v in h for v in F[i])]
    return [F[i] for i in k], [FT[i] for i in k]

def normals(V, F):
    T = tris(F); n = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); N = np.zeros_like(V)
    for i in range(3): np.add.at(N, T[:, i], n)
    return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)
