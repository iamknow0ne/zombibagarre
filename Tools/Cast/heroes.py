"""The four survivors: their bodies, what they wear, what they carry."""
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mh, own, sew
from build import *

def _t(m, **k): t = mh.macro(**m); t.update({a.replace('__', '/').replace('_', '-'): v for a, v in k.items()}); return t
def rook():
    t = _t(dict(gender=1, age=.60, muscle=.66, weight=.50, height=.62, proportions=.75)); t.update({'head/head-rectangular': .5, 'chin/chin-prominent-incr': .25, 'chin/chin-width-incr': .2, 'nose/nose-hump-incr': .3, 'cheek/l-cheek-bones-incr': .4, 'cheek/r-cheek-bones-incr': .4, 'cheek/l-cheek-volume-decr': .35, 'cheek/r-cheek-volume-decr': .35, 'mouth/mouth-lowerlip-volume-decr': .2}); return Char('rook', t, 'male_beard_well')
def saint():
    t = _t(dict(gender=0, age=.52, muscle=.58, weight=.46, height=.60, african=1, caucasian=0, proportions=.85, cup=.45, firm=.7)); t.update({'head/head-oval': .7, 'cheek/l-cheek-bones-incr': .3, 'cheek/r-cheek-bones-incr': .3}); return Char('saint', t, 'female_afr_well')
def torque():
    t = _t(dict(gender=1, age=.66, muscle=.92, weight=.68, height=.72, african=.8, caucasian=.2, proportions=.6)); t.update({'head/head-rectangular': .5, 'neck/neck-scale-horiz-incr': .5, 'torso/torso-vshape-incr': .3, 'chin/chin-prominent-incr': .5, 'chin/chin-prognathism-decr': .6, 'mouth/mouth-scale-vert-decr': .3, 'mouth/mouth-trans-backward': .35, 'nose/nose-scale-horiz-decr': .25, 'nose/nose-volume-decr': .2, 'forehead/forehead-trans-forward': .3, 'head/head-scale-vert-incr': .3}); return Char('torque', t, 'male_afr_well')
def vesper():
    t = _t(dict(gender=0, age=.50, muscle=.62, weight=.42, height=.55, asian=1, caucasian=0, proportions=.85, cup=.42, firm=.7)); t.update({'head/head-oval': .6, 'cheek/l-cheek-bones-incr': .35, 'cheek/r-cheek-bones-incr': .35}); return Char('vesper', t, 'female_asn_well')
BODIES = dict(rook=rook, saint=saint, torque=torque, vesper=vesper)

PATTERNS = {
 'rook': {'jacket': dict(hem=.20, skirt=True, rows=13, flare=.05, waist=.0, open=.0, ease=.017, sleeve=.021, cuff=.955, belt=.0, extra=.055, collar=-.01, frames=32)},
 'saint': {'coat': dict(hem=.66, skirt=True, open=.03, lapel=.45, sweep=.16, ease=.015, sleeve=.019, cuff=.955, belt=.0, flare=.13, split=.25, vent=.26, extra=.05, frames=36)},
 'vesper': {'coat': dict(hem=.62, skirt=True, open=.03, lapel=.35, sweep=.42, ease=.012, sleeve=.017, cuff=.955, belt=.0, flare=.10, split=.9, vent=.06, extra=.05, frames=36)},
}

from wear import *
TW = .5   # own fabric sheets are painted so that their average is this, linear
def lin(h): h = int(h, 16); s = np.array([h >> 16 & 255, h >> 8 & 255, h & 255]) / 255.; return tuple((np.where(s < .04045, s / 12.92, ((s + .055) / 1.055) ** 2.4) / TW).round(4))
OLIVE, IVORY, NAVY, BROWN, RUST, KHAKI, GREY, HIDE, DARK, RED = lin('5a5a3a'), lin('c2b496'), lin('2c3856'), lin('4d3a2a'), lin('8c3a22'), lin('6a5d45'), lin('6b6a66'), lin('5a3520'), lin('2b2624'), lin('7a201a')

def undressed(c, keep_neck=True):
    """Only what the clothes leave bare: head, neck and hands."""
    W = mh.weights(); lim = [i for i, n in enumerate(NAMES) if n[:3] in ('hip', 'spi', 'che', 'cla', 'arm', 'for', 'thi', 'shi', 'foo', 'toe')]; h = W[:, lim].sum(1) > .55; y = c.B[:, 1]; h |= (W[:, IDX['upper']] > .5) & (y < J(c, 'neck')[1] - .075)
    for s in 'LR':  # wrists stay
        ax = J(c, 'hand' + s) - J(c, 'fore' + s); u = ((c.B - J(c, 'fore' + s)) @ ax) / (ax @ ax); h &= ~((W[:, IDX['foreT' + s]] + W[:, IDX['hand' + s]] > .5) & (u > .78))
    return set(np.flatnonzero(h))

