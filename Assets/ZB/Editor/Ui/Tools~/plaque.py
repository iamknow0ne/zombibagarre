#!/usr/bin/env python3
"""The logo, and the blank plate the page titles sit on: enamelled steel street signs, chipped, shot at and rained on.
ZOMBIE is fired into the enamel by the town. BAGARRE is stencilled over it by the people who stayed.
  plaque.py maps      numpy: colour, normal, roughness, metal, opacity into Tools/dl/plaque   (Tools/.venv/bin/python)
  plaque.py render    calls Blender on the maps and writes Resources/Ui/Art/logo.png and plate.png
"""
import math, os, subprocess, sys
ROOT = '/'.join(os.path.abspath(__file__).split('/')[:-6]); TMP = ROOT + '/Tools/dl/plaque'; OUT = ROOT + '/Assets/ZB/Resources/Ui/Art'
BLENDER = '/Applications/Blender.app/Contents/MacOS/Blender'


def maps(name, w, h, logo):
    import numpy as np, cv2
    from scipy import ndimage as nd
    from art import noise, step, col, text
    y, x = np.mgrid[0:h, 0:w].astype('f8'); r = 54 if logo else 30; m = 14
    qx, qy = np.abs(x - w / 2) - (w / 2 - m - r), np.abs(y - h / 2) - (h / 2 - m - r)
    sd = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r; inside = -sd          # distance from the rim, inwards
    a = step(-1, 1, inside + noise(h, w, 1.6, 1, 20) * .7); S = h / 1240 if logo else .34
    u, v = x / w * 2 - 1, y / h * 2 - 1; high = 60 * S * (1 - np.abs(u) ** 5) * (1 - np.abs(v) ** 3.5) - 16 * S * np.exp(-(inside - 0) / (9 * S)) + 5 * S * np.exp(-((inside - 34 * S) / (10 * S)) ** 2)

    blue, white, green, steel = col('#18407a'), col('#d9d6c8'), col('#1d5a45'), col('#2b2522')
    c = np.zeros((h, w, 3)) + blue
    border = step(-1.5, 1.5, 52 * S - inside); keyline = step(-1.5, 1.5, 5 * S - np.abs(inside - 58 * S))
    c = c * (1 - border[..., None]) + green * border[..., None]; c = c * (1 - keyline[..., None]) + white * keyline[..., None]; raised = keyline * .8
    if logo:
        t = text((w, h), 'ZOMBIE', 'LeagueGothic.ttf', int(470 * S), (w * .5, h * .285), track=44 * S)
        small = np.maximum(text((w, h), 'SAINT-ROCH', 'LeagueGothic.ttf', int(92 * S), (w * .145, h * .275), track=5 * S), text((w, h), 'QUARANTAINE', 'LeagueGothic.ttf', int(92 * S), (w * .855, h * .275), track=5 * S))
        for cx in (.145, .855): small = np.maximum(small, ((np.abs(x - w * cx) < 168 * S) & (np.abs(np.abs(y - h * .275) - 70 * S) < 3 * S)) * 1.)
        t = np.maximum(t, small); c = c * (1 - t[..., None]) + white * t[..., None]; raised = np.maximum(raised, t)
    high += nd.gaussian_filter(raised, 2.2) * 2.4 * S + noise(h, w, 3.2, 3) * .5 * S

    # where the enamel is gone: rim, screws, shots
    holes = [(.036, .5), (.964, .5)] if not logo else [(.036, .10), (.964, .10), (.036, .90), (.964, .90)]
    shots = [(.3885, .283, .78), (.79, .125, .8)] if logo else []
    n1, n2 = noise(h, w, 1.9, 5, 4), noise(h, w, 1.1, 6, 20); near = np.exp(-np.maximum(inside, 0) / (20 * S)) * 1.45
    opening = np.zeros((h, w))
    for i, (px, py) in enumerate(holes):
        d = np.hypot(x - px * w, y - py * h) / S; near += np.exp(-np.maximum(d - 26, 0) / 14) * 1.7; high -= 14 * S * np.exp(-(d / 30) ** 2)
    rng = np.random.default_rng(8); crack = np.zeros((h, w))
    for px, py, k in shots:
        dx, dy = (x - px * w) / S, (y - py * h) / S; d = np.hypot(dx, dy) / k; t = np.arctan2(dy, dx)
        jag = sum(np.cos(t * f + rng.uniform(0, 6.3)) * g for f, g in ((3, 9), (5, 8), (9, 7), (17, 4))); near += step(74, 60, d + jag) * 3
        opening = np.maximum(opening, step(24, 21, d + jag * .16)); high -= 34 * S * np.exp(-(d / 46) ** 2); high += 9 * S * np.exp(-((d - 78) / 16) ** 2)
        for _ in range(11):
            g = rng.uniform(0, 6.28); L = rng.uniform(110, 230); off = np.abs(((t - g + math.pi) % (2 * math.pi)) - math.pi) * d * k; crack = np.maximum(crack, step(2.4, .8, off + n2 * .5) * (d < L) * (d > 55) * step(L, L * .6, d))
    gone = step(.93, 1.02, near + n1 * .13 + n2 * .07 + step(2.5, 2.9, n1 * .8 + n2 * .7) * 1.2); halo = step(.80, 1.0, nd.gaussian_filter(gone, 5 * S) * 1.7) * (1 - gone)
    rust = np.clip(.5 + noise(h, w, 1.7, 9, 6) * .25 + noise(h, w, .8, 10) * .10, 0, 1)[..., None]; rusty = col('#2a120a') * (1 - rust) + col('#8a431c') * rust
    c = c * (1 - .75 * crack[..., None]); c = c * (1 - halo[..., None] * .75) + steel * halo[..., None] * .75

    # rust runs down from every wound, soot gathers low
    src = gone * (rng.random((1, w)) * .5 + .5) * step(-.4, 1.6, nd.gaussian_filter1d(rng.standard_normal((1, w)), 3 * S, 1) * 3); run = src.copy(); f = .9945 if logo else .985
    for i in range(1, h): run[i] = np.maximum(run[i], run[i - 1] * f)
    run = nd.gaussian_filter(run, (6 * S, 1.6)) * (1 - gone) * .62; c = c * (1 - run[..., None]) + col('#5a2b14') * run[..., None]
    grime = np.clip(.16 + .11 * noise(h, w, 2.4, 11) + .30 * step(.0, 1, v), 0, .6); c = c * (1 - grime[..., None] * .75) + col('#0c0d0c') * grime[..., None] * .75

    rough = .16 + .10 * step(-.5, 2, noise(h, w, 2, 12)) + grime * .35 + run * .4; rough = rough * (1 - halo) + .55 * halo; metal = np.zeros((h, w))
    c = c * (1 - gone[..., None]) + rusty * gone[..., None]; rough = rough * (1 - gone) + (.70 + .2 * rust[..., 0]) * gone; high -= gone * 5.5 * S; high += gone * noise(h, w, 1.3, 13) * 1.0 * S

    if logo:       # the stencil: sprayed fast, too much paint in places
        b = text((w, h), 'BAGARRE', 'BigShouldersStencil-Black.ttf', int(700 * S), (w * .5, h * .69), track=12 * S); tilt = cv2.getRotationMatrix2D((w / 2, h * .69), 1.15, 1); b = cv2.warpAffine(b, tilt, (w, h))
        soft = nd.gaussian_filter(b, 1.6 * S); mist = nd.gaussian_filter(b, 26 * S) * .34 * step(-.8, 2.4, noise(h, w, .15, 14)) + nd.gaussian_filter(b, 8 * S) * .25; wear = step(1.35, 2.3, noise(h, w, 1.25, 15, 8) + noise(h, w, .6, 16) * .35)
        p = np.clip(step(.3, .7, soft + n2 * .03) * (1 - wear * .85), 0, 1); drip = np.zeros((h, w))
        bottom = np.array([np.max(np.where(b[:, i] > .5)[0]) if b[:, i].max() > .5 else 0 for i in range(w)]); foot = np.where(bottom > h * .84)[0]
        for _ in range(17):
            i = int(rng.choice(foot)); i = min(max(i, 9), w - 9); y0 = bottom[i]; 
            if y0 < h * .6: continue
            L = rng.uniform(25, 118) * S; wd = rng.uniform(3, 5.5) * S; along = np.clip((y - y0 + 6) / L, 0, 1.2); d = np.abs(x - i) - wd * (1 - .4 * along); drip = np.maximum(drip, step(1, -1, d) * (y > y0 - 10 * S) * (y < y0 + L)); drip = np.maximum(drip, step(1, -1, np.hypot(x - i, y - y0 - L) - wd * 1.25))
        p = np.maximum(p, drip); shade = np.clip(1 + .10 * noise(h, w, 2, 17) - .35 * (nd.gaussian_filter(b, 14 * S) < .55) * 0, .5, 1.3); ink = col('#e8431a') * shade[..., None]
        k = np.maximum(p, mist * (1 - gone * .3)) * (1 - opening); c = c * (1 - k[..., None]) + ink * k[..., None]; rough = rough * (1 - p) + (.66 + .1 * wear) * p; high += nd.gaussian_filter(p, 1.6 * S) * 1.7 * S + drip * 1.5 * S

    # rain
    drops = np.zeros((h, w)); N = 1500 if logo else 260
    for _ in range(N):
        px, py, q = rng.uniform(0, w), rng.uniform(0, h), rng.pareto(2.6) * 3.4 * S + 2.4 * S; q = min(q, 15 * S); i0, i1, j0, j1 = int(max(0, py - q - 2)), int(py + q * 1.3 + 3), int(max(0, px - q - 2)), int(px + q + 3)
        dy = (y[i0:i1, j0:j1] - py); d = np.hypot(x[i0:i1, j0:j1] - px, dy * np.where(dy > 0, .85, 1.1)) / q; drops[i0:i1, j0:j1] = np.maximum(drops[i0:i1, j0:j1], np.sqrt(np.clip(1 - d * d, 0, 1)) * q)
    wet = step(0, 1, drops); high += drops * .62; rough = rough * (1 - wet) + .03 * wet; c = c * (1 - wet * .22)[..., None]
    gy, gx = np.gradient(nd.gaussian_filter(high, .8)); nz = 1 / np.sqrt(gx ** 2 + gy ** 2 + 1); nrm = np.dstack([-gx * nz, gy * nz, nz]) * .5 + .5
    os.makedirs(TMP, exist_ok=True); w8 = lambda n, i: cv2.imwrite(f'{TMP}/{name}_{n}.png', (np.clip(i, 0, 1) * 65535).astype('u2')[..., ::-1] if i.ndim == 3 else (np.clip(i, 0, 1) * 65535).astype('u2'))
    w8('c', c); w8('n', nrm); w8('r', rough); w8('m', gone * .35 * (1 - rust[..., 0])); w8('a', a * (1 - opening)); print(name, w, h)


