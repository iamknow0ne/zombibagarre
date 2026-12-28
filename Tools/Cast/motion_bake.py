"""Turns performances into Resources/Cast/motion.bytes.
Sources: Kimodo takes (Tools/dl/kimodo/out/*.npz) and store clips written by CastClips.Export (Tools/dl/clips/*.raw).
  motion_bake.py            bake everything listed in motion_table.py
  motion_bake.py strip out.jpg name[:sample] ...   stick figures, to choose takes by eye"""
import os, sys, struct, glob, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mh import NAMES, IDX, PAR
HERE = os.path.dirname(os.path.abspath(__file__)); KIM = HERE + '/../dl/kimodo/out/'; RAW = HERE + '/../dl/clips/'
OUT = HERE + '/../../Assets/ZB/Resources/Cast/motion.bytes'; N = len(NAMES); FPS = 30
F = np.diag([-1., 1, 1])

def soma_map():
    m = {'hips': 0, 'spine': 1, 'chest': 2, 'upper': 3, 'neck': 4, 'head': 6}
    for s, o, l in (('L', 11, 67), ('R', 39, 72)):
        m.update({'clav' + s: o, 'arm' + s: o + 1, 'fore' + s: o + 2, 'hand' + s: o + 3})
        for i in (1, 2, 3): m[f'thumb{i}{s}'] = o + 3 + i
        for k, f in enumerate(('index', 'mid', 'ring', 'pinky')):
            for i in (1, 2, 3): m[f'{f}{i}{s}'] = o + 8 + k * 5 + i
        m.update({'thigh' + s: l, 'shin' + s: l + 1, 'foot' + s: l + 2, 'toe' + s: l + 3})
    return m
SOMA = soma_map()

def m2q(M):
    m = M.reshape(-1, 3, 3); q = np.empty((len(m), 4)); t = np.trace(m, axis1=1, axis2=2)
    c = np.stack([m[:, 0, 0], m[:, 1, 1], m[:, 2, 2], t], 1).argmax(1)
    for i in range(3):
        k = c == i; j, l = (i + 1) % 3, (i + 2) % 3; a = m[k]
        q[k, i] = 1 + a[:, i, i] - a[:, j, j] - a[:, l, l]; q[k, j] = a[:, j, i] + a[:, i, j]; q[k, l] = a[:, l, i] + a[:, i, l]; q[k, 3] = a[:, l, j] - a[:, j, l]
    k = c == 3; a = m[k]; q[k, 0] = a[:, 2, 1] - a[:, 1, 2]; q[k, 1] = a[:, 0, 2] - a[:, 2, 0]; q[k, 2] = a[:, 1, 0] - a[:, 0, 1]; q[k, 3] = 1 + t[k]
    return (q / np.linalg.norm(q, axis=1, keepdims=True)).reshape(M.shape[:-2] + (4,))
def q2m(q):
    x, y, z, w = np.moveaxis(q, -1, 0)
    return np.stack([1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w), 2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w), 2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)], -1).reshape(q.shape[:-1] + (3, 3))
def qmul(a, b):
    ax, ay, az, aw = np.moveaxis(a, -1, 0); bx, by, bz, bw = np.moveaxis(b, -1, 0)
    return np.stack([aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz], -1)
def nlerp(a, b, t):
    s = np.sign((a * b).sum(-1, keepdims=True)); s[s == 0] = 1; q = a * (1 - t) + b * s * t; return q / np.linalg.norm(q, axis=-1, keepdims=True)
def yawq(y): return np.stack([np.zeros_like(y), np.sin(y / 2), np.zeros_like(y), np.cos(y / 2)], -1)

