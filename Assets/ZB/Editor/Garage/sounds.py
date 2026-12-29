#!/usr/bin/env python3
"""Makes every sound of the cars from nothing: engine loops, tyres, road, horn, door, crash, thud, radio.
   Tools/.venv/bin/python Assets/ZB/Editor/Garage/sounds.py      writes Resources/Drive/Sound (loops) and Resources/Audio/Fx (single sounds)"""
import numpy as np, wave, os
from scipy.signal import butter, sosfilt, sosfiltfilt
R = os.path.realpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../..')) + '/Assets/ZB/Resources/'; SR = 44100; rng = np.random.default_rng(5)
os.makedirs(R + 'Drive/Sound', exist_ok=True)

def save(name, x, loud=.85, loop=False):
    x = x / (np.abs(x).max() + 1e-9) * loud; f = R + ('Drive/Sound/%s.wav' if loop else 'Audio/Fx/%s.wav') % name
    with wave.open(f, 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype('<i2').tobytes())
def t(s): return np.arange(int(s * SR)) / SR
def noise(n): return rng.standard_normal(n)
def band(x, lo, hi, order=2, wrap=False):
    if wrap: n = len(x); x = np.concatenate([x, x, x])          # a loop is filtered as a loop, so its ends still meet
    if lo <= 20: s = butter(order, hi, 'low', fs=SR, output='sos')
    elif hi >= SR / 2 - 100: s = butter(order, lo, 'high', fs=SR, output='sos')
    else: s = butter(order, [lo, hi], 'band', fs=SR, output='sos')
    y = sosfilt(s, x); return y[n:2 * n] if wrap else y
def decay(n, seconds): return np.exp(-np.arange(n) / SR / seconds)

def engine(fire, seconds, rough, bright, name):
    """Four cylinders, each firing a short pressure pulse into a pipe. fire: explosions a second. No two cylinders are quite equal, and that is what makes it sound old."""
    n = int(seconds * SR); shots = int(round(fire * seconds / 4)) * 4; per = n / shots; x = np.zeros(n); cyl = np.array([1, .80, .93, .72]); late = np.array([0, .035, -.02, .05]); L = int(.035 * SR); k = np.arange(L) / SR
    for i in range(shots):
        c = i % 4; at = (i + late[c] + rng.normal(0, .012 * rough)) * per; a = cyl[c] * (1 + rng.normal(0, .10 * rough)); pulse = a * (np.exp(-k * 150) * np.sin(2 * np.pi * 74 * k) + .5 * np.exp(-k * 260) * np.sin(2 * np.pi * 178 * k + c) + bright * .30 * np.exp(-k * 520) * np.sin(2 * np.pi * 510 * k + 2 * c))
        idx = (int(at) + np.arange(L)) % n; np.add.at(x, idx, pulse)
    puff = np.abs(x); puff = band(puff, 10, 60, 2, True); x += .20 * rough * band(noise(n), 160, 1500, 2, True) * (.3 + puff / (puff.max() + 1e-9))
    whine = np.sin(2 * np.pi * round(fire * 6.02 * seconds) / seconds * t(seconds)); rattle = band(noise(n), 2200, 5200, 2, True) * (puff / puff.max()) ** 2; x += .010 * bright * whine + .06 * rough * rattle
    pipe = x.copy()
    for d, g in ((.0061, .55), (.0113, .30), (.0171, .18)): pipe += g * np.roll(x, int(d * SR))
    save(name, np.tanh(band(pipe, 32, 3600, 2, True) * 1.1 / np.abs(pipe).max() * 2.2), .8, True)
engine(27, 2.963, 1, .6, 'engine_low'); engine(112, 2.0, .45, 1.5, 'engine_high')

n = 3 * SR; x = band(noise(n), 300, 5200, 1, True) + .8 * band(noise(n), 60, 260, 2, True); wob = 1 + .16 * np.sin(2 * np.pi * 3 * np.arange(n) / n * 2 + 1) + .10 * np.sin(2 * np.pi * 7 * np.arange(n) / n); save('road', x * wob, .6, True)
# tyres on wet setts: three tones that wander, half drowned in hiss
n = 2 * SR; k = np.arange(n) / n; x = np.zeros(n)
for f, a in ((610, 1), (905, .7), (1330, .4)): ph = 2 * np.pi * (f * 2 * k) + 5 * np.sin(2 * np.pi * 5 * k) + 2.2 * np.sin(2 * np.pi * 13 * k + f); x += a * np.tanh(2 * np.sin(ph))
x = band(x, 400, 3800, 2, True) * (.7 + .3 * band(noise(n), 10, 30, 2, True) / .03 * .05) + .9 * band(noise(n), 900, 5200, 1, True); save('squeal', x, .55, True)
# a patrol radio between two stations: hiss, a voice-like murmur nobody can make out, squelch
n = 9 * SR; h = band(noise(n), 500, 3000, 2, True) * .25; m = np.zeros(n)
for a, b in ((.7, 2.6), (3.6, 4.9), (6.1, 8.2)):
    i, j = int(a * SR), int(b * SR); q = t((j - i) / SR + .001)[:j - i]; pitch = 118 + 14 * np.sin(2 * np.pi * 1.3 * q) + 8 * np.sin(2 * np.pi * 2.9 * q); buzz = np.sign(np.sin(2 * np.pi * np.cumsum(pitch) / SR)) * .6; syll = np.clip(band(noise(j - i), 2, 7, 1) * 14 + .5, 0, 1); v = band(buzz, 420, 950) * (1 - syll) + band(buzz, 900, 2300) * syll; m[i:j] += v * np.clip(band(np.abs(noise(j - i)), 2, 8, 1), 0, 2) * 2.4
    m[j - 1200:j] += noise(1200) * .5
