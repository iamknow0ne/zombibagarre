# Draws the pictures that get pressed into metal: lettering, scrollwork, knurling. White is deep.
#   python stamp.py out.png '{"lines": ["AR-26", "SAINT-ROCH"], "size": [1024, 256]}'   or   '{"scroll": "scroll", "size": [...], "seed": 1}'
import sys, json, math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
out, d = sys.argv[1], json.loads(sys.argv[2]); W, H = d['size']; K = 3
im = Image.new('L', (W * K, H * K), 0); dr = ImageDraw.Draw(im)

def words():
    n = len(d['lines']); px = d.get('px') or int(H / n * .92)
    for i, s in enumerate(d['lines']):
        f = ImageFont.truetype(d['font'], int(px * K * (1 if i == 0 or d.get('same') else .62))); w = dr.textlength(s, font=f); x = {'l': 6 * K, 'c': (W * K - w) / 2, 'r': W * K - w - 6 * K}[d.get('align', 'l')]
        y = (0 if i == 0 else px * K * (1.0 + (i - 1) * .66)); dr.text((x, y), s, font=f, fill=255)

def brush(pts, w0, w1):
    for i, (a, b) in enumerate(zip(pts, pts[1:])):
        t = i / len(pts); w = max(1, (w0 * math.sin(math.pi * min(1, t * 1.15 + .12)) + w1) * K); dr.line([a, b], fill=255, width=int(w)); r = w / 2; dr.ellipse([b[0] - r, b[1] - r, b[0] + r, b[1] + r], fill=255)

def leaf(x, y, a, L, w, turn):
    """One curled leaf, solid, with a vein left standing."""
    up, dn = [], []; n = 16; px, py, an = x, y, a
    for i in range(n + 1):
        t = i / n; r = w * math.sin(math.pi * min(1, t ** .75)) * (1 + .18 * math.sin(t * 19)); up.append((px - math.sin(an) * r, py + math.cos(an) * r)); dn.append((px + math.sin(an) * r * .55, py - math.cos(an) * r * .55)); an += turn * .13; px += math.cos(an) * L / n; py += math.sin(an) * L / n
    dr.polygon(up + dn[::-1], fill=255); q, an = (x, y), a
    for i in range(n - 3):
        an += turn * .13; p = (q[0] + math.cos(an) * L / n, q[1] + math.sin(an) * L / n); dr.line([q, p], fill=40, width=max(1, int(.9 * K))); q = p
def scroll():
    """Engraver's work: a row of spirals, each throwing solid leaves outward, inside a double border on a stippled ground."""
    r = random.Random(d['seed']); w, h = W * K, H * K; m = h * .05
    for i in range(int(W * H / 60)): x, y = r.uniform(m, w - m), r.uniform(m, h - m); e = r.uniform(.5, 1.1) * K; dr.ellipse([x - e, y - e, x + e, y + e], fill=95)
    n = max(1, round((w - 4 * m) / (h * .80))); step = (w - 4 * m) / n; s = 1
    for i in range(n):
        cx, cy, R = m * 2 + step * (i + .5), h * .5, (h - 3 * m) * .5; pts = []; N = 90; a0 = r.uniform(0, 6.28)
        for j in range(N): t = j / N; a = a0 + s * t * 2 * math.pi * 1.65; q = R * (1 - t) ** .8 * .72; pts.append((cx + math.cos(a) * q, cy + math.sin(a) * q))
        dr.line(pts, fill=0, width=int(h * .055)); 
        for j in range(2, 74, 7):
            p, q = pts[j], pts[j + 1]; an = math.atan2(q[1] - p[1], q[0] - p[0]); t = 1 - j / N; leaf(p[0], p[1], an - s * 1.05, R * (.60 * t + .12), R * .135 * (t + .35), s * 1.0)
            if j % 2: leaf(p[0], p[1], an + s * .75, R * .26 * t + 2 * K, R * .06, -s)
        for j in range(N - 1): dr.line([pts[j], pts[j + 1]], fill=255, width=max(2, int(h * .030 * (1 - j / N * .6))))
        c = pts[-1]; e = h * .035; dr.ellipse([c[0] - e, c[1] - e, c[0] + e, c[1] + e], fill=255)
        for x, q in ((m * 2 + step * i, 1), (m * 2 + step * (i + 1), -1)):   # fill the corners the circles leave
            for k in (-1, 1): y = cy + k * (h * .5 - m * 1.9); leaf(x + q * 2 * K, y, -k * q * .30 + (0 if q > 0 else math.pi), step * .40, h * .040, k * q * .5); leaf(x + q * 2 * K, y, -k * math.pi / 2 + q * k * .35, h * .24, h * .036, -k * q * .6)
        s = -s
    dr.rectangle([0, 0, w, m * .5], fill=0); dr.rectangle([m * .5, m * .5, w - m * .5, h - m * .5], outline=255, width=int(3 * K)); dr.rectangle([m * 1.25, m * 1.25, w - m * 1.25, h - m * 1.25], outline=200, width=int(1.4 * K))