# a generic adult for measuring feet and hands: joint offsets in the T-pose
def dummy():
    O = np.zeros((N, 3)); f = lambda n, x, y, z: O.__setitem__(IDX[n], (x, y, z))
    f('hips', 0, 0, 0); f('spine', 0, .10, 0); f('chest', 0, .12, 0); f('upper', 0, .13, -.01); f('neck', 0, .18, 0); f('head', 0, .10, .02); f('jaw', 0, .02, .02); f('eyeL', -.03, .07, .07); f('eyeR', .03, .07, .07)
    for s, x in (('L', -1), ('R', 1)):
        f('clav' + s, .03 * x, .12, .01); f('arm' + s, .14 * x, 0, -.02); f('armT' + s, .14 * x, 0, -.02); f('fore' + s, .28 * x, 0, 0); f('foreT' + s, .13 * x, 0, 0); f('hand' + s, .26 * x, 0, 0)
        for k, g in enumerate(('index', 'mid', 'ring', 'pinky')): f(f'{g}1{s}', .09 * x, 0, .03 - .02 * k); f(f'{g}2{s}', .035 * x, 0, 0); f(f'{g}3{s}', .025 * x, 0, 0)
        f(f'thumb1{s}', .025 * x, -.015, .03); f(f'thumb2{s}', .035 * x, -.015, .015); f(f'thumb3{s}', .03 * x, 0, 0)
        f('thigh' + s, .095 * x, -.045, 0); f('shin' + s, 0, -.425, 0); f('foot' + s, 0, -.425, -.02); f('toe' + s, 0, -.055, .13)
    return O
OFF = dummy(); LEG = .85; FOOTH = .085; HIPOFF = .045

class Take:
    """pos: hips in 'leg lengths' above the ankle rest; rot: local rotations, Unity axes"""
    def __init__(s, pos, rot): s.pos = pos; s.rot = rot
    n = property(lambda s: len(s.pos))
    def cut(s, a, b): return Take(s.pos[a:b].copy(), s.rot[a:b].copy())
    def world(s):  # joint positions in metres on the generic adult
        G = np.zeros((s.n, N, 3, 3)); P = np.zeros((s.n, N, 3)); L = q2m(s.rot)
        for i in range(N):
            if PAR[i] < 0: G[:, i] = L[:, i]; P[:, i] = s.pos * LEG + [0, FOOTH + HIPOFF, 0]
            else: G[:, i] = G[:, PAR[i]] @ L[:, i]; P[:, i] = P[:, PAR[i]] + np.einsum('tij,j->ti', G[:, PAR[i]], OFF[i])
        return P, G
    def turned(s, yaw):
        q = yawq(np.array([yaw])); M = q2m(q)[0]; r = s.rot.copy(); r[:, 0] = qmul(np.repeat(q, s.n, 0), r[:, 0]); return Take(s.pos @ M.T, r)
    def heading(s):
        z = q2m(s.rot[:, 0])[:, :, 2]; return np.unwrap(np.arctan2(z[:, 0], z[:, 2]))

_foot = {}
def kimodo(name, i):
    d = np.load(KIM + name + '.npz'); P = d['posed_joints'][i] @ F; G = F @ d['global_rot_mats'][i] @ F
    D = np.tile(np.eye(3), (len(P), N, 1, 1))
    for n, j in SOMA.items(): D[:, IDX[n]] = G[:, j]
    for s in 'LR':
        D[:, IDX['armT' + s]] = D[:, IDX['arm' + s]]; D[:, IDX['foreT' + s]] = D[:, IDX['fore' + s]]
        for x in ('jaw', 'eye' + s): D[:, IDX[x]] = D[:, IDX['head']]
    L = np.stack([D[:, i] if PAR[i] < 0 else np.swapaxes(D[:, PAR[i]], -1, -2) @ D[:, i] for i in range(N)], 1)
    pos = P[:, 0].copy(); fh = .075; pos[:, 1] -= fh + .084; return Take(pos / .854, cont(m2q(L)))
def raw(name):
    b = open(RAW + name + '.raw', 'rb').read(); n, k = struct.unpack('<ii', b[:8]); a = np.frombuffer(b[8:], np.float32).reshape(n, 3 + 4 * k).astype(float)
    p = a[:, :3].copy(); p[:, 1] -= .085 + .04; return Take(p / .825, cont(a[:, 3:].reshape(n, k, 4)))
