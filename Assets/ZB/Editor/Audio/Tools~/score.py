#!/usr/bin/env python3
"""The music of Saint-Roch, played note by note into stems that loop together.
Real players: Versilian Studios Chamber Orchestra 2 CE (CC0), one steady C on an old Hohner accordion (CC0), a throat singer (CC0).
Drawn here: the hurdy-gurdy, the distorted bass, and the screws between the piano's strings.
  score.py [menu lull fight boss ends]
The tune: a musette waltz someone still remembers, D minor, A D C# D F E. Whole in the menu, in pieces everywhere else."""
import subprocess, sys
from cut import *
J = {}; META = json.load(open(CC0)); NAMES = {'C': 0, 'C#': 1, 'D': 2, 'D#': 3, 'E': 4, 'E#': 5, 'F': 5, 'F#': 7, 'G': 7, 'A': 9, 'A#': 10, 'B': 11}      # the library writes F# where it means G
def piece(f): J[f.__name__] = f; return f
T = lambda s: np.arange(int(s * SR)) / SR
def hz(m): return 440 * 2 ** ((m - 69) / 12)
def N(s):                       # "D3" -> midi, "Eb2" too
    k = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}[s[0]]; k += {'#': 1, 'b': -1}.get(s[1], 0); return k + 12 * (int(s[-1]) + 1)


# ---------- players ----------
class Section:
    """A family of recordings, one articulation. Plays any note from the nearest recording."""
    def __init__(self, want, gain=1., trimdb=-30):
        self.S = []; self.gain = gain; self.turn = 0
        for i, v in META.items():
            if v['uploader'] != 'Samulis' or not v['title'].startswith(want): continue
            try: path(i)
            except FileNotFoundError: continue
            n = v['title'].split(' - ')[-1].split(' ')[0]; self.S.append((NAMES[n[:-1]] + 12 * (int(n[-1]) + 1), i))
        self.trim = trimdb; assert self.S, want
    def play(self, m, dur, vel=1., rel=.12, start=0):
        d = min(abs(k - m) for k, _ in self.S); near = [q for q in self.S if abs(q[0] - m) <= d + 2.01]; self.turn += 1; k, i = near[self.turn % len(near)]; x = go(L(i, low=22), self.trim, .004); x = nrm(x[:int(12 * SR)]); x = sp(x, 2 ** ((m - k + U(-.05, .05)) / 12))[int(start * SR):]
        n = min(len(x), int((dur + rel) * SR)); return fade(x[:n], .003 if start == 0 else .15, rel) * vel * self.gain


_acc = None
def accordion(m, dur, vel=1., detune=.17, attack=.07):
    """Three reeds a note, never quite agreeing: that is what makes it sound like Paris, and at night, like nobody is well."""
    global _acc
    if _acc is None: _acc = nrm(L(178092, .5, 4.4))
    x = 0
    for c, g in ((0, 1), (detune, .8), (-detune * .85, .7)):
        r = 2 ** ((m - 72 + c) / 12); y = sp(_acc, r); n = int((dur + .25) * SR)
        while len(y) < n: k = int(.4 * SR); t = np.linspace(0, 1, k); y = np.concatenate([y[:-k], y[-k:] * np.sqrt(1 - t) + y[k:2 * k] * np.sqrt(t), y[2 * k:]])
        x = x + y[:n] * g
    e = np.clip(np.arange(len(x)) / (attack * SR), 0, 1); b = 1 + .10 * np.sin(2 * np.pi * U(.3, .5) * np.arange(len(x)) / SR + U(0, 6)); return fade(lp(x * e * b, 4200), .01, .22) * vel * .4


