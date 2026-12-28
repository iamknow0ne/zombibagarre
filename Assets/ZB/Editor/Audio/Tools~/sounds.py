#!/usr/bin/env python3
"""Cuts and layers every one-shot sound. sounds.py [group ...] does only those; no argument does all.
A gun is three things here: `gun_x` (crack, body, punch, moving parts), and at run time a tail for the place it is fired in
(`tail_<weight>_open`, `tail_<weight>_street`) and what the shooter's hands do (`pump`, `bolt` ...)."""
import sys
from cut import *
J = {}
def g(f): J[f.__name__] = f; return f
T = lambda s: np.arange(int(s * SR)) / SR


def sub(f0, f1, sec, drop=.05, k=7.):
    """The push of air: a tone that falls, felt more than heard, with a little second harmonic so small speakers show it too."""
    t = T(sec); f = f1 + (f0 - f1) * np.exp(-t / drop); p = 2 * np.pi * np.cumsum(f) / SR; return (np.sin(p) + .25 * np.sin(2 * p)) * np.exp(-t * k) * np.clip(t / .0015, 0, 1)
def wind(sec, lo, hi, k): return bp(rng.standard_normal(int(sec * SR)), lo, hi) * np.exp(-T(sec) * k)
def shot(i, a=0, b=None, sec=.5, k=6.): return soft(go(L(i, a, b), -14)[:int(sec * SR)], k, .03)
def crackle(sec, rate, lo=900, hi=9000, k=0.):
    """Electric arc: hundreds of tiny discharges, bunched on the mains' hundred beats a second."""
    n = int(sec * SR); t = T(sec); p = rng.random(n) < rate / SR * (1 + np.sin(2 * np.pi * 100 * t)) ** 3; y = np.zeros(n)
    for _ in range(16): x = np.where(p & (rng.integers(0, 16, n) == 0), rng.normal(0, 1, n), 0); ir = np.exp(-np.arange(260) / U(12, 50)) * rng.standard_normal(260); y += ss.fftconvolve(x, ir)[:n]          # sixteen different sparks, so no colour repeats
    return bp(y, lo, hi) * np.exp(-t * k)


# ---------- guns ----------
RIFLE = lambda: [shot(162397, k=9), shot(162398, k=9), shot(162403, k=9), shot(427598, k=8), shot(396325, k=9), shot(396326, k=9), shot(396327, k=9)]
@g
def guns():
    clicks = many((386202, 386206, 386208), gap=.05, mx=.08)[:14]; clank = many((386214, 386215, 386219), mx=.12)[:6]; r = RIFLE(); boom = [shot(161342, sec=.5), shot(186951, sec=.7, k=7), shot(212678, sec=.6, k=8)]
    def gun(name, crack, body, f, low, mech, lu, n=8, bright=0, k=5., sec=.55):
        S = []
        for i in range(n):
            c, b = crack[i % len(crack)], body[(i * 2 + 1) % len(body)]; x = lay((hp(sp(c, U(.97, 1.05)), 700)[:int(.12 * SR)], -2), (sp(b, U(.92, 1.0)), 0, .0005), (sub(*f), low, .001), (sp(clicks[i % len(clicks)], U(.8, 1.1)), mech, U(.028, .045)), (sp(clank[i % len(clank)], U(1.2, 1.5)), mech - 5, U(.05, .065)))
            S.append(sat(punch(shelf(soft(x[:int(sec * SR)], k, .05), 3500, bright), .35), 1.7))
        out(name, S, lu, .0004, .08)
    gun('gun_carbine', r, r, (165, 58, .22, .03, 15), -4, -15, -12, 10, 1)
    nine = [shot(427592, k=10), shot(163456, k=8), shot(151065, sec=.4, k=12), shot(217805, sec=.4, k=14), shot(159703, sec=.4, k=12)] + [soft(go(x)[:int(.2 * SR)], 14, .03) for x in cut(L(201667), gap=.05, mx=.12)[:4]]
    gun('gun_smg', nine, nine, (190, 72, .13, .02, 24), -7, -12, -14, 12, 2, 11, .3)
    mag = [shot(346905, 0, 1.4, .7, 5), shot(346905, 1.5, None, .7, 5), shot(231248, .8, None, .7, 5), shot(151069, 0, .6, .6, 6), shot(49512, 0, 3, .7, 6)]; gun('gun_revolver', mag, mag, (140, 44, .4, .045, 9), -2, -17, -10.5, 8, 0, 4, .8)
    sg = [shot(159706, sec=.8, k=5), shot(159710, 0, .9, .8, 5), shot(159705, 0, .9, .8, 5), shot(163455, sec=.7, k=5), shot(257963, sec=.8, k=5), shot(184418, sec=.8, k=6)]; gun('gun_shotgun', sg, sg + [boom[0]], (125, 44, .36, .05, 11), -6, -18, -10, 8, 1, 3.4, .9)
    snp = [shot(431831, 2, None, .9, 4), shot(231245, 1, None, .9, 4), shot(163460, sec=.7, k=4), shot(386842, sec=.9, k=5)]; gun('gun_marksman', [r[0], r[3], snp[2]], snp, (130, 42, .42, .05, 9), -6, -16, -10, 7, 2, 2.8, 1.1)
    # a launcher coughs rather than cracks: tube, spring, air
    tube = [L(336487), L(164585), L(164581)]; spring = many((386195, 386196), mx=.3)[:4]; out('gun_launcher', [sat(lay((sub(150, 52, .32, .06, 13), -5), (sp(tube[i % 3], U(.95, 1.15))[:int(.5 * SR)], -5), (lp(sp(boom[i % 3], .9), 2600)[:int(.4 * SR)], 0), (wind(.28, 300, 2600, 14), -6, .004), (sp(spring[i % len(spring)], U(.7, .85)), -13, .03)), 1.5) for i in range(6)], -12.5, .001, .1)
    # the arc: one hard discharge, then what is left running along the ground
    weld = go(L(396240)); w = cut(L(396240), gap=.08, mx=.35)[:6]; out('gun_arc', [sat(lay((crackle(.5, 5200, 700, 11000, 7), 0), (sp(w[i % len(w)], U(.8, 1.1)), -2), (sub(210, 60, .3, .04, 11), -3), (sp(r[i % 7], .8)[:int(.09 * SR)], -7), (bp(np.sign(np.sin(2 * np.pi * U(96, 104) * T(.45))), 200, 5200) * np.exp(-T(.45) * 9), -10)), 1.4) for i in range(8)], -13.5, .0004, .1)
    pop = go(L(386162)); ig = [L(386379), L(386385), L(386380)]; out('flame_start', [lay((ig[i], 0), (sp(pop, .9)[:int(.6 * SR)], -3), (wind(.5, 120, 900, 5), -9)) for i in range(3)], -18, .002, .15); out('flame_end', [lay((soft(sp(L(386384), .7), 5), 0), (sp(L(386385), .6), -5)) for i in range(2)], -24, .01, .3)
    rush = lay((loopable(L(395883)), 0), (loopable(sp(L(244230), .7)), -5), (loopable(sp(L(186924), 1.2)), -4)); out('flame_loop', [loop(sat(shelf(rush, 1800, 3), 1.3), 3.2, .5)], -17, 0, 0)
