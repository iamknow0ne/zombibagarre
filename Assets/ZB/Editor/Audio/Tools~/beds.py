#!/usr/bin/env python3
"""What the town sounds like when nobody is shooting. Loops go to Resources/Audio/Bed (ogg), far-off events to Fx as far_*.
beds.py [loops far]"""
import subprocess, sys
from cut import *
J = {}
def g(f): J[f.__name__] = f; return f
T = lambda s: np.arange(int(s * SR)) / SR


def wide(x, sec, xf=2.5, off=None):
    """One recording heard by two ears: the same place, a different moment on each side."""
    n = int((sec + xf) * SR); x = np.tile(x, 1 + int(2.2 * n / len(x))) if len(x) < 2.2 * n else x
    if len(x) < 2 * n: pass
    a = loop(join(x, n), sec, xf); o = int((off or sec * .43) * SR); return np.stack([a, np.roll(a, o)], 1)
def join(x, n, xf=1.2):
    """Makes a recording long enough by overlapping it with itself, equal power, never at the same place."""
    k = int(xf * SR)
    if len(x) >= n: return x[:n]
    y = x.copy()
    while len(y) < n: t = np.linspace(0, 1, k); s = int(rng.integers(0, max(1, len(x) // 4))); z = x[s:]; y = np.concatenate([y[:-k], y[-k:] * np.sqrt(1 - t) + z[:k] * np.sqrt(t), z[k:]])
    return y[:n]
def even(x, w=.6, amt=.7):
    """Takes the loudest events down so that a loop does not give itself away."""
    e, h = env(x, 50); e = np.interp(np.arange(len(x)), np.arange(len(e)) * h, ss.medfilt(e, 2 * int(w / .05 / 2) + 1) + 1e-6); return x * (np.median(e) / e) ** amt
def write(name, x, lu):
    os.makedirs(OUT + '/Bed', exist_ok=True); x = lim(x * 10 ** ((lu - lufs(x)) / 20), .8); w = f'/tmp/zb_{name}.wav'; wf.write(w, SR, (x * 32767).astype('i2')); subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', w, '-c:a', 'libvorbis', '-q:a', '4', f'{OUT}/Bed/{name}.ogg'], check=True); os.remove(w)
    m = x if x.ndim == 1 else x.mean(1); e, h = env(m, 100); d = 20 * np.log10(e); seam = abs(20 * np.log10((np.abs(m[:400]).mean() + 1e-6) / (np.abs(m[-400:]).mean() + 1e-6))); print(f"{name:14s} {len(x)/SR:5.1f}s {lufs(x):6.1f} LUFS  swing {np.percentile(d,95)-np.percentile(d,5):4.1f} dB  seam {seam:4.1f} dB  centre {measure(m[:SR*4])['centroid']:5.0f}Hz", flush=True)


@g
def loops():
    w1, w2, w3 = lp(L(256862), 1400), L(411846), L(79253); write('wind', wide(even(join(w1, int(40 * SR)), 1.5, .5), 32) * 1. + wide(shelf(even(join(w2, int(40 * SR))), 3000, -8), 32, off=9) * .10 + wide(join(even(w3), int(40 * SR)), 32, off=17) * .12, -30)
    st = [even(clean(L(i), 0)) for i in (395937, 323427, 398741)]; write('rain_street', wide(join(st[0], int(34 * SR)), 28) + wide(join(st[1], int(34 * SR)), 28, off=7) * .6, -27); write('rain_soft', wide(join(even(L(137022)), int(30 * SR)), 24) + wide(join(even(L(101676)), int(30 * SR)), 24, off=5) * .5, -30)
    gut = even(L(398737), .4, .5); spout = even(L(427602), .4, .5); write('gutter', loop(join(gut, int(20 * SR)), 17, 2), -26); write('rain_roof', wide(join(even(L(415236)), int(26 * SR)), 22) * .8 + wide(join(even(L(398742)), int(26 * SR)), 22, off=6) * .7, -28); write('spout', loop(join(spout, int(20 * SR)), 17, 2), -26)
    # a sodium lamp: mains hum, its harmonics, and a ballast that is about to go
    t = T(12); n = len(t); a = sum(k_ * np.sin(2 * np.pi * 100 * h * t + h) for h, k_ in ((1, 1), (2, .5), (3, .55), (4, .2), (5, .3), (7, .16), (9, .08), (12, .05))); fl = lp(rng.standard_normal(n), 1.2); fl = 1 + .25 * fl / fl.std(); rasp = bp(np.tanh(a * 4), 900, 5200) * .10 * np.clip(fl, .2, 2); write('lamp', loop((a * .35 + rasp) * (1 + .06 * fl) + bp(rng.standard_normal(n), 2000, 7000) * .02, 10, 1.5), -28)
    small = even(L(234550), .3, .3); crk = L(363092); big = L(186924); write('fire_small', loop(join(small, int(18 * SR)) + .5 * join(L(422850), int(18 * SR)), 15, 2), -24); write('fire_big', loop(sat(join(big, int(20 * SR)) * 1. + join(nrm(crk), int(20 * SR)) * .6 + join(nrm(small), int(20 * SR)) * .5, 1.2), 17, 2), -21)
    # far under everything: a town that is not empty
    hum = lp(L(134953), 700); write('town', wide(join(even(hum), int(40 * SR)), 32) + wide(join(even(lp(L(405054), 500)), int(40 * SR)), 32, off=11) * .5, -36)


@g
def far():
    """Things that happen three streets away: every one is played into the square and loses its top on the way."""
    away = lambda x, cut_=1600, s=1: lp(lay((x, -7), (verb(x, 'open', s), 0), (verb(verb(x, 'open', s + 3)[:int(3 * SR)], 'open', s + 5), -6)), cut_, 2)
    dogs = [trim(clean(L(i, *w), 14), -30) for i, w in ((390805, (0, 6)), (390804, (0, 8)), (420448, ()), (410555, (0, 5)), (418156, (1, 6)), (398430, (0, 7)), (420447, ()))]; out('far_dog', [fade(away(sp(d, U(.86, .98))[:int(5 * SR)], 1500, k)[:int(8 * SR)], .02, 1.5) for k, d in enumerate(dogs)], -33, .02, 1)
    sir = [L(262278, 0, 12), L(421017, 3, 13), L(203720, 0, 10), L(159686, 0, 10)]; out('far_siren', [fade(away(sp(x, U(.9, 1.0)), 1050, k), 2.5, 4) for k, x in enumerate(sir)], -37, 2, 3); guns = [go(L(i)) for i in (431822, 431828, 162397, 346905)]; out('far_gun', [fade(away(lay(*[(guns[(k + j) % 4][:int(1.5 * SR)], -U(0, 5), t) for j, t in enumerate(np.cumsum([0, *[U(.25, 1.1) for _ in range(int(rng.integers(0, 4)))]]))]), 1300, k)[:int(7 * SR)], .004, 2) for k in range(6)], -31, .004, 1.5)
    metal = [L(394673, 0, 4), L(429130, 0, 4), L(395041, 0, 4), L(399453), L(176542), L(334683)]; out('far_metal', [fade(away(sp(x, U(.7, .9)), 1900, k)[:int(6 * SR)], .02, 1.5) for k, x in enumerate(metal)], -35, .02, 1); gl = [L(389793), L(245410), L(347783, 0, 3)]; out('far_glass', [fade(away(x, 2600, k)[:int(5 * SR)], .004, 1.2) for k, x in enumerate(gl)], -36, .004, 1)
    import glob; v = sorted(glob.glob(f'{OUT}/Fx/walker_*~*.ogg')) + sorted(glob.glob(f'{OUT}/Fx/runner_alert~*.ogg')); rd = load; crowd = lambda: lay(*[(sp(rd(v[int(rng.integers(len(v)))]), U(.85, 1.1)), -U(0, 9), U(0, 5)) for _ in range(13)]); out('far_crowd', [fade(away(crowd(), 1100, k)[:int(9 * SR)], 1, 2.5) for k in range(5)], -35, .8, 2)
    # the church tells the hour, whether anyone is there or not
    tw = L(432467); t = T(8); f = 196.; bellv = lambda r: sum(a * np.sin(2 * np.pi * f * r * m * t + p) * np.exp(-t * d) for m, a, d, p in ((.5, .8, .30, 0), (1, 1, .55, 1), (1.19, .6, .7, 2), (1.5, .35, .9, .4), (2, .7, 1.1, 1.7), (2.52, .25, 1.7, 2), (3.01, .25, 2, 1), (4.12, .14, 3, .3), (5.43, .08, 4.2, .9))) * np.clip(t / .002, 0, 1)
    out('far_bell', [fade(away(lay((bellv(r), 0), (tw[:int(6 * SR)], -14)), 2200, k)[:int(9 * SR)], .001, 3) for k, r in enumerate((1, .998, 1.002))], -31, .001, 2.5); out('wave_start', [fade(lay((lp(verb(bellv(.75), 'open', 4), 3200), 0), (lp(verb(bellv(1.5), 'open', 6), 2600), -9, .02), (sp(L(373914), .8)[:int(3 * SR)], -9), (lp(sp(L(149966), .8), 260), -12), (away(crowd(), 1200, 2)[:int(6 * SR)], -10, .5))[:int(7 * SR)], .001, 3)], -18, .001, 2.5)
    out('wave_clear', [fade(lay((lp(sp(L(375540), .8)[:int(5 * SR)], 1400), 0), (verb(sp(L(373569), 1.0)[:int(2 * SR)], 'open'), -5, .1), (clean(L(434548, .4, 2.4), 14), -13, .5))[:int(6 * SR)], .02, 2.5)], -23, .02, 2)
    th = [L(414064), L(434352, 0, 12), L(242013) if os.path.exists(SRC[1] + '/242013.wav') else L(414064)]; out('far_thunder', [fade(lp(sp(x, U(.85, 1)), 900)[:int(11 * SR)], .05, 3) for x in th], -26, .04, 2.5)


if __name__ == '__main__':
    for n in sys.argv[1:] or J: print('##', n); J[n]()
    credits('beds')