def gurdy(notes, dur, buzz=()):
    """Wheel, two drones and a melody string; `buzz` are the moments the wrist snaps the wheel and the loose bridge rattles. notes: (midi, start, length)"""
    n = int((dur + .4) * SR); t = np.arange(n) / SR; wheel = 1 + .16 * np.sin(2 * np.pi * 1.7 * t) + .05 * lp(rng.standard_normal(n), 6) * 30
    def string(f, a): ph = np.cumsum(f * (1 + .0012 * np.sin(2 * np.pi * 5.1 * t))) / SR; s = sum(np.sin(2 * np.pi * k * ph + k * k) / k ** .85 * (1 + .5 * np.cos(k * 1.3)) for k in range(1, 22)); return s * a
    mel = np.zeros(n); f = np.zeros(n); last = hz(notes[0][0])
    for m, s, l in notes: i, j = int(s * SR), int((s + l) * SR); f[i:] = hz(m); mel[i:j] = np.minimum(1, (np.arange(min(j, n) - i)) / (.03 * SR))
    f[f == 0] = last; f = np.exp(ss.filtfilt(*ss.butter(1, 40 / (SR / 2)), np.log(f))); x = string(f, 1) * lp(mel, 30) + .42 * string(np.full(n, hz(50)), 1) + .30 * string(np.full(n, hz(57)), 1); x = x * wheel + bp(rng.standard_normal(n), 1500, 6000) * .5 * wheel
    dog = np.zeros(n)
    for b in buzz: i = int(b * SR); k = min(n - i, int(.13 * SR)); dog[i:i + k] += np.exp(-np.arange(k) / (.045 * SR))
    x += np.tanh(string(np.full(n, hz(50)), 6)) * dog * 2.4 * (ss.square(2 * np.pi * hz(50) * t, .12) * .5 + .5); return fade(bell(bp(x, 170, 5200), 1150, 5, 1.4), .03, .35) * .10


def bass(m, dur, vel=1., grit=5., bend_=0):
    """Low E pulled too hard through a small broken amplifier."""
    t = T(dur + .05); f = hz(m) * 2 ** (bend_ * np.exp(-t * 9) / 12); p = np.cumsum(f) / SR; x = (2 * (p % 1) - 1) + .6 * np.sign(np.sin(2 * np.pi * p * 1.003)) + .9 * np.sin(2 * np.pi * p); pick_ = bp(rng.standard_normal(len(t)), 900, 4000) * np.exp(-t * 90) * 1.2; x = (x * (.55 + .45 * np.exp(-t * 6)) + pick_)
    y = np.tanh(hp(x, 60) * grit); y = np.tanh(bell(hp(y, 120), 900, 7, .8) * 1.6); y = bell(bell(lp(hp(y, 100), 3600, 4), 480, -4, 1), 1900, 6, 1.4) * .75 + np.sin(2 * np.pi * p) * .26; return fade(y, .002, .05) * vel * .5


def prepared(m, dur=2.4, vel=1., rattle=.5):
    """A piano with bolts and felt between its strings: a struck thud, a dull inharmonic note, something loose that rings after."""
    t = T(dur); f = hz(m); x = sum(a * np.sin(2 * np.pi * f * k * np.sqrt(1 + .0011 * k * k) * t + k) * np.exp(-t * (1.3 + .75 * k)) for k, a in enumerate((1, .8, .45, .5, .25, .22, .12, .10), 1)); bolt_ = sum(a * np.sin(2 * np.pi * f * q * t) * np.exp(-t * d) for q, a, d in ((2.76, .32, 3.2), (4.07, .2, 4.5), (5.43, .16, 6), (6.8, .08, 9)))
    felt = lp(rng.standard_normal(len(t)), 420) * np.exp(-t * 34) * 5; buzz = bp(x * (1 + .8 * np.sign(np.sin(2 * np.pi * f * .5 * t))), 900, 5200) * np.exp(-t * 5); return fade(lp(x + bolt_ * rattle * 1.4 + felt * .30 + buzz * rattle * .5, 3600) * np.clip(t / .0015, 0, 1), .001, .3) * vel * .28