def loopable(x): x = x / (np.abs(x).max() + 1e-9); return np.tile(x, 1 + int(4.2 * SR / len(x)))[:int(4.2 * SR)]

@g
def tails():
    """What the town does with a shot. Real recordings where the field answered well, and the same shots played into drawn façades."""
    lite, heavy, boom = [shot(162397), shot(427592, sec=.4), shot(427598)], [shot(346905, 0, 1.4), shot(431831, 2, None, .8), shot(163455)], [shot(388329, sec=1.4, k=2), shot(162261, sec=1.2, k=2), shot(268556, sec=1.4, k=2)]
    real = [go(L(396325, .05))[int(.12 * SR):], go(L(404561))[int(.12 * SR):], go(L(231245, 1))[int(.12 * SR):int(3 * SR)]]
    for name, S, lu, top in (('light', lite, -25, 5200), ('heavy', heavy, -21.5, 4200), ('boom', boom, -19, 2800)):
        for where in ('open', 'street'):
            V = []
            for i in range(4 if name != 'boom' else 3):
                x = lp(verb(S[i % 3], where, 3 + i), top, 1); p = [(x, 0)]
                if where == 'open': p.append((soft(sp(real[i % 3], U(.82, 1.0)), 1.2, .1), -4, .03))
                if name == 'boom': p.append((lp(sp(L(149966), U(.9, 1.1)), 400)[:int(3.4 * SR)], -3))
                y = lay(*p); V.append(fade(y[:int((3.3 if where == 'open' else 1.7) * SR)], .012, 1.1 if where == 'open' else .6))
            out(f'tail_{name}_{where}', V, lu, .008, .5)