def tails(c, chains, y0, segs=3, own_=.62):
    """Bones for a hanging coat: chains = {name: angle}; returns a function that hands the cloth over to them below y0."""
    hip = J(c, 'hips'); bot = [None]; c.extra = getattr(c, 'extra', []); base = len(c.extra); names = list(chains); ang = np.radians(list(chains.values()))
    def f(V, W):
        low = V[:, 1].min(); ys = np.linspace(y0, low, segs + 1); K = np.concatenate([W, np.zeros((len(V), len(names) * segs))], 1)
        for k, (n, a) in enumerate(zip(names, ang)):
            for s in range(segs):
                y = ys[s]; m = (np.abs(V[:, 1] - y) < .05); d = np.array([np.sin(a), 0, np.cos(a)]); z = (V[m] - hip) @ d; r = np.percentile(z[z > 0], 80) if (z > 0).any() else .15; c.extra.append((f'tail{n}{s}', 'hips' if s == 0 else f'tail{n}{s - 1}', hip * [1, 0, 1] + d * r + [0, y, 0]))
        A = np.arctan2(V[:, 0] - hip[0], V[:, 2] - hip[2]); dA = np.abs((A[:, None] - ang[None] + np.pi) % (2 * np.pi) - np.pi); wa = np.exp(-(dA / .55) ** 2); wa /= wa.sum(1, keepdims=True); t = np.clip((y0 - V[:, 1]) / max(y0 - low, .01), 0, 1) * segs; onarm = W[:, [i for i, n in enumerate(NAMES) if n[:3] in ('arm', 'for', 'han')]].sum(1); give = own_ * np.clip(t * 1.4, 0, 1) * (1 - np.clip(onarm * 2, 0, 1)); K *= (1 - give)[:, None]
        for s in range(segs): ws = np.clip(1 - np.abs(t - s - .5), 0, 1) if 0 < s < segs - 1 else np.where(t < .5, 1, np.clip(1.5 - t, 0, 1)) if s == 0 else np.where(t > segs - .5, 1, np.clip(t - segs + 1.5, 0, 1)); K[:, W.shape[1] + np.arange(len(names)) * segs + s] += give[:, None] * wa * ws[:, None]
        return K / np.maximum(K.sum(1, keepdims=True), 1e-9)
    return f

def Sk(c): return Skin(c, [p for p in c.parts if not p.name.startswith('scarf')], True)   # straps lie on the clothes, not on the scarf or the hands
def trunk(c): x = abs(J(c, 'armL')[0]) * .93; return lambda p, t: abs(p[0]) < x
def head_top(c): return c.B[:13380][:, 1].max()
def finish(c, eye='eye_brown', brows='eyebrow008', lashes='eyelashes01'):
    c.nude(hide=undressed(c)); c.eyes(eye)
    if brows: c.hair(brows, tint=4, grow=.0006)
    if lashes: c.hair(lashes, tint=0)
    c.meta['set'] = c.id; return c
def legs(c, pants, boots, thick=None, tex='own_man_down3_grey', under=.0):
    p = own.man_item('Pants', c, tex=tex, kind=CLOTH, detail=D_DENIM, dscale=10., col=pants, frays=False, thick=thick); h = J(c, 'hips')[1]; p.V = p.V - mh.normals(p.V, p.F) * under * np.clip((p.V[:, 1] - (h - .62)) / .25, 0, 1)[:, None]   # slimmer where a coat hangs over them
    own.man_item('Shoes', c, tex='own_man_down2', kind=LEATHER, detail=D_LEATHER, dscale=6., col=boots, frays=False, clear=.002, thick=.86 if thick and thick < 1 else None)
def fuzz(c, where, layers, length, col, tex='own_fuzz', scale=5.):
    h = [p for p in c.parts if p.name == 'head'][0]; m = where(h.V); fur(c, h, m, layers, length, tex, 'fuzz', col=col, scale=scale)
def jawline(c):  # where a beard grows
    e = (J(c, 'eyeL') + J(c, 'eyeR')) / 2; mouth = J(c, 'jaw')
    def f(V): d = V - e; y = d[:, 1]; z = d[:, 2]; ax = np.abs(d[:, 0]); low = np.clip((-.030 - ax * .10 - y) / .012, 0, 1); front = np.clip((z + .075) / .02, 0, 1); lips = np.clip((np.hypot(ax / 1.45, y + .064) - .0135) / .006, 0, 1); cheek = 1 - np.clip((z + .022) / .01, 0, 1) * np.clip((.052 + y + ax * .35) / .012, 0, 1) * (ax > .022); under = np.clip((y + .150) / .02, 0, 1); nose = 1 - np.clip((.026 - ax) / .005, 0, 1) * np.clip((y + .054) / .005, 0, 1); return low * nose * front * lips * np.clip(cheek, 0, 1) * under
    return f
def scalp(c, front=.045):
    e = (J(c, 'eyeL') + J(c, 'eyeR')) / 2
    def f(V): d = V - e; return np.clip((d[:, 1] - front + np.clip(-d[:, 2] - .01, 0, .12) * 1.15) / .012, 0, 1) * np.clip((d[:, 1] + .055) / .02, 0, 1) * (1 - np.clip((d[:, 2] + .045) / .01, 0, 1) * np.clip((front + .004 - d[:, 1]) / .01, 0, 1))
    return f

