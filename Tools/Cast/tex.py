"""Paints the texture slices listed in Tools/out/slices.json: Art/Cast/Tex/<set>_{a,n,m}_NN.png
a = colour + alpha, n = normal (r g) , m = metal, occlusion, (skin: blood map | cloth: 0), smoothness."""
import os, sys, json, glob, re, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mh
from PIL import Image
from scipy import ndimage as nd
H = os.path.dirname(os.path.abspath(__file__)); X = H + '/../dl/mh/x/'; O = H + '/../out/tex/'; os.makedirs(O, exist_ok=True)
S = 1024
def g1(p): return sorted(glob.glob(X + p))[0]
def img(p, box=None, size=None, mode='RGB'):
    a = Image.open(p).convert(mode); w, h = a.size
    if box: a = a.crop((int(box[0] * w), int((1 - box[1] - box[3]) * h), int((box[0] + box[2]) * w), int((1 - box[1]) * h)))
    return np.asarray(a.resize((size or S,) * 2, Image.LANCZOS), float) / 255
def nrm_of(h, k):  # height -> normal, uv up
    gy, gx = np.gradient(h); return np.stack([.5 - gx * k, .5 + gy * k], 2)
def lum(a): return a[..., :3] @ [.3, .59, .11]
def noise(s, seed, n=None):
    n = n or S
    if s >= 16:   # wide clouds: drawn small and enlarged, wrapping round
        m = n // 8; q = np.pad(noise(s / 8, seed, m), 4, mode='wrap'); x = np.asarray(Image.fromarray(q.astype(np.float32)).resize(((m + 8) * 8,) * 2, Image.BICUBIC))[32:-32, 32:-32]; return x / x.std()
    x = nd.gaussian_filter(np.random.RandomState(seed).randn(n, n), s, mode='wrap'); return x / x.std()
