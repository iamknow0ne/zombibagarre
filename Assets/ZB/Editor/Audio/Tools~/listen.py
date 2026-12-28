#!/usr/bin/env python3
"""Ears for those who have none. Measures the finished sounds and a rehearsal of the whole mix.
  listen.py bank            every sound: length, attack, body, takes that are too alike, anything that is a bare beep or bare noise
  listen.py tape            Logs/rehearsal.wav against Logs/rehearsal.txt: loudness of each moment, headroom, shots over voices over music
  listen.py credits         writes ../CREDITS.md from the recordings really used
"""
import glob, sys
from cut import *


def bank():
    names = {}
    for f in sorted(q for q in glob.glob(OUT + '/Fx/*') if not q.endswith('.meta')): names.setdefault(os.path.basename(f).split('~')[0], []).append(f)
    bad = 0
    for n, F in names.items():
        X = [load(f) for f in F]; M = [measure(x) for x in X]; notes = []
        # a print of each take: energy in 24 bands over 12 moments. Two takes closer than .985 are the same sound twice
        def mark(x): _, _, S = ss.stft(x, SR, nperseg=1024); P = np.abs(S) ** 2; b = np.array_split(P[2:330], 24); t = np.stack([np.array([c.sum() for c in np.array_split(q.sum(0), 12)]) if q.shape[1] >= 12 else np.resize(q.sum(0), 12) for q in b]); v = np.log10(t + 1e-9).ravel(); return (v - v.mean()) / (v.std() + 1e-9)
        if len(X) > 1:
            V = [mark(x) for x in X]; near = [(i, j) for i in range(len(V)) for j in range(i) if (V[i] * V[j]).mean() > .985]; 
            if near: notes.append(f'alike {near[:4]}')
        flat, tone = np.median([m['flat'] for m in M]), 0
        for x in X[:3]: p = np.abs(np.fft.rfft(x * np.hanning(len(x)))) ** 2; k = int(np.argmax(p)); w = max(2, int(12 * len(x) / SR)); tone = max(tone, p[max(0, k - w):k + w].sum() / p.sum())
        if flat > .42: notes.append(f'bare noise {flat:.2f}')
        if tone > .8 and M[0]['centroid'] > 200: notes.append(f'bare tone {tone:.2f}')
        if any(m['lead'] > 25 for m in M) and not n.startswith(('far_', 'swing', 'wave', 'flame', 'walker', 'runner', 'brute', 'spitter', 'armored', 'volatile', 'warden', 'tail', 'breath', 'focus', 'm_', 'f_', 'cyl_spin', 'debris', 'draw', 'throw', 'tinnitus')): notes.append(f"late {max(m['lead'] for m in M):.0f}ms")
        if any(m['peak'] > .9 for m in M): notes.append('hot')
        l = [m['loud'] for m in M]
        if max(l) - min(l) > 1.5: notes.append(f'uneven {max(l)-min(l):.1f}dB')
        if notes: bad += 1; print(f'{n:20s} {len(F):2d}  ' + ', '.join(notes))
    print(len(names), 'sounds', sum(map(len, names.values())), 'takes', bad, 'to look at', round(sum(os.path.getsize(f) for F in names.values() for f in F) / 1e6, 1), 'MB')


def tape():
    sr, x = wf.read(ROOT + '/Logs/rehearsal.wav'); x = x / 32768.; L_ = [l.split('\t') for l in open(ROOT + '/Logs/rehearsal.txt').read().split('\n') if l]; print(L_[-1], len(x) / sr, 's at', sr)
    ev = [(float(a), b) for a, b in (q for q in L_ if len(q) == 2)] + [(len(x) / sr, 'end')]
    for (a, n), (b, _) in zip(ev, ev[1:]):
        if b - a < .25: continue
        y = x[int(a * sr):int(b * sr)]; e = np.sqrt((y ** 2).mean(1)); k = lambda q: 20 * np.log10(np.percentile(np.sqrt(np.convolve(e ** 2, np.ones(int(.03 * sr)) / int(.03 * sr), 'same')) + 1e-9, q)); p = np.abs(np.fft.rfft(y.mean(1))) ** 2; f = np.fft.rfftfreq(len(y), 1 / sr); s = p.sum() + 1e-12
        print(f"{a:7.2f} {n:16s} {lufs_at(y, sr):6.1f} LUFS  peak {20*np.log10(np.abs(y).max()+1e-9):5.1f}  quiet {k(10):6.1f}  loud {k(99):6.1f}  <120 {p[f<120].sum()/s:.2f}  .3-3k {p[(f>300)&(f<3000)].sum()/s:.2f}  >5k {p[f>5000].sum()/s:.3f}")
    import cv2
    m = x.mean(1); R = []
    for i in range(0, int(len(m) / sr), 30): t = tile(ss.resample_poly(m[i * sr:(i + 30) * sr], SR, sr) if sr != SR else m[i * sr:(i + 30) * sr], f'{i}s', 1500, 150, 30., 10000); [cv2.putText(t, n[:16], (int((a - i) * 50), 40 + 14 * (q % 4)), 0, .38, (120, 255, 160), 1, 16) for q, (a, n) in enumerate(ev) if i <= a < i + 30]; R.append(t)
    cv2.imwrite(ROOT + '/Captures/tape.jpg', np.vstack(R), [1, 84])
def lufs_at(y, sr): return lufs(ss.resample_poly(y, SR, sr, axis=0) if sr != SR else y)


def credits_():
    J = json.load(open(CC0)); u = json.load(open(HERE + '/used.json')); ids = sorted({i for v in u.values() for i in v}, key=int); who = {}
    for i in ids: who.setdefault(J[i]['uploader'], []).append(i)
    t = ['# Sound credits', '', f'{len(ids)} recordings by {len(who)} people, every one released under [CC0](https://creativecommons.org/publicdomain/zero/1.0/) on Freesound and fetched through the FSD50K set (Fonseca et al.). Nobody asks for credit; they get it anyway. The number is the page: `freesound.org/s/<number>`.', '', 'The orchestra is Versilian Studios Chamber Orchestra 2, Community Edition (uploaded by Samulis, CC0). Music, mixes, the hurdy-gurdy, the distorted bass, the prepared piano, lamp hum, electric arcs, bell partials and room echoes were made for this game by the scripts in `Tools~`.', '', '| Recorded by | Freesound |', '|---|---|'] + [f"| {w} | {', '.join(who[w])} |" for w in sorted(who, key=str.lower)]
    open(HERE + '/../CREDITS.md', 'w').write('\n'.join(t) + '\n'); print(len(ids), 'recordings', len(who), 'people')


if __name__ == '__main__': {'bank': bank, 'tape': tape, 'credits': credits_}[sys.argv[1]]()