def pack(c, sk, col, leather, roll):
    """Canvas and leather rucksack, bedroll on top, straps over the shoulders."""
    u = J(c, 'upper'); R = frame((0, .06, -1)); s, d = sk.out(np.array([0, u[1] - .02, -.5]), np.array([0, u[1] - .02, u[2]]), .06); at = np.array([0, u[1] - .045, s[2] - .050]); K = dict(sk=sk, tex='own_canvas', detail=D_CANVAS)
    add = lambda p: (c.parts.append(p), p)[1]
    add(box(at, R, (.225, .285, .098), 'pack', .34, 15, .009, .005, 1, col=col, **K)); add(box(at + [0, .116, -.008], R, (.236, .082, .118), 'packlid', .45, 11, .010, .004, 2, col=np.array(col) * .86, **K)); add(box(at + [0, -.052, -.057], R, (.150, .122, .034), 'packpocket', .45, 11, .008, .004, 3, col=np.array(col) * .95, **K))
    for x in (-.123, .123): add(box(at + [x, -.042, .0], R, (.036, .140, .072), 'packside', .5, 9, .006, .004, 4, col=np.array(col) * .9, **K))
    a = np.linspace(-.165, .165, 26); C = np.stack([a, np.full(26, 0.), np.zeros(26)], 1) + at + [0, .183, .004]; m = 22; q = np.arange(m) * 2 * np.pi / m; rr = .044 * (1 + .06 * np.sin(5 * q) + .03 * np.sin(11 * q)); p = add(sweep(C, np.repeat([[0, 1., 0]], 26, 0), np.stack([np.cos(q) * rr, np.sin(q) * rr], 1), taper=1 - .10 * np.exp(-((np.abs(a) - .10) / .014) ** 2), name='roll', kind=CLOTH, tex='own_wool', detail=D_WOOL, col=roll)); p.W = np.repeat(sk.w(at[None], 24), len(p.V), 0); p.col = worn(p.V, p.F, roll, .3)
    for x in (-.10, .10): add(ring(at + [x, .183, .004], np.stack([[0, 0, 1.], [0, 1., 0], [1., 0, 0]], 1), .0455, .0040, 22, name='rollstrap', kind=LEATHER, tex='own_leather', detail=D_LEATHER, col=leather)).W = np.repeat(sk.w(at[None], 24), 22 * 8, 0)
    for x in (-.054, .054):
        cc = np.array([at + [x, .158, -.062], at + [x, .085, -.071], at + [x, .014, -.057], at + [x, -.035, -.079]]); p = add(sweep(catmull(cc, 14), np.repeat([[0, 0, -1.]], 14, 0), flat(.017, .0035), name='packstrap', kind=LEATHER, tex='own_leather', detail=D_LEATHER, col=leather)); p.W = np.repeat(sk.w(at[None], 24), len(p.V), 0); b = buckle(sk, at + [x, .032, -.066], np.array([0, 0, -1.]), np.array([0, 1., 0]), .021); add(b).W = np.repeat(sk.w(at[None], 24), len(b.V), 0)
    y = u[1]
    for g in (-1, 1):  # shoulder straps
        pts = [(.10 * g, y + .06, -.25), (.105 * g, y + .16, -.06), (.11 * g, y + .17, .05), (.115 * g, y + .03, .25), (.125 * g, y - .10, .28), (.17 * g, y - .22, .20), (.20 * g, y - .27, .02), (.13 * g, y - .28, -.2)]
        p, Q, U = strap(sk, pts, lambda q: np.array([q[0] * .55, min(q[1], y + .02), u[2]]), w=.046, t=.008, n=64, name='sling', tex='own_leather', col=leather); add(p); i = 34; add(buckle(sk, Q[i], U[i], (Q[i + 1] - Q[i]) / np.linalg.norm(Q[i + 1] - Q[i]), .05))

def shorten(c, y):
    """Drops the part of the trousers that a closed jacket hides, so that it cannot poke through."""
    p = [p for p in c.parts if p.tex == 'own_man_down3_grey'][0]; k = [i for i, f in enumerate(p.F) if min(p.V[v][1] for v in f) < y]
    if p.FT is not None: p.FT = [p.FT[i] for i in k]
    p.F = [p.F[i] for i in k]

def rook_look():
    c = rook(); c.jaw = 0; legs(c, KHAKI, (.75, .75, .75), under=.012); c.wear('toigo_fisherman_sweater', only=trunk(c), tex='own_wool', detail=D_KNIT, dscale=7., col=DARK, grow=-.004, frays=False); c.parts[-1].T = c.parts[-1].T * .8
    sewn(c, 'jacket', PATTERNS['rook']['jacket'], OLIVE, 'own_canvas', D_CANVAS); sk = Sk(c); u, h = J(c, 'upper')[1], J(c, 'hips')[1]
    for g in (-1, 1): pocket(c, sk, (.085 * g, u - .10, .3), (.22 * g, 0, 1), .115, .125, OLIVE, 'own_canvas', D_CANVAS); pocket(c, sk, (.105 * g, h + .035, .3), (.45 * g, 0, 1), .145, .155, OLIVE, 'own_canvas', D_CANVAS, t=.018)
    pl, Q, U = strap(sk, [(.012, u + .03, .3), (.014, u - .15, .3), (.014, h + .10, .3), (.014, h - .06, .3)], lambda p: p * [1, 1, 0], w=.040, t=.005, n=40, name='placket', kind=CLOTH, tex='own_canvas', detail=D_CANVAS, col=OLIVE); c.parts.append(pl); belt(c, sk, h + .125, .042, HIDE)
    collar(c, sk, .080, OLIVE, 'own_canvas', D_CANVAS, open_=.75); scarf(c, RUST, 'own_wool', D_LINEN, 2, .026); shorten(c, h - .11); pack(c, Sk(c), KHAKI, HIDE, lin('4a4f45')); gloves(c, cut=True)
    # thigh holster
    sk = Skin(c, None, False, ('thighR',)); t = J(c, 'thighR'); a = t + [-.13, -.16, .01]; s, d = sk.out(a + [-.1, 0, 0], np.array([t[0], a[1], t[2]]), .05); R = frame(d, (0, 1, .12)); c.parts.append(box(s + d * .022, R, (.075, .19, .040), 'holster', .5, 9, .004, .002, 6, sk=sk, kind=LEATHER, tex='own_leather', detail=D_LEATHER, col=HIDE))
    for dy in (.05, -.045): m = np.array([t[0], a[1] + dy, t[2]]); p, _, _ = strap(sk, [m + np.array([np.sin(x), 0, np.cos(x)]) * .2 for x in np.arange(10) * 2 * np.pi / 10], lambda q: np.array([t[0], q[1], t[2]]), .028, .004, 40, closed=True, tex='own_leather', col=HIDE); c.parts.append(p)
    finish(c); c.hair('culturalibre_hair_02', tint=4); c.wear('jujube_newsboy_cap', tex='own_canvas', kind=CLOTH, detail=D_CANVAS, dscale=5., col=OLIVE, grow=.002, frays=False); q = c.parts[-1]; q.T = q.T * .4; q.col = worn(q.V, q.F, OLIVE, .3); fuzz(c, lambda V, f=jawline(c): f(V) * .40, 3, .0022, (.10, .062, .04)); return c

