#!/usr/bin/env python3
"""The infected, the warden and the survivors' own breath. voices.py [group ...]
A throat that no longer has anyone behind it: real belches, snores, grunts, retching and animals, slowed until the folds can be counted,
with breath over them and something wet underneath. No take shares its main recording with its neighbours."""
import sys
from cut import *
J = {}
def g(f): J[f.__name__] = f; return f
T = lambda s: np.arange(int(s * SR)) / SR


def bend(x, r0, r1, curve=1.):
    """Tape speed that slides from r0 to r1 while the sound lasts."""
    n = len(x); u = np.linspace(0, 1, n) ** curve; r = r0 + (r1 - r0) * u; pos = np.cumsum(r); pos = pos[pos < n - 2]; m = int(n / ((r0 + r1) / 2)) + 1
    if len(pos) < m: pos = np.cumsum(np.interp(np.linspace(0, 1, m), np.linspace(0, 1, n), r)); pos = pos[pos < n - 2]
    y = lp(x, min(16000, SR / 2 * .9 / max(r0, r1, 1)), 4) if max(r0, r1) > 1 else x; return np.interp(pos, np.arange(n), y)
def folds(x, hz=34, depth=.6):
    """Loose vocal folds: the voice flutters at an uneven low rate."""
    n = len(x); f = hz * (1 + .25 * lp(rng.standard_normal(n), 3) * 60); p = np.cumsum(np.clip(f, 14, 80)) / SR; a = 1 - depth + depth * np.abs(np.sin(np.pi * p)) ** .6 * 1.3; return x * a
def mouth(x, f1, f2, g1=7, g2=5): return bell(bell(x, f1, g1, 1.6), f2, g2, 2.2)
def tail(x, a=.02, b=.2): return fade(x, a, b)
def seg(i, a=0, b=None): return clean(L(i, a, b), 12)
def whole(ids, db=-34, mx=1.7): return [fade(trim(clean(L(i), 12), db)[:int(mx * SR)], .003, .2) for i in ids]
def pieces(ids, gap, mx, n=3, tail_=-34): return [y for i in ids for y in cut(clean(L(i), 12), gap=gap, mx=mx, rise=4, tail=tail_)[:n]]

BELCH = lambda: whole((399763, 399765, 399766, 399767, 399768, 399769, 399761, 399758, 399764, 399762, 399760, 399754, 399751, 399752, 399750, 399755, 399757, 399759, 389463, 387961, 387963, 392227, 12730, 234947))
GRUNT = lambda: pieces((427972, 256603), .5, .7, 7) + pieces((218895, 218894), .6, .9, 6)
AIR = lambda: [seg(396048, a, a + 1.4) for a in (0, .8, 1.4)] + [seg(426229, a, a + 2.2) for a in (.2, 3.0, 6.0, 7.2)] + [seg(434548, a, a + 1.2) for a in (.5, 3.2, 6)] + [seg(202271, a, a + 1.6) for a in (1, 4, 7)] + [seg(339182, a, a + 1.6) for a in (1, 5)]
WET = lambda: whole([i for i in (190580, 209576, 167454) if ok(i)], mx=.9) + pieces((370710,), .35, .8, 5) + pieces((411761,), .3, .7, 5)
BEAST = lambda: pieces((326743, 429124, 320345), .5, 1.8, 3) + [seg(261149, 0, 2), seg(20208, 1, 3), seg(20208, 5, 7), seg(337167, 2, 4), seg(337167, 7, 9)]
SNORE = lambda: pieces((432996, 419783, 406814), .8, 1.8, 5)
CRY = lambda: [trim(clean(L(i, *w), 12), -34) for i, w in ((396799, (0, 1.05)), (345450, ()), (178313, (.95, 2.85)), (243380, (.25, 2.3)), (243376, (.3, 2.9)), (249791, (.38, 1.6)), (257691, (.55, 2.35)), (416545, ()), (402861, ()), (221543, ()), (320247, ()))]
def ok(i):
    try: path(i); return True
    except FileNotFoundError: return False


