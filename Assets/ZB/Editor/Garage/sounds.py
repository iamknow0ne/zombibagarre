#!/usr/bin/env python3
"""The patrol car's radio, made from nothing: Resources/Drive/Sound/radio.wav. All other sounds of the cars are recordings (ZombieBagarre-sound)."""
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

# a patrol radio between two stations: hiss, a voice-like murmur nobody can make out, squelch
n = 9 * SR; h = band(noise(n), 500, 3000, 2, True) * .25; m = np.zeros(n)
for a, b in ((.7, 2.6), (3.6, 4.9), (6.1, 8.2)):
    i, j = int(a * SR), int(b * SR); q = t((j - i) / SR + .001)[:j - i]; pitch = 118 + 14 * np.sin(2 * np.pi * 1.3 * q) + 8 * np.sin(2 * np.pi * 2.9 * q); buzz = np.sign(np.sin(2 * np.pi * np.cumsum(pitch) / SR)) * .6; syll = np.clip(band(noise(j - i), 2, 7, 1) * 14 + .5, 0, 1); v = band(buzz, 420, 950) * (1 - syll) + band(buzz, 900, 2300) * syll; m[i:j] += v * np.clip(band(np.abs(noise(j - i)), 2, 8, 1), 0, 2) * 2.4
    m[j - 1200:j] += noise(1200) * .5
save('radio', np.tanh(band(m + h, 420, 2900, 3, True) * 2.6), .5, True)

print('radio made')