def saint_look():
    c = saint(); c.jaw = 0; legs(c, DARK, (.55, .5, .5), thick=.93, under=.016); c.wear('toigo_fisherman_sweater', only=trunk(c), tex='own_wool', detail=D_KNIT, dscale=7., col=lin('3c3f44'), grow=-.004, frays=False); y0 = J(c, 'hips')[1] + .02
    sewn(c, 'coat', PATTERNS['saint']['coat'], IVORY, 'own_canvas', D_LINEN, tails=tails(c, dict(BL=152, BR=208, SL=85, SR=275, FL=28, FR=332), y0)); sk = Sk(c); u, h = J(c, 'upper')[1], J(c, 'hips')[1]; w = J(c, 'spine')[1] + .02
    collar(c, sk, .080, IVORY, 'own_canvas', D_LINEN, open_=.95, flare=.40); belt(c, sk, w, .050, HIDE)
    for g in (-1, 1): pocket(c, sk, (.125 * g, h - .035, .3), (.55 * g, 0, 1), .150, .150, IVORY, 'own_canvas', D_LINEN, t=.014)
    # storm flap across the shoulders
    scarf(c, lin('57564f'), 'own_wool', D_LINEN, 2, .024); sk = Sk(c)
    # the medic's satchel: sling across the back, bag on the left hip
    a = np.array([.20, h - .03, -.03]); s, d = sk.out(np.array([.5, a[1], a[2] - .06]), np.array([.05, a[1], a[2]]), .05); R = frame((1, 0, -.30)); bag = s + R[:, 2] * .040; K = dict(sk=sk, tex='own_leather', detail=D_LEATHER, kind=LEATHER); c.parts.append(box(bag, R, (.225, .180, .074), 'bag', .30, 13, .010, .003, 9, col=HIDE, **K)); c.parts.append(box(bag + R[:, 2] * .022 + [0, .029, 0], R, (.238, .134, .050), 'bagflap', .35, 11, .006, .002, 10, col=np.array(HIDE) * 1.15, **K))
    f = bag + R[:, 2] * .049 + [0, .029, 0]
    for q in ((.060, .020), (.020, .060)): c.parts.append(box(f, R, (q[0], q[1], .006), 'cross', .4, 5, 0, 0, 0, sk=sk, kind=CLOTH, tex='own_canvas', detail=D_LINEN, col=RED))
    p, Q, U = strap(sk, [(.24, h + .07, -.12), (.10, u - .16, -.35), (-.07, u + .06, -.25), (-.115, u + .17, -.02), (-.09, u + .04, .30), (.03, u - .16, .35), (.17, h + .14, .22), (.25, h + .07, .05)], lambda q: np.array([q[0] * .45, min(q[1], u + .02), J(c, 'upper')[2]]), w=.044, t=.007, n=84, name='sling', tex='own_leather', col=HIDE); c.parts.append(p); c.parts.append(buckle(sk, Q[56], U[56], (Q[57] - Q[56]) / np.linalg.norm(Q[57] - Q[56]), .05)); gloves(c, cut=True, col=(.09, .06, .045))
    finish(c, 'eye_brown'); plaits(c); beret(c, RED); return c