def make(prefix, n, lu, r, vowels, air=-7, wet=-13, beast=None, rough=.45, hz=34, top=5200, extra=None):
    """Five moods from one kind of throat. r: how far down it is slowed; vowels: where the mouth resonates."""
    B, Gr, A, W, Be, Sn, Cr = BELCH(), GRUNT(), AIR(), WET(), BEAST(), SNORE(), CRY(); c = lambda S, k: S[k % len(S)]; o = int(rng.integers(40))
    def finish(x, k): f1, f2 = vowels[k % len(vowels)]; y = lp(mouth(folds(x, hz * U(.85, 1.2), rough), f1 * U(.92, 1.08), f2 * U(.92, 1.08)), top); return extra(y) if extra else y
    def add(main, k, a=air, w=wet, late=.0): p = [(main, 0), (sp(c(A, k * 3 + o), U(.72, .92))[:int((len(main) / SR + .35) * SR)], a, late), (sp(c(W, k * 5 + o), U(.6, .85)), w, len(main) / SR * U(.25, .6))]; return p
    out(prefix + '_idle', [tail(finish(lay(*add(bend(c(B if k % 3 else Sn, k + o), r * U(.95, 1.1), r * U(.75, .9)), k, air + 1)), k)[:int(3.1 * SR)], .06, .5) for k in range(n)], lu - 6, .05, .3)
    out(prefix + '_alert', [tail(finish(lay((sp(c(A, k * 2 + o + 1), 1.0)[:int(.45 * SR)], -8), *[(s, q, t + .16) for s, q, t in [(*p, 0)[:3] for p in add(bend(c(B, k * 2 + o + 5), r * .9, r * U(1.3, 1.55)), k + 4, air - 2)]]), k + 1)[:int(2.3 * SR)], .02, .35) for k in range(n)], lu - 2.5, .02, .2)
    def attack(k):
        p = add(bend(c(Gr + Cr if k % 2 else B, k * 3 + o), r * U(1.35, 1.5), r * U(1.0, 1.15)), k + 7, air - 1, wet - 2); b = c(Be, k + o); p.append((sp(b, U(.85, 1.1) * (r + .35))[:int(1.1 * SR)], beast if beast is not None else -7)); return tail(finish(sat(lay(*p), 2.2), k + 2)[:int(1.3 * SR)], .008, .2)
    out(prefix + '_attack', [attack(k) for k in range(n)], lu, .006, .15)
    out(prefix + '_pain', [tail(finish(sat(lay((bend(c(Gr, k * 2 + o), r * U(1.3, 1.5), r * U(.95, 1.1)), 0), (sp(c(W, k + o), U(.8, 1.0)), wet + 5, .05), (sp(c(B, k + o + 9), r * 1.35)[:int(.4 * SR)], -6, .02)), 1.6), k)[:int(.75 * SR)], .005, .15) for k in range(n)], lu - 2.5, .004, .12)
    def die(k):
        m = bend(c(Cr if k % 2 else Gr, k + o), r * U(1.25, 1.4), r * U(.7, .8), .8); e = len(m) / SR; return tail(finish(lay((m, 0), (bend(c(B, k * 3 + o + 2), r, r * .6), -4, e * .45), (sp(c(W, k * 2 + o), .7), -8, e * .8), (sp(c(A, k + o), .62), -8, e * .75)), k + 3)[:int(3.6 * SR)], .006, .9)
    out(prefix + '_death', [die(k) for k in range(n)], lu - 1.5, .005, .4)