KIT = {}
def hit(name, vel=1., r=1.):
    if not KIT:
        KIT.update(deep=lay((sp(L(369075), .8)[:int(.9 * SR)], 0), (sp(L(164585), .85), -2)), skin=lay((sp(L(369114), .95)[:int(.5 * SR)], 0), (lp(sp(L(406276), .7), 2600), -7)), low=lay((trim(L(373914), -40)[:int(1.8 * SR)], 0), (sp(L(369073), .7), -4)), tim=go(L(373910))[:int(1.5 * SR)], anvil=shelf(sp(L(386117), .62), 3800, -7), sheet=shelf(sp(L(340494), .7)[:int(1.3 * SR)], 3000, -5), door=sp(L(48980), .8)[:int(1.0 * SR)], stick=sp(L(406275), 1.15)[:int(.2 * SR)], snare=lay((sp(L(369114), 1.35)[:int(.25 * SR)], 0), (soft(sp(L(48980), 1.7)[:int(.2 * SR)], 16), -5), (soft(sp(L(406272), .8), 12), -6), (soft(L(386213), 22), -16, .004)), chain=soft(L(386213), 9), gong=lp(sp(go(L(375533)), .6)[:int(7 * SR)], 1800))
        for k in KIT: KIT[k] = nrm(go(KIT[k], -24, .001) if k != 'gong' else KIT[k])
    x = KIT[name]; return (sp(x, r) if abs(r - 1) > .01 else x) * vel


# ---------- the desk ----------
_hall = None
def hall():
    """Two different ears of the same stone nave."""
    global _hall
    if _hall is None:
        n = int(2.9 * SR); t = np.arange(n) / SR; H = []
        for s in (1, 2):
            r = np.random.default_rng(s); y = r.standard_normal(n) * np.exp(-t * 2.5) * np.clip(t / .03, 0, 1); f, tt, S = ss.stft(y, SR, nperseg=1024); S *= np.exp(-np.outer((f / 3000) ** 1.2, tt) * 2); _, y = ss.istft(S, SR, nperseg=1024); y = hp(y[:n], 90); H.append(y / np.sqrt((y ** 2).sum()))
        _hall = np.stack(H, 1)
    return _hall
class Desk:
    def __init__(self, sec): self.n = int(sec * SR); self.x = np.zeros((self.n + int(9 * SR), 2)); self.s = np.zeros(len(self.x))
    def add(self, x, t, gain=0., pan=0., send=-12.):
        g = 10 ** (gain / 20); i = int(max(0, t) * SR); x = x[:len(self.x) - i]; a = (pan + 1) * np.pi / 4; self.x[i:i + len(x), 0] += x * np.cos(a) * g * 1.2; self.x[i:i + len(x), 1] += x * np.sin(a) * g * 1.2; self.s[i:i + len(x)] += x * g * 10 ** (send / 20)
    def done(self, wrap=True, wet=1.):
        w = np.stack([ss.fftconvolve(self.s, hall()[:, c])[:len(self.x)] for c in (0, 1)], 1); y = self.x + w * wet; y = hp(y, 26)
        if not wrap: return y
        o = y[:self.n].copy(); k = len(y) - self.n; o[:k] += y[self.n:]; return o              # what rings past the end is already ringing at the start


def bounce(stems, lu, name=None):
    """Levels all stems of a piece together, so that everything playing at once lands on `lu` LUFS and never clips."""
    mix = sum(stems.values()); g = 10 ** ((lu - lufs(mix)) / 20); pk = np.abs(mix * g).max(); os.makedirs(OUT + '/Music', exist_ok=True)
    for k, x in stems.items():
        y = lim(x * g, .84); w = f'/tmp/zb_{k}.wav'; wf.write(w, SR, (y * 32767).astype('i2')); subprocess.run(['ffmpeg', '-y', '-v', 'error', '-i', w, '-c:a', 'libvorbis', '-q:a', '5', f'{OUT}/Music/{k}.ogg'], check=True); os.remove(w)
        p = np.abs(np.fft.rfft(y.mean(1))) ** 2; f = np.fft.rfftfreq(len(y), 1 / SR); print(f"{k:14s} {len(y)/SR:6.2f}s {lufs(y):6.1f} LUFS  peak {20*np.log10(np.abs(y).max()+1e-9):5.1f}  low {p[f<120].sum()/p.sum():.2f}  mid {p[(f>300)&(f<3000)].sum()/p.sum():.2f}  high {p[f>3000].sum()/p.sum():.3f}", flush=True)
    print(f"   together {lufs(mix*g):.1f} LUFS, peak {20*np.log10(pk):.1f} dB")