def beret(c, col):
    e = (J(c, 'eyeL') + J(c, 'eyeR')) / 2; hd = c.B[:13380]; hd = hd[(hd[:, 1] > e[1] + .035)]; cen = np.array([0, e[1] + .058, hd[:, 2].mean()]); R = mh.turn(np.array([0, 1., 0]), np.array([-.26, 1., -.20])); n, m = 44, 12; V = []; q = (hd - cen) @ R; rn = np.random.RandomState(4); ph = rn.rand(6) * 6.28
    for j in range(m + 1):
        t = j / m
        for i in range(n):
            a = i / n * 2 * np.pi; d = np.array([np.sin(a), 0, np.cos(a)]); k = np.abs(q[:, 1] - .0) < .02; r0 = (q[k] @ d).max() + .014; droop = .5 + .5 * np.cos(a - 4.5)
            prof = [(1.0, -.012), (1.02, .006), (1.05, .013), (1.19, .020), (1.36, .031), (1.42, .044), (1.36, .057), (1.20, .068), (.95, .077), (.66, .083), (.38, .086), (.15, .087), (.0, .087)][j]; r = r0 * (1 + (prof[0] - 1) * (.60 + .75 * droop)) if prof[0] > 1 else r0 * prof[0]; w = (.004 * np.sin(5 * a + ph[0]) + .003 * np.sin(9 * a + ph[1] + t * 4) + .002 * np.sin(14 * a + ph[2])) * np.sin(np.pi * min(1, t * 1.1)); V.append(cen + R @ (d * (r + w) + np.array([0, prof[1] + w * .8 - .032 * droop * max(0, prof[0] - 1) * 2.2, 0])))
    V = np.array(V); F = [[j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i] for j in range(m) for i in range(n)]; p = Part('beret', V, F, np.stack([V[:, 0], V[:, 2]], 1), None, None, kind=CLOTH, tex='own_wool', detail=D_WOOL, dscale=7., bone='head', frays=False); outward(p, cen[None] + [[0, .02, 0], [0, .03, 0]]); p.col = worn(p.V, p.F, col, .25); c.parts.append(p); b = Part('band', *_band(c, cen, R, n), kind=LEATHER, tex='own_leather', detail=D_LEATHER, bone='head', col=DARK, frays=False); c.parts.append(outward(b, cen[None])); c.parts.append(dome(cen + R @ np.array([.0, .088, 0]), np.stack([R[:, 0], R[:, 2], R[:, 1]], 1), .004, .008, 8, 3, name='nub', kind=CLOTH, tex='own_wool', detail=D_WOOL, col=col, bone='head'))
def _band(c, cen, R, n):
    hd = c.B[:13380]; q = (hd - cen) @ R; V = []; k = np.abs(q[:, 1]) < .02
    for y, o in ((-.014, .008), (-.014, .0155), (.004, .0165), (.006, .010)):
        for i in range(n): a = i / n * 2 * np.pi; d = np.array([np.sin(a), 0, np.cos(a)]); V.append(cen + R @ (d * ((q[k] @ d).max() + o) + [0, y, 0]))
    return np.array(V), [[j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i] for j in range(3) for i in range(n)]

def plaits(c):
    """Box braids gathered loosely behind the shoulders."""
    e = (J(c, 'eyeL') + J(c, 'eyeR')) / 2; hd = c.B[:13380]; W = mh.weights()[:13380]; H = hd[W[:, IDX['head']] > .5]; cen = np.array([0, e[1] + .02, H[:, 2].mean() - .01]); rs = np.random.RandomState(8); sk = Skin(c); u = J(c, 'upper'); V, F, T, WW = [], [], [], []; o = to = 0; top = J(c, 'neck')
    base = len(getattr(c, 'extra', [])); c.extra = getattr(c, 'extra', []); y1 = top[1] + .02
    for s in range(3): c.extra.append((f'braid{s}', 'head' if s == 0 else f'braid{s - 1}', np.array([0, y1 - s * .10, cen[2] - .115 - .005 * s])))
    roots = [(a, h) for h, n, w in ((.052, 11, 1.9), (.022, 12, 2.1), (-.012, 10, 1.7), (-.045, 8, 1.2)) for a in np.linspace(np.pi - w, np.pi + w, n)]
    for i, (a, h) in enumerate(roots):
        d = np.array([np.sin(a), 0, np.cos(a)]); k = np.abs(H[:, 1] - (e[1] + h)) < .012; r = ((H[k] - cen) @ d).max() if k.any() else .08; p0 = cen * [1, 0, 1] + [0, e[1] + h, 0] + d * (r + .004); side = np.sign(d[0]) if abs(d[0]) > .25 else 0; L = rs.uniform(.26, .36); tx = d[0] * .10 + rs.uniform(-.02, .02); ty = e[1] - .06 - L; q = np.array([tx, ty, -.4]); s, dd = sk.out(q, np.array([tx * .6, min(ty, u[1]), u[2]]), .03); p1 = s + dd * rs.uniform(.010, .030)
        mid = np.array([p0[0] * .75 + tx * .25, (p0[1] + p1[1]) / 2 + .02, min(p0[2], p1[2]) - .012]); v, f, t, C = braid(p0, p1, (mid - (p0 + p1) / 2) , 40, rs.uniform(.0072, .0092), i, 1.); 
        V.append(v); F += [[x + o for x in g] for g in f]; T.append(t); y = v[:, 1]; w = np.zeros((len(v), len(NAMES) + base + 3)); z = np.clip((y1 + .02 - y) / .10, 0, 3); w[:, IDX['head']] = np.clip(1 - z * 1.6, 0, 1)
        for b in range(3): w[:, len(NAMES) + base + b] = np.clip(1 - np.abs(z - b - .5), 0, 1) if b < 2 else np.clip(z - 1.5, 0, 1)
        WW.append(w / np.maximum(w.sum(1, keepdims=True), 1e-9)); o += len(v)
    c.parts.append(Part('braids', np.concatenate(V), F, np.concatenate(T), None, np.concatenate(WW), kind=CLOTH, tex='own_plait', detail=D_WOOL, dscale=3., col=(.030, .022, .018), frays=False)); fuzz(c, scalp(c, .050), 4, .006, (.028, .020, .016), scale=5.)