@g
def walker(): make('walker', 14, -16, .62, ((430, 1000), (520, 1200), (380, 860), (600, 1100)))
@g
def runner(): make('runner', 9, -15.5, .86, ((640, 1500), (720, 1700), (560, 1900)), air=-4, wet=-15, beast=-4, hz=46, top=7600)
@g
def brute(): make('brute', 7, -13, .44, ((280, 640), (330, 760), (240, 700)), air=-10, wet=-10, beast=-1, rough=.6, hz=24, top=3400, extra=lambda y: lay((y, 0), (lp(sp(y, .5)[:len(y)], 180), -5)))
@g
def spitter():
    make('spitter', 8, -15.5, .74, ((800, 2100), (950, 2400), (700, 1800)), air=-6, wet=-3, beast=-9, rough=.7, hz=52, top=7000); W = WET(); h = L(398077); out('spitter_spit', [lay((sp(W[k % len(W)], U(1.0, 1.25)), 0), (soft(hp(h[int(k * .3 * SR):int((k * .3 + .5) * SR)], 1500), 7), -8, .05), (sp(BELCH()[k], 1.0)[:int(.25 * SR)], -5)) for k in range(5)], -18, .004, .12)
@g
def armored():
    def visor(y): d = int(.0021 * SR); z = bp(y, 260, 2600); w = np.zeros(len(z) + d * 3); w[:len(z)] += z; w[d:d + len(z)] += z * .55; w[2 * d:2 * d + len(z)] += z * .3; return bell(w, 850, 6, 2)[:len(y)]    # a voice shut in a helmet
    make('armored', 7, -15, .60, ((420, 980), (520, 900)), air=-3, wet=-14, extra=visor)
@g
def volatile(): make('volatile', 7, -15, .70, ((500, 1300), (620, 1500)), air=-9, wet=0, beast=-8, rough=.3, hz=18, top=5600)


@g
def warden():
    """Bronze first. The bell is pitched so its hum tone sits near 41 Hz and is felt in the chest; the flesh inside it answers."""
    def partials(f, sec, k): t = T(sec); return sum(a * np.sin(2 * np.pi * f * m * t + p) * np.exp(-t * k * d) for m, a, d, p in ((.5, 1.0, .55, 0), (1, .9, .8, 1), (1.19, .55, 1.0, 2), (1.5, .4, 1.3, .5), (2.0, .95, 1.5, 1.7), (2.51, .42, 2.2, .2), (2.66, .36, 2.4, 2.2), (3.01, .34, 3, 1), (4.1, .24, 4, .4), (5.4, .16, 5.5, 1.2))) * np.clip(t / .002, 0, 1)
    towers = [i for i in (432467, 432465) if ok(i)]; bowl = L(421829); strike = [L(i) for i in (386117, 386120, 386123, 386119)]; hall = lambda x, s: lay((x, 0), (verb(x, 'open', s), -7))
    def toll(k): f = (82.4, 81.0, 83.6, 82.0)[k]; return sat(hall(lay((partials(f, 7, .42), 0), (partials(f * 1.004, 7, .45), -5), (sp(bowl, .28)[:int(6 * SR)], -9), (lp(sp(strike[k], .5), 2400), -6), (np.sin(2 * np.pi * np.cumsum(28 + 30 * np.exp(-T(1.4) / .07)) / SR) * np.exp(-T(1.4) * 2.6), -1)), 5 + k), 1.5)
    out('warden_bell', [toll(k)[:int(7 * SR)] for k in range(4)], -11, .001, 2.5)
    Be, B, Cr, W, A = BEAST(), BELCH(), CRY(), WET(), AIR(); c = lambda S, k: S[k % len(S)]; low = lambda x: lay((x, 0), (lp(sp(x, .5)[:len(x)], 140), -3)); metal = [seg(i) for i in (394673, 429130, 395042, 395041)]; plates = many((340494, 48980, 414848), gap=.15, mx=.9)[:6]
    def roar(k, sec, r): x = lay((bend(c(Be, k), r, r * .7), 0), (bend(c(Be, k + 3), r * 1.1, r * .8), -3, .12), (bend(c(Cr, k + 2), r * .8, r * .6), -5, .1), (bend(c(B, k * 2), r * .8, r * .6), -4, .2)); return low(lp(mouth(folds(sat(x, 2.4), 22, .5), 230, 620), 3600))[:int(sec * SR)]
    out('warden_roar', [tail(lay((roar(k, 4.2, .5), 0), (toll(k)[:int(5 * SR)], -4, .25)), .03, 1.4) for k in range(3)], -10.5, .02, 1.2); out('warden_attack', [tail(lay((roar(k + 3, 1.7, .62), 0), (sp(c(metal, k), .5)[int(.3 * SR):int(1.5 * SR)], -9), (sp(c(plates, k), .5), -7, .3)), .01, .4) for k in range(5)], -13, .008, .3)
    out('warden_pain', [tail(lay((roar(k + 5, 1.1, .7), 0), (lp(sp(c(plates, k), .55), 3000), -1), (partials(82.4, 1.6, 2.2), -7, .01)), .003, .3) for k in range(5)], -13.5, .002, .3); out('warden_idle', [tail(lay((sp(c(A, k * 2), .42), -2), (folds(bend(c(B, k * 3 + 1), .36, .30), 17, .6), 0, .2), (sp(c(metal, k), .42)[int(.5 * SR):int(2.7 * SR)], -11, .3), (partials(82.4, 2.6, 1.2), -14, .5)), .1, .8) for k in range(5)], -19, .08, .7)
    def fall(k): return lay((roar(k + 1, 4.5, .42), 0), (toll(k), -2, 1.6), (partials(77, 6, .5), -4, 3.1), *[(sp(c(plates, k + j), .45), -5 - j, 1.9 + j * .55) for j in range(5)], (sp(c(W, k), .4), -10, 3))
    out('warden_death', [tail(fall(k)[:int(9 * SR)], .02, 3) for k in range(2)], -10, .01, 3); out('warden_step', [sat(lay((np.sin(2 * np.pi * np.cumsum(30 + 42 * np.exp(-T(.7) / .05)) / SR) * np.exp(-T(.7) * 6), 0), (lp(sp(c(plates, k), .6), 1800), -9), (lp(sp(L(369074), .8), 600)[:int(.6 * SR)], -4)), 1.4) for k in range(5)], -15, .001, .2)