save('radio', np.tanh(band(m + h, 420, 2900, 3, True) * 2.6), .5, True)

# ---------- single sounds ----------
for i in range(2):       # the starter turns, the engine catches
    q = t(1.15); n = len(q); turn = np.sin(2 * np.pi * (9.5 + i) * q); x = band(noise(n), 500, 2600) * (.35 + .65 * np.clip(turn, 0, 1)) * .8 + np.sin(2 * np.pi * (310 + 60 * turn) * q) * .22; cut = int((.62 + .1 * i) * SR); x[cut:] *= decay(n - cut, .03)
    c = n - cut; k = np.arange(c) / SR; rev = 26 + 40 * np.exp(-((k - .12) / .12) ** 2); ph = np.cumsum(rev) / SR; burst = np.exp(-((ph % 1) * 5)) * np.sin(2 * np.pi * 80 * k); x[cut:] += 3 * np.tanh(2 * burst) * np.minimum(1, k * 30) * np.minimum(1, (c - np.arange(c)) / SR * 5); save('car_start~%d' % i, x, .8)
for i in range(2):
    q = t(.42); n = len(q); x = np.sin(2 * np.pi * 92 * q * (1 - .3 * q)) * decay(n, .055) + band(noise(n), 200, 1500) * decay(n, .03) * .9 + band(noise(n), 1500, 6000) * decay(n, .012) * .5; j = int(.03 * SR); x[j:] += .5 * band(noise(n - j), 900, 3400) * decay(n - j, .018); save('car_door~%d' % i, x, .8)
for i in range(5):       # sheet metal: a thump, a crunch of many small breaks, rings that die at once, bits falling
    q = t(1.3); n = len(q); x = 1.5 * np.sin(2 * np.pi * (58 + 6 * i) * q) * decay(n, .07); crunch = np.zeros(n)
    for _ in range(46): j = int(abs(rng.normal(0, .09)) * SR); L = int(rng.uniform(.004, .03) * SR); crunch[j:j + L] += band(noise(L), 500, rng.uniform(1800, 6500)) * decay(L, .006) * rng.uniform(.4, 1.6)
    x += crunch
    for _ in range(9): f = rng.uniform(260, 2300); x += .20 * np.sin(2 * np.pi * f * q + rng.uniform(0, 6)) * decay(n, rng.uniform(.03, .15))
    for _ in range(14): j = int(rng.uniform(.18, 1.1) * SR); L = min(n - j, 2200); x[j:j + L] += .16 * np.sin(2 * np.pi * rng.uniform(1800, 5200) * q[:L]) * decay(L, .010) * rng.uniform(.3, 1)
    save('car_crash~%d' % i, np.tanh(x * 1.2), .9)
for i in range(5):       # a body against a wing: soft and low, with the sheet answering
    q = t(.5); n = len(q); x = 1.6 * np.sin(2 * np.pi * (70 + 7 * i) * q * (1 - .5 * q)) * decay(n, .05) + band(noise(n), 90, 700) * decay(n, .035) * 1.6; x += band(noise(n), 700, 2600) * decay(n, .012) * .5
    for f in (210 + 20 * i, 390, 610 + 30 * i): x += .22 * np.sin(2 * np.pi * f * q) * decay(n, .06)
    save('car_thud~%d' % i, np.tanh(x), .9)
q = t(.85); n = len(q); x = sum(np.tanh(3 * np.sin(2 * np.pi * f * q + 1.2 * np.sin(2 * np.pi * f * 2 * q))) for f in (415, 523)); x = band(x, 380, 4200) * np.minimum(1, q * 60) * np.minimum(1, (q[-1] - q) * 28); save('car_horn~0', x + .03 * noise(n), .75)
print('sounds made')