@g
def hands():
    """Reloads in stages, and everything else fingers do to a weapon."""
    rat = many((386202, 386206, 386205), gap=.04, mx=.09)[:20]; bar_ = many((386214, 386215, 386218, 386219, 386196), mx=.25)[:8]; slide = many((386195, 412430, 387957), gap=.2, mx=.4)[:6]; cam = many((390620, 390621, 425245, 155385), gap=.1, mx=.25)[:16]; cloth = [trim(L(i), -34) for i in (172629, 172622, 172627)]; clip_ = many((405043,), gap=.2, mx=.3)[:10]; plas = many((427390, 431448), mx=.2)[:3]; brass = many((400115, 184744, 19778, 233410), mx=.3)[:6]
    c = lambda S, i, a=.9, b=1.1: sp(S[i % len(S)], U(a, b))
    out('mag_out', [lay((c(cam, i, .7, .9), 0), (c(slide, i, .9, 1.1), -4, .03), (c(clip_, i, .8, 1), -7, .07), (cloth[i % 3], -13, .05)) for i in range(5)], -23); out('mag_in', [lay((c(clip_, i, .7, .85), -4), (c(rat, i, .6, .75), 0, .055), (c(bar_, i, .7, .85)[:int(.1 * SR)], -4, .056), (lp(c(plas, i, .8, 1), 900), -9, .055)) for i in range(5)], -20.5)
    out('bolt', [lay((c(slide, i, 1.0, 1.2)[:int(.16 * SR)], -3), (c(cam, i + 3, .7, .85), -5, .02), (c(rat, i, .55, .7), 0, .13), (c(bar_, i, .85, 1.0)[:int(.12 * SR)], -3, .132)) for i in range(5)], -19.5)
    mos = [cut(L(159710, .95, 1.75), gap=.12, mx=.3)[:2], cut(L(159705, .95, 2.4), gap=.12, mx=.3)[:2], cut(L(233044, 1.7, 2.9), gap=.12, mx=.35)[:2], cut(L(233044, 4.9, 6.3), gap=.12, mx=.35)[:2]]; mos = [m for m in mos if len(m) == 2]
    out('pump', [lay((sp(m[0], U(.94, 1.04)), -1), (c(slide, i, .8, .95)[:int(.12 * SR)], -9, .03), (sp(m[1], U(.94, 1.04)), 0, U(.15, .18)), (lp(c(plas, i), 700), -9, .165)) for i, m in enumerate(mos)], -18.5)
    out('shell_in', [lay((c(clip_, i, .9, 1.1)[:int(.09 * SR)], -6), (c(rat, i + 4, .6, .8), 0, .06), (hp(c(plas, i, 1.1, 1.3), 260), -11, .055)) for i in range(6)], -23); spin = L(139001) if path_ok(139001) else L(386208); out('cyl_open', [lay((c(rat, i, .8, .95), 0), (c(clip_, i, .8, .9), -6, .03), (c(brass, i, .8, 1.0), -8, .12), (c(brass, i + 2, .8, 1.0), -10, .19), (c(brass, i + 3), -12, .24)) for i in range(3)], -22)
    out('cyl_spin', [fade(shelf(sp(spin, U(.7, .85)), 5000, -6), .01, .1) for _ in range(2)], -25); out('cyl_close', [lay((c(rat, i, .5, .6), 0), (c(bar_, i, .8, .95)[:int(.09 * SR)], -4)) for i in range(3)], -20)
    gas = L(398077); out('can_out', [lay((c(rat, i, .5, .6), -2), (hp(gas[int(.5 * SR):int(1.0 * SR)], 1800), -9, .04), (c(bar_, i, .6, .7), -4, .28)) for i in range(2)], -21, .001, .1); out('can_in', [lay((c(bar_, i, .55, .65), -2), (lp(L(164585), 400)[:int(.2 * SR)], -3), (c(rat, i, .5, .6), 0, .2), (c(rat, i + 3, .5, .6), -2, .29)) for i in range(2)], -19.5)
    out('cell_in', [lay((c(rat, i, .55, .7), 0), (c(bar_, i, .7, .8)[:int(.1 * SR)], -5), (bp(np.sin(2 * np.pi * np.cumsum(np.linspace(180, 1500, int(.5 * SR))) / SR) * np.sin(np.pi * T(.5) / .5) * (1 + .5 * np.sin(2 * np.pi * 100 * T(.5))), 150, 4000), -16, .08), (crackle(.35, 900), -14, .2)) for i in range(2)], -20.5, .001, .1)
    out('dry', [lay((c(rat, i, .85, 1.05), 0), (c(cam, i, .9, 1.1)[:int(.05 * SR)], -7, .012)) for i in range(5)], -23); out('draw_gun', [lay((cloth[i % 3], -5), (c(clip_, i, .8, 1), -2, .08), (c(cam, i, .8, .9), -5, .16)) for i in range(4)], -26, .005, .08)
    st = [trim(L(394338), -46), *many((245204,), gap=.5, mx=1.0, drop=30)[:3], trim(L(351367), -40)]; out('draw_blade', [lay((shelf(sp(x, U(.86, .98)), 7000, -3), 0), (cloth[i % 3], -12)) for i, x in enumerate(st)], -23, .003, .2)
def path_ok(i):
    try: path(i); return True
    except FileNotFoundError: return False