SCENE = r'''
import bpy, math, sys
TMP, OUT, name, W, H, px = sys.argv[-6], sys.argv[-5], sys.argv[-4], int(sys.argv[-3]), int(sys.argv[-2]), int(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; asp = W / H
bpy.ops.mesh.primitive_plane_add(size=1); o = bpy.context.object; o.scale = (asp, 1, 1); bpy.ops.object.transform_apply(scale=True)
m = bpy.data.materials.new('m'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; o.data.materials.append(m)
def tex(k, srgb):
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{TMP}/{name}_{k}.png'); t.image.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'; return t.outputs['Color']
nt.links.new(tex('c', True), b.inputs['Base Color']); nt.links.new(tex('r', False), b.inputs['Roughness']); nt.links.new(tex('m', False), b.inputs['Metallic']); nt.links.new(tex('a', False), b.inputs['Alpha'])
n = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tex('n', False), n.inputs['Color']); nt.links.new(n.outputs['Normal'], b.inputs['Normal'])
def area(loc, size, power, colour, sy=None):
    d = bpy.data.lights.new('l', 'AREA'); d.energy = power; d.color = colour; d.shape = 'RECTANGLE'; d.size = size; d.size_y = sy or size; l = bpy.data.objects.new('l', d); s.collection.objects.link(l); l.location = loc
    v = -l.location; l.rotation_euler = v.to_track_quat('-Z', 'Y').to_euler()
area((-asp * .75, 1.05, 1.0), .5, 30, (1, .66, .36), .25); area((asp * .9, .8, .7), .3, 11, (.45, .66, 1)); area((0, 2.2, 2.1), asp * 1.4, 26, (1, .86, .72), .22); area((-asp * .2, -1.6, 1.8), 1.5, 5, (.5, .7, 1), .3)
w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.055, .07, .09, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9
c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = asp; co = bpy.data.objects.new('c', c); co.location = (0, 0, 5); s.collection.objects.link(co); s.camera = co
s.render.engine = 'CYCLES'; s.cycles.samples = 160; s.cycles.use_denoising = True; s.render.film_transparent = True; s.render.resolution_x = px; s.render.resolution_y = round(px * H / W); s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Punchy'; s.view_settings.exposure = 1.0 if name == 'logo' else 1.7
p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(d, 'use', d.type == 'METAL') for d in p.devices]; s.cycles.device = 'GPU'
s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.render.filepath = f'{OUT}/{name}.png'; bpy.ops.render.render(write_still=True)
'''
SIZES = {'logo': (2720, 1240, 2000), 'plate': (1500, 260, 1500)}
if __name__ == '__main__':
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); what = sys.argv[1]; only = sys.argv[2:] or list(SIZES)
    for n in only:
        w, h, px = SIZES[n]
        if what in ('maps', 'all'): maps(n, w, h, n == 'logo')
        if what in ('render', 'all'):
            open(TMP + '/scene.py', 'w').write(SCENE); r = subprocess.run([BLENDER, '-b', '--factory-startup', '-P', TMP + '/scene.py', '--', TMP, OUT, n, str(w), str(h), str(px)], capture_output=True, text=True); print(*[l for l in r.stdout.split('\n') + r.stderr.split('\n') if 'Error' in l or 'Saved' in l], sep='\n')
