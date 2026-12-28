# Paints the marks effects leave behind, and blood in flight. Everything is drawn from shapes and noise; no photographs.
#   python marks.py <out folder> [blood|holes|spurt|flash ...]
# blood_*  4 x 4: row 0 thrown forward (toward +x), row 1 burst, row 2 pools, row 3 drops, drag, sole, runs down a wall
# holes_*  4 x 4: see HOLES below
# spurt    8 x 8: eight throws (rows), eight moments (columns): rg slope, b thickness, a cover
import sys, os, math, numpy as np
from PIL import Image
from scipy.spatial import cKDTree
from scipy.ndimage import gaussian_filter, map_coordinates, zoom
out = sys.argv[1]; todo = sys.argv[2:] or ['blood', 'holes', 'spurt']; os.makedirs(out, exist_ok=True)
S = 512; Y, X = (np.mgrid[0:S, 0:S] + .5) / S; Y = 1 - Y       # x right, y up, 0..1

def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def noise(r, size, n=4, sx=1, sy=1):
    """Smooth noise about 0, with n finer layers."""
    v = 0; a = 1; t = 0
    for i in range(n): v = v + a * _n1(r, size / 2 ** i, sx, sy); t += a * a; a *= .55
    return v / math.sqrt(t)
def _n1(r, s, sx, sy):
    q = gaussian_filter(r.randn(S + 0, S), (max(s * S * sy, .6), max(s * S * sx, .6)), mode='wrap'); return q / q.std()
