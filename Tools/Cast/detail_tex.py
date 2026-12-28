"""Close-up weave, grain and pores: Art/Cast/Tex/detail_NN.png, r g = normal, b = tone, a = smoothness, all around .5.
Fabrics are Poly Haven scans (CC0); skin pores are drawn here."""
import os, json, urllib.request, numpy as np
from PIL import Image
from scipy import ndimage as nd
H = os.path.dirname(os.path.abspath(__file__)); D = H + '/../dl/fabric/'; O = H + '/../out/tex/'; os.makedirs(D, exist_ok=True); os.makedirs(O, exist_ok=True)
S = 1024
FAB = ['rough_linen', 'denim_fabric_03', 'cotton_jersey', 'caban', 'brown_leather', 'stretch_poplin', 'curly_teddy_natural', 'hessian_380', 'knitted_fleece']
def get(n, k):
    f = D + f'{n}_{k}.jpg'
    if not os.path.exists(f):
        q = lambda u: urllib.request.urlopen(urllib.request.Request(u, headers={'User-Agent': 'texture-tool'})).read()
        j = json.loads(q('https://api.polyhaven.com/files/' + n)); key = {'diff': ('Diffuse', 'diff', 'col'), 'nor': ('nor_gl',), 'rough': ('Rough', 'rough')}[k]
        key = [x for x in j if x in key or (k == 'diff' and 'diff' in x.lower())][0]; open(f, 'wb').write(q(j[key]['1k']['jpg']['url']))
    return np.asarray(Image.open(f).convert('RGB').resize((S, S), Image.LANCZOS), float) / 255
def save(i, nx, ny, tone, sm):
    a = np.stack([nx, ny, tone, sm], 2); Image.fromarray((np.clip(a, 0, 1) * 255).round().astype(np.uint8), 'RGBA').save(O + 'detail_%02d.png' % i)
def flat(x, s=60): return x - nd.gaussian_filter(x, s, mode='wrap')
def noise(s, seed): return nd.gaussian_filter(np.random.RandomState(seed).randn(S, S), s, mode='wrap')
# skin: pores as small pits between a net of fine furrows
r = np.random.RandomState(3); n = 9000; d = np.full((S, S), 9.); y, x = r.randint(0, S, n), r.randint(0, S, n); seeds = np.ones((3 * S, 3 * S), bool)
for a in range(3):
    for b in range(3): seeds[y + a * S, x + b * S] = False
e, (iy, ix) = nd.distance_transform_edt(seeds, return_indices=True); idx = (iy % S) * S + ix % S; e = e[S:2 * S, S:2 * S]; idx = idx[S:2 * S, S:2 * S]
edge = (np.roll(idx, 1, 0) != idx) | (np.roll(idx, 1, 1) != idx); furrow = nd.gaussian_filter(edge.astype(float), 1.1, mode='wrap'); pore = np.exp(-(e / 1.7) ** 2) * (r.rand(S * S)[idx] > .55)
h = -furrow * 1.0 - nd.gaussian_filter(pore, .7, mode='wrap') * 1.6 + noise(2, 1) * 1.2 + noise(7, 2) * 3; gy, gx = np.gradient(h); k = .55
save(0, .5 - gx * k, .5 + gy * k, .5 + (noise(3, 5) * 1.2 + noise(14, 6) * 5) * .10 - furrow * .10 - pore * .15, .5 + noise(5, 7) * .5 - furrow * .25)
for i, f in enumerate(FAB, 1):
    n = get(f, 'nor'); c = get(f, 'diff').mean(2); q = get(f, 'rough').mean(2); c = flat(c); q = flat(q)
    save(i, .5 + flat(n[..., 0]), .5 + flat(n[..., 1]), .5 + c / max(c.std() * 6, .02) * .5 * min(1, c.std() / .03 + .3), .5 - q * 1.2)
print('details', len(FAB) + 1)