def knurl():
    """A gunsmith's checkered panel: fine diamonds inside a pointed border, nothing outside it."""
    st = int(7.5 * K); w, h = W * K, H * K; m = 14 * K
    for i in range(-h // st - 1, w // st + h // st + 2): dr.line([(i * st, 0), (i * st + h, h)], fill=255, width=int(1.7 * K)); dr.line([(i * st, h), (i * st + h, 0)], fill=255, width=int(1.7 * K))
    def shape(q): return [(w * .5, q), (w - q, h * .16), (w - q * 1.6, h * .5), (w - q, h * .84), (w * .5, h - q), (q, h * .84), (q * 1.6, h * .5), (q, h * .16)]
    mask = Image.new('L', im.size, 0); ImageDraw.Draw(mask).polygon(shape(m * 1.5), fill=255); im.paste(0, (0, 0), Image.eval(mask, lambda v: 255 - v)); dr.line(shape(m) + shape(m)[:1], fill=255, width=int(3.2 * K), joint='curve')
def damask():
    """Folded steel: contour lines of a warped field."""
    import numpy as np
    from scipy.ndimage import gaussian_filter
    q = np.random.RandomState(d['seed']); a = gaussian_filter(q.rand(H, W), (H / 9, W / 26)); b = gaussian_filter(q.rand(H, W), (H / 30, W / 70)); a = (a - a.mean()) / a.std() + .35 * (b - b.mean()) / b.std(); y = np.linspace(0, 1, H)[:, None]
    v = np.sin((a * .9 + y * 7) * 7.5); return Image.fromarray(((v * .5 + .5) ** 1.5 * 255).astype('uint8'))
def hamon():
    """The temper line of a blade: one restless wave with mist above it."""
    import numpy as np
    from scipy.ndimage import gaussian_filter1d, gaussian_filter
    q = np.random.RandomState(d['seed']); x = np.arange(W); n = lambda s: (lambda v: v / v.std())(gaussian_filter1d(q.randn(W), s)); c = H * (.55 + .055 * np.sin(x / W * 46 + n(140) * 1.4) + .030 * n(26) + .035 * n(110)); y = np.arange(H)[:, None]; e = y - c
    v = np.exp(-(e / (H * .020)) ** 2) * .75 + .30 * np.exp(-np.abs(e) / (H * .13)) * (e < 0) * (.6 + .4 * gaussian_filter(q.randn(H, W), (2, 10)) * 8); return Image.fromarray((np.clip(v, 0, 1) * 255).astype('uint8'))
def cracks():
    """Fault lines, for the hammer that breaks streets: the borders between broken cells, wider toward the middle."""
    import numpy as np
    from scipy.ndimage import gaussian_filter, map_coordinates
    q = np.random.RandomState(d['seed']); y, x = np.mgrid[0:H, 0:W].astype(float); f = lambda s, a: gaussian_filter(q.randn(H, W), s) * a
    x2, y2 = x + f(14, 420) + f(4, 34), y + f(14, 420) + f(4, 34); p = q.rand(26, 2) * [W * 1.2, H * 1.2] - [W * .1, H * .1]; dd = np.sort(np.stack([np.hypot(x2 - a, y2 - b) for a, b in p]), 0); e = dd[1] - dd[0]
    r = np.hypot((x - W / 2) / W, (y - H / 2) / H) * 2; wd = 13 * np.clip(1.15 - r, .06, 1) * np.clip(.55 + f(40, 60), .1, 1.3); return Image.fromarray((np.clip(1 - e / wd, 0, 1) ** .6 * 255).astype('uint8'))

if 'lines' in d: words()
else:
    k = d['scroll']; q = {'scroll': scroll, 'knurl': knurl, 'damask': damask, 'cracks': cracks, 'hamon': hamon}[k]()
    if q is not None: im = q.resize((W * K, H * K))
im.resize((W, H), Image.LANCZOS).filter(ImageFilter.GaussianBlur(.8)).save(out)