def cont(q):
    q = q / np.linalg.norm(q, axis=-1, keepdims=True)
    for t in range(1, len(q)): q[t][(q[t] * q[t - 1]).sum(-1) < 0] *= -1
    return q
def load(src):
    if src.endswith('.raw'): return raw(src[:-4])
    n, _, i = src.partition(':'); return kimodo(n, int(i or 0))

BODY = [IDX[n] for n in NAMES if not any(n.startswith(f) for f in ('thumb', 'index', 'mid', 'ring', 'pinky', 'jaw', 'eye')) and not n.startswith(('armT', 'foreT'))]
def smooth(x, w):
    k = np.hanning(w + 2)[1:-1]; k /= k.sum(); e = np.pad(x, ((w, w), (0, 0)), 'reflect', reflect_type='odd'); return np.stack([np.convolve(e[:, i], k, 'same')[w:-w] for i in range(x.shape[1])], 1)

def straighten(t, a, b):
    """Turn the take so it travels along +z between frames a and b."""
    d = t.pos[b] - t.pos[a]; return t.turned(-np.arctan2(d[0], d[2]))

def find_loop(t, lo, hi, skip=15, vmin=0.):
    P, _ = t.world(); h = t.heading(); R = P - P[:, :1] * [1, 0, 1]
    c, s = np.cos(-h), np.sin(-h); X = R.copy(); X[..., 0] = c[:, None] * R[..., 0] + s[:, None] * R[..., 2]; X[..., 2] = -s[:, None] * R[..., 0] + c[:, None] * R[..., 2]
    X = X[:, BODY]; V = np.gradient(X, axis=0) * FPS; best = (9e9, 0, 0)
    for a in range(skip, t.n - lo - 2):
        b = np.arange(a + lo, min(a + hi, t.n - 2)); 
        if len(b) == 0: continue
        e = np.linalg.norm(X[b] - X[a], axis=2).mean(1) + .12 * np.linalg.norm(V[b] - V[a], axis=2).mean(1) + .10 * np.abs((h[b] - h[a] + np.pi) % (2 * np.pi) - np.pi)
        e *= 1 + .25 * (1 - (b - a) / hi); d = t.pos[b] - t.pos[a]; e = e + 3 * np.clip(vmin - np.hypot(d[:, 0], d[:, 2]) / (b - a) * FPS * LEG, 0, None) / max(vmin, .1); k = e.argmin()
        if e[k] < best[0]: best = (e[k], a, int(b[k]))
    return best