@g
def cases():
    b = many((400115, 400116, 400112, 400113, 233410, 349277, 184742, 184743, 151842), gap=.06, mx=.16)[:26]; sh = [go(L(i)) for i in (337233, 337234, 337235) if path_ok(i)]; near = many([i for i in (337233, 337234, 337235, 406091, 94122) if path_ok(i)], gap=.05, mx=.2)[:12] or b; S = []
    for i in range(12):   # a case bounces three to five times, each hop shorter, each ring its own
        t, h, p = 0, U(.13, .19), []; r = U(.92, 1.15)
        for k in range(int(rng.integers(3, 6))): src = near if k % 2 == 0 else b; p.append((sp(src[int(rng.integers(len(src)))], r * U(.95, 1.06)), -k * 4.5, t)); t += h; h *= U(.5, .62)
        S.append(shelf(lay(*p), 8000, -4))
    out('case_brass', S, -29, .0005, .08); pl = many((427390, 431448, 400866), mx=.2)[:4]; out('case_hull', [lay(*[(sp(hp(bell(pl[(i + k) % len(pl)], 900, 8), 380), U(1.5, 1.9))[:int(.06 * SR)], -k * 5, k * .13 * .75 ** k) for k in range(4)]) for i in range(6)], -30, .0005, .05)

# ---------- what is hit ----------
@g
def impacts():
    st = many((369981, 204110, 389692), gap=.08, mx=.3)[:16]; grit = [soft(x, 18) for x in many((353799, 398778, 401346), gap=.1, mx=.25)[:12]]; ric = many((386108, 386129, 386111), mx=.5)[:3]; crack = RIFLE(); wood = many((386222, 320733, 419928, 164472, 183451, 144945), gap=.2, mx=.35)[:12]; plate = many((340494, 164573, 340493, 414848, 386219), gap=.12, mx=.5)[:12]; gl = many((233606, 245410, 401619, 203368, 203372, 199906), gap=.15, mx=.7)[:10]; wet = [trim(clean(L(i)), -40) for i in (360942, 361030, 148972, 159663)] + many((379345, 413645), gap=.3, mx=.3)[:4]; fist = [trim(L(i), -32) for i in (209393, 348243, 416886, 416889, 416890)]; dust = [soft(wind(.35, 400, 4200, 12), 4) for _ in range(4)]
    tick = lambda i: hp(crack[i % 7], 2500)[:int(.012 * SR)]; c = lambda S, i, a=.9, b=1.1: sp(S[i % len(S)], U(a, b))
    out('imp_stone', [lay((tick(i), -5), (c(st, i, .75, 1.0), 0, .001), (c(grit, i, .8, 1.2), -9, .05), (c(grit, i + 5, .8, 1.3), -14, .13), (dust[i % 4], -15, .004)) for i in range(10)], -20, .0004, .08); out('imp_plaster', [lay((lp(c(st, i, .55, .7), 2600), 0), (dust[i % 4], -7, .002), (c(grit, i, .7, 1), -9, .07), (c(grit, i + 3, .7, 1), -12, .17), (c(grit, i + 7, .7, 1), -16, .26)) for i in range(7)], -21.5, .0006, .1)
    out('imp_wood', [lay((c(wood, i, .8, 1.0), 0), (tick(i), -9), (c(wood, i + 5, 1.1, 1.4)[:int(.1 * SR)], -12, .03)) for i in range(9)], -20, .0005, .08); out('imp_metal', [lay((c(plate, i, .85, 1.15), 0), (tick(i), -4), (c(plate, i + 4, 1.2, 1.5), -9, .002)) for i in range(10)], -20, .0004, .18)
    out('imp_glass', [lay((c(gl, i, .95, 1.15)[:int(.35 * SR)], 0), (tick(i), -5)) for i in range(6)], -21, .0004, .12); out('imp_dirt', [lay((lp(c(fist, i, .8, 1), 900), 0), (c(grit, i, .6, .8), -4, .004), (c(grit, i + 4, .8, 1), -10, .06)) for i in range(6)], -22, .0006, .08)
    sp_ = many((391948, 391949, 404829, 164595, 420223), gap=.2, mx=.5)[:7]; out('imp_water', [lay((c(sp_, i, .85, 1.1), 0), (lp(c(fist, i, .7, .9), 600), -7)) for i in range(6)], -22, .001, .12); out('imp_flesh', [lay((lp(c(fist, i, .75, .95), 2600), 0), (c(wet, i, .85, 1.1), -5, .003), (tick(i), -14)) for i in range(12)], -19.5, .0006, .08)
    out('ricochet', [fade(shelf(whine(U(2600, 3800), U(900, 1500), U(.35, .6)), 5000, -5), .002, .2) for _ in range(6)], -26, .002, .2)
    dry = [trim(L(i), -44) for i in (403642, 403643, 403644, 403645, 395423, 257926)] + many((234235, 174941, 249811), gap=.12, mx=.35)[:8]; out('head', [lay((c(dry, i, .7, .9), 0), (c(wet, i, .75, .95), -2, .012), (lp(c(fist, i, .7, .8), 1800), -2), (c(wet, i + 3, .9, 1.1), -8, .09)) for i in range(8)], -16.5, .0005, .12)
    chop = many((269484, 269483, 18621, 386223, 386224), gap=.25, mx=.45)[:9]; rip = [trim(L(i), -36) for i in (172623, 172628, 172625, 172626)]
    out('cut_flesh', [lay((c(chop, i, .85, 1.05), 0), (c(wet, i, .85, 1.05), -4, .012), (lp(c(fist, i, .7, .85), 1800), -6), (c(rip, i, .9, 1.1)[:int(.2 * SR)], -12, .01)) for i in range(10)], -16.5, .0005, .1); out('blunt_flesh', [lay((c(fist, i, .55, .7), 0), (sub(110, 45, .16, .03, 18), -4), (c(dry, i, .65, .8), -5, .008), (c(wet, i, .7, .85), -8, .02)) for i in range(8)], -15.5, .0006, .1)
    out('sever', [lay((c(chop, i, .72, .88), 0), (c(dry, i * 3, .7, .85), -1, .012), (c(rip, i, .8, 1)[:int(.4 * SR)], -7, .03), (c(wet, i * 2, .75, .85), -3, .07), (c(wet, i * 2 + 3, .9, 1.1), -8, .22)) for i in range(7)], -15, .0006, .14)
    cl = [soft(shelf(x, 5000, -4), 7, .03) for x in many((340493, 386215, 386214, 386196), gap=.2, mx=.7)[:9]]; out('blade_stone', [lay((c(cl, i, .85, 1.0), 0), (c(st, i, .8, 1), -2, .001), (c(grit, i, .9, 1.1), -11, .05)) for i in range(6)], -19, .0004, .2); out('blade_metal', [lay((c(cl, i, .75, .95), 0), (c(plate, i, .8, 1), -3, .001)) for i in range(6)], -18, .0004, .25)
