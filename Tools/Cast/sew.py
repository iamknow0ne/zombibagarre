"""Hands a body to tailor.py and brings the finished garment back as a Part.   sew.py <hero> <garment> [preview] to try one out."""
import os, sys, json, subprocess, hashlib, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mh
from mh import IDX, NAMES
from scipy.spatial import cKDTree
HERE = os.path.dirname(os.path.abspath(__file__)); C = HERE + '/../out/cloth/'; os.makedirs(C, exist_ok=True); BL = '/Applications/Blender.app/Contents/MacOS/Blender'

def dump(c, f):
    V, T, F, FT, G = mh.base(); q = lambda g: np.array([F[i] + [-1] * (4 - len(F[i])) for i in range(len(F)) if G[i] == g]); W = mh.weights(); B = c.B
    def part(g): f_ = q(g); u = np.unique(f_[f_ >= 0]); m = -np.ones(len(B), int); m[u] = np.arange(len(u)); return B[u], np.where(f_ >= 0, m[f_], -1), W[u]
    bv, bf, bw = part('body'); tv, tf, tw = part('helper-tights'); arms = [i for i, n in enumerate(NAMES) if n[:3] in ('arm', 'for', 'han', 'thu', 'ind', 'mid', 'rin', 'pin')]
    np.savez_compressed(f, V=bv, F=bf, bodyarm=bw[:, arms].sum(1), TV=tv, TF=tf, TW=tw, names=np.array(NAMES), P=c.P)

def garment(c, name, spec, preview=None, again=False):
    """Simulated once and kept; the key is the body and the pattern."""
    spec = dict(spec); P = c.P; h = lambda k: float(P[IDX[k]][1]); hem = spec['hem']   # hem: fraction of the way from hip to ankle
    spec['hem'] = h('hips') - hem * (h('hips') - h('footL')); key = hashlib.md5((json.dumps(spec, sort_keys=True) + str(c.B[::97].round(4).tolist())).encode()).hexdigest()[:10]; out = C + f'{c.id}_{name}_{key}.npz'
    if not os.path.exists(out) or again:
        b = C + f'{c.id}_body.npz'; dump(c, b); r = subprocess.run([BL, '-noaudio', '-b', '--factory-startup', '-P', HERE + '/tailor.py', '--', b, out, json.dumps(spec)] + ([preview] if preview else []), capture_output=True, text=True)
        if not os.path.exists(out): raise RuntimeError(r.stdout[-1500:] + r.stderr[-1500:])
        print([l for l in r.stdout.split('\n') if 'TAILOR' in l])
    d = np.load(out); return d['V'], [[int(i) for i in f if i >= 0] for f in d['F']], d['UV'], [[int(i) for i in f if i >= 0] for f in d['L']]

def skin(c, V, legs=None, tails=()):
    """Weights for free-hanging cloth: from the nearest body points, blurred, with the skirt handed over to its own bones."""
    V0, _, F, _, G = mh.base(); bf, _ = mh.body_faces(('body',)); u = np.unique([i for f in bf for i in f]); W = mh.weights()[u]; d, i = cKDTree(c.B[u]).query(V, k=12); w = 1 / (d + .012) ** 2; w /= w.sum(1, keepdims=True); return (W[i] * w[..., None]).sum(1)

if __name__ == '__main__':
    import heroes
    h, g = sys.argv[1:3]; c = heroes.BODIES[h](); garment(c, g, heroes.PATTERNS[h][g], sys.argv[3] if len(sys.argv) > 3 else None, again=True)
