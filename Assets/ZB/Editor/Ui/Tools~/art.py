#!/usr/bin/env python3
"""Makes the printed matter of the interface: card stock, paper, thermal slips, ration coupons, paint, stamps, stains.
Everything is generated here except the portraits, which come from the old game's own paintings.
  art.py [name ...]     all of them, or only the ones named
Needs numpy, scipy, opencv, pillow (Tools/.venv).
"""
import math, os, sys
import cv2, numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '../../../../..'))
OUT = ROOT + '/Assets/ZB/Resources/Ui/Art'
FONTS = ROOT + '/Assets/ZB/Resources/Ui/Fonts'
OLD = ROOT + '/Ref/old'
JOBS = {}


def job(f): JOBS[f.__name__] = f; return f
def col(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], 'f8') / 255
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def noise(h, w, beta=2., seed=0, lo=0, hi=1e9):
    """Cloudy noise that joins its own edges. beta 0 is grain, 2 and more is stains. lo and hi keep a band of sizes (cycles per sheet)."""
    r = np.random.default_rng(seed); f = np.fft.rfft2(r.standard_normal((h, w)))
    fy, fx = np.fft.fftfreq(h)[:, None] * max(h, w), np.fft.rfftfreq(w)[None] * max(h, w)
    k = np.hypot(fx, fy); k[0, 0] = 1; a = k ** (-beta / 2) * (k >= lo) * (k <= hi); a[0, 0] = 0
    x = np.fft.irfft2(f * a, (h, w)); return x / x.std()


def fibres(h, w, n, seed, length=26):
    r = np.random.default_rng(seed); im = np.zeros((h, w), 'f4')
    for _ in range(n):
        x, y, a = r.uniform(0, w), r.uniform(0, h), r.uniform(0, 6.28); pts = []
        for _ in range(6): pts.append((x, y)); a += r.normal(0, .5); x += math.cos(a) * length / 6; y += math.sin(a) * length / 6
        cv2.polylines(im, [np.array(pts, 'f4').reshape(-1, 1, 2).astype('i4')], False, float(r.uniform(-1, 1)), 1, cv2.LINE_AA)
    return im


def save(name, rgb, alpha=None):
    os.makedirs(os.path.dirname(f'{OUT}/{name}.png'), exist_ok=True)
    a = np.clip(rgb, 0, 1); a = a if a.ndim == 3 else np.repeat(a[..., None], 3, 2)
    if alpha is not None: a = np.dstack([a, np.clip(alpha, 0, 1)])
    Image.fromarray((a * 255 + .5).astype('u1')).save(f'{OUT}/{name}.png'); print(name, a.shape[1], 'x', a.shape[0])


def text(size, s, font, px, xy, anchor='mm', track=0, var=None):
    im = Image.new('L', size, 0); d = ImageDraw.Draw(im); f = ImageFont.truetype(f'{FONTS}/{font}', px)
    if track == 0: d.text(xy, s, fill=255, font=f, anchor=anchor)
    else:
        w = sum(f.getlength(c) + track for c in s) - track; x = xy[0] - (w / 2 if anchor[0] == 'm' else 0)
        for c in s: d.text((x, xy[1]), c, fill=255, font=f, anchor='l' + anchor[1]); x += f.getlength(c) + track
    return np.asarray(im, 'f8') / 255