def slope(h, k): gy, gx = np.gradient(h); n = np.stack([-gx * k, gy * k, np.ones_like(h)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True)
class Drops:
    """Adds many small round or stretched drops to one height field."""
    def __init__(s, n=S): s.n = n; s.h = np.zeros((n, n), np.float32)
    def add(s, x, y, r, ax=1, ay=0, stretch=1, h=1, tail=0):
        n = s.n; R = r * max(1, stretch) * (1 + tail) * 1.3; x0, x1 = int(max(0, (x - R) * n)), int(min(n, (x + R) * n + 2)); y0, y1 = int(max(0, (1 - y - R) * n)), int(min(n, (1 - y + R) * n + 2))
        if x1 <= x0 or y1 <= y0: return
        yy, xx = np.mgrid[y0:y1, x0:x1]; dx = (xx + .5) / n - x; dy = 1 - (yy + .5) / n - y; u = dx * ax + dy * ay; v = -dx * ay + dy * ax
        if tail: k = np.clip(u / (r * stretch), -1 - tail, 1); v = v / np.where(k < 0, np.clip(1 + k / (1 + tail), .04, 1), 1); u = np.where(u < 0, u / (1 + tail), u)   # a comma: fat in front, thin behind
        q = (u / (r * stretch)) ** 2 + (v / r) ** 2; d = np.clip(1 - q, 0, 1); s.h[y0:y1, x0:x1] = np.maximum(s.h[y0:y1, x0:x1], (h * np.sqrt(d)).astype(np.float32) * min(1, r * n / 1.2))
def atlas(name, tiles, normal=3.0):
    d = np.zeros((S * 4, S * 4, 4), np.float32); n = np.zeros((S * 4, S * 4, 3), np.float32); n[..., 2] = 1; k = np.zeros((S * 4, S * 4, 4), np.float32); k[..., 1] = 1
    for i, t in enumerate(tiles):
        if t is None: continue
        c, a, h, m, sm = t; y, x = (i // 4) * S, (i % 4) * S; e = np.minimum(np.minimum(X, 1 - X), np.minimum(Y, 1 - Y)); a = a * ss(0, .02, e); d[y:y + S, x:x + S] = np.dstack([c, a]); n[y:y + S, x:x + S] = slope(h * S, normal / 1); k[y:y + S, x:x + S] = np.dstack([m * np.ones_like(a), np.ones_like(a), np.ones_like(a), sm * np.ones_like(a)])
    srgb = lambda v: np.where(v <= .0031308, v * 12.92, 1.055 * np.clip(v, 1e-6, 1) ** (1 / 2.4) - .055)
    save(name + '_d', np.dstack([srgb(d[..., :3]), d[..., 3]])); save(name + '_n', n * .5 + .5); save(name + '_k', k)
    pv = srgb(np.array([.09, .088, .085]) * (1 - d[..., 3:4]) + d[..., :3] * d[..., 3:4] * (.7 + .5 * np.clip(n @ np.array([-.45, .6, .66]), 0, 1)[..., None]) + .35 * d[..., 3:4] * k[..., 3:4] ** 3 * np.clip(n @ np.array([-.35, .5, .79]), 0, 1)[..., None] ** 40); Image.fromarray((np.clip(pv, 0, 1) * 255).astype('u1')).resize((1280, 1280)).save(out + '/view_%s.jpg' % name)
def save(n, a): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('u1')).save(out + '/%s.png' % n)

# ---------------------------------------------------------------- blood
def blood_look(h, r, rim=0):
    """Height to colour: thin smears are brown-red and let the ground through, thick blood is nearly black."""
    h = np.clip(h, 0, 1); a = ss(.03, .20, h); t = ss(.15, .85, h); g = noise(r, .02, 3) * .5
    c = np.stack([.135 - .100 * t, .0095 - .0080 * t, .0070 - .0058 * t], -1) * (1 + .18 * g)[..., None]; c = c * (1 - .45 * rim)[..., None] if np.ndim(rim) else c
    return c, a * (.80 + .18 * t), gaussian_filter(h, 1.2) * .012, 0, .52 + .40 * t
def thrown(seed, spread, n, heavy):
    r = np.random.RandomState(seed); D = Drops()
    for i in range(n):
        d = min(.82, .02 + abs(r.randn()) ** 1.25 * .30); an = r.randn() * spread * (.55 + d); x, y = .13 + d * math.cos(an), .5 + d * math.sin(an); rr = (.0022 + .017 * r.rand() ** 4.2) * (1.25 - d * .7) * heavy; D.add(x, y, rr, math.cos(an), math.sin(an), 1 + r.rand() * 2.6 * (d + .3), .35 + .6 * r.rand() ** .5, tail=r.rand() * 1.6 * (d > .1))
    for i in range(int(6 * heavy)):   # a few long throws with beads along them
        an = r.randn() * spread * .5; L = r.uniform(.3, .75)
        for j in range(26): q = j / 26 * L; D.add(.13 + q * math.cos(an), .5 + q * math.sin(an) + .004 * math.sin(j), (.0085 * (1 - j / 30) ** 1.4 + .0010) * r.uniform(.5, 1.25), math.cos(an), math.sin(an), r.uniform(1.4, 3), .7)
    core = ss(.085, .0, np.hypot((X - .145) / 1.35, Y - .5) + noise(r, .03) * .014) * .85; h = np.maximum(D.h, core * (.55 + .45 * ss(-.3, .8, noise(r, .015)))); return blood_look(h, r)
def burst(seed, n, core_r, mist=0):
    r = np.random.RandomState(seed); D = Drops(); lobes = r.rand(7) * 6.28
    for i in range(n):
        an = lobes[r.randint(7)] + r.randn() * .28 if r.rand() < .6 else r.rand() * 6.283; d = core_r * .8 + abs(r.randn()) ** 1.2 * .15; d = min(d, .47); rr = (.0020 + .015 * r.rand() ** 4.5) * (1.3 - d * 1.3); D.add(.5 + d * math.cos(an), .5 + d * math.sin(an), rr, math.cos(an), math.sin(an), 1 + r.rand() * 3.2 * d * 2, .35 + .6 * r.rand() ** .5, tail=r.rand() * 1.4)
    for a in lobes:
        for j in range(18): d = core_r * .7 + j / 18 * r.uniform(.05, .20); D.add(.5 + d * math.cos(a), .5 + d * math.sin(a), .012 * (1 - j / 19) ** 1.2 + .0012, math.cos(a), math.sin(a), 2, .8)
    an = np.arctan2(Y - .5, X - .5); d = np.hypot(X - .5, Y - .5) + noise(r, .05, 4) * .020 + sum(.010 * np.cos((an - a)) ** 9 * -1 for a in lobes); core = ss(core_r, core_r * .55, d) * (.70 + .3 * ss(-.8, .6, noise(r, .04))); return blood_look(np.maximum(D.h, core), r)
def pool(seed, r0):
    r = np.random.RandomState(seed); w = noise(r, .10, 2) * .050 + noise(r, .04, 3) * .016; d = np.hypot((X - .5) * r.uniform(.85, 1.2), Y - .5) + w; h = ss(r0, r0 - .055, d); inner = ss(r0 - .02, r0 - .12, d); D = Drops()
    for i in range(40): a = r.rand() * 6.283; q = r0 + abs(r.randn()) * .06; D.add(.5 + q * math.cos(a), .5 + q * math.sin(a), .0025 + .010 * r.rand() ** 3, h=.6)
    h = np.maximum(h * (.62 + .38 * inner), D.h); c, a, hh, m, s = blood_look(h, r); rim = ss(.05, .3, h) * ss(.75, .35, h); c = c * (1 - .35 * rim)[..., None]; return c, np.maximum(a * ss(.02, .12, h), 0), gaussian_filter(ss(0, .5, h), 5) * .030 + noise(r, .03, 2) * .00012, 0, .60 + .36 * inner
def drops(seed):
    r = np.random.RandomState(seed); D = Drops(); [D.add(r.uniform(.06, .94), r.uniform(.06, .94), .0030 + .020 * r.rand() ** 4, 1, 0, 1 + r.rand() * .3, .4 + .6 * r.rand()) for i in range(70)]; return blood_look(D.h, r)
def drag(seed):
    r = np.random.RandomState(seed); w = .5 + noise(r, .25, 1, 1, .02) * .03; s = noise(r, .006, 3, 26, 1); body = ss(.24, .12, np.abs(Y - w)) * ss(.02, .10, X) * ss(.99, .50, X); h = body * np.clip(.42 + s * .24 - X * .22 + noise(r, .06) * .10, 0, 1); return blood_look(h, r)
def sole(seed):
    r = np.random.RandomState(seed); x, y = X - .5, Y - .5; front = ((y - .13) / .23) ** 2 + ((x - .012) / (.105 - .02 * y)) ** 2; heel = ((y + .27) / .125) ** 2 + (x / .078) ** 2; arch = (np.abs(x + .012) < .048) & (y > -.2) & (y < 0); m = np.maximum(ss(1.05, .85, front), ss(1.05, .82, heel)) + arch * .0
    lug = (np.sin((y + np.abs(x) * .55) * 150) > -.25) * 1.; lug = gaussian_filter(lug, 1.2); ring = np.maximum(ss(.62, .80, front) * ss(1.05, .9, front), ss(.55, .8, heel) * ss(1.05, .9, heel)); ink = np.clip(.62 + noise(r, .05) * .35, 0, 1); return blood_look(m * np.maximum(lug, ring) * ink * .55, r)
def runs(seed):
    r = np.random.RandomState(seed); D = Drops(); top = .84
    for i in range(16):
        x = .5 + r.randn() * .13; L = r.uniform(.12, .70) * (1 - abs(x - .5) * 1.4); w = r.uniform(.0028, .0075); px = x; n = int(L * 260); y0 = top - r.rand() * .16
        for j in range(n): px += r.randn() * .00055; D.add(px, y0 - j / 260, w * (1 - .35 * j / n), h=.62)
        D.add(px, y0 - L, w * 1.75, 0, 1, 1.5, .95)
    for i in range(150): D.add(.5 + r.randn() * .16, top - .07 + r.randn() * .075, .0020 + .013 * r.rand() ** 4, h=.4 + .5 * r.rand())
    core = ss(.17, .03, np.hypot((X - .5) * .9, (Y - top + .07) * 1.7) + noise(r, .04) * .022) * .9; return blood_look(np.maximum(D.h, core), r)
def blood(): atlas('blood', [thrown(3, .16, 520, 1.0), thrown(5, .27, 700, 1.0), thrown(8, .10, 330, .85), thrown(13, .36, 460, 1.25), burst(21, 420, .12), burst(22, 620, .085), burst(23, 300, .16), burst(24, 760, .05), pool(31, .36), pool(32, .33), pool(33, .37), pool(34, .31), drops(41), drag(42), sole(43), runs(44)], 7)

# ---------------------------------------------------------------- holes, burns, frost
def worley(r, n, jitter=1):
    p = r.rand(n, 2) * 1.2 - .1; w = noise(r, .05, 3) * .012; d = cKDTree(p).query(np.stack([X + w, Y - w], -1).reshape(-1, 2), 2)[0]; return d[:, 0].reshape(S, S), (d[:, 1] - d[:, 0]).reshape(S, S)
def rays(r, n, x0=.5, y0=.5, L=(.15, .45), w=.0022, wob=.25):
    """Cracks running out from a point."""
    m = np.zeros((S, S), np.float32)
    for i in range(n):
        a = i / n * 6.283 + r.uniform(-.25, .25); x, y = x0, y0; q = r.uniform(*L); k = 0
        while k < q: x += math.cos(a) * .002; y += math.sin(a) * .002; a += r.randn() * wob * .1; k += .002; ww = w * (1 - k / q) + .0006; ix, iy = int(x * S), int((1 - y) * S); e = max(1, int(ww * S)); m[max(0, iy - e):iy + e, max(0, ix - e):ix + e] = np.maximum(m[max(0, iy - e):iy + e, max(0, ix - e):ix + e], 1 - .7 * k / q)
    return gaussian_filter(m, .7)
def chip(seed, R, inside, halo, haloA, crack, deep=.05, rough=.5):
    """A round knocked a piece out: jagged bowl, broken lip, cracks, pale dust thrown round it."""
    r = np.random.RandomState(seed); an = np.arctan2(Y - .5, X - .5); d = np.hypot(X - .5, Y - .5); jag = noise(r, .035, 4) * .028 * (R / .1) + .012 * np.sign(np.sin(an * 5 + seed)) * np.abs(np.sin(an * 5 + seed)) ** .5 * (R / .1); q = d + jag; bowl = ss(R, R * .62, q); core = ss(R * .34, R * .16, d + noise(r, .02) * .006)
    ck = rays(r, crack, L=(R * 1.0, R * 2.9)) if crack else np.zeros((S, S)); g = noise(r, .012, 3); dust = ss(R * 3.8, R * .9, d + noise(r, .09) * .06) * (.55 + .25 * noise(r, .02)) * haloA; dust = np.clip(dust, 0, 1)
    c = np.asarray(halo)[None, None] * (1 + .12 * g[..., None]); c = c * (1 - bowl[..., None]) + np.asarray(inside)[None, None] * (1 + rough * .5 * g[..., None]) * bowl[..., None]; lip = ss(R * 1.18, R, q) * ss(R * .82, R, q); c = c * (1 + .5 * lip[..., None]); dk = np.clip(core * .96 + ck * .85 * (1 - bowl), 0, 1)[..., None]; c = c * (1 - dk) + .004 * dk
    h = -deep * bowl - deep * .8 * core + g * .0035 * bowl + lip * .008 - ck * .010; return np.clip(c, 0, 1), np.clip(np.maximum(np.maximum(bowl, dust), ck), 0, 1), gaussian_filter(h, .8) * .55, 0, .12 + .05 * bowl
def wood(seed):
    r = np.random.RandomState(seed); f = noise(r, .004, 3, 1, 30); x, y = (X - .5) / .055, (Y - .5) / .19; q = np.sqrt(x * x + y * y) + f * .16; bowl = ss(1, .72, q); core = ss(.42, .25, np.hypot((X - .5) / .055, (Y - .5) / .07) + f * .06); spl = ss(.35, .9, f) * ss(1.9, .7, np.hypot((X - .5) / .075, (Y - .5) / .20)); a = np.clip(np.maximum(bowl, spl), 0, 1)
    c = np.array([.44, .27, .125]) * (1 + .30 * f[..., None]) * (1 - .92 * core[..., None]); return np.clip(c, 0, 1), a, gaussian_filter(-.030 * bowl - .05 * core + f * .006 * a, .8) * .6, 0, .18
def metal(seed):
    r = np.random.RandomState(seed); d = np.hypot(X - .5, Y - .5); an = np.arctan2(Y - .5, X - .5); q = d + noise(r, .03) * .004; core = ss(.050, .040, q); ring = ss(.092, .070, q + noise(r, .02) * .006); chip_ = ss(.155, .09, d + noise(r, .03, 4) * .035); a = np.clip(np.maximum(ring, chip_ * .9), 0, 1); s = noise(r, .004, 2)
    c = np.array([.52, .51, .49]) * (1 + .12 * s[..., None]); c = c * (1 - .5 * (chip_ * (1 - ring))[..., None]); c = c * (1 - core[..., None]) + .006 * core[..., None]; h = -.045 * ss(.115, .03, d) - .05 * core + .010 * ss(.070, .055, q) * ss(.040, .052, q); return np.clip(c, 0, 1), a, h * .7, .92 * (1 - core), .62 - .3 * core
def glass(seed):
    r = np.random.RandomState(seed); d = np.hypot(X - .5, Y - .5); an = np.arctan2(Y - .5, X - .5); c1 = rays(r, 19, L=(.20, .48), w=.0016, wob=.10); rings = np.zeros((S, S))
    for R in (.075, .13, .20, .30): seg = ss(.2, .5, noise(np.random.RandomState(seed + int(R * 100)), .10, 1)); rings = np.maximum(rings, ss(.0032, .0008, np.abs(d + noise(r, .06, 2) * .006 - R)) * seg)
    hole = ss(.036, .030, d + noise(r, .02) * .006); frost = ss(.10, .03, d + noise(r, .02) * .014) * .75; a = np.clip(c1 * .85 + rings * .8 + frost + ss(.46, .05, d) * .06, 0, 1); a = np.maximum(a, hole); c = np.ones((S, S, 3)) * np.array([.58, .64, .66]) * (1 - hole[..., None]) + .004 * hole[..., None]; return c, a, (c1 + rings) * .010 - hole * .04, 0, .55
def scorch(seed, R):
    r = np.random.RandomState(seed); an = np.arctan2(Y - .5, X - .5); d = np.hypot(X - .5, Y - .5); q = np.random.RandomState(seed + 1); st = map_coordinates(gaussian_filter(q.randn(64, 720), (3, 2.2), mode='wrap') * 5, [np.clip(d * 90, 0, 63), (an / 6.2832 + .5) * 719], order=1, mode='wrap'); s = d - st * .055 * ss(.04, .3, d) + noise(r, .06) * .018; a = ss(R, R * .28, s) * (.86 + .12 * noise(r, .01)); ash = ss(R * .42, R * .1, s + noise(r, .03) * .03)
    c = np.array([.010, .009, .0085]) * (1 - ash[..., None]) + np.array([.060, .056, .052]) * (1 + .4 * noise(r, .008)[..., None]) * ash[..., None]; return np.clip(c, 0, 1), np.clip(a, 0, 1) * .96, -.012 * ash + noise(r, .008) * .0015 * a, 0, .10
def char(seed):
    r = np.random.RandomState(seed); d = np.hypot(X - .5, Y - .5) + noise(r, .10, 4) * .065; a = ss(.46, .20, d) * np.clip(.75 + noise(r, .03, 3) * .25, 0, 1); e = worley(r, 420)[1]; ck = ss(.010, .002, e) * ss(.30, .15, d); c = np.array([.012, .010, .009]) * (1 + .6 * noise(r, .02)[..., None]) + np.array([.05, .045, .04]) * ss(.6, 1.4, noise(r, .012))[..., None]; return np.clip(c, 0, 1), np.clip(a, 0, 1), -ck * .006 + noise(r, .01) * .001, 0, .14
def frost(seed):
    r = np.random.RandomState(seed); D = Drops(); 
    def fern(x, y, a, L, w, k):
        n = int(L / .006)
        for i in range(n):
            t = i / max(n, 1); D.add(x, y, w * (1 - t * .8), math.cos(a), math.sin(a), 2, .4 + .5 * (1 - t)); x += math.cos(a) * .006; y += math.sin(a) * .006; a += r.randn() * .035
            if k and i % 4 == 2: s = 1 if (i // 4) % 2 else -1; fern(x, y, a + s * 1.0, L * .42 * (1 - t) + .012, w * .6, k - 1)
    for i in range(17): fern(.5, .5, i * .3696 + r.randn() * .1, r.uniform(.26, .46), .0044, 2)
    d = np.hypot(X - .5, Y - .5); g = noise(r, .006, 3); rime = ss(.44, .08, d + noise(r, .07) * .05) * np.clip(.50 + .20 * g, 0, 1); a = np.clip(np.maximum(D.h * 1.1, rime), 0, 1); return np.ones((S, S, 3)) * np.array([.60, .70, .78]) * (.80 + .25 * a[..., None]), a * .92, D.h * .0035 + g * .0004 * rime, 0, .55 + .2 * D.h
def slash(seed):
    r = np.random.RandomState(seed); w = .5 + (X - .5) ** 2 * .10 + noise(r, .10, 2) * .003; k = ss(.03, .20, X) * ss(.98, .75, X); e = np.abs(Y - w); cut_ = ss(.0065, .0025, e / np.clip(k, .05, 1)); sp = ss(.030, .004, e / np.clip(k, .05, 1) + noise(r, .008, 3, 3, 1) * .006); c = np.array([.38, .36, .33]) * (1 + .2 * noise(r, .01)[..., None]) * (1 - .95 * cut_[..., None]); return np.clip(c, 0, 1), np.clip(np.maximum(cut_, sp * .8), 0, 1) * (k > .02), -cut_ * .030 - sp * .006, 0, .25
def forked(seed):
    r = np.random.RandomState(seed); D = Drops()
    def go(x, y, a, L, w):
        while L > 0 and w > .0006:
            a2 = a + r.randn() * .5; x += math.cos(a2) * .008; y += math.sin(a2) * .008; L -= .008; D.add(x, y, w, math.cos(a2), math.sin(a2), 1.6, 1); w *= .985
            if r.rand() < .16: go(x, y, a + r.choice([-1, 1]) * r.uniform(.4, 1.0), L * .6, w * .6)
    for i in range(11): go(.5, .5, i * .571 + r.randn() * .2, r.uniform(.22, .44), .0040)
    d = np.hypot(X - .5, Y - .5); halo = gaussian_filter(D.h, 7) * 1.3 + ss(.12, .02, d); a = np.clip(D.h + halo * .8, 0, 1); return np.ones((S, S, 3)) * np.array([.012, .010, .010]) + np.array([.10, .085, .07]) * (D.h > .5)[..., None], a * .9, -D.h * .006, 0, .2
def broken(seed):
    r = np.random.RandomState(seed); d0, e = worley(r, 90); d = np.hypot(X - .5, Y - .5); wd = .012 * ss(.48, .05, d) + .0004; ck = ss(wd, wd * .3, e) * ss(.48, .36, d + noise(r, .05) * .04); lift = noise(r, .05, 1) * .5 + d0 * 4; bowl = ss(.13, .03, d + noise(r, .03) * .02); dust = ss(.40, .08, d + noise(r, .08) * .05) * .5; c = np.array([.20, .19, .175]) * (1 + .25 * noise(r, .01)[..., None]) * (1 - .93 * ck[..., None]); return np.clip(c, 0, 1), np.clip(np.maximum(np.maximum(ck, dust * (1 + .3 * noise(r, .015))), bowl * .95), 0, 1), gaussian_filter(-ck * .035 + lift * .012 * ss(.4, .1, d) - bowl * .05, .8), 0, .12
def holes(): atlas('holes', [chip(51, .070, (.115, .112, .108), (.150, .146, .140), .42, 5), chip(52, .110, (.42, .385, .32), (.40, .37, .32), .55, 7), wood(53), metal(54), glass(55), chip(56, .12, (.045, .032, .022), (.07, .052, .036), .6, 0, .03), scorch(57, .46), scorch(58, .44), char(59), frost(60), slash(61), chip(62, .095, (.36, .33, .28), (.36, .34, .30), .5, 8), forked(63), None, chip(64, .060, (.13, .125, .12), (.16, .155, .15), .38, 4), broken(65)], 5)

# ---------------------------------------------------------------- blood in flight
def spurt():
    T = 256; Q = 384; sheet = np.zeros((T * 8, T * 8, 4), np.float32)
    for v in range(8):
        r = np.random.RandomState(70 + v); cone = [.16, .24, .34, .20, .45, .28, .60, .12][v]; lig = []
        for i in range(24 + v * 2):
            a = r.randn() * cone; s0 = r.uniform(.08, .35); s1 = s0 + r.uniform(.15, .60) * (1 - abs(a) * .7); lig.append((a, s0, min(s1, .93), r.uniform(.006, .017), r.uniform(-.25, .25), r.rand(46), r.randn(46), r.uniform(-.5, 1)))
        for t in range(8):
            u = (t + 1) / 8; go = 1 - (1 - u) ** 1.7; D = Drops(Q)
            for a, s0, s1, w, bend, jr, jn, g in lig:
                for j in range(46):
                    f = j / 45; s = (s0 + (s1 - s0) * f) * go; an = a + bend * f * go; x = .06 + s * math.cos(an); y = .5 + s * math.sin(an) - .10 * g * u * u * (.4 + f) + jn[j] * .010 * go; brk = np.clip((u - .15) * 1.5, 0, 1); rr = w * (1.25 - f * .55) * (1 - .45 * u) * (1 - brk * .85 * (jr[j] > .28 + .45 * (1 - brk)))
                    if rr > .0011: D.add(x, y, rr, math.cos(an), math.sin(an), 1.3 + 1.6 * (1 - brk), .9)
            h = gaussian_filter(D.h, .8); h = zoom(h, T / Q, order=1); hs = gaussian_filter(h, .9); gy, gx = np.gradient(hs * 9); al = ss(.10, .42, h) * (1 - .55 * ss(.6, 1, u)); im = np.dstack([np.clip(.5 - gx * .5, 0, 1), np.clip(.5 + gy * .5, 0, 1), np.clip(gaussian_filter(h, 3) * 1.15, 0, 1), al]); sheet[v * T:v * T + T, t * T:t * T + T] = im
    save('spurt_k', sheet); a = sheet[..., 3:4]; Image.fromarray((np.clip(np.array([.75, .10, .08]) * (1.1 - .8 * sheet[..., 2:3]) * a + .12, 0, 1) * 255).astype('u1')).resize((1280, 1280)).save(out + '/view_spurt.jpg')
# ---------------------------------------------------------------- muzzle flashes
def tongue(r, T, x0, y0, a, L, W, heat=1, wild=1.0):
    """One jet of burning gas: narrow and white where it leaves, swelling, then torn into streaks."""
    yy, xx = (np.mgrid[0:T, 0:T] + .5) / T; yy = 1 - yy; dx, dy = xx - x0, yy - y0; u = (dx * math.cos(a) + dy * math.sin(a)) / L; v = (-dx * math.sin(a) + dy * math.cos(a)); q = np.clip(u, 0, 1)
    n = lambda su, sv, seed: map_coordinates(_grid(r), [(v / W * sv + seed) % 63, (u * su + seed * 1.7) % 63], order=1, mode='wrap')
    v = v + (n(5, 1.2, 3) - .5) * W * 1.5 * q * wild; w = W * (.20 + 1.55 * q ** .75 * (1 - q) ** .42); body = np.exp(-(v / np.maximum(w, 1e-4)) ** 2 * 1.9); streak = n(3.2, 7, 11) * .6 + n(7, 15, 29) * .4
    k = body * np.clip(1 - q, 0, 1) ** .8 + (streak - .5) * 1.25 * q ** .7 * body; k = ss(.10, .95, k) * (u > -.02) * ss(1.02, .80, u + (streak - .5) * .5); core = np.exp(-(v / (W * (.13 + .30 * q))) ** 2) * ss(.62, .05, q) * ss(-.03, .0, u); return np.clip(k * .62 + core * .75, 0, 1) * heat
def _grid(r): return gaussian_filter(r.rand(64, 64), .7, mode='wrap') * 1.0 if False else np.clip((gaussian_filter(r.randn(64, 64), .8, mode='wrap') * 1.35 + .5), 0, 1)
def flash():
    T = 256; sheet = np.zeros((T * 8, T * 8), np.float32); d = math.radians
    for f in range(4):
        for v in range(8):
            r = np.random.RandomState(900 + f * 10 + v); J = r.uniform
            if f == 0: jets = [(0, J(.50, .74), .085, 1)] + [(s * J(48, 74), J(.20, .34), .050, .85) for s in (1, -1)] + [(s * J(20, 34), J(.26, .44), .045, .7) for s in (1, -1) if J(0, 1) < .7]
            elif f == 1: jets = [(J(-5, 5), J(.42, .72), .090, 1), (J(-24, 24), J(.22, .40), .055, .7)]
            elif f == 2: jets = [(J(-6, 6), J(.62, .86), .150, 1)] + [(J(-32, 32), J(.34, .62), .075, .85) for _ in range(4)]
            else: jets = [(J(-5, 5), J(.58, .82), .125, 1)] + [(s * J(14, 40), J(.30, .52), .065, .8) for s in (1, -1)] + [(s * J(76, 100), J(.12, .20), .035, .6) for s in (1, -1)]
            im = np.zeros((T, T)); [np.maximum(im, tongue(r, T, .06, .5, d(a), L, W, h), out=im) for a, L, W, h in jets]; yy, xx = (np.mgrid[0:T, 0:T] + .5) / T; im = np.clip(im + np.exp(-((xx - .075) ** 2 + (yy - .5) ** 2) / .0012) * .9, 0, 1); sheet[f * T:f * T + T, v * T:v * T + T] = im
            m = [5, 3, 7, 6][f]; o = J(0, 6.28); hd = np.zeros((T, T)); [np.maximum(hd, tongue(r, T, .5, .5, o + i / m * 6.283 + J(-.35, .35), J(.18, .44) * [1, .75, 1, 1][f], .055, .85), out=hd) for i in range(m)]; g = np.hypot(xx - .5, yy - .5); hd = np.clip(hd + np.exp(-(g / .085) ** 2) * 1.1, 0, 1); sheet[(f + 4) * T:(f + 5) * T, v * T:v * T + T] = hd
    e = np.minimum(np.arange(T), np.arange(T)[::-1]) / T; e = ss(0, .04, np.minimum.outer(e, e)); sheet *= np.tile(e, (8, 8)); Image.fromarray((np.clip(sheet, 0, 1) * 255).astype('u1')).save(out + '/flash_k.png'); h = sheet[..., None] * 1.25; Image.fromarray((np.clip(np.concatenate([h * 2.2, h * 1.15 - .1, h - .55], -1), 0, 1) * 255).astype('u1')).resize((1280, 1280)).save(out + '/view_flash.jpg')
for t in todo: globals()[t]()