def whine(f0, f1, sec):
    """A deflected bullet tumbling away: a narrow, wobbling band of air."""
    t = T(sec); f = f1 + (f0 - f1) * np.exp(-t * 4); a = 1 + .5 * np.sin(2 * np.pi * np.cumsum(38 + 60 * np.exp(-t * 5)) / SR); p = 2 * np.pi * np.cumsum(f * (1 + .004 * lp(rng.standard_normal(len(t)), 200) * 20)) / SR; return (np.sin(p) + .3 * np.sin(2.01 * p)) * a * np.exp(-t * 6) * np.clip(t / .01, 0, 1) + bp(rng.standard_normal(len(t)), f1, f0) * .1 * np.exp(-t * 7)

@g
def breaks():
    pane = [go(L(i)) for i in (389793, 233606, 199906, 321139, 273647, 328611, 245410)]; bits = many((352066, 352068, 257350, 203374, 208696, 376308), gap=.12, mx=.5)[:10]; crk = [trim(L(i), -42) for i in (164472, 354102, 319231, 183453, 183451, 144945, 354095)] + many((109359, 378292, 183450), gap=.25, mx=.7)[:6]; bits = [b[:int(.3 * SR)] for b in bits]; drop = [trim(L(i), -46) for i in (349263, 349264, 349265, 349266, 349268, 349270)]; dr = many((369981,), gap=.4, mx=1.2)[:8]; bk = many((204110,), gap=.12, mx=.5)[:6]; grit = [soft(x, 16) for x in many((353799, 398778, 401346), gap=.1, mx=.25)[:12]]; plate = [L(i) for i in (340494, 414848, 48980, 386219)]; c = lambda S, i, a=.9, b=1.1: sp(S[i % len(S)], U(a, b))
    rain = lambda S, n, t0, t1, g0: [(soft(c(S, int(rng.integers(99)), .8, 1.5), U(18, 45), .004), g0 - 10 * k / (2 * n) + U(-8, 1), t0 + (t1 - t0) * U(0, 1) ** 1.5) for k in range(2 * n)]          # falling bits: no rhythm, no two alike
    out('break_glass', [fade(lay((c(pane, i, .88, 1.05)[:int(1.6 * SR)], 0), (sub(130, 60, .2, .03, 14), -10), *rain(bits, 7, .25, 1.4, -10)), .0005, .3) for i in range(7)], -17, .0005, .3); out('break_wood', [lay((c(crk, i * 2, .62, .8), 0), (c(crk, i * 3 + 1, .9, 1.05), -4, .05), (c(drop, i, .75, .95), -4, .17), *rain(drop, 4, .3, .9, -11)) for i in range(7)], -16.5, .0006, .2)
    out('break_stone', [lay((c(dr, i, .55, .7), 0), (c(dr, i + 3, .7, .85), -3, .12), (c(bk, i, .7, .85), -4, .07), (sub(95, 40, .35, .05, 8), -5), *rain(grit, 12, .3, 1.7, -8)) for i in range(6)], -15.5, .0008, .3); out('break_plaster', [lay((lp(c(dr, i, .7, .85), 2600), 0), (soft(wind(.8, 300, 3200, 4), 2), -10, .03), *rain(grit, 9, .15, 1.1, -7)) for i in range(5)], -18, .0008, .25)
    out('break_metal', [lay((c(plate, i, .6, .75)[:int(1.4 * SR)], 0), (c(plate, i + 1, .9, 1.1)[:int(.7 * SR)], -5, .16), (c(plate, i + 2, 1.1, 1.3)[:int(.5 * SR)], -9, .33)) for i in range(5)], -16.5, .0006, .3); out('debris', [lay(*rain(grit + bk, 14, .1, 2.2, -4), *rain(bits, 4, .4, 1.9, -12)) for i in range(5)], -22, .02, .4)