TUNE = [('A4', 0, 2), ('D5', 2, 1), ('C#5', 3, 2), ('D5', 5, 1), ('F5', 6, 2), ('E5', 8, 1), ('D5', 9, 3), ('Bb4', 12, 2), ('D5', 14, 1), ('A4', 15, 2), ('F4', 17, 1), ('G4', 18, 1), ('A4', 19, 1), ('Bb4', 20, 1), ('A4', 21, 3),
        ('A4', 24, 2), ('D5', 26, 1), ('C#5', 27, 2), ('D5', 29, 1), ('G5', 30, 2), ('F5', 32, 1), ('E5', 33, 2), ('D5', 35, 1), ('C#5', 36, 2), ('E5', 38, 1), ('A4', 39, 2), ('C#5', 41, 1), ('D5', 42, 6)]      # sixteen bars of three
CHORDS = ['Dm', 'Dm', 'Bb', 'Dm', 'Gm', 'Dm', 'Gm', 'A', 'Dm', 'Dm', 'Gm', 'Dm', 'A', 'A', 'Dm', 'Dm']; TRIAD = dict(Dm=('D3', 'F3', 'A3'), Bb=('Bb2', 'D3', 'F3'), Gm=('G2', 'Bb2', 'D3'), A=('A2', 'C#3', 'E3'))


@piece
def menu():
    b = 60 / 72; bar = 3 * b; D = Desk(32 * bar); C = Section('Cello Section - vibrato sustain'); Z = Section('Cello Section - tight pizzicato'); V = Section('Viola Section - vibrato sustain'); H = Section('Harp')
    for rep in (0, 1):
        o = rep * 16 * bar
        for i, c in enumerate(CHORDS):
            r, t3, f5 = (N(x) for x in TRIAD[c]); t = o + i * bar; D.add(prepared(r - 12, 2.8, .9, .35), t, -3, -.25, -9)
            for q in (1, 2): h = U(-.012, .02); D.add(prepared(t3 + 12, 1.1, .5, .8), t + q * b + h, -9, .3, -8); D.add(prepared(f5 + 12, 1.1, .5, .6), t + q * b + h, -11, .35, -8)
            if i % 2 == 0: D.add(C.play(r - 12 if r > 45 else r, 2 * bar, .9, .8), t, -13, -.1, -8)
            if rep: D.add(Z.play(r, .5), t, -13, -.3, -10); D.add(V.play(f5 + 12, bar * .95, .7, .5), t, -20, .4, -7)
        # first time the accordion plays it alone and far off; second time a cello takes the first half from it
        for m, s, l in TUNE:
            late = U(-.02, .05)
            if rep == 0 or s >= 24: D.add(accordion(N(m), l * b * .96, U(.8, 1)), o + s * b + late, -8.5, .12, -5)
            if rep and s < 24: D.add(C.play(N(m) - 12, l * b, 1, .25), o + s * b + late, -9, -.15, -7)
            if rep and l >= 2: D.add(accordion(N(m) - 12, l * b * .9, .6), o + s * b + b * .5, -16, .3, -4)
    for i in range(0, 32, 4): D.add(hit('gong', U(.5, .8), U(.9, 1.05)), i * bar, -19, 0, -8)
    for i in (15, 31): D.add(H.play(N('D5'), 2), i * bar, -16, .4, -5); D.add(H.play(N('A4'), 2), i * bar + b, -18, .3, -5)
    bounce({'menu': D.done()}, -19)