def torque_look():
    c = torque(); c.jaw = 0; legs(c, lin('3b3a38'), (.6, .55, .5), thick=1.05); own.man_item('Pullover_For_Jacket', c, tex='own_man_up3_grey', kind=CLOTH, detail=D_JERSEY, dscale=10., col=lin('4a4034'), frays=False); own.man_item('Jacket', c, tex='own_man_up2_grey', kind=LEATHER, detail=D_LEATHER, dscale=9., col=BROWN, frays=False, grow=.004, thick=1.06); sk = Sk(c); u, h = J(c, 'upper')[1], J(c, 'hips')[1]; nk = J(c, 'neck')
    # shearling collar
    collar(c, sk, .092, lin('3a2d22'), 'own_wool', D_FLEECE, open_=.85, flare=.25); q = c.parts[-1]; fur(c, q, np.ones(len(q.V)), 7, .017, 'own_curl', 'shearling', col=(.20, .155, .115), scale=5.)
    # leather apron down the front, tool belt, braces
    rows = np.linspace(u - .06, h - .30, 22); V, T, F = [], [], []; nx = 15
    for j, y in enumerate(rows):
        w = np.interp(j / 21, [0, .30, .42, 1], [.085, .115, .185, .20])
        for i in range(nx): x = (i / (nx - 1) * 2 - 1); yy = max(y, h - .02); s, d = sk.out(np.array([x * w, yy, .4]), np.array([x * w * .5, yy, J(c, 'hips')[2]]), .03); s = s + d * .010; s[1] = y; s[2] += .012 * np.sin(x * 7) * max(0, (h - y)) * 2 + max(0, h - y) * .06; V.append(s); T.append((x * w, y))
    for j in range(21):
        for i in range(nx - 1): a = j * nx + i; F.append([a, a + nx, a + nx + 1, a + 1])
    ap = Part('apron', V, F, T, None, None, kind=LEATHER, tex='own_leather', detail=D_LEATHER, dscale=4., frays=False); n = mh.normals(ap.V, ap.F)
    if n[:, 2].mean() < 0: ap.F = [f[::-1] for f in ap.F]; ap.FT = [f[::-1] for f in ap.FT]
    ap.col = worn(ap.V, ap.F, lin('4b3323'), .2); W = sk.w(ap.V, 12); t = np.clip((h - .02 - ap.V[:, 1]) / .28, 0, 1)[:, None]; H = np.zeros_like(W); H[:, IDX['hips']] = .55; H[:, IDX['thighL']] = .225; H[:, IDX['thighR']] = .225; ap.W = W * (1 - t) + H * t; c.parts.append(ap); sk = Sk(c); Q, U = belt(c, sk, h + .085, .058, HIDE); sk = Sk(c)
    m = J(c, 'hips') * [0, 0, 1]
    def at(deg, y, off): a = np.radians(deg); d = np.array([np.sin(a), 0, np.cos(a)]); s, _ = sk.out(d * .5 + [0, y, m[2]], m + [0, y, 0], .05); return s + d * off, frame(d)
    K = dict(sk=sk, kind=LEATHER, tex='own_leather', detail=D_LEATHER)
    for i, (deg, w, hh, dd) in enumerate(((62, .10, .13, .055), (105, .12, .15, .065), (150, .10, .12, .06), (205, .13, .16, .065), (250, .11, .14, .06), (298, .09, .17, .045))):
        p, R = at(deg, h + .015, dd / 2); c.parts.append(box(p, R, (w, hh, dd), 'pouch', .40, 9, .005, .002, 20 + i, col=np.array(HIDE) * (1 + .15 * np.sin(i * 2)), **K)); c.parts.append(box(p + [0, hh * .33, 0] + R[:, 2] * .006, R, (w * 1.05, hh * .40, dd * 1.1), 'lid', .42, 7, .003, .001, 30 + i, col=np.array(HIDE) * .8, **K))
    for deg, L in ((82, .24), (228, .28), (275, .22)):   # spanner, hammer, screwdriver standing in their loops
        p, R = at(deg, h + .03, .045); C = np.linspace(-.5, .5, 8)[:, None] * [0, L, 0] + p; q = sweep(C, np.repeat([R[:, 2]], 8, 0), flat(.018, .007), name='tool', kind=METAL, detail=D_LEATHER, col=(.32, .31, .30)); q.W = np.repeat(sk.w(p[None], 20), len(q.V), 0); c.parts.append(q); k = box(p + [0, L * .5, 0], R, (.046, .036, .015), 'toolhead', .4, 5, 0, 0, 0, sk=sk, kind=METAL, detail=D_LEATHER, col=(.34, .33, .31)); c.parts.append(k)
    for g in (-1, 1): p, Q, U = strap(sk, [(.05 * g, h + .10, -.4), (.085 * g, u - .05, -.4), (.10 * g, u + .17, -.05), (.105 * g, u + .05, .4), (.085 * g, u - .08, .4)], lambda q: np.array([q[0] * .6, min(q[1], u + .02), J(c, 'upper')[2]]), .044, .008, 48, name='brace', tex='own_leather', col=HIDE); c.parts.append(p); c.parts.append(buckle(sk, Q[40], U[40], (Q[41] - Q[40]) / np.linalg.norm(Q[41] - Q[40]), .05))
    gloves(c, 'toigo_gloves_medium', col=(.16, .10, .055)); finish(c, 'eye_brown'); goggles(c); fuzz(c, jawline(c), 7, .013, (.022, .016, .013)); fuzz(c, scalp(c, .048), 6, .0085, (.020, .015, .012)); return c