@g
def blasts():
    big = [go(L(i), -5, .002)[:int(3 * SR)] for i in (388329, 268556, 268554, 162261)]; cr = [shot(163455), shot(212678, sec=.6), shot(394174, sec=.6)]; deb = clean(L(367622)); low = [L(149966), L(184651), L(186929)]; c = lambda S, i, a=.9, b=1.1: sp(S[i % len(S)], U(a, b))
    out('blast', [sat(punch(lay((c(cr, i, .75, .9), -1), (c(big, i, .8, .95), 0, .004), (sub(105, 27, 1.1, .11, 3.6), 1, .002), (lp(c(low, i, .8, 1), 500)[:int(1.6 * SR)], -2, .01), (soft(deb[int(.35 * SR):int(3.2 * SR)], .8), -13, .35)), .3), 1.9) for i in range(5)], -8.5, .0005, .7)
    woof = [L(386163), L(386164), L(386162)]; fl = [L(186932), L(323496), L(242721)]; gl = [go(L(i)) for i in (401619, 164539, 273647)]; out('blast_fire', [sat(lay((c(gl, i, .95, 1.05)[:int(.7 * SR)], -7), (c(woof, i, .7, .85)[:int(1.6 * SR)], 0, .03), (c(fl, i, .75, .9)[:int(2 * SR)], -3, .06), (sub(90, 34, .7, .1, 5), -2, .03)), 1.5) for i in range(4)], -12, .001, .6)
    ice = [trim(L(i), -46) for i in (262635, 262634, 406071, 406073, 406074, 406076)] + many((342546, 119452, 177214), gap=.2, mx=.7)[:6]; hiss = L(398077); out('blast_frost', [lay((soft(hp(hiss[int(1.2 * SR):int(3.0 * SR)], 900), 2.6), -7), (c(ice, i, .5, .65), 0), (c(ice, i + 4, .8, 1), -3, .05), (c(ice, i + 7, 1, 1.2), -5, .16), (c(ice, i + 2, 1.1, 1.3), -8, .31), (sub(120, 45, .4, .06, 8), -4)) for i in range(4)], -13.5, .001, .5)
    out('blast_shock', [sat(lay((crackle(1.4, 5200, 500, 11000, 2.6), -1), (sub(160, 38, .8, .08, 5), 0), (c(cr, i, .8, 1)[:int(.2 * SR)], -3), (bp(np.sign(np.sin(2 * np.pi * 50 * T(1.2))), 90, 3600) * np.exp(-T(1.2) * 3.4), -7), (sp(L(396240)[:int(1.2 * SR)], .8), -5, .05)), 1.4) for i in range(4)], -12, .0005, .5)
    pin = many((386213, 386214, 400115), mx=.3)[:4]; sw = [trim(clean(L(i), 20), -34) for i in (60007, 60009, 59995, 60005)]; out('pin', [lay((c(pin, i, 1.1, 1.3), 0), (c(many((390620,), gap=.1, mx=.1), i), -4, .07)) for i in range(3)], -24, .0006, .08); out('throw', [lay((c(sw, i, .8, 1), 0), (trim(L(172629), -34), -10)) for i in range(5)], -24, .008, .08); st = many((386215, 386214, 420102), mx=.2)[:5]; out('clink', [lay((c(st, i, .8, 1), 0), (c(st, i + 1, .9, 1.1), -6, .17), (c(st, i + 2), -11, .27)) for i in range(5)], -25, .0005, .1)
    ring = T(5); out('tinnitus', [fade((np.sin(2 * np.pi * 4180 * ring) + .5 * np.sin(2 * np.pi * 4196 * ring) + .22 * np.sin(2 * np.pi * 6270 * ring)) * np.exp(-ring * .9), .15, 1.5)], -38, .15, 1.5)