def paper(h, w, base, seed, stain=.05, grain=.018, age=.10):
    """Old uncoated paper: cloudy yellowing, fibres, a little foxing."""
    c = noise(h, w, 2.6, seed); g = noise(h, w, .4, seed + 1); f = fibres(h, w, h * w // 900, seed + 2)
    t = 1 + stain * c * .5 + grain * g + .035 * f; rgb = col(base) * t[..., None]
    y, x = np.mgrid[0:h, 0:w]; edge = np.minimum.reduce([x, y, w - 1 - x, h - 1 - y]) / min(h, w)
    e = np.exp(-(edge + .02 * noise(h, w, 2.2, seed + 3)) * 14) * age; rgb = rgb * (1 - e[..., None] * np.array([.7, 1.2, 1.9]))
    fox = step(2.5, 3.6, noise(h, w, 1.4, seed + 4, 12, 90)); return rgb * (1 - fox[..., None] * np.array([.05, .12, .2]))


def folds(rgb, xs, ys, seed, depth=.10):
    """Creases with a lit side and a dark side, worn pale along the ridge."""
    h, w = rgb.shape[:2]; y, x = np.mgrid[0:h, 0:w].astype('f8'); g = np.zeros((h, w)); wear = np.zeros((h, w))
    for i, p in enumerate(xs): d = x - (p * w + 1.2 * np.cumsum(np.random.default_rng(seed + i).normal(0, .22, h))[:, None]); g += np.sign(d) * np.exp(-np.abs(d) / (w * .03)) * depth; wear += np.exp(-(d / 1.6) ** 2)
    for i, p in enumerate(ys): d = y - (p * h + 1.2 * np.cumsum(np.random.default_rng(seed + 9 + i).normal(0, .22, w))[None]); g += np.sign(d) * np.exp(-np.abs(d) / (h * .02)) * depth; wear += np.exp(-(d / 1.6) ** 2)
    k = step(-.6, 1.2, noise(h, w, 1.2, seed + 40)); return rgb * (1 - g * .55)[..., None] + (wear * k * .10)[..., None]


def ragged(h, w, seed, m=6, rough=2.2):
    """Mask of a sheet cut by hand: straight, but not a computer's straight."""
    n = noise(h, w, 1.7, seed, 4, 400) * rough; y, x = np.mgrid[0:h, 0:w]
    return step(m - 1, m + 1, np.minimum.reduce([x, y, w - 1 - x, h - 1 - y]) + n)


def shadowed(rgb, a, pad, blur, strength=.6, drop=4):
    """Gives a sheet its own soft shadow, in the same picture."""
    h, w = a.shape; A = np.zeros((h + pad * 2, w + pad * 2)); A[pad:-pad, pad:-pad] = a
    s = nd.gaussian_filter(np.roll(A, drop, 0), blur) * strength; C = np.zeros((*A.shape, 3)); C[pad:-pad, pad:-pad] = rgb
    o = A + s * (1 - A); return C * (A / np.maximum(o, 1e-4))[..., None], o


# ---------- surfaces ----------
@job
def board():       # dark pressed card, tiles
    n = 1024; b = col('#1b1d1d') * (1 + .10 * noise(n, n, 2.4, 1, 2)[..., None] * .5 + .055 * noise(n, n, .5, 2)[..., None] + .16 * fibres(n, n, 5200, 3, 20)[..., None])
    scuff = step(1.9, 3.4, noise(n, n, 1.1, 4, 6, 200)); save('board', b + scuff[..., None] * .045)


@job
def sheet():       # a notice: bone paper, folded in four, pinned once before
    h, w = 1640, 1200; p = folds(paper(h, w, '#d3c8b0', 10, .07), [.5], [.34, .67], 20); a = ragged(h, w, 30)
    for x, y in ((.5, .016), (.5, .984)): yy, xx = np.mgrid[0:h, 0:w]; a *= step(3, 5, np.hypot(xx - x * w, yy - y * h))
    save('sheet', *shadowed(p, a, 40, 16))


@job
def sheet_wide():
    h, w = 900, 1500; p = folds(paper(h, w, '#d3c8b0', 50, .07), [.335, .667], [.5], 60); save('sheet_wide', *shadowed(p, ragged(h, w, 70), 40, 16))


@job
def slip():        # thermal paper: colder, smoother, torn on the cutter's teeth. Stretch only its height
    h, w = 900, 760; p = paper(h, w, '#dcdad2', 80, .025, .010, .05); y, x = np.mgrid[0:h, 0:w]
    t = 19.
    saw = np.abs((x / t) % 1 - .5) * 2 * 9 + noise(1, w, 1, 82, 20)[0][None] * .8
    a = step(-1, 1, y - saw - 2) * step(-1, 1, (h - 1 - y) - saw - 2) * step(0, 1.5, x) * step(0, 1.5, w - 1 - x); save('slip', *shadowed(p, a, 30, 11, .55))


def wave_print(h, w, kind):
    """Security printing. The rarer the coupon, the finer the engraving: rules, waves, rosette, double rosette with a sun."""
    s = 2; H, W = h * s, w * s; im = np.zeros((H, W), 'u1'); d = lambda pts, t=1: cv2.polylines(im, [np.array(pts).reshape(-1, 1, 2).astype('i4')], False, 255, t, cv2.LINE_AA)
    if kind == 0:
        for y in range(0, H, 22): d([(0, y), (W, y)])
    if kind >= 1:
        for k in range(-4, int(H / 26) + 4): X = np.linspace(0, W, 400); d(np.c_[X, k * 26 + 22 * np.sin(X / W * 9 * math.pi + k * .42) + 9 * np.sin(X / W * 21 * math.pi)])
    if kind >= 2:
        cx, cy = W / 2, H * .37; t = np.linspace(0, 2 * math.pi, 2400); im[:] = im * .55
        cv2.circle(im, (int(cx), int(cy)), int(W * .40), 0, -1)
        for k in range(26): r = W * (.37 - .010 * k); d(np.c_[cx + (r + W * .022 * np.sin(13 * t + k * .5)) * np.cos(t), cy + (r + W * .022 * np.sin(13 * t + k * .5)) * np.sin(t)])
    if kind >= 3:
        for k in range(60): a = k * 2 * math.pi / 60; d([(cx + math.cos(a) * W * .40, cy + math.sin(a) * W * .40), (cx + math.cos(a) * W * 1.2, cy + math.sin(a) * W * 1.2)], 3)
    return cv2.resize(im, (w, h), interpolation=cv2.INTER_AREA) / 255.


def coupon(name, h, w, kind, base, ink, seed, hole=11, pitch=30):
    p = folds(paper(h, w, base, seed, .10, .020, .20), [], [.5 + .03 * (seed % 3 - 1)], seed, .07); m = 34; y, x = np.mgrid[0:h, 0:w]
    g = wave_print(h, w, kind); inner = step(m, m + 1, np.minimum.reduce([x, y, w - 1 - x, h - 1 - y])); wear = step(-1.6, .2, noise(h, w, .9, seed + 5))
    e = np.minimum.reduce([x, y, w - 1 - x, h - 1 - y]); line = (np.abs(e - m) < 2.2) * 1.
    if kind >= 1: line = np.maximum(line, np.abs(e - m - 8) < 1)
    if kind >= 3: line = np.maximum(line, (np.abs(e - m - 18) < 5) * 1.)
    k = np.clip(g * inner * .46 + line * .8, 0, 1) * (.6 + .4 * wear); p = p * (1 - k[..., None]) + col(ink) * k[..., None]
    a = np.ones((h, w)); nx, ny = round(w / pitch), round(h / pitch)                       # the perforation
    for i in range(nx + 1):
        for yy in (0, h - 1): cv2.circle(a, (int(i * (w - 1) / nx), yy), hole, 0, -1, cv2.LINE_AA)
    for i in range(ny + 1):
        for xx in (0, w - 1): cv2.circle(a, (xx, int(i * (h - 1) / ny)), hole, 0, -1, cv2.LINE_AA)
    save(name, *shadowed(p, nd.gaussian_filter(a, .6), 30, 12, .6, 6))


KINDS = [('#a8a290', '#33322c'), ('#8ea4ab', '#12384a'), ('#877d8a', '#33193d'), ('#c79f4e', '#5e2706')]


@job
def coupons():
    for k, (b, i) in enumerate(KINDS): coupon(f'coupon_{k}', 1080, 720, k, b, i, 100 + k * 9); coupon(f'coupon_wide_{k}', 360, 1080, min(k, 1) if k < 2 else k, b, i, 160 + k * 9, 9, 26)


# ---------- paint and ink ----------
def stroke(h, w, seed, dry=.55, ends=.05):
    """One pass of a loaded roller: solid in the middle, dry and streaky where it lifts."""
    y, x = np.mgrid[0:h, 0:w].astype('f8'); u, v = x / w, y / h
    streak = nd.gaussian_filter1d(noise(h, w, .3, seed), w * .05, 1); streak /= streak.std(); spots = noise(h, w, 1.1, seed + 1)
    edge = np.minimum(v, 1 - v) * h - 5 - 2.5 * nd.gaussian_filter1d(noise(h, w, 1, seed + 2), 20, 1); lift = step(1 - dry, 1.02, u)
    body = step(-1, 1.5, edge) * step(0, 6, x - w * ends * (.5 + .35 * streak)) * step(0, 10, w * (1 - ends * .5) - x + streak * w * .03)
    holes = step(1.0, 1.7, spots + streak * .5 + lift * 2.1); return np.clip(body * (1 - holes * (.25 + .75 * lift)), 0, 1)


@job
def swipes():
    for i in range(3): a = stroke(150, 1000, 200 + i * 7, .5); save(f'swipe_{i}', np.ones((*a.shape, 3)), a)
    a = stroke(150, 1500, 233, .07, .03); save('swipe_row', np.ones((*a.shape, 3)), a)        # for lines with words along their whole length


@job
def strips():      # thin painted bar, for health and progress. Stretch nothing: crop it
    a = stroke(28, 900, 260, .12, .004); save('strip', np.ones((*a.shape, 3)), a)


@job
def hurt():        # a wide brush arc: where the blow came from. Up is ahead
    n = 1024; y, x = np.mgrid[0:n, 0:n].astype('f8'); dx, dy = x - n / 2, y - n / 2; r = np.hypot(dx, dy) / (n / 2); t = np.arctan2(dx, -dy)
    c = noise(n, n, 1.3, 270) * .012; q = nd.gaussian_filter(noise(n, n, .2, 271), 1); half = .50
    w = .055 * np.clip(1 - (t / half) ** 2, 0, 1) ** .7; band = step(-.006, .006, w - np.abs(r - .86 + c))
    ang = (np.sin(r * 330 + noise(n, n, 2, 272)) * .5 + .5); dry = step(.35, 1.0, np.abs(t) / half) * ang; save('hurt', np.ones((n, n, 3)), band * np.clip(1 - dry * 1.15, 0, 1) * (np.abs(t) < half))


@job
def wound():       # dried blood creeping in from the edges of the lens
    h, w = 720, 1280; y, x = np.mgrid[0:h, 0:w].astype('f8'); u, v = x / w * 2 - 1, y / h * 2 - 1; d = (np.abs(u) ** 3.2 + np.abs(v) ** 3.2) ** (1 / 3.2)
    n1, n2 = noise(h, w, 2.2, 280), noise(h, w, 1.5, 281, 10); a = step(.80, 1.16, d + n1 * .055 + n2 * .025); rim = np.exp(-((a - .35) / .16) ** 2) * .5
    save('wound', col('#3a0806') * (1 - rim * .35)[..., None] + (step(.6, 1, a) * .02)[..., None], np.clip(a * .92 + rim * .25, 0, .95))


@job
def shades():
    h, w = 512, 1024; y, x = np.mgrid[0:h, 0:w] / np.array([h, w]).reshape(2, 1, 1); dith = np.random.default_rng(3).uniform(-1, 1, (h, w)) / 255
    save('shade_left', np.ones((h, w, 3)) * col('#07090a'), (1 - step(.0, 1, x)) ** 1.25 * .93 + dith); save('shade_down', np.ones((h, w, 3)) * col('#07090a'), step(0, 1, y) ** 1.3 * .92 + dith)
    n = 1024; y, x = np.mgrid[0:n, 0:n] / n * 2 - 1; save('vignette', np.ones((n, n, 3)) * col('#050607'), step(.55, 1.45, np.hypot(x, y)) * .9 + np.random.default_rng(4).uniform(-1, 1, (n, n)) / 255)
    b = nd.gaussian_filter(np.pad(np.ones((40, 40)), 44), 15); save('soft', np.zeros((128, 128, 3)), b / b.max())   # soft dark patch that sits behind HUD text


@job
def tape():
    h, w = 90, 300; n = noise(h, w, 1.6, 290); y, x = np.mgrid[0:h, 0:w]; saw = np.abs((y / 9.) % 1 - .5) * 8; a = step(0, 1.5, x - saw - 1) * step(0, 1.5, w - 2 - saw - x) * step(0, 1.5, y - 1) * step(0, 1.5, h - 2 - y)
    wr = nd.gaussian_filter1d(noise(h, w, .8, 291), 9, 0); save('tape', col('#c0aa7e') * (1 + .05 * n + .04 * wr)[..., None], a * (.80 + .04 * n))


@job
def stamps():
    def one(name, word, seed, w=760, h=250):
        a = text((w, h), word, 'BigShouldersStencil-Black.ttf', 168, (w / 2, h / 2 - 2), track=6); e = np.minimum.reduce([*np.mgrid[0:h, 0:w], *(np.array([h - 1, w - 1]).reshape(2, 1, 1) - np.mgrid[0:h, 0:w])])
        a = np.maximum(a, ((e > 8) & (e < 19)) * 1.); a = np.maximum(a, ((e > 24) & (e < 27)) * 1.); a = step(.25, .75, nd.gaussian_filter(a, 1.1) + noise(h, w, 1.2, seed) * .05)
        save(name, np.ones((h, w, 3)), a * np.clip(1.05 - step(.5, 2.0, noise(h, w, 1.0, seed + 1)) * 1.0 - step(.9, 2.4, noise(h, w, 2.4, seed + 2)) * .5, .04, 1))
    for i, (n, t) in enumerate(dict(issued_fr='DÉLIVRÉ', issued_en='ISSUED', dead_fr='DÉCÉDÉ', dead_en='DECEASED', post_fr='À AFFICHER', post_en='FOR DISPLAY').items()): one('stamp_' + n, t, 300 + i * 5, 760 if len(t) < 8 else 1000)


# ---------- pictures ----------
def crop_portrait(src, box, name, size=1000):
    im = Image.open(src).convert('RGB').crop(box).resize((size, size), Image.LANCZOS); a = np.asarray(im, 'f8') / 255; g = np.random.default_rng(len(name)).normal(0, 1, a.shape[:2])
    save(name, a + nd.gaussian_filter(g, .7)[..., None] * .022)        # a little film grain hides the enlargement


@job
def portraits():
    for i, n in enumerate(['rook', 'saint', 'torque', 'vesper']): x, y = i % 2 * 627, i // 2 * 627; crop_portrait(OLD + '/docs/art/survivors-original.png', (x + 3, y + 3, x + 624, y + 624), 'hero_' + n)
    for i, n in enumerate(['warden', 'dredger', 'bloom', 'cinder']): x, y = i % 2 * 627, i // 2 * 627; crop_portrait(OLD + '/docs/art/wardens-original.png', (x + 3, y + 3, x + 624, y + 624), 'boss_' + n)
    im = Image.open(OLD + '/public/art/quarantine-key-art-v1.png').convert('RGB'); os.makedirs(OUT, exist_ok=True); im.save(OUT + '/town.png'); print('town', im.size)


@job
def evidence():
    """Turns the studio's photographs of the infected into what a patrol brought back: flash, fast film, a bad print.
    Works from Tools/dl/photos (raw) into Resources/Ui/Photos."""
    src, dst = ROOT + '/Tools/dl/photos', ROOT + '/Assets/ZB/Resources/Ui/Photos'
    for f in sorted(os.listdir(src) if os.path.isdir(src) else []):
        im = Image.open(f'{src}/{f}').convert('RGB'); W = im.width; flip, tilt, z, cx, cy = dict(foe_runner=(1, -7, .74, .46, .36), foe_spitter=(0, 5, .50, .47, .37), foe_brute=(0, -3, .80, .45, .60)).get(f[:-4], (0, 0, 1, .5, .5)); im = im.transpose(Image.FLIP_LEFT_RIGHT) if flip else im; im = im.rotate(tilt, Image.BICUBIC); q = W * z / 2; X, Y = min(max(cx * W, q), W - q), min(max(cy * W, q), W - q); im = im.crop((int(X - q), int(Y - q), int(X + q), int(Y + q))).resize((W, W), Image.LANCZOS); a = np.asarray(im, 'f8') / 255; h, w = a.shape[:2]; s = len(f) * 7; y, x = np.mgrid[0:h, 0:w]; g = nd.gaussian_filter(a.mean(2), .8); g = np.clip(g / max(np.percentile(g, 99.6), .05), 0, 1) ** .95; bloom = nd.gaussian_filter(np.clip(g - .6, 0, 1), 22) * .7
        wall = .10 + .025 * noise(h, w, 2.2, s) + .05 * np.exp(-((x / w - .42) ** 2 + (y / h - .4) ** 2) * 6); k = step(.02, .10, nd.gaussian_filter(a.mean(2), 2)); g = np.clip(np.maximum(g + bloom, wall * (1 - k * .6)), 0, 1); g = g * (1 - .55 * step(.55, 1.05, np.hypot(x / w - .5, y / h - .5) * 1.35)); g = g + noise(h, w, .5, s + 1) * .035 * (.4 + g); g = step(-.02, 1.02, g) * .92 + .035
        rgb = col('#0d100f') * (1 - g[..., None]) + col('#dcd3bd') * g[..., None]; Image.fromarray((np.clip(rgb, 0, 1) * 255).astype('u1')).save(f'{dst}/{f}'); print(f)


if __name__ == '__main__':
    for n in sys.argv[1:] or JOBS: JOBS[n]()
