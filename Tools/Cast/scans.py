"""Poly Haven surface scans (CC0) for bodies that are not made of cloth: bark, roots, moss, straw. Fetched once into Tools/dl/scan."""
import os, json, urllib.request, numpy as np
from PIL import Image
D = os.path.dirname(os.path.abspath(__file__)) + '/../dl/scan/'
def get(n, k, size=1024):
    os.makedirs(D, exist_ok=True); f = D + f'{n}_{k}.jpg'
    if not os.path.exists(f):
        q = lambda u: urllib.request.urlopen(urllib.request.Request(u, headers={'User-Agent': 'texture-tool'})).read(); j = json.loads(q('https://api.polyhaven.com/files/' + n))
        key = [x for x in j if (k == 'diff' and ('diff' in x.lower() or 'col' in x.lower())) or (k == 'nor' and x.lower() == 'nor_gl') or (k == 'rough' and x.lower() == 'rough') or (k == 'ao' and x.lower() == 'ao') or (k == 'disp' and 'disp' in x.lower())][0]; open(f, 'wb').write(q(j[key]['1k']['jpg']['url']))
    im = Image.open(f).convert('RGB'); return np.asarray(im.resize((size, size), Image.LANCZOS), float) / 255
if __name__ == '__main__':
    import sys
    I = [Image.fromarray((get(n, 'diff', 300) * 255).astype('u1')) for n in sys.argv[2:]]; w = Image.new('RGB', (300 * min(6, len(I)), 300 * ((len(I) + 5) // 6)))
    for i, x in enumerate(I): w.paste(x, (i % 6 * 300, i // 6 * 300))
    w.save(sys.argv[1])