# ---------- blades ----------
@g
def swings():
    air = [trim(clean(L(i), 20), -34) for i in (59990, 59992, 59995, 60002, 60003, 60005, 60007, 60009, 60013)]; lite = [trim(clean(L(i)), -36) for i in (395264, 395265, 395266, 391952, 388281, 389690)]; big = cut(clean(L(393943)), gap=.35, mx=.7, tail=-34)[:5] + cut(clean(L(60010)), gap=.18, mx=.5)[:5]; ring = [trim(L(i), -60) for i in (118796, 118799)]; c = lambda S, i, a=.9, b=1.1: sp(S[i % len(S)], U(a, b))
    out('swing_blade', [fade(lay((c(air, i, 1.0, 1.2), 0), (c(lite, i, .95, 1.1), -4, .02), (hp(c(ring, i, 1, 1.1), 3000)[:int(.35 * SR)], -24, .03)), .02, .09) for i in range(10)], -22.5, .012, .08); out('swing_heavy', [fade(lay((c(air, i * 5 + 2, .6, .74), 0), (c(big, i, .72, .9), -2, .03), (lp(c(air, i, .45, .5), 500), -5, .04)), .03, .14) for i in range(8)], -19, .02, .12); out('swing_thrust', [fade(lay((c(air, i * 3, .9, 1.0), 0), (c(lite, i, .8, .9), -5, .01))[:int(.3 * SR)], .012, .1) for i in range(6)], -23, .01, .08)

# ---------- feet and bodies ----------
@g
def feet():
    thud = [trim(lp(L(i), 700), -26) for i in (166509, 345440, 251788, 422756)]; best = lambda S, n: sorted(S, key=lambda y: -loud(y))[:n]; c = lambda S, i, a=.9, b=1.05: sp(S[i % len(S)], U(a, b)); pick = lambda ids, n, **k: [y for i in ids if path_ok(i) for y in best(cut(clean(L(i), 12), **{**dict(gap=.22, mx=.32, rise=4.5, tail=-32), **k}), n)]
    st = pick((429317, 431902, 422756, 422762, 138095, 429314, 321543), 4); gr = pick((398778, 401346, 422758, 422747, 419931), 4); out('step_stone', [lay((c(st, i * 5, .82, .96), 0), (c(thud, i), -6, .002), (soft(c(gr, i * 3, 1.1, 1.3), 22), -12, .005)) for i in range(14)], -27, .001, .07)
    wt = pick((404472, 98489, 316579, 391949, 404829), 4, gap=.28, mx=.4, tail=-28); out('step_wet', [fade(lay((c(wt, i, .85, 1.1), 0), (c(wt, i + 3, 1.1, 1.3), -9, .06)), .003, .14) for i in range(12)], -29, .003, .12); out('step_dirt', [lay((c(pick_dirt(pick), i * 3), 0), (c(thud, i), -7, .003)) for i in range(10)], -27.5, .002, .07)
    wd = pick((405112, 119914, 168258, 275252), 4); out('step_wood', [c(wd, i, .85, 1) for i in range(10)], -26.5, .001, .08); mt = pick((422687, 421134, 421147, 421141), 3); out('step_metal', [c(mt, i, .8, 1) for i in range(8)], -26.5, .001, .1); gl = many((208696, 376308, 352066, 352068), gap=.15, mx=.35)[:6]; out('step_glass', [lay((c(gl, i, .9, 1.1), 0), (c(thud, i), -8)) for i in range(6)], -26, .001, .1)
    fall = [trim(L(i), -36) for i in (346692, 389665, 164585, 345440, 133282)]; fl = pick((389170, 431655, 78966, 389805), 4, gap=.15, tail=-24); wet = many((379345, 413645), gap=.3, mx=.3)[:4]; out('fall', [lay((c(fall, i, .6, .7), 0), (c(fall, i + 2, .75, .85), -3, .14), (c(fl, i, .6, .8), -8, .02), (c(wt, i, .8, 1), -10, .13), (c(wet, i), -12, .15), (c(st, i, .7, .8), -9, .22)) for i in range(9)], -19.5, .002, .16)
    out('dodge', [lay((c(fl, i, .65, .75), 0), (c(st, i * 3, .8, .9), -5, .05), (c(wt, i, .8, 1), -7, .06), (c(fl, i + 3, .7, .8), -4, .22), (c(st, i + 4, .8, .9), -6, .30)) for i in range(6)], -23.5, .01, .1); out('cloth', [fade(c(fl, i, .8, 1), .01, .09) for i in range(10)], -34, .01, .08)
_dirt = []
def pick_dirt(pick):
    if not _dirt: _dirt.extend(pick((353799, 422854, 429802, 431893, 422854), 5))
    return _dirt