@piece
def lull():
    """Between waves: almost nothing. Breath, two notes of the waltz, a string pulled and let go."""
    sec = 64.; A, B = Desk(sec), Desk(sec); C = Section('Cello Section - vibrato sustain'); Q = Section('Organ - quiet'); Tr = Section('Viola Section - tremolo'); Vn = Section('Violin Section - tremolo'); ct = Section('Cello Section - tremolo')
    def hold(who, m, t, g, pan):          # one long note from two bows that relay each other, so the drone never stops for breath
        for late in (-2.5, 5.2): x = who.play(m, 9.2, 1, 2.5); x = x * np.clip(np.arange(len(x)) / (2.5 * SR), 0, 1); A.add(x, (t + late) % sec, g, pan, -8)
    for k, (a, c) in enumerate((('D2', 'A2'), ('D2', 'A2'), ('Bb1', 'F2'), ('A1', 'E2'))):
        t = k * 16; hold(C, N(a) if N(a) > 35 else N(a) + 12, t, -9, -.3); hold(C, N(c), t + 1.5, -13, .3); hold(Q, N(a) + 12 if N(a) < 36 else N(a), t + .7, -14, 0); A.add(ct.play(N(c) + 12, 7, .5, 3, .4), t + 6, -22, .5, -6)
        A.add(accordion(N(a) + 24, 5.5, .6, .24, 2.2), t + 9, -15, .2, -3); A.add(accordion(N(c) + 13 if k == 3 else N(c) + 12, 5.0, .5, .24, 2.4), t + 9.6, -17, .35, -3)
    for t, m, v in ((2, 'A4', 1), (3.4, 'D5', .8), (4.1, 'C#5', .7), (11, 'D3', .8), (18, 'A4', .9), (19.4, 'D5', .8), (20.1, 'F5', .7), (21.8, 'E5', .6), (28.5, 'A2', .8), (34, 'Bb4', .9), (35.4, 'D5', .7), (36.2, 'A4', .7), (44, 'F3', .7), (50, 'A4', .9), (51.4, 'C#5', .8), (52.1, 'E5', .7), (53.6, 'C#5', .5), (59, 'A2', .9)): B.add(prepared(N(m), 3.4, v, .9), t, -5, U(-.5, .5), -4)
    for t in (9.5, 26, 41.5, 57): B.add(hit('deep', .8, U(.6, .7)), t, -12, 0, -6); B.add(shelf(hit('sheet', .5, U(.45, .6)), 1500, -8), t + 1.2, -21, U(-.6, .6), -2)
    for t in (15, 47): B.add(Vn.play(N('A5'), 5, .5, 2.5, .3), t, -26, -.5, -4); B.add(Vn.play(N('Bb5'), 4, .5, 2.5, .3), t + 1.5, -28, .5, -4)
    bounce({'lull_a': A.done(), 'lull_b': B.done()}, -21)