def hug(c, C, lift):
    """Lay a head band on the skull: each point drops onto the skin and leans with it."""
    h = [p for p in c.parts if p.name == 'head'][0]; N = mh.normals(h.V, h.F); t = cKDTree(h.V); C = np.array(C); d, i = t.query(C, k=14); U = N[i].mean(1); U /= np.linalg.norm(U, axis=1, keepdims=True); U = np.array([np.roll(U, k, 0) for k in (-2, -1, 0, 1, 2)]).mean(0); U /= np.linalg.norm(U, axis=1, keepdims=True); g = ((h.V[i] - C[:, None]) * U[:, None]).sum(2).max(1); g = np.convolve(np.r_[g[-2:], g, g[:2]], np.ones(5) / 5, 'same')[2:-2]; return C + U * (g + lift)[:, None], U

def goggles(c):
    e = (J(c, 'eyeL') + J(c, 'eyeR')) / 2; hd = c.B[:13380]; cen = np.array([0, e[1] + .050, hd[hd[:, 1] > e[1]][:, 2].mean()]); tilt = mh.turn(np.array([0, 1., 0]), np.array([0, 1., -.10])); q = (hd - cen) @ tilt; a = np.arange(54) * 2 * np.pi / 54; k = np.abs(q[:, 1]) < .009; C, U = [], []
    for x in a: d = np.array([np.sin(x), 0, np.cos(x)]); C.append(cen + tilt @ (d * ((q[k] @ d).max() + .004))); U.append(tilt @ d)
    C, U = hug(c, C, .006); p = sweep(C, U, flat(.026, .005), True, name='gogglestrap', kind=LEATHER, tex='own_leather', detail=D_LEATHER, col=HIDE, bone='head'); c.parts.append(p)
    for g in (-1, 1): d = np.array([.42 * g, .10, .9]); d /= np.linalg.norm(d); s = cen + tilt @ (d * ((q[k] @ d).max() + .014)); R = frame(tilt @ d); c.parts += [ring(s, R, .029, .0060, 26, name='rim', kind=METAL, detail=D_LEATHER, col=(.50, .36, .18), bone='head'), ring(s - R[:, 2] * .010, R, .031, .0085, 26, name='cup', kind=LEATHER, tex='own_leather', detail=D_LEATHER, col=DARK, bone='head'), dome(s + R[:, 2] * .001, R, .027, .006, 20, 4, name='lens', kind=EYE, tex='own_lens', detail=D_LEATHER, bone='head')]
    c.parts.append(box(cen + [0, .010, q[k][:, 2].max() + .020], tilt, (.018, .010, .010), 'bridge', .5, 5, 0, 0, 0, kind=METAL, detail=D_LEATHER, col=(.45, .33, .17), bone='head'))

def vesper_look():
    c = vesper(); c.jaw = 0; legs(c, lin('23232b'), (.45, .42, .42), thick=.88, under=.016); c.wear('toigo_fisherman_sweater', only=trunk(c), tex='own_wool', detail=D_KNIT, dscale=7., col=lin('3a3336'), grow=-.004, frays=False); h, u = J(c, 'hips')[1], J(c, 'upper')[1]
    sewn(c, 'coat', PATTERNS['vesper']['coat'], NAVY, 'own_canvas', D_WOOL, tails=tails(c, dict(BL=160, BR=200, SL=95, SR=265, FL=40, FR=320), h + .02)); sk = Sk(c); w = J(c, 'spine')[1] + .02; collar(c, sk, .078, NAVY, 'own_canvas', D_WOOL, open_=.9, flare=.25, stand=.014); belt(c, sk, w, .052, HIDE)
    # sash over the belt, red, with its ends at the left hip
    sk = Sk(c); m = J(c, 'hips') * [0, 0, 1]; p, _, _ = strap(sk, [(np.sin(x) * .32, w + .012 + .006 * np.sin(2 * x), m[2] + np.cos(x) * .32) for x in np.arange(14) * 2 * np.pi / 14], lambda q: m + [0, q[1], 0], .058, .009, 70, closed=True, name='sash', kind=CLOTH, tex='own_wool', detail=D_LINEN, col=RED); p.col = worn(p.V, p.F, RED, .25); c.parts.append(p)
    # sling for the sword and a pouch
    sk = Sk(c); p, Q, U = strap(sk, [(-.12, w + .02, -.35), (.02, u - .10, -.4), (.10, u + .10, -.2), (.115, u + .17, 0), (.08, u + .02, .35), (-.05, u - .17, .4), (-.15, w + .03, .25)], lambda q: np.array([q[0] * .45, min(q[1], u + .02), J(c, 'upper')[2]]), .036, .006, 72, name='sling', tex='own_leather', col=HIDE); c.parts.append(p); s, d = sk.out(np.array([-.35, h + .06, -.30]), np.array([0, h + .06, m[2]]), .05); c.parts.append(box(s + d * .032, frame(d), (.13, .12, .062), 'pouch', .42, 9, .005, .002, 41, sk=sk, kind=LEATHER, tex='own_leather', detail=D_LEATHER, col=HIDE))
    scarf(c, lin('7a2320'), 'own_wool', D_LINEN, 2, .024); gloves(c, cut=True, col=(.045, .038, .036))
    # wrapped forearms
    sk = Skin(c)
    for g in 'LR':
        A, B_ = J(c, 'fore' + g), J(c, 'hand' + g); ax = B_ - A; o1 = np.cross(ax, [0, 0, 1.]); o1 /= np.linalg.norm(o1); o2 = np.cross(ax / np.linalg.norm(ax), o1); pts = [A + ax * (.60 + .055 * t) + (o1 * np.cos(t * 6.283) + o2 * np.sin(t * 6.283)) * .12 for t in np.arange(0, 6.01, .125)]; p, _, _ = strap(sk, pts, lambda q: A + ax * np.clip((q - A) @ ax / (ax @ ax), 0, 1), .024, .0035, 150, name='wrap', kind=CLOTH, tex='own_canvas', detail=D_LINEN, col=lin('4a4640')); c.parts.append(p)
    finish(c, 'eye_brown'); c.hair('rehmanpolanski_hair_bun_brown', tint=4, grow=.002); strands(c); headband(c, RED); return c