@g
def heroes():
    """The four who still have a voice. Two registers, never a word."""
    e1 = pieces((427972,), .5, .6, 9); e2 = pieces((218895, 218894), .6, .8, 7); hurt = pieces((256603,), .9, .8, 6) + pieces((128227,), .45, .6, 4) + [trim(L(i), -36) for i in (252231, 221543)]; f = [i for i in (384214, 426271, 241591) if ok(i)]; hi = pieces((399626,), .3, .9, 2) + pieces((384214,), .4, .6, 8) if f else hurt; c = lambda S, k: S[k % len(S)]
    out('m_hurt', [sp(c(hurt, k), U(.92, 1.0)) for k in range(9)], -21, .003, .08); out('m_effort', [sp(c(e2 + e1, k * 2), U(.95, 1.02)) for k in range(9)], -25, .004, .06); out('m_die', [lay((sp(L(345450), .94), 0), (sp(L(190580), .85), -15, .9)), lay((sp(L(243380, .25, 2.3), .92), 0), (L(190580), -16, 1.1))], -19, .006, .4)
    up = lambda x, r: bell(sp(x, r), 1900, 3, 1.2); out('f_hurt', [up(c(hurt + hi, k * 2 + 1), U(1.30, 1.42)) for k in range(9)], -21.5, .003, .08); out('f_effort', [up(c(e2 + hi, k * 2), U(1.32, 1.42)) for k in range(9)], -25.5, .004, .06); out('f_die', [lay((up(L(243376, .3, 2.9), 1.34), 0), (sp(L(190580), .95), -17, 1.2)), lay((up(L(257691, .55, 2.35), 1.36), 0), (L(190580), -17, .9))], -19.5, .006, .4)
    b = L(434548); out('breath_low', [tail(clean(b[int(a * SR):int((a + 1.7) * SR)], 14), .08, .3) for a in (.4, 2.4, 4.6, 6.8)], -29, .06, .3)


if __name__ == '__main__':
    for n in sys.argv[1:] or J: print('##', n); J[n]()
    credits('voices')
