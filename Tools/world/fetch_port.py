#!/usr/bin/env python3
"""What Port des Cendres takes from Poly Haven (CC0) on top of Saint-Roch's things, and its sky.
Run with Tools/.venv/bin/python. Files that are already there are left alone."""
import concurrent.futures as cf, os
import numpy as np
from fetch import surface, prop, safe, get, info, HERE
SURF = 'container_side rusty_metal_04 weathered_plank_siding metal_plate'.split()
PROP = 'lifebuoy life_jacket ocean_buoy lateral_sea_marker boulder_01 wicker_basket_01 industrial_storage_cart worn_metal_rack plastic_container caged_hanging_light'.split()
RES = os.path.join(HERE, '../../Assets/ZB/Resources/World/')

def read_hdr(b):
    """Radiance picture -> float rgb"""
    i = b.index(b'\n\n') + 2; j = b.index(b'\n', i); p = b[i:j].split(); h, w = int(p[1]), int(p[3]); d = np.frombuffer(b, np.uint8, offset=j + 1); out = np.zeros((h, w, 4), np.uint8); o = 0
    for y in range(h):
        o += 4
        for c in range(4):
            x = 0
            while x < w:
                n = int(d[o]); o += 1
                if n > 128: out[y, x:x + n - 128, c] = d[o]; o += 1; x += n - 128
                else: out[y, x:x + n, c] = d[o:o + n]; o += n; x += n
    return out[..., :3].astype(np.float32) * np.ldexp(1., out[..., 3:].astype(int) - 136).astype(np.float32)
def write_hdr(a, path):
    m = a.max(2); e = np.ceil(np.log2(np.maximum(m, 1e-9))); q = np.dstack([np.clip(a / np.exp2(e)[..., None] * 256, 0, 255), np.clip(e + 128, 0, 255)]).astype(np.uint8); q[m < 1e-9] = 0
    open(path, 'wb').write(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y %d +X %d\n' % a.shape[:2] + q.tobytes())

def sky():
    """The hour before dawn: a dark blue lid, one cold pale band over the sea where the day will come up. Brightness is set so that 1 is the zenith."""
    p = RES + 'sky_port.hdr'
    if os.path.exists(p): return 0
    a = read_hdr(get(info('qwantani_dawn_puresky')['hdri']['1k']['hdr']['url'])); h, w = a.shape[:2]; l = a @ np.array([.25, .6, .15], np.float32); sun = np.unravel_index(np.argmax(l[:h // 2]), l[:h // 2].shape)[1]; a = np.roll(a, w // 2 - sun, 1); l = np.roll(l, w // 2 - sun, 1)
    l = l / np.median(l[:h // 6]); l = np.minimum(l, 9) ** .75; el = (np.arange(h)[:, None] + .5) / h; az = np.abs((np.arange(w)[None] + .5) / w - .5) * 2   # el 0 zenith, .5 horizon; az 0 towards the dawn
    band = np.exp(-((el - .5) / .055) ** 2) * (.35 + .65 * np.exp(-(az / .42) ** 2)); lid = np.clip(1 - el * 2, 0, 1); cold = np.array([.40, .60, .88], np.float32); pale = np.array([.84, .95, .96], np.float32)
    c = l[..., None] * (cold * (1 - band[..., None]) + pale * band[..., None]); c *= (.42 + .5 * lid + 1.25 * band)[..., None]; c[h // 2:] *= np.linspace(.8, .25, h - h // 2)[:, None, None]; write_hdr(c.astype(np.float32), p); print('sky', [round(float(v), 3) for v in c.mean((0, 1))]); return 1

if __name__ == '__main__':
    with cf.ThreadPoolExecutor(6) as ex: a, b = ex.map(safe(surface), SURF), ex.map(safe(prop), PROP); print('surfaces', sum(a), 'props', sum(b), flush=True)
    sky()