def loop(t, a, b, blend=12, travel=True):
    """In-place seamless cycle from frames a..b; returns the take and its speed in leg lengths per second."""
    blend = min(blend, a, (b - a) // 2); t = straighten(t, a, b) if travel else t.turned(-t.heading()[a:b].mean()); n = b - a
    drift = (t.heading()[b] - t.heading()[a]) if travel else 0
    c = t.cut(a, b); v = (t.pos[b] - t.pos[a]) / n; s = np.arange(n)[:, None]
    # take out the travel and any slow turning, then fade the tail into what came before the start
    pre = t.cut(a - blend, a); k = np.arange(-blend, 0)[:, None]
    c.pos = c.pos - v * s * [1, 0, 1] - t.pos[a] * [1, 0, 1]; pre.pos = pre.pos - v * k * [1, 0, 1] - t.pos[a] * [1, 0, 1]
    if abs(drift) > .01:
        y = -drift * (np.arange(n) / n - .5); c.rot[:, 0] = qmul(yawq(y), c.rot[:, 0]); y = -drift * (k[:, 0] / n + .5 * np.sign(1)); pre.rot[:, 0] = qmul(yawq(-drift * (k[:, 0] / n - .5) - drift), pre.rot[:, 0]) if False else qmul(yawq(-drift * (k[:, 0] / n - .5)), pre.rot[:, 0])
    w = (np.arange(1, blend + 1) / (blend + 1)); w = w * w * (3 - 2 * w)
    c.pos[n - blend:] = c.pos[n - blend:] * (1 - w[:, None]) + pre.pos * w[:, None]
    c.rot[n - blend:] = nlerp(c.rot[n - blend:], pre.rot, w[:, None, None]); c.rot = cont(c.rot)
    c.pos[:, [0, 2]] -= c.pos[:, [0, 2]].mean(0); return c, float(np.hypot(v[0], v[2]) * FPS)

def contacts(t, speed):
    P, _ = t.world(); o = np.zeros((t.n, 2))
    for k, s in enumerate('LR'):
        for j in ('foot', 'toe'):
            p = P[:, IDX[j + s]]; v = np.gradient(p, axis=0) * FPS; v[:, 2] += speed * LEG; low = p[:, 1] < (.16 if j == 'foot' else .075)
            o[:, k] = np.maximum(o[:, k], low & (np.hypot(v[:, 0], v[:, 2]) < .45 + .18 * speed * LEG))
    return o

def handspeed(t, bones=('handR', 'handL')):
    P, _ = t.world(); C = P[:, IDX['chest']]   # only counts while the hand is out in front
    v = np.max([np.linalg.norm(np.gradient(P[:, IDX[b]] - C * [1, 0, 1], axis=0), axis=1) * FPS * np.clip((P[:, IDX[b], 2] - C[:, 2] - .12) / .3, 0, 1) for b in bones], 0); return np.convolve(v, np.ones(3) / 3, 'same')

def strip(out, items, cols=14, S=100):
    from PIL import Image, ImageDraw
    im = Image.new('RGB', (cols * S + 90, len(items) * S), (24, 24, 28)); d = ImageDraw.Draw(im)
    for r, it in enumerate(items):
        t = it[1] if isinstance(it, tuple) else load(it); nm = it[0] if isinstance(it, tuple) else it; t = t.turned(-t.heading()[:5].mean()); P, _ = t.world()
        d.text((2, r * S + 4), nm.replace('HumanM@', '')[:14], fill='yellow'); d.text((2, r * S + 18), '%.1fs' % (t.n / FPS), fill='gray')
        for c in range(cols):
            f = int(c * (t.n - 1) / (cols - 1)); p = P[f] - P[f, 0] * [1, 0, 1]; a = np.radians(50); q = np.stack([p[:, 0] * np.cos(a) + p[:, 2] * np.sin(a), p[:, 1]], 1) * S * .5
            X = lambda i: (90 + c * S + S / 2 + q[i, 0], (r + 1) * S - 6 - q[i, 1])
            for i in range(1, N):
                if NAMES[i][:3] in ('eye', 'jaw'): continue
                d.line([X(PAR[i]), X(i)], fill=(255, 120, 90) if NAMES[i][-1] == 'R' else (110, 170, 255) if NAMES[i][-1] == 'L' else (230, 230, 230), width=2)
            h = X(IDX['head']); d.ellipse([h[0] - 4, h[1] - 10, h[0] + 5, h[1] - 1], fill=(230, 230, 230))
    im.save(out, quality=88)

def bake():
    from motion_table import TABLE
    ranked = {}; out = []; os.makedirs(os.path.dirname(OUT), exist_ok=True)
    for name, kind, src, o in TABLE:
        base = src.replace('*', ':').split(':')[0]
        if not (os.path.exists(KIM + base + '.npz') or os.path.exists(RAW + src[:-4] + '.raw')): print('missing', name, src); continue
        sp = 0; hit = 0
        if '*' in src:   # "take*1": of the four samples, the one with the second cleanest loop
            n0, r = src.split('*'); a = (int(o.get('lo', 1.0) * FPS), int(o.get('hi', 5) * FPS)); key = (n0, a, o.get('min', .3))
            if key not in ranked: ranked[key] = sorted(range(4), key=lambda i: find_loop(load(f'{n0}:{i}'), *a, vmin=o.get('min', .3) if kind == 'walk' else 0)[0])
            src = f'{n0}:{ranked[key][int(r)]}'
        t = load(src)
        if o.get('mirror'): t = mirror(t)
        if kind == 'walk':   # find the best cycle
            e, a, b = find_loop(t, int(o.get('lo', 1.0) * FPS), int(o.get('hi', 5) * FPS), vmin=o.get('min', .3)); t, sp = loop(t, a, b); print('%-12s %-18s loop err %.3f  %.1fs  speed %.2f' % (name, src, e, t.n / FPS, sp * LEG))
        elif kind == 'idle':
            e, a, b = find_loop(t, int(o.get('lo', 3) * FPS), 210); t, _ = loop(t, a, b, 20, False); print('%-12s %-18s loop err %.3f  %.1fs' % (name, src, e, t.n / FPS))
        elif kind == 'cycle':  # a store clip that already loops: first and last frame are the same
            t = t.cut(0, t.n - 1); t.pos[:, [0, 2]] -= t.pos[:, [0, 2]].mean(0); sp = rmspeed(o['rm'], t.n) if 'rm' in o else o.get('speed', 0) / LEG
        else:  # one-shot
            a = int(o.get('a', 0) * FPS); b = int(o.get('b', t.n / FPS) * FPS); y = np.radians(o['yaw']) if 'yaw' in o else t.heading()[a:b].mean() if o.get('square') else t.heading()[a:a + 3].mean(); t = t.turned(-y).cut(a, b)
            t.pos[:, [0, 2]] -= t.pos[0, [0, 2]]
            keep = o.get('travel', 0.); xz = t.pos[:, [0, 2]]; sm = smooth(xz, 15) if t.n > 20 else xz; t.pos[:, [0, 2]] = xz - sm * (1 - keep)
            if kind == 'hit': v = handspeed(t, o.get('bones', ('handR', 'handL'))); lo = int(.1 * t.n); hit = (lo + v[lo:int(.9 * t.n)].argmax()) / FPS; hit = o.get('at', hit)
            print('%-12s %-18s %.2fs %s' % (name, src, t.n / FPS, 'contact %.2f' % hit if hit else ''))
        out.append((name, kind in ('walk', 'idle', 'cycle'), sp, hit, t, contacts(t, sp)))
    with open(OUT, 'wb') as f:
        f.write(struct.pack('<4sii', b'ZBMO', N, len(out)))
        for n, lp, sp, hit, t, c in out:
            f.write(struct.pack('<24siiff', n.encode(), t.n, int(lp), sp, hit)); h = np.concatenate([t.pos, (c[:, 0] + 2 * c[:, 1])[:, None]], 1).astype('<f4'); f.write(h.tobytes()); f.write((np.clip(t.rot, -1, 1) * 32767).round().astype('<i2').tobytes())
    print('baked', len(out), os.path.getsize(OUT) // 1024, 'KB'); return out

def rmspeed(src, n):  # the root-motion twin of a store clip says how fast it travels
    if not os.path.exists(RAW + src[:-4] + '.raw'): print('no root motion', src); return 0
    r = raw(src[:-4]); d = r.pos[-1] - r.pos[0]; return float(np.hypot(d[0], d[2]) / (r.n - 1) * FPS)

def mirror(t):
    m = np.array([IDX[n[:-1] + ('R' if n[-1] == 'L' else 'L')] if n[-1] in 'LR' and n[:-1] + ('R' if n[-1] == 'L' else 'L') in IDX else IDX[n] for n in NAMES])
    r = t.rot[:, m].copy(); r[..., 1] *= -1; r[..., 2] *= -1; return Take(t.pos * [-1, 1, 1], r)

if __name__ == '__main__':
    if len(sys.argv) > 1 and sys.argv[1] == 'strip': strip(sys.argv[2], sys.argv[3:])
    else: bake()