@piece
def fight():
    """138 to the minute, thirty-two bars. Four stems: gut strings, skins and iron, the broken amplifier, and what screams on top."""
    b = 60 / 138; s16 = b / 4; bar = 4 * b; sec = 32 * bar; S, K, G, X = (Desk(sec) for _ in range(4)); sc = Section('Cello Section - spiccato'); sv = Section('Viola Section - spiccato'); vn = Section('Violin Section - spiccato'); tb = Section('Tuba - staccato'); bn = Section('Tenor Trombone - staccato'); hn = Section('F Horn - staccato'); tr = Section('Violin Section - tremolo'); ct = Section('Cello Section - tremolo')
    roots = ['D2', 'D2', 'Eb2', 'D2', 'Bb2', 'Bb2', 'G2', 'A2']; acc = [1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 1, 0]; top = [0, 0, 7, 0, 0, 8, 0, 0, 7, 0, 0, 5, 0, 0, 3, 1]
    for i in range(32):
        r = N(roots[i % 8]); t = i * bar; ph = i // 8; fill = i % 8 == 7; low = r - 12 if r > 45 else r
        for k in range(16):
            v = (1. if acc[k] else .55) * U(.88, 1.05); at = t + k * s16 + U(-.004, .006); m = r + top[k]
            if ph == 3 and k % 2 and not acc[k]: continue
            S.add(sc.play(m, s16 * 1.2, v, .07), at, -6, -.35 + .1 * (k % 2), -15)
            if ph in (1, 2) and (acc[k] or ph == 2): S.add(sv.play(m + 12, s16 * 1.2, v * .9, .07), at, -10, .4, -13)
            if ph == 2 and acc[k]: S.add(vn.play(m + 24, s16, v, .06), at, -15, .15, -11)
        for k, n, g, rr in [(0, 'deep', 0, 1), (3, 'skin', -7, 1), (6, 'deep', -4, 1.05), (10, 'skin', -6, .94), (12, 'deep', -3, .96), (4, 'snare', -8, .8), (12, 'snare', -5, .8), (14, 'skin', -9, 1.1)]:
            if ph == 0 and n == 'snare' and i < 4: continue
            K.add(hit(n, U(.88, 1), rr * U(.985, 1.015)), t + k * s16, g, dict(deep=0, skin=.35, snare=-.12)[n], -14)
        for k in range(0, 16, 2): K.add(hit('stick', U(.35, .7), U(.96, 1.04)), t + k * s16, -21, .55, -14)
        if i % 2 == 1: K.add(hit('anvil', .9, U(.96, 1.04)), t + 8 * s16, -13, -.5, -8)
        if i % 4 == 0: K.add(hit('sheet', .9, .9), t, -9, .45, -8); K.add(hit('low', 1, 1), t, -3, 0, -11)
        if fill: [K.add(hit('skin', .6 + .04 * k, 1.25 - .04 * k), t + (8 + k) * s16, -5, -.5 + k / 8, -12) for k in range(8)]
        for k, l in ((0, 2), (3, 2), (6, 3), (10, 1), (12, 2), (14, 1.6)):
            if ph == 0 and i < 4 and k not in (0, 6): continue
            G.add(bass(low, l * s16 * .92, 1, 5.5, 2 if k == 0 and i % 4 == 0 else 0), t + k * s16, -3, 0, -22)
            if ph >= 2 and k in (0, 6): G.add(bass(low + 12, l * s16 * .9, .7, 7), t + k * s16, -9, .25, -20)
        if i % 2 == 0: [X.add(p.play(m, .35, v, .12), t, g, q, -9) for p, m, v, g, q in ((tb, low, 1, -5, -.1), (bn, r + 12, 1, -8, .3), (bn, r + 13 if roots[i % 8] == 'D2' and i % 4 == 2 else r + 19, .9, -10, -.3), (hn, r + 24, .8, -13, .1))]
        if fill: [X.add(p.play(m, .25, 1, .1), t + 12 * s16, g, q, -9) for p, m, g, q in ((tb, low, -6, -.1), (bn, r + 13, -8, .3), (hn, r + 25, -12, -.2))]
        if i % 8 in (2, 6): X.add(tr.play(N('A4') if i % 16 < 8 else N('C5'), bar * 1.9, .9, .3, .1) * np.linspace(.15, 1, int((bar * 1.9 + .3) * SR))[:len(tr.play(N('A4'), bar * 1.9, 1, .3, .1))] if False else swell(tr.play(N('A4') + (3 if i % 16 >= 8 else 0), bar * 1.9, .9, .3, .1)), t, -15, .5, -9); X.add(swell(tr.play(N('Bb4') + (3 if i % 16 >= 8 else 0), bar * 1.9, .9, .3, .1)), t, -16, -.5, -9); X.add(swell(ct.play(N('D3'), bar * 1.9, .9, .3, .1)), t, -14, -.2, -11)
    # the waltz, forced into four and played on a wheel that needs rosin
    for start in (8, 24):
        q = b * 1.; pick_ = [(N(m) - (0 if start == 24 else 12), s * q, l * q * .95) for m, s, l in TUNE if s < 24]; X.add(gurdy(pick_, 24 * q + 4 * b, [k * b for k in range(0, 28) if k % 4 in (0, 3)]), start * bar, 3 if start == 24 else 1, -.25 if start == 8 else .2, -10)
    bounce({'fight_a': S.done(), 'fight_b': shelf(shelf(K.done(), 1500, 7), 110, -4, False), 'fight_c': G.done(), 'fight_d': X.done()}, -14.5)
