# Turns saved gas grids into flipbook sheets, by adding up light straight through the box.
#   python flip.py <kind> <grid folder> <out folder> [tile size]
# <kind>_a: R lit from the right, G lit from the left, B lit from above, A how solid
# <kind>_b: R lit from below, G lit from behind, B lit from the front, A heat (what glows)
import sys, os, glob, numpy as np
from PIL import Image
from scipy.ndimage import zoom, gaussian_filter
kind, src, out = sys.argv[1:4]; S = int(sys.argv[4]) if len(sys.argv) > 4 else 256
# frames used, loop crossfade, smoke thickness, heat gain, window of the box shown: centre x, bottom z, size (metres of the short side)
if kind == 'flash':   # four forms, eight moments: seen from the side (upper half) and head on (lower half)
    A = np.zeros((S * 8, S * 8), np.float32)
    for v in range(4):
        for t in range(8):
            f = np.load('%s%d/f%03d.npz' % (src, v, t + 2))['f'].astype(np.float32) / 120; e = np.clip(f, 0, 1.2) ** 1.5; side = np.flipud(e.sum(1)); head = np.flipud(e[:, :, :].sum(2)); h, w = side.shape
            a = zoom(side, S / w, order=1); y = (S - a.shape[0]) // 2; A[v * S + y:v * S + y + a.shape[0], t * S:t * S + S] = a[:, :S]; b = zoom(head, S / h, order=1)[:S, :S]; A[(v + 4) * S:(v + 4) * S + S, t * S:t * S + S] = b
    for k in range(8): A[k * S:k * S + S] /= max(np.percentile(A[k * S:k * S + S, S:S * 4], 99.8), 1e-4)
    os.makedirs(out, exist_ok=True); A = np.clip(A, 0, 1); im = Image.fromarray((np.sqrt(A) * 255).astype(np.uint8)); im.save(out + '/flash_k.png'); im.resize((1280, 1280)).save(out + '/view_flash.jpg'); sys.exit()
P = {'fire':  dict(a=60, n=64, fade=6, k=3.0, h=1.0),
     'lick':  dict(a=3.5, n=64, fade=0, k=2.2, h=1.0, step=.34, win=(2.7, 2.7)),   # the fire of the blast seen closer: run it on the blast grids
     'blast': dict(a=2,  n=64, fade=0, k=7.0, h=1.0, step=1.45),
     'puff':  dict(a=2,  n=64, fade=0, k=2.6, h=0, step=1.36),
     'plume': dict(a=100, n=64, fade=6, k=4.0, h=0)}[kind]
box = {'fire': (1.5, 1.1, 1.7), 'lick': (4.2, 4.2, 4.6), 'blast': (4.2, 4.2, 4.6), 'puff': (2.4, 2.4, 2.4), 'plume': (2.2, 2.2, 4.4)}[kind]

def load(i):
    j = int(i); t = i - j
    if t > .01: a, b = load(j), load(j + 1); return a[0] * (1 - t) + b[0] * t, a[1] * (1 - t) + b[1] * t
    z = np.load(src + '/f%03d.npz' % j); d, f = z['d'].astype(np.float32) / 60, z['f'].astype(np.float32) / 120
    if 'win' in P: w, h = P['win']; m = (d.shape[2] - int(w / box[0] * d.shape[2])) // 2; n = int(h / box[2] * d.shape[0]); d, f = d[:n, :, m:d.shape[2] - m], f[:n, :, m:d.shape[2] - m]
    return d, f
def through(d, axis, k, rev):
    a = np.flip(d, axis) if rev else d; c = np.cumsum(a, axis) - a * .5; c = np.flip(c, axis) if rev else c; s = c * k
    return .62 * np.exp(-s) + .28 * np.exp(-s * .33) + .10 * np.exp(-s * .08)   # light that bounced around inside gets further
def draw(i):
    d, f = load(i); dx = (P['win'][1] if 'win' in P else box[2]) / d.shape[0]; k = P['k'] * dx
    if kind in ('fire', 'lick'): d = d * 1.0
    # axes z, y, x. The eye looks along +y.
    front = np.cumsum(d, 1) - d * .5; w = np.exp(-front * k) * (1 - np.exp(-d * k)); al = w.sum(1); e = np.maximum(al, 1e-4)
    L = [through(d, 2, k, True), through(d, 2, k, False), through(d, 0, k, True), through(d, 0, k, False), through(d, 1, k, True), through(d, 1, k, False)]
    maps = [(w * l).sum(1) / e for l in L]
    heat = (np.exp(-front * k * .8) * np.clip(f, 0, 1.2) ** 1.6).sum(1) * dx
    return [np.flipud(m) for m in maps + [al, heat]]
def frame(j):
    return draw(P['a'] + j * P['step'] if 'win' in P else P['a'] + int(round(j * P.get('step', 1))))
N = P['n']; fr = []
for j in range(N):
    m = frame(j)
    if P['fade'] and j >= N - P['fade']:   # ease the end into what came before the start, so the loop has no jump
        t = (j - (N - P['fade']) + 1) / (P['fade'] + 1); q = draw(P['a'] - (N - j)); m = [x * (1 - t) + y * t for x, y in zip(m, q)]
    fr.append(m)
hmax = max(np.percentile(m[7], 99.7) for m in fr) if P['h'] else 1; print(kind, 'heat', round(float(hmax), 3), 'solid', round(float(max(m[6].max() for m in fr)), 2))
a = np.zeros((S * 8, S * 8, 4), np.float32); b = a.copy()
for j, m in enumerate(fr):
    h, w = m[0].shape; s = S / h; pad = np.zeros((8, S, S), np.float32)
    im = np.stack([zoom(x, s, order=1) for x in m]); hh, ww = im.shape[1:]
    if ww > S: im = im[:, :, (ww - S) // 2:(ww - S) // 2 + S]; ww = S
    pad[:, :min(hh, S), (S - ww) // 2:(S - ww) // 2 + ww] = im[:, :S]
    ed = np.clip(np.minimum.reduce([np.arange(S), np.arange(S)[::-1]]) / (S * (.24 if kind == 'lick' else .06)), 0, 1); ed = np.minimum.outer(np.where(np.arange(S) > S / 2, 1, ed), ed); ed = ed * ed * (3 - 2 * ed)
    y, x = (j // 8) * S, (j % 8) * S
    r, l, t, bo, bk, ft, al, he = pad; al = al * ed; he = np.clip(he / max(hmax, 1e-4), 0, 1.6) * ed
    a[y:y + S, x:x + S] = np.stack([r, l, t, al], -1); b[y:y + S, x:x + S] = np.stack([bo, bk, ft, np.sqrt(np.clip(he, 0, 1))], -1)
os.makedirs(out, exist_ok=True)
for n, x in (('a', a), ('b', b)): Image.fromarray((np.clip(x, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(out + '/%s_%s_k.png' % (kind, n))
# a quick look: heat and solid
h = b[..., 3] ** 2; pv = np.stack([np.clip(h * 2.4, 0, 1), np.clip(h * 1.1 - .05, 0, 1), np.clip(h - .55, 0, 1)], -1) + (a[..., 3:4] * (.5 * a[..., 2:3] + .3 * a[..., 0:1]))
Image.fromarray((np.clip(pv, 0, 1) * 255).astype(np.uint8)).resize((1280, 1280)).save(out + '/view_%s.jpg' % kind)
