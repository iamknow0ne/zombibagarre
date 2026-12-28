"""The cutting table: reading recordings, taking them apart, layering, levelling, and measuring what comes out.
Grown from Gloamreach's snd.py. Used by sounds.py, beds.py and score.py."""
import json, os, re, subprocess, sys
import numpy as np, scipy.io.wavfile as wf, scipy.signal as ss
from fractions import Fraction
from functools import lru_cache
from scipy.ndimage import maximum_filter1d, uniform_filter1d

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(HERE + '/../../../../..')
SRC = [ROOT + '/Tools/dl/snd/wav', '/Users/hostin/vibecoding/Gloamreach/Tools/dl/snd/wav']
CC0 = '/Users/hostin/vibecoding/Gloamreach/Tools/dl/snd/cc0.json'; OUT = ROOT + '/Assets/ZB/Resources/Audio'
SR = 44100; USED = set(); rng = np.random.default_rng(17); REPORT = {}


# ---------- reading ----------
def path(i):
    for d in SRC:
        if os.path.exists(f'{d}/{i}.wav'): return f'{d}/{i}.wav'
    raise FileNotFoundError(i)


@lru_cache(maxsize=400)
def raw(i, stereo=False):
    sr, x = wf.read(path(i)); x = x.astype('f4') / {'int16': 32768, 'int32': 2147483648}.get(str(x.dtype), 1)
    if x.ndim > 1 and not stereo: x = x[:, np.argmax(np.abs(x).max(0))] if x.shape[1] == 2 else x.mean(1)
    if x.ndim == 1 and stereo: x = np.stack([x, x], 1)
    return ss.resample_poly(x, SR, sr, axis=0).astype('f4') if sr != SR else x


def L(i, a=0, b=None, low=26):
    USED.add(str(i)); x = raw(str(i)); x = x[int(a * SR):None if b is None else int(b * SR)]; return hp(x - x.mean(), low)


# ---------- filters ----------
def _f(x, fc, kind, o): return ss.sosfiltfilt(ss.butter(o, np.clip(np.array(fc) / (SR / 2), 1e-4, .98), kind, output='sos'), x, axis=0) if len(x) > 80 else x
def hp(x, f, o=2): return _f(x, f, 'high', o)
def lp(x, f, o=2): return _f(x, f, 'low', o)
def bp(x, a, b, o=2): return _f(x, [a, b], 'band', o)
def shelf(x, f, db, high=True): y = hp(x, f, 1) if high else lp(x, f, 1); return x + y * (10 ** (db / 20) - 1)
def bell(x, f, db, q=1.2):
    A = 10 ** (db / 40); w = 2 * np.pi * f / SR; al = np.sin(w) / 2 / q; b = [1 + al * A, -2 * np.cos(w), 1 - al * A]; a = [1 + al / A, -2 * np.cos(w), 1 - al / A]; return ss.lfilter(np.array(b) / a[0], np.array(a) / a[0], x, axis=0)