def swell(x): return x * np.linspace(.12, 1, len(x)) ** 1.5


@piece
def boss():
    """The Warden's bell hums on E, so the orchestra goes there and stays under it. 96 to the minute, twenty-four bars. Stem b is for the second phase."""
    b = 60 / 96; bar = 4 * b; sec = 24 * bar; A, B = Desk(sec), Desk(sec); s16 = b / 4; tu = Section('Tuba - sustain'); tt = Section('Tenor Trombone - '); hs = Section('F Horn - sustain'); ct = Section('Cello Section - tremolo'); sc = Section('Cello Section - spiccato'); cs = Section('Cello Section - vibrato sustain'); tr = Section('Violin Section - tremolo'); sv = Section('Viola Section - spiccato')
    def toll(f=82.41): t = T(6); return sum(a * np.sin(2 * np.pi * f * m * t + p) * np.exp(-t * d) for m, a, d, p in ((.5, 1, .35, 0), (1, .8, .5, 1), (1.19, .45, .7, 2), (1.5, .3, .9, .4), (2, .5, 1.1, 1.7), (2.66, .2, 1.8, 2), (3.01, .15, 2.4, 1), (4.1, .1, 3, .3))) * np.clip(t / .003, 0, 1) * .3
    line = ['E1', 'E1', 'F1', 'E1', 'E1', 'G1', 'F1', 'D#1']
    for i in range(24):
        t = i * bar; r = N(line[i % 8]) + 0; hi = r + 12
        if i % 2 == 0: A.add(toll(), t, -4, 0, -8)
        A.add(hit('low', 1, .86), t, -3, 0, -12); A.add(hit('deep', 1, .8), t, -1, 0, -13); A.add(hit('deep', .9, .8), t + 10 * s16, -4, 0, -13); A.add(hit('deep', .7, .86), t + 13 * s16, -7, 0, -13); A.add(hit('door', .9, .7), t + 8 * s16, -7, .3, -9)
        if i % 4 == 3: [A.add(hit('low', .55 + .06 * k, 1 + .04 * k), t + (8 + k) * s16, -7, -.3, -10) for k in range(8)]
        for k, l in ((0, 6), (6, 3), (10, 5)): A.add(bass(r + 12, l * s16 * .95, 1, 6.5, 1 if k == 0 else 0), t + k * s16, -5, 0, -20); A.add(bass(r, l * s16 * .95, 1, 3), t + k * s16, -8, 0, -24)
        A.add(tu.play(hi, bar * .9, 1, .3), t, -8, -.2, -9); A.add(tt.play(hi + 12, bar * .55, 1, .3), t, -9, .3, -9); A.add(swell(ct.play(hi + 12, bar * .95, .9, .15, .05)), t, -13, -.45, -11)
        if i % 8 in (0, 4): A.add(cs.play(N('B2'), bar * 3.6, .8, .6), t, -14, .4, -9)
        if i % 8 == 6: A.add(swell(tr.play(N('B4'), bar * 1.9, .9, .2, .1)), t, -17, .5, -8); A.add(swell(tr.play(N('C5'), bar * 1.9, .9, .2, .1)), t, -18, -.5, -8)
        # second phase: the strings run, iron joins, and something sings from the throat
        for k in range(16): v = 1 if k % 3 == 0 else .55; m = hi + 12 + [0, 0, 1, 0, 0, 3, 0, 0, 1, 0, 0, 7, 0, 6, 0, 1][k]; B.add(sc.play(m, s16, v, .07), t + k * s16, -7, .3, -14); (k % 3 == 0) and B.add(sv.play(m + 12, s16, v, .07), t + k * s16, -11, -.4, -12)
        for k in (4, 12): B.add(hit('snare', .9, .72), t + k * s16, -7, -.1, -11); B.add(hit('anvil', .8, .8), t + k * s16, -16, -.5, -8)
        if i % 2: B.add(hit('sheet', .9, .8), t + 14 * s16, -12, .5, -8)
        if i % 4 == 0: B.add(hs.play(hi + 24, bar * 1.6, 1, .5), t, -10, .15, -7); B.add(hs.play(hi + 25, bar * 1.2, 1, .5), t + 2 * bar, -11, -.15, -7)
    th = clean(L(220058), 8); f = 73.; th = nrm(sp(th[int(.4 * SR):int(10.4 * SR)], 82.41 / f)); 
    for k in range(3): B.add(fade(th[:int(8 * SR)], .8, 1.5), k * 8 * bar + 2 * bar, -7, 0, -9)
    bounce({'boss_a': shelf(shelf(A.done(), 900, 6), 120, -6, False), 'boss_b': B.done()}, -14)