def headband(c, col):
    e = (J(c, 'eyeL') + J(c, 'eyeR')) / 2; ps = [p.V for p in c.parts if p.name == 'head']; hd = np.concatenate(ps); hd = hd[hd[:, 1] > e[1] - .03]; cen = np.array([0, e[1] + .062, np.median(hd[:, 2])]); tilt = mh.turn(np.array([0, 1., 0]), np.array([0, 1., .30])); q = (hd - cen) @ tilt; C, U = [], []; k = np.abs(q[:, 1]) < .006; a = np.arange(60) * 2 * np.pi / 60
    r = np.array([np.percentile((q[k] @ np.array([np.sin(x), 0, np.cos(x)])), 99.2) for x in a]); r = np.convolve(np.r_[r[-3:], r, r[:3]], np.ones(5) / 5, 'same')[3:-3] + .009
    for x, y in zip(a, r): d = np.array([np.sin(x), 0, np.cos(x)]); C.append(cen + tilt @ (d * y)); U.append(tilt @ d)
    C, U = hug(c, C, .009); p = sweep(C, U, flat(.026, .004), True, name='headband', kind=CLOTH, tex='own_wool', detail=D_LINEN, bone='head'); p.col = worn(p.V, p.F, col, .3); c.parts.append(p); kn = C[30]; c.extra = getattr(c, 'extra', []); b = len(c.extra)
    for s in range(3): c.extra.append((f'ribbon{s}', 'head' if s == 0 else f'ribbon{s - 1}', kn + [0, -.075 * s, -.012 - .010 * s]))
    for g in (-1, 1):
        L = .25 if g > 0 else .20; Z = catmull([kn + [.004 * g, 0, -.004], kn + [.018 * g, -.05, -.03], kn + [.026 * g, -L * .6, -.035], kn + [.034 * g, -L, -.03]], 18); t = sweep(Z, np.repeat([[.3 * g, 0, -1.]], 18, 0), flat(.024, .003), name='ribbon', kind=CLOTH, tex='own_wool', detail=D_LINEN, col=col); z = np.clip((kn[1] - t.V[:, 1]) / .075, 0, 3); W = np.zeros((len(t.V), len(NAMES) + b + 3)); W[:, IDX['head']] = np.clip(1 - z * 2, 0, 1)
        for s in range(3): W[:, len(NAMES) + b + s] = np.clip(1 - np.abs(z - s - .5), 0, 1) if s < 2 else np.clip(z - 1.5, 0, 1)
        t.W = W / np.maximum(W.sum(1, keepdims=True), 1e-9); c.parts.append(t)

def strands(c):
    """Loose locks that escaped the knot, in front of the ears and at the nape."""
    e = (J(c, 'eyeL') + J(c, 'eyeR')) / 2; r = np.random.RandomState(5)
    for i in range(22):
        g = 1 if i % 2 else -1; f = i < 12; z = r.uniform(-.02, .035) if f else r.uniform(-.13, -.10); x = (.066 if f else r.uniform(.01, .05)) * g; p0 = np.array([x, e[1] + r.uniform(.02, .07) - (0 if f else .07), J(c, 'head')[2] + z]); L = r.uniform(.09, .17); pts = catmull([p0, p0 + [.012 * g, -L * .35, .004], p0 + [.014 * g + r.uniform(-.006, .006), -L * .7, r.uniform(-.01, .014)], p0 + [r.uniform(-.004, .016) * g, -L, r.uniform(-.012, .020)]], 14); p = sweep(pts, np.repeat([[g, 0, .4]], 14, 0), [(-.0035, 0), (0, .0012), (.0035, 0), (0, -.0008)], taper=np.linspace(1, .15, 14), name='strand', kind=CLOTH, detail=D_WOOL, col=(.020, .017, .018), bone='head'); c.parts.append(p)

def warden_look(): import warden; return warden.warden_look()
def dredger_look(): import dredger; return dredger.dredger_look()
def bloom_look(): import bloom; return bloom.bloom_look()
import functools as _f
def _also(n): import bloom; return getattr(bloom, n)()
# the last pictures of a sheet are those a phone can leave out: see docs/JOIN-Bloom.md
ORDER = {'bloom': ['own_bark', 'own_root', 'own_rib', 'own_heart', 'skin_h_female_old', 'own_milk', 'own_weave', 'own_moss', 'own_canvas', 'own_leaf', 'own_leather', 'own_petal', 'own_fungus', 'own_wood', 'own_iron']}
ALSO = dict(bloom=[_f.partial(_also, 'root_look'), _f.partial(_also, 'pod_look')])   # things that share somebody's sheets
HEROES = dict(rook=rook_look, saint=saint_look, torque=torque_look, vesper=vesper_look, warden=warden_look, dredger=dredger_look, bloom=bloom_look)