def clean(x, red=16, q=12, n=1024):
    """Turns down whatever is there in the quietest moments: the room, the hiss."""
    if len(x) < n * 4: return x
    _, _, S = ss.stft(x, SR, nperseg=n, noverlap=n * 3 // 4); A = np.abs(S); e = A.sum(0); k = e <= np.percentile(e, q); N = A[:, k].mean(1, keepdims=True) * 1.7 + 1e-9
    g = np.maximum(np.clip((A ** 2 - N ** 2) / (A ** 2 + 1e-12), 0, 1) ** .5, 10 ** (-red / 20)); g = ss.medfilt2d(g, (5, 3)); _, y = ss.istft(S * g, SR, nperseg=n, noverlap=n * 3 // 4); y = y[:len(x)]; return np.pad(y, (0, len(x) - len(y)))


# ---------- shape ----------
def env(x, ms=5): h = max(1, int(SR * ms / 1000)); n = len(x) // h; return np.sqrt((x[:n * h].reshape(n, h) ** 2).mean(1) + 1e-14), h
def fade(x, a=.002, b=.03):
    x = np.array(x, 'f8'); n, m = min(len(x) // 2, max(1, int(a * SR))), min(len(x) // 2, max(1, int(b * SR))); r = np.linspace(0, 1, n), np.linspace(1, 0, m) ** 1.6
    if x.ndim > 1: r = r[0][:, None], r[1][:, None]
    x[:n] *= r[0]; x[-m:] *= r[1]; return x
def trim(x, db=-46, pre=.003, post=.02):
    e, h = env(x, 3); d = 20 * np.log10(e / e.max()); k = np.where(d > db)[0]; y = x[max(0, int(k[0] * h - pre * SR)):min(len(x), int(k[-1] * h + h + post * SR))]; return fade(y, .001, min(.22, len(y) / SR * .3))
def go(x, db=-15, pre=.003):
    """Starts where the sound starts."""
    e, h = env(x, 2); d = 20 * np.log10(e / e.max()); k = int(np.argmax(d > db)); return x[max(0, int(k * h - pre * SR)):]
def soft(x, k=9., hold=.02): t = np.maximum(np.arange(len(x)) / SR - hold, 0); return x * np.exp(-t * k)
def onsets(x, gap=.12, rise=5, drop=24):
    e, h = env(x, 4); d = 20 * np.log10(e); th = max(d.max() - drop, np.percentile(d, 25) + 6); on, last = [], -1e9
    for i in range(1, len(d)):
        if d[i] > th and d[i] - d[max(0, i - 7):i].min() > rise and (i - last) * h / SR > gap: on.append(i); last = i
    return [int(max(0, i * h - .004 * SR)) for i in on]
def cut(x, gap=.15, mx=.6, mn=.03, rise=5, drop=24, tail=-40):
    """Every separate hit in a recording, loudest first."""
    o, S = onsets(x, gap, rise, drop), []
    for k, a in enumerate(o):
        y = x[a:min(len(x), a + int(mx * SR), o[k + 1] - int(.004 * SR) if k + 1 < len(o) else len(x))]
        if len(y) < mn * SR: continue
        e, h = env(y, 5); d = 20 * np.log10(e / e.max()); p = int(np.argmax(e)); q = [j for j in range(p, len(d)) if d[j] < tail]; y = y[:q[0] * h] if q else y
        if len(y) >= mn * SR: S.append(fade(y, .001, min(.16, len(y) / SR * .5)))
    return sorted(S, key=lambda y: -np.abs(y).max())
def many(ids, red=0, **k):
    S = []
    for i in ids: S += cut(clean(L(i), red) if red else L(i), **k)
    return S
def sp(x, r):
    """Tape speed: slower is lower and longer."""
    if abs(r - 1) < .004: return x
    f = Fraction(1 / r).limit_denominator(60); return ss.resample_poly(x, f.numerator, f.denominator, axis=0)
def U(a, b): return float(rng.uniform(a, b))


# ---------- levels ----------
def nrm(x, g=1.): return x / (np.abs(x).max() + 1e-9) * g
def weigh(x): return shelf(hp(x, 60, 1), 1700, 4)
def loud(x, w=.05):
    """Loudest moment as the ear weighs it (BS.1770 curve), in dB."""
    y = weigh(x); y = y if y.ndim == 1 else y.mean(1) * 1.2; n = int(w * SR); y = np.pad(y, (0, max(0, n - len(y)))); p = np.convolve(y ** 2, np.ones(n) / n, 'valid'); return 10 * np.log10(p.max() + 1e-12) - .7
def lufs(x):
    """Gated programme loudness."""
    y = weigh(x); y = y if y.ndim > 1 else y[:, None]; n = int(.4 * SR); h = n // 4; p = np.array([(y[i:i + n] ** 2).mean(0).sum() for i in range(0, max(1, len(y) - n), h)]); l = -.691 + 10 * np.log10(p + 1e-12); g = p[l > -70]
    if len(g) == 0: return -70.
    t = -.691 + 10 * np.log10(g.mean()) - 10; g = g[-.691 + 10 * np.log10(g) > t]; return -.691 + 10 * np.log10(g.mean())
def lay(*parts):
    """(sound, dB, seconds in): each part is set by its own peak."""
    parts = [(p[0], p[1], p[2] if len(p) > 2 else 0) for p in parts]; o = np.zeros(max(len(x) + int(t * SR) for x, _, t in parts))
    for x, g, t in parts: i = int(t * SR); o[i:i + len(x)] += fade(nrm(x), .0002, min(.035, len(x) / SR * .4)) * 10 ** (g / 20)     # a layer never ends on an edge
    return o
def sat(x, d=1.5): return np.tanh(nrm(x) * d) / np.tanh(d)
def punch(x, amt=.5, at=.004, rel=.06):
    """Lets the first instant through and leans on what follows."""
    e = np.abs(x); f = ss.lfilter([1 - np.exp(-1 / (SR * at))], [1, -np.exp(-1 / (SR * at))], e); s = ss.lfilter([1 - np.exp(-1 / (SR * rel))], [1, -np.exp(-1 / (SR * rel))], e); return x * np.clip((f + 1e-4) / (s + 1e-4), .4, 3) ** amt
def lim(x, c=.89):
    a = np.abs(x) if x.ndim == 1 else np.abs(x).max(1); n = int(.0015 * SR); g = uniform_filter1d(np.minimum(1, c / (maximum_filter1d(a, 2 * n + 1) + 1e-9)), n); return np.clip(x * (g if x.ndim == 1 else g[:, None]), -c, c)
def loop(x, sec, xf=1.5):
    """A length that joins its own beginning."""
    n, k = int(sec * SR), int(xf * SR); x = x[:n + k]; t = np.linspace(0, 1, k); t = t if x.ndim == 1 else t[:, None]; y = x[:n].copy(); y[:k] = x[:k] * np.sqrt(t) + x[n:n + k] * np.sqrt(1 - t); return y


# ---------- rooms ----------
def room(kind, seed=1):
    """Impulse of a place, drawn from its geometry: façades that answer after their distance, then a diffuse tail that darkens."""
    r = np.random.default_rng(seed); n = int(SR * (3.2 if kind == 'open' else 1.7)); y = np.zeros(n); t = np.arange(n) / SR
    if kind == 'open':   # market square: walls 25 to 60 m away, church further
        for d, g in ((26, .50), (34, .42), (41, .36), (58, .30), (83, .20), (121, .13)): k = int(2 * d / 343 * SR); b = r.standard_normal(700) * np.exp(-np.arange(700) / 130); y[k:k + 700] += lp(b, 3800 - d * 18) * g * .5
        y += r.standard_normal(n) * np.exp(-t * 2.6) * np.clip((t - .10) * 9, 0, 1) * .035
    else:                # narrow street: walls 4 m apart, a flutter between them
        for k in range(26): d = 3.6 * (k + 1) + r.uniform(-.5, .5); i = int(2 * d / 343 * SR); b = r.standard_normal(260) * np.exp(-np.arange(260) / 45); y[i:i + 260] += lp(b, 6800 - k * 170) * .80 ** k * .8
        y += r.standard_normal(n) * np.exp(-t * 5.2) * np.clip((t - .01) * 30, 0, 1) * .10
    # air and stone take the top away as it lasts
    f, tt, S = ss.stft(y, SR, nperseg=1024); S *= np.exp(-np.outer((f / 4200) ** 1.3, tt) * 2.4); _, y = ss.istft(S, SR, nperseg=1024); return y / np.sqrt((y ** 2).sum())
def verb(x, kind, seed=1): return ss.fftconvolve(x, room(kind, seed))


# ---------- writing ----------
DARK = ('walker', 'runner', 'brute', 'spitter', 'armored', 'volatile', 'warden', 'far_', 'tail_')   # nothing above 9 kHz in these: half the rate, a quarter of the memory
def out(name, takes, lu=-16, a=.0008, b=.03, cap=.89, folder='Fx'):
    """Every take of a sound brought to the same loudness, written as name~0, name~1 ... Short hard sounds as wav, long soft ones as ogg."""
    os.makedirs(f'{OUT}/{folder}', exist_ok=True); rows = []; dark = name.startswith(DARK); soft_ = dark or name.startswith(('m_', 'f_', 'breath', 'wave_', 'blast', 'debris', 'break_', 'focus', 'tinnitus', 'ui_go', 'ui_level')); ext = 'ogg' if soft_ else 'wav'
    for f in os.listdir(f'{OUT}/{folder}'):
        if f.split('~')[0] == name and not (f'.{ext}' in f and int(re.split('[~.]', f)[1]) < len(takes)): os.remove(f'{OUT}/{folder}/{f}')
    for k, x in enumerate(takes):
        if a < .0035: x = go(x, -15, .0012)          # what should strike at once does
        e, h = env(x, 10); q = np.where(20 * np.log10(e / e.max()) > -56)[0]; x = fade(x[:min(len(x), int((q[-1] + 4) * h))], a, b); x = lim(x * 10 ** ((lu - loud(x)) / 20), cap); rows.append(measure(x)); p = f'{OUT}/{folder}/{name}~{k}'
        if not soft_: wf.write(p + '.wav', SR, (x * 32767).astype('i2')); continue
        r = SR // 2 if dark else SR; y = ss.resample_poly(x, 1, 2) if dark else x; subprocess.run(['ffmpeg', '-y', '-v', 'error', '-f', 's16le', '-ar', str(r), '-ac', '1', '-i', '-', '-c:a', 'libvorbis', '-q:a', '6', p + '.ogg'], input=(np.clip(y, -1, 1) * 32767).astype('<i2').tobytes(), check=True)
    REPORT[name] = rows; r = np.array([[m['sec'], m['loud'], m['centroid'], m['low'], m['rise']] for m in rows]); print(f"{name:22s} {len(takes):2d}  {r[:,0].min():.2f}-{r[:,0].max():.2f}s  {r[:,1].mean():6.1f}dB  centre {r[:,2].mean():5.0f}Hz  low {r[:,3].mean():.2f}  rise {r[:,4].mean():4.0f}ms", flush=True)
def load(f):
    """Any finished sound, back as numbers."""
    if f.endswith('.wav'): return wf.read(f)[1] / 32768.
    return np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', f, '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True).stdout, 'f4').astype('f8')


def measure(x):
    p = np.abs(np.fft.rfft(x * np.hanning(len(x)), max(len(x), 4096))) ** 2; f = np.fft.rfftfreq(max(len(x), 4096), 1 / SR); e, h = env(x, 2); k = int(np.argmax(e)); s = int(np.argmax(e > e.max() * .1)); P = p[(f > 40) & (f < 16000)]
    return dict(sec=len(x) / SR, loud=loud(x), peak=float(np.abs(x).max()), centroid=float((p * f).sum() / p.sum()), low=float(p[f < 160].sum() / p.sum()), rise=(k - s) * h / SR * 1000, flat=float(np.exp(np.log(P + 1e-12).mean()) / P.mean()), lead=s * h / SR * 1000)


# ---------- pictures, since nobody here can hear ----------
def tile(x, title, W=360, H=150, sec=2., top=14000):
    import cv2
    x = x if x.ndim == 1 else x[:, 0]; _, _, S = ss.stft(np.pad(x, (0, 600)), SR, nperseg=512, noverlap=416); d = 20 * np.log10(np.abs(S[:int(top / SR * 512)]) + 1e-7); g = (np.clip((d + 100) / 72, 0, 1) * 255).astype('u1')[::-1]; w = max(4, int(min(1, len(x) / SR / sec) * W)); im = np.full((H, W, 3), 24, 'u1')
    im[:, :w] = cv2.applyColorMap(cv2.resize(g, (int(W * len(x) / SR / sec) if len(x) / SR > sec else w, H), interpolation=cv2.INTER_AREA)[:, :w], cv2.COLORMAP_INFERNO); cv2.putText(im, title.encode('ascii', 'replace').decode(), (6, 14), 0, .42, (255, 255, 255), 1, 16); return im
def sheet(tiles, fn, cols=4):
    import cv2
    while len(tiles) % cols: tiles.append(np.zeros_like(tiles[0]))
    cv2.imwrite(fn, np.vstack([np.hstack(tiles[i:i + cols]) for i in range(0, len(tiles), cols)]), [1, 84])
def show(names, fn, take=4, folder='Fx', sec=2.):
    import glob; sheet([tile(load(f), os.path.basename(f)[:-4], sec=sec) for n in names for f in sorted(q for q in glob.glob(f'{OUT}/{folder}/{n}~*') if not q.endswith('.meta'))[:take]], fn)
def sources(ids, fn, sec=6.):
    J = json.load(open(CC0)); sheet([tile(nrm(raw(str(i))), f"{i} {J[str(i)]['title'][:30]} {len(raw(str(i)))/SR:.1f}s", 450, 110, sec) for i in ids], fn, 3)


def survey(ids):
    J = json.load(open(CC0))
    for i in ids:
        try: x = L(i)
        except Exception as e: print(i, 'missing', e); continue
        o = onsets(x, .1, 6, 20); m = measure(go(x)[:int(.4 * SR)]); d = 20 * np.log10(env(x, 20)[0] + 1e-9); clip = (np.abs(raw(str(i))) > .985).sum(); print(f"{i:>6} {J[str(i)]['title'][:34]:34s} {len(x)/SR:5.1f}s hits {len(o):2d} floor {np.percentile(d,8)-d.max():4.0f} centre {m['centroid']:5.0f} low {m['low']:.2f} rise {m['rise']:3.0f} clip {clip}")


def credits(kind):
    """Remembers which recordings were used, for CREDITS.md."""
    p = HERE + '/used.json'; u = json.load(open(p)) if os.path.exists(p) else {}; u[kind] = sorted(USED | set(u.get(kind, [])) if len(sys.argv) > 1 else USED); json.dump(u, open(p, 'w'))