@piece
def ends():
    D = Desk(15); C = Section('Cello Section - vibrato sustain'); H = Section('F Horn - sustain'); t = T(7); D.add(hit('gong', 1, .8), 0, -6, 0, -8); D.add(hit('low', 1, .7), 0, -2, 0, -9)
    for k, (m, l) in enumerate((('D3', 2.6), ('C#3', 2.6), ('C3', 2.4), ('A2', 6))): D.add(C.play(N(m), l, 1, .9), .4 + k * 2.3, -6, -.2, -7); D.add(C.play(N(m) - 12 if N(m) > 47 else N(m), l, .9, .9), .4 + k * 2.3, -9, .2, -7)
    for m, s in (('A4', 1.6), ('D5', 3.0), ('C#5', 3.9), ('A3', 8.2)): D.add(prepared(N(m), 3.4, .9, 1), s, -8, .3, -4)
    D.add(accordion(N('A4'), 4.2, .8, .3, .6) * np.linspace(1, .05, int(4.45 * SR))[:int(4.45 * SR)], 9.2, -11, .1, -4); D.add(accordion(N('D4'), 4.2, .7, .3, .9) * np.linspace(1, .05, int(4.45 * SR)), 9.4, -12, -.1, -4)
    x = D.done(False)[:int(17 * SR)]; bounce({'dead': fade(x, .001, 3)}, -17)
    # morning: the same tune, whole, and for once the last chord is major
    b = 60 / 84; D = Desk(30); V = Section('Violin Section - tremolo'); Va = Section('Viola Section - vibrato sustain'); P = Section('Harp')
    for i, c in enumerate(CHORDS[:4] + CHORDS[12:14]): 
        r, a, f = (N(q) for q in TRIAD[c]); s = i * 3 * b; D.add(prepared(r, 2.6, .8, .2), s, -7, -.2, -9); D.add(C.play(r, 3 * b, .9, .5), s, -9, -.2, -8); [D.add(P.play(n + 12, 1.5), s + (k + 1) * b, -13, .35, -7) for k, n in enumerate((a, f))]
    for m, s, l in [q for q in TUNE if q[1] < 12] + [(m, s - 24, l) for m, s, l in TUNE if 36 <= s < 42]: D.add(accordion(N(m), l * b * .96, .95, .1), s * b, -7, .1, -7); D.add(accordion(N(m) - 12, l * b * .96, .6, .1), s * b, -13, .3, -7)
    e = 18 * b
    for m, g in (('D2', -6), ('A2', -8), ('D3', -8), ('F#3', -9), ('A3', -11)): D.add(C.play(N(m), 6, 1, 3), e, g, U(-.4, .4), -7)
    for k, m in enumerate(('D3', 'F#3', 'A3', 'D4', 'F#4', 'A4', 'D5')): D.add(P.play(N(m), 3), e + k * .11, -9, -.4 + k * .13, -7)
    D.add(accordion(N('F#5'), 5.2, .7, .08, .4), e, -11, .15, -5); D.add(accordion(N('D5'), 5.2, .7, .08, .4), e, -11, .05, -5); D.add(hit('gong', .8, 1), e, -14, 0, -8); bounce({'won': fade(D.done(False)[:int(23 * SR)], .001, 4)}, -17)


if __name__ == '__main__':
    for n in sys.argv[1:] or J: print('##', n); J[n]()
    credits('score')