@g
def interface():
    """Paper, ink, metal, a field radio's switches. Nothing that beeps."""
    pap = many((389465, 390864, 426256, 429508, 424606, 426815, 416495), gap=.1, mx=.3)[:14]; key = many((390620, 390621, 425245, 271010), gap=.08, mx=.1)[:12]; rat = many((386202, 386206), gap=.04, mx=.08)[:10]; wood = [trim(L(i), -40) for i in (406276, 406275, 406271, 406270)]; stamp = [L(164585), L(386226)]; c = lambda S, i, a=.9, b=1.1: sp(S[i % len(S)], U(a, b))
    out('ui_hover', [soft(shelf(c(pap, i, 1.1, 1.4), 6000, -4)[:int(.06 * SR)], 40, .006) for i in range(6)], -38, .003, .03); out('ui_click', [lay((c(rat, i, .7, .85), 0), (lp(c(wood, i, .8, .9), 1200)[:int(.08 * SR)], -3), (c(pap, i, 1, 1.2)[:int(.08 * SR)], -11, .01)) for i in range(4)], -27, .0008, .05); out('ui_back', [lay((c(pap, i, .8, .95)[:int(.14 * SR)], 0), (c(rat, i, .55, .65), -5, .03)) for i in range(3)], -29, .003, .06)
    out('ui_buy', [lay((c(rat, i, .5, .6), -2), (lp(c(wood, i, .55, .65), 900), 0), (sp(L(400115), .6), -13, .02), (c(pap, i), -8, .07)) for i in range(3)], -23, .0008, .12); out('ui_deny', [lay((lp(c(wood, i, .45, .5), 700), 0), (c(rat, i, .4, .45), -8), (lp(c(wood, i + 1, .42, .46), 700), -3, .10)) for i in range(2)], -25, .001, .1)
    out('ui_stamp', [sat(lay((lp(sp(stamp[0], .9), 500), 0), (sp(stamp[1], .7)[:int(.2 * SR)], -3), (c(pap, i, .7, .8)[:int(.12 * SR)], -9, .004), (c(rat, i, .5, .6), -9, .02)), 1.3) for i in range(3)], -18, .0006, .1); out('ui_paper', [lay((c(pap, i, .7, .85), 0), (c(pap, i + 5, .8, .95), -2, .12), (c(pap, i + 8, .9, 1.1), -6, .26)) for i in range(3)], -26, .006, .1)
    t = T(.5); teeth = np.zeros(len(t)); teeth[(np.arange(0, .5, 1 / 76) * SR).astype(int)] = 1; head = ss.fftconvolve(teeth, bp(rng.standard_normal(300), 900, 5200) * np.exp(-np.arange(300) / 60))[:len(t)]; out('ui_print', [lay((head, 0), (bp(rng.standard_normal(len(t)), 1500, 6000) * .2, -16), (c(rat, 3, .6, .7), -4, .47))], -33, .004, .06)
    bell_ = L(421829); drum = L(373914); out('ui_level', [lay((lp(sp(drum, 1.0), 500)[:int(1.6 * SR)], 0), (sp(bell_, .75)[:int(2.4 * SR)], -9, .02), (c(pap, 2, .8, .9), -12, .05))], -20, .001, 1.0); out('ui_go', [lay((lp(sp(drum, .72), 420)[:int(2.4 * SR)], 0), (sp(L(334683)[int(.1 * SR):], .7)[:int(1.4 * SR)], -5), (sp(bell_, .5)[:int(3 * SR)], -12, .1))], -17, .001, 1.3)
    out('pick_health', [lay((sp(L(391503)[int(.3 * SR):int(.75 * SR)], 1.0), 0), (trim(L(172622), -34), -4, .2))], -25, .004, .1); out('pick_ammo', [lay((c(rat, i, .6, .7), 0), (sp(L(400116), .7)[:int(.4 * SR)], -9, .04), (c(many((405043,), gap=.2, mx=.3), i, .8, .9), -3, .08)) for i in range(3)], -23, .001, .1); out('pick', [lay((c(pap, i, .8, .9), -3), (c(rat, i, .6, .7), 0, .06)) for i in range(3)], -25, .002, .08)
    # bullet time: the world leans back, then forward again
    lowrush = lp(verb(sub(90, 30, 1.2, .3, 2.5), 'street'), 400); air = sp(L(393943), .5)[:int(1.6 * SR)]; out('focus_in', [lay((lowrush[:int(1.8 * SR)], 0), (fade(air, .05, .8), -6), (sp(bell_, .35)[:int(2 * SR)], -13))], -20, .01, .8); out('focus_out', [lay((fade(air[::-1], .5, .03), 0), (sub(40, 95, .35, .2, 5), -4, len(air) / SR - .05))], -22, .2, .15)
    t = T(.9); beat = lp(sub(62, 38, .25, .05, 16), 200); out('heart', [lay((beat, 0), (sp(beat, 1.1), -4, .23))], -22, .004, .1)


if __name__ == '__main__':
    for n in sys.argv[1:] or J: print('##', n); J[n]()
    credits('sounds')