def mix(a, b, t): return a * (1 - t) + b * t
def soft(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

SK = {'male_mid': 'makehuman_system*/skins/middleage_caucasian_male/*.png', 'male_old': 'makehuman_system*/skins/old_caucasian_male/*.png', 'male_young': 'makehuman_system*/skins/young_caucasian_male/*.png',
      'male_afr': 'makehuman_system*/skins/middleage_african_male/*.png', 'male_beard': 'skins02*/skins/jartur69_mid*/*.png', 'male_beard2': 'skins02*/skins/jartur69_old*/*.png',
      'female_young': 'makehuman_system*/skins/young_caucasian_female/*.png', 'female_old': 'makehuman_system*/skins/old_caucasian_female/*.png', 'female_afr': 'makehuman_system*/skins/young_african_female/*.png', 'female_asn': 'makehuman_system*/skins/young_asian_female/*.png',
      'female_zed': 'makehuman_system*/skins/middleage_caucasian_female/*.png'}
_z = {}
def zed(box):
    if box not in _z: _z[box] = (img(g1('skins03*/skins/sohh_female*/*diffuse.png'), box), lum(img(g1('skins03*/skins/sohh_female*/*bump.png'), box)))
    return _z[box]
def skin(name, head, sick=1.):
    from build import HEADBOX
    box = HEADBOX if head else (0, 0, 1, 1); a = img(g1(SK[name]), box); za, zb = zed(box); r = sum(map(ord, name))
    # the ruined face (blood, rot, blisters) laid over this person's own skin; its hair-less scalp keeps ours
    d = za - nd.gaussian_filter(za, (70, 70, 0)); L = lum(a); blood = soft(za[..., 0] - za[..., 1:].mean(2), .10, .32); valid = soft(lum(za), .03, .10)
    big = noise(38, r) * .5 + noise(12, r + 1) * .35 + noise(4, r + 2) * .15; ve = np.abs(noise(9, r + 3) + .5 * noise(4, r + 4)); vein = np.exp(-(ve / .06) ** 2) * soft(noise(50, r + 5), -.2, .9)
    pale = np.stack([L * .93 + .035, L * .94 + .05, L * .86 + .05], 2)      # drained of blood
    c = mix(a, pale, .62 * sick) * (1 + .10 * sick * big[..., None]); c += d * [.75, .75, .75] * (valid * sick)[..., None]
    c = mix(c, c * [.80, .62, .74], (soft(big, .5, 1.8) * .65 * sick)[..., None]); c = mix(c, c * [.62, .60, .78], (vein * .45 * sick)[..., None])
    c = mix(c, za * [.75, .6, .6], (blood * .55 * valid * sick)[..., None])
    n0 = 'skins02*/skins/mindfront_skin_male_afr*/*NRM.png' if 'afr' in name else 'skins02*/skins/mindfront_aksel*/*NRM.png'
    h = zb * 2.0 * valid * sick + nd.gaussian_filter(L, 1.2) * 1.6 + big * .10 * sick; n = nrm_of(nd.gaussian_filter(h, .8), 2.2)
    if 'afr' in name: n += img(g1(n0), box)[..., :2] - .5
    sm = .40 + .12 * (nd.gaussian_filter(L, 4) - L.mean()) + blood * .25 * sick - .05 * big * sick; ao = np.clip(.55 + .9 * nd.gaussian_filter(L, 2) / max(L.mean(), .1) * .5, 0, 1)
    return c, np.ones((S, S)), n, np.stack([np.zeros((S, S)), ao, blood * sick, sm], 2)
def eye(name):
    al = np.ones((S, S)) if name == 'dead' else img(g1('makehuman_system*/eyes/materials/' + {'brown': 'brown', 'dark': 'brown', 'blue': 'blue', 'green': 'green'}[name] + '_eye.png'), mode='RGBA')[..., 3]   # the clear cornea is cut away on the living
    f = img(g1('makehuman_system*/eyes/materials/' + {'dead': 'grey', 'brown': 'brown', 'dark': 'brown', 'blue': 'blue', 'green': 'green'}[name] + '_eye.png'), size=512); f = np.asarray(Image.fromarray((f * 255).astype('u1')).resize((S, S)), float) / 255
    if name == 'dead':  # clouded iris, yellow white with burst vessels
        L = lum(f)[..., None]; f = mix(f, L * [1, .97, .84], .75); f = mix(f, np.array([.72, .72, .66]) * (.6 + .5 * L), .35); v = np.exp(-(noise(7, 3) / .07) ** 2) * soft(noise(30, 4), -.4, .6); f = mix(f, np.array([.45, .05, .04]), v[..., None] * .5)
    return f, al, np.full((S, S, 2), .5), np.stack([np.zeros((S, S)), np.ones((S, S)), np.zeros((S, S)), np.full((S, S), .93)], 2)
def sheet(garment, how=''):
    t = mh.find(garment).tex(); a = img(t['diffuse'], mode='RGBA') if 'diffuse' in t else np.ones((S, S, 4)) * [.7, .7, .7, 1]; c, al = a[..., :3], a[..., 3]
    n = img(t['normalmap'])[..., :2] if 'normalmap' in t else np.full((S, S, 2), .5); ao = lum(img(t['aomap'])) if 'aomap' in t else np.ones((S, S))
    if 'normalmap' not in t: n = nrm_of(nd.gaussian_filter(lum(c), 1.5), 1.6)
    if 'plain' in how:   # wipe prints and logos: keep only the light and dark of the cloth
        L = lum(c); m = nd.median_filter(L[::4, ::4], 25); m = np.kron(m, np.ones((4, 4))); k = np.clip(L / np.maximum(nd.gaussian_filter(m, 8), .05), .75, 1.2); c = np.repeat((.62 * k)[..., None], 3, 2)
    if 'nologo' in how:  # take the printed emblem and stripes off a blue shirt: fill them from the cloth around them
        blue = (c[..., 2] > c[..., 0] * 1.35) & (al > .5); area = nd.binary_closing(blue[::4, ::4], iterations=14); area = np.kron(area, np.ones((4, 4))).astype(bool); bad = area & ~nd.binary_erosion(blue, iterations=2); i = nd.distance_transform_edt(bad, return_distances=False, return_indices=True); f = c[i[0], i[1]]; c = np.where(bad[..., None], nd.gaussian_filter(f, (4, 4, 0)), c); n = np.where(bad[..., None], .5 + (n - .5) * .4, n)
    if 'grey' in how:    # colour comes from the tint
        L = lum(c); c = np.repeat(np.clip(L / max(np.percentile(L[al > .5], 70), .05) * .62, 0, 1)[..., None], 3, 2)
    hair = 'hair' in mh.find(garment).path; 
    if hair:
        L = lum(c); c = np.repeat(np.clip(L / max(np.percentile(L[al > .5], 80), .02) * .55, 0, 1)[..., None], 3, 2); n = nrm_of(L * 2, 1.2)
        # colour bleeds into the clear parts so the edges do not glow
    if al.min() < .5:
        i = nd.distance_transform_edt(al < .5, return_distances=False, return_indices=True); c = c[i[0], i[1]]
    sm = np.full((S, S), .55 if hair else .30) + (lum(c) - .4) * .10; return c, al, n, np.stack([np.zeros((S, S)), ao, np.zeros((S, S)), sm], 2)
def paint(name):
    if name.startswith('skin_h_') or name.startswith('skin_b_'):
        k = name[7:]; well = k.endswith('_well'); return skin(k[:-5] if well else k, name[5] == 'h', 0. if well else 1.)
    if name.startswith('eye_'): return eye(name[4:])
    if name == 'teeth':
        c = img(g1('makehuman_system*/teeth/teeth_base/*.png')); L = lum(c); return c * [.80, .70, .52], np.ones((S, S)), nrm_of(L, 1.), np.stack([np.zeros((S, S)), np.ones((S, S)), np.zeros((S, S)), np.full((S, S), .72)], 2)
    if name.startswith('own_'): import own; return own.paint(name[4:], S)
    b, _, how = name.partition('#'); return sheet(b, how)

if __name__ == '__main__':
    st = sys.argv[1] if len(sys.argv) > 1 else 'foe'; sl = json.load(open(H + '/../out/slices.json' if st == 'foe' else H + f'/../out/slices_{st}.json')); only = sys.argv[2:]
    if len(sys.argv) > 1 and st not in ('foe', 'dredger', 'bloom', 'garden'): S = 2048
    for n, i in sorted(sl.items(), key=lambda x: x[1]):
        f = [O + f'{st}_{k}_{i:02d}.png' for k in 'anm']; tag = O + f'{st}_{i:02d}.name'
        if only and not any(o in n for o in only): continue
        if not only and os.path.exists(tag) and open(tag).read() == n: continue
        c, al, nm, m = paint(n); q = lambda a, md: Image.fromarray((np.clip(a, 0, 1) * 255).round().astype(np.uint8), md)
        q(np.concatenate([c, al[..., None]], 2), 'RGBA').save(f[0]); q(np.concatenate([nm, np.ones_like(nm[..., :1])], 2), 'RGB').save(f[1]); q(m, 'RGBA').save(f[2]); open(tag, 'w').write(n); print(i, n, flush=True)
