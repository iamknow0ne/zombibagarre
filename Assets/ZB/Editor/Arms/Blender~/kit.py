# Workshop for the weapons: shapes, materials, baking and export. The weapons themselves are in guns.py, melee.py and thrown.py.
# Everything is drawn in the game's own space, in metres: x right, y up, z along the barrel, zero at the right hand's grip.
import bpy, bmesh, math, os, random, zlib, time
import numpy as np
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(HERE + '/../../../../..')
TEX = ROOT + '/Tools/dl/tex/'
STAMPS = ROOT + '/Tools/dl/stamps/'

def B(p): return Vector((-p[0], -p[2], p[1]))            # game space to Blender space

# ---------------------------------------------------------------- state: what the next shape is made of
class Now: mat = None; tiers = '0123'; group = 'body'
parts = []      # (object, tiers, group)
points = {}     # name -> (position, forward, up): empties for the game
pivots = {}     # group -> where it turns or slides from

def use(mat=None, tiers=None, group=None):
    if mat is not None: Now.mat = mat
    if tiers is not None: Now.tiers = tiers
    elif group is not None: Now.tiers = '0123'      # a new moving part starts out on every tier
    if group is not None: Now.group = group
def point(name, p, fwd=(0, 0, 1), up=(0, 1, 0)): points[name] = (p, fwd, up)
def pivot(group, p): pivots[group] = p

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); parts.clear(); points.clear(); pivots.clear(); mats.clear(); Now.tiers = '0123'; Now.group = 'body'
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.unit_settings.system = 'METRIC'
    try:
        p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.kernel_optimization_level = 'OFF'; p.get_devices()
        for d in p.devices: d.use = d.type == 'METAL'
        sc.cycles.device = 'GPU'
    except Exception as e: print('no gpu', e)

def keep(o, smooth=38):
    """Takes a finished shape into the weapon."""
    o.data.materials.clear(); o.data.materials.append(material(Now.mat))
    smooth_by(o, smooth); parts.append((o, Now.tiers, Now.group)); return o
def smooth_by(o, deg): o.data.shade_smooth(); o.data.set_sharp_from_angle(angle=math.radians(deg))
def only(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
def link(name, me):
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def from_bm(bm, name='p'):
    bm.normal_update(); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); return link(name, me)
def drop(o):
    for i, p in enumerate(parts):
        if p[0] is o: del parts[i]; break
    bpy.data.objects.remove(o, do_unlink=True)

# ---------------------------------------------------------------- shapes
def fillet(pts, r=0, n=4):
    """Rounds the corners of an outline. A point may carry its own radius as a third number."""
    out = []; m = len(pts)
    for i in range(m):
        p = pts[i]; rr = p[2] if len(p) > 2 else r; c = np.array(p[:2], float)
        if rr <= 0: out.append(tuple(c)); continue
        a, b = np.array(pts[i - 1][:2], float) - c, np.array(pts[(i + 1) % m][:2], float) - c; la, lb = np.linalg.norm(a), np.linalg.norm(b)
        if la < 1e-6 or lb < 1e-6: continue
        a, b = a / la, b / lb; an = math.acos(np.clip(a @ b, -1, 1))
        if an > 3.05: out.append(tuple(c)); continue
        t = min(rr / math.tan(an / 2), la * .48, lb * .48); p0, p1 = c + a * t, c + b * t
        for k in range(n + 1):
            u = k / n; q = (1 - u) ** 2 * p0 + 2 * u * (1 - u) * c + u * u * p1; out.append(tuple(q))
    return out
def circle(z, y, r, n=20): return [(z + math.cos(i * 2 * math.pi / n) * r, y + math.sin(i * 2 * math.pi / n) * r) for i in range(n)]
def slot(z0, z1, y, r, n=8): return [(z1 + math.sin(math.pi * i / n) * r, y + math.cos(math.pi * i / n) * r) for i in range(n + 1)] + [(z0 - math.sin(math.pi * i / n) * r, y - math.cos(math.pi * i / n) * r) for i in range(n + 1)]
def rect(z0, y0, z1, y1, r=0): return fillet([(z0, y0), (z1, y0), (z1, y1), (z0, y1)], r) if r else [(z0, y0), (z1, y0), (z1, y1), (z0, y1)]

def _prism(loops, half, bevel, seg, place):
    """An outline with holes, given thickness and a rounded edge, then put in place by place(u, v, w)."""
    seg = (1 if bevel >= .0024 else 0) if seg is None else seg
    cu = bpy.data.curves.new('c', 'CURVE'); cu.dimensions = '2D'; cu.fill_mode = 'BOTH'; cu.extrude = max(half - bevel, 1e-5); cu.bevel_depth = bevel; cu.bevel_resolution = seg; cu.offset = -bevel
    for lp in loops:
        s = cu.splines.new('POLY'); s.points.add(len(lp) - 1); s.use_cyclic_u = True
        for i, q in enumerate(lp): s.points[i].co = (q[0], q[1], 0, 1)
    o = bpy.data.objects.new('c', cu); me = bpy.data.meshes.new_from_object(o); bpy.data.objects.remove(o); bpy.data.curves.remove(cu)
    for v in me.vertices: v.co = B(place(*v.co))
    bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); return from_bm(bm)
def plate(pts, w, x=0, b=.0012, r=0, holes=(), seg=None, slant=None):
    """A side outline (z, y) with thickness w across x. slant(z, y, x) may move points afterwards."""
    f = (lambda u, v, k: slant(u, v, x + k)) if slant else (lambda u, v, k: (x + k, v, u))
    return keep(_prism([fillet(pts, r)] + [list(h) for h in holes], w / 2, min(b, w * .45), seg, f))
def bar(pts, z0, z1, b=.0008, r=0, holes=(), seg=None):
    """A cross-section (x, y) drawn out along the barrel."""
    m = (z0 + z1) / 2; return keep(_prism([fillet(pts, r)] + [list(h) for h in holes], abs(z1 - z0) / 2, b, seg, lambda u, v, k: (u, v, m + k)))
def slab(pts, y0, y1, b=.0008, r=0, holes=(), seg=None):
    """A top outline (z, x) with height."""
    m = (y0 + y1) / 2; return keep(_prism([fillet(pts, r)] + [list(h) for h in holes], abs(y1 - y0) / 2, b, seg, lambda u, v, k: (v, m + k, u)))
def box(x, y, z, sx, sy, sz, b=.001, rot=None, seg=0):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: v.co = (v.co.x * sx, v.co.y * sy, v.co.z * sz)
    if b: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(b, min(sx, sy, sz) * .45), segments=seg + 1, profile=.6, affect='EDGES')
    return keep(_place(bm, (x, y, z), rot))
def _place(bm, at, rot):
    R = Matrix.Identity(3)
    for ax, deg in (rot or ()): R = Matrix.Rotation(math.radians(deg), 3, ax) @ R
    for v in bm.verts: v.co = B(R @ v.co + Vector(at))
    return from_bm(bm)
AX = {'z': lambda a, r, t: (r * math.cos(t), r * math.sin(t), a), 'x': lambda a, r, t: (a, r * math.sin(t), r * math.cos(t)), 'y': lambda a, r, t: (r * math.cos(t), a, r * math.sin(t))}
def round_n(r): return int(min(34, max(9, 8 + r * 1300)))
def lathe(prof, at=(0, 0, 0), axis='z', n=None, rot=None, closed=False):
    """Turned on a lathe: prof is (along, radius). A radius of 0 closes the end."""
    n = n or round_n(max(r for _, r in prof))
    bm = bmesh.new(); rings = []
    for a, r in prof:
        rings.append([bm.verts.new(AX[axis](a, 0, 0))] if r <= 1e-6 else [bm.verts.new(AX[axis](a, r, 2 * math.pi * i / n)) for i in range(n)])
    seq = list(zip(rings, rings[1:])) + ([(rings[-1], rings[0])] if closed else [])
    for p, q in seq:
        for i in range(n):
            j = (i + 1) % n
            f = [p[0], q[i], q[j]] if len(p) == 1 and len(q) > 1 else [p[i], p[j], q[0]] if len(q) == 1 and len(p) > 1 else [p[i], p[j], q[j], q[i]] if len(p) > 1 else None
            if f: bm.faces.new(f)
    if not closed:
        for r in (rings[0], rings[-1]):
            if len(r) > 1: bm.faces.new(r)
    return keep(_place(bm, at, rot))
def rod(a0, a1, r, at=(0, 0, 0), axis='z', b=.0008, n=None, rot=None, bore=0, deep=.02):
    """A cylinder with chamfered ends; bore drills the far end."""
    b = min(b, r * .5); p = [(a0, 0), (a0, r - b), (a0 + b, r), (a1 - b, r), (a1, r - b)]
    p += [(a1, bore + b * .6), (a1 - b * .6, bore), (a1 - deep, bore), (a1 - deep, 0)] if bore else [(a1, 0)]
    return lathe(p, at, axis, n, rot)
def pipe(a0, a1, r, bore, at=(0, 0, 0), axis='z', b=.0008, n=None, rot=None):
    return lathe([(a0, bore + b), (a0, r - b), (a0 + b, r), (a1 - b, r), (a1, r - b), (a1, bore + b), (a1 - b, bore), (a0 + b, bore)], at, axis, n, rot, closed=True)
def tube(path, r, n=10, flat=None, up=(1, 0, 0), smooth=0, caps=True, taper=None):
    """Sweeps a round (or flat = (half width along up, half height)) section along points."""
    P = [Vector(p) for p in path]
    if smooth:
        q = []
        for i in range(len(P) - 1):
            a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
            for k in range(smooth):
                t = k / smooth; q.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
        P = q + [P[-1]]
    bm = bmesh.new(); rings = []; N = None
    for i, p in enumerate(P):
        t = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized()
        N = (Vector(up) if N is None else N); N = N - t * N.dot(t)
        if N.length < 1e-4: N = t.orthogonal()
        N.normalize(); M = t.cross(N); k = taper(i / max(1, len(P) - 1)) if taper else 1
        if flat:
            w, h = flat[0] * k, flat[1] * k; c = min(w, h) * .45; sec = [(w, h - c), (w - c, h), (-w + c, h), (-w, h - c), (-w, -h + c), (-w + c, -h), (w - c, -h), (w, -h + c)]
        else: sec = [(math.cos(2 * math.pi * j / n) * r * k, math.sin(2 * math.pi * j / n) * r * k) for j in range(n)]
        rings.append([bm.verts.new(B(p + N * u + M * v)) for u, v in sec])
    for a, b in zip(rings, rings[1:]):
        for i in range(len(a)): j = (i + 1) % len(a); bm.faces.new([a[i], a[j], b[j], b[i]])
    if caps: bm.faces.new(rings[0]); bm.faces.new(rings[-1])
    return keep(from_bm(bm))
def loft(sec, n=28, sub=3, caps=True):
    """Skin over cross-sections, for grips, stocks and hafts. Each: (z, y, half width, half height, squareness 2 round..5 boxy, lean in degrees[, x])."""
    S = [np.array(list(s) + [0] * (7 - len(s)), float) for s in sec]; q = []
    for i in range(len(S) - 1):
        a, b, c, d = S[max(i - 1, 0)], S[i], S[i + 1], S[min(i + 2, len(S) - 1)]
        for k in range(sub): t = k / sub; q.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    q.append(S[-1]); bm = bmesh.new(); rings = []
    for z, y, w, h, e, lean, x in q:
        ring = []; e = max(e, 1.6); l = math.radians(lean)
        for i in range(n):
            t = 2 * math.pi * i / n; c, s = math.cos(t), math.sin(t); u = math.copysign(abs(c) ** (2 / e), c) * w; v = math.copysign(abs(s) ** (2 / e), s) * h
            ring.append(bm.verts.new(B((x + u, y + v * math.cos(l), z - v * math.sin(l)))))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for i in range(n): j = (i + 1) % n; bm.faces.new([a[i], a[j], b[j], b[i]])
    if caps:
        for r in (rings[0], rings[-1]):
            c = sum((v.co for v in r), Vector()) / n; k = [bm.verts.new(c + (v.co - c) * .86) for v in r]
            for i in range(n): j = (i + 1) % n; bm.faces.new([r[i], r[j], k[j], k[i]])
            bm.faces.new(k)
    return keep(from_bm(bm), 50)
def screw(x, y, z, side=1, r=.0032, h=.0012, kind='hex', axis='x'):
    """A screw head standing proud of the surface; side is the way it faces."""
    s = side; rr = r * .52; at = (x, y, z); d = h * .8
    lathe([(-.001 * s, r), (h * .6 * s, r), (h * s, r * .82), (h * s, rr), ((h - d) * s, rr * .92), ((h - d) * s, 0)], at, axis, 6 if kind == 'nut' else 12)
def rail(z0, z1, y, w=.0106, x=0, side='y'):
    """A toothed accessory rail."""
    p = [(-w * .72, 0), (-w, .0032), (-w * .82, .0058), (w * .82, .0058), (w, .0032), (w * .72, 0)]
    n = int(round((z1 - z0) / .01)); st = (z1 - z0) / n
    prev = [(-w * .7, -.001), (-w * .7, .0032), (w * .7, .0032), (w * .7, -.001)]
    def put(q): return [(x + a, y + b) for a, b in q] if side == 'y' else [(x + (b if side == 'r' else -b), y + a) for a, b in q]
    bar(put(prev), z0, z1, .0003); [bar(put(p), z0 + i * st + st * .14, z0 + i * st + st * .72, .0005) for i in range(n)]
def turn(o, at, rot):
    """Turns a finished shape about a point."""
    R = Matrix.Identity(3)
    for ax, deg in rot: R = Matrix.Rotation(math.radians(deg), 3, ax) @ R
    for v in o.data.vertices:
        g = Vector((-v.co.x, v.co.z, -v.co.y)) - Vector(at); v.co = B(R @ g + Vector(at))
    o.data.update(); return o
def cut(o, *tools):
    """Takes the tool shapes away from o."""
    for t in tools:
        m = o.modifiers.new('b%d' % len(o.modifiers), 'BOOLEAN'); m.object = t; m.solver = 'EXACT'
    old = o.data; me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me; bpy.data.meshes.remove(old); [drop(t) for t in tools]; smooth_by(o, 38); return o
def soften(o, w=.001, seg=2, angle=30):
    only(o); m = o.modifiers.new('v', 'BEVEL'); m.width = w; m.segments = seg; m.limit_method = 'ANGLE'; m.angle_limit = math.radians(angle); m.use_clamp_overlap = True
    bpy.ops.object.modifier_apply(modifier='v'); smooth_by(o, 45); return o
def rough_up(o, amount=.0006, size=.012, seed=0):
    """Slightly uneven, as hand-made and well-used things are."""
    from mathutils import noise
    for v in o.data.vertices: v.co += noise.noise_vector(v.co / size + Vector((seed, 0, 0))) * amount
    return o
def wrap(center, r, z0, z1, width=.022, pitch=.015, thick=.0009, seed=1, axis='z', start=0):
    """Tape or cord wound round something. center(z) -> (x, y), r(z) -> (rx, ry)."""
    rnd = random.Random(seed); turns = max(1, abs(z1 - z0) / pitch); n = int(turns * 26); bm = bmesh.new(); prev = None
    for i in range(n + 1):
        t = i / n; z = z0 + (z1 - z0) * t; a = start + t * turns * 2 * math.pi; cx, cy = center(z); rx, ry = r(z); lift = thick * (1 + .8 * math.sin(a * .5 + seed) + .5 * rnd.random()); ww = width * (.96 + .08 * rnd.random())
        ring = [bm.verts.new(B(_ax(axis, cx + math.cos(a) * (rx + l), cy + math.sin(a) * (ry + l), z + k * ww))) for k, l in ((-.5, -.0004), (-.49, lift), (0, lift * 1.15), (.49, lift), (.5, -.0004))]
        if prev: [bm.faces.new([prev[k], prev[k + 1], ring[k + 1], ring[k]]) for k in range(4)]
        prev = ring
    return keep(from_bm(bm), 60)
def _ax(axis, u, v, a): return (u, v, a) if axis == 'z' else (u, a, v) if axis == 'y' else (a, v, u)

# ---------------------------------------------------------------- pictures pressed or painted onto the metal
def stamp_text(name, lines, size=(1024, 256), font='/System/Library/Fonts/Supplemental/DIN Condensed Bold.ttf', px=None, align='l'):
    """Lettering as a height picture. Drawn by Tools/.venv python, since Blender has no fonts-to-image of its own."""
    import subprocess, json
    p = STAMPS + name + '.png'; os.makedirs(STAMPS, exist_ok=True)
    subprocess.check_call([ROOT + '/Tools/.venv/bin/python', HERE + '/stamp.py', p, json.dumps(dict(lines=lines, size=size, font=font, px=px, align=align))]); return p
def stamp_scroll(name, size=(1024, 512), seed=1, kind='scroll'):
    import subprocess, json
    p = STAMPS + name + '.png'; os.makedirs(STAMPS, exist_ok=True)
    subprocess.check_call([ROOT + '/Tools/.venv/bin/python', HERE + '/stamp.py', p, json.dumps(dict(scroll=kind, size=size, seed=seed))]); return p
def on(z0, y0, z1, y1, img, side=1, depth=.0004, fill=None, metal=.55, plane='x', glow=0):
    """Where a stamp sits: a rectangle in the side view (z, y); side 1 is the right of the gun, -1 the left, 0 both. plane 'y' lays it on top as (z, x)."""
    return dict(z0=z0, y0=y0, z1=z1, y1=y1, img=img, side=side, depth=depth, fill=fill, metal=metal, plane=plane, glow=glow)

# ---------------------------------------------------------------- materials
STEEL = (.60, .585, .56)
KINDS = {
    #          colour          metal rough  under     under-rough wear scratch dirt rust  grain    grain-size
    'blued':   dict(c=(.16, .17, .19), m=.82, r=.34, u=STEEL, ur=.30, wear=.55, scr=.35, dirt=.5, rust=.10, img='Metal046A', gain=1.0),
    'park':    dict(c=(.21, .215, .21), m=.80, r=.50, u=STEEL, ur=.34, wear=.55, scr=.35, dirt=.6, rust=.12, micro=.35),
    'steel':   dict(c=(.50, .49, .47), m=1, r=.36, u=(.68, .67, .64), ur=.24, wear=.5, scr=.6, dirt=.7, rust=.25, img='Metal062C', gain=1.3),
    'bright':  dict(c=(.66, .65, .62), m=1, r=.24, u=(.8, .79, .77), ur=.16, wear=.3, scr=.7, dirt=.45, rust=.05),
    'paint':   dict(c=(.12, .14, .09), m=0, r=.55, u=(.42, .41, .40), ur=.38, um=1, wear=.8, scr=.5, dirt=.7, rust=.25, micro=.25),
    'alu':     dict(c=(.16, .165, .17), m=.85, r=.44, u=(.62, .62, .62), ur=.32, wear=.6, scr=.45, dirt=.55, rust=0, micro=.2),
    'poly':    dict(c=(.062, .063, .064), m=0, r=.56, u=(.13, .13, .13), ur=.7, um=0, wear=.45, scr=.5, dirt=.6, rust=0, micro=.8),
    'rubber':  dict(c=(.048, .047, .046), m=0, r=.78, u=(.09, .088, .085), ur=.85, um=0, wear=.4, scr=.2, dirt=.8, rust=0, micro=.6),
    'wood':    dict(c=(1, 1, 1), m=0, r=.46, u=(.40, .27, .16), ur=.62, um=0, wear=.42, scr=.5, dirt=.8, rust=0, img='Wood066', wood=1),
    'leather': dict(c=(1, 1, 1), m=0, r=.60, u=(.34, .22, .13), ur=.7, um=0, wear=.5, scr=.35, dirt=.8, rust=0, img='Leather033C', scale=7, ew=.0007),
    'cloth':   dict(c=(.30, .27, .20), m=0, r=.88, u=(.36, .33, .26), ur=.92, um=0, wear=.35, scr=0, dirt=1.0, rust=0, img='Fabric061', scale=11, tintimg=1, ew=.0006),
    'tape':    dict(c=(.10, .10, .10), m=0, r=.60, u=(.22, .21, .19), ur=.8, um=0, wear=.5, scr=.3, dirt=.8, rust=0, img='Fabric030', scale=12, tintimg=1, soft=1, ew=.0007),
    'brass':   dict(c=(.72, .48, .20), m=1, r=.30, u=(.86, .64, .33), ur=.20, wear=.5, scr=.5, dirt=.8, rust=0, patina=(.10, .16, .11)),
    'copper':  dict(c=(.62, .28, .15), m=1, r=.32, u=(.84, .44, .28), ur=.22, wear=.5, scr=.4, dirt=.7, rust=0, patina=(.09, .22, .17)),
    'burnt':   dict(c=(.24, .19, .16), m=1, r=.48, u=(.45, .40, .35), ur=.36, wear=.35, scr=.3, dirt=.5, rust=.10, img='Metal062C', gain=1.1, heat=1),
    'glow':    dict(c=(.02, .02, .02), m=0, r=.3, u=(.02, .02, .02), ur=.3, um=0, wear=0, scr=0, dirt=0, rust=0),
    'ceramic': dict(c=(.62, .58, .50), m=0, r=.42, u=(.5, .46, .4), ur=.7, um=0, wear=.3, scr=.25, dirt=1.0, rust=0),
}
mats = {}
class G:
    """Short words for building a node graph."""
    def __init__(s, m): s.t = m.node_tree; s.n = s.t.nodes; s.l = s.t.links
    def node(s, kind, **kw):
        x = s.n.new(kind); [setattr(x, k, v) for k, v in kw.items()]; return x
    def put(s, sock, v):
        if v is None: return
        if isinstance(v, bpy.types.NodeSocket): s.l.new(v, sock)
        elif hasattr(sock.default_value, '__len__') and not hasattr(v, '__len__'): sock.default_value = [v] * len(sock.default_value)
        elif hasattr(sock.default_value, '__len__') and len(sock.default_value) == 4 and len(v) == 3: sock.default_value = tuple(v) + (1,)
        else: sock.default_value = v
    def m(s, op, a, b=None, c=None, clamp=False):
        x = s.node('ShaderNodeMath', operation=op, use_clamp=clamp); [s.put(x.inputs[i], v) for i, v in enumerate((a, b, c))]; return x.outputs[0]
    def add(s, a, b): return s.m('ADD', a, b)
    def sub(s, a, b): return s.m('SUBTRACT', a, b)
    def mul(s, a, b): return s.m('MULTIPLY', a, b)
    def step(s, v, lo, hi, a=0, b=1):
        x = s.node('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP'); [s.put(x.inputs[i], q) for i, q in enumerate((v, lo, hi, a, b))]; return x.outputs[0]
    def mix(s, t, a, b):
        x = s.node('ShaderNodeMix', data_type='RGBA'); s.put(x.inputs[0], t); s.put(x.inputs[6], a); s.put(x.inputs[7], b); return x.outputs[2]
    def mixf(s, t, a, b):
        x = s.node('ShaderNodeMix', data_type='FLOAT'); s.put(x.inputs[0], t); s.put(x.inputs[2], a); s.put(x.inputs[3], b); return x.outputs[0]
    def tint(s, a, b):
        x = s.node('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY'); x.inputs[0].default_value = 1; s.put(x.inputs[6], a); s.put(x.inputs[7], b); return x.outputs[2]
    def noise(s, P, scale, detail=5, rough=.55, warp=0):
        x = s.node('ShaderNodeTexNoise'); s.put(x.inputs['Vector'], P); x.inputs['Scale'].default_value = scale; x.inputs['Detail'].default_value = detail; x.inputs['Roughness'].default_value = rough; x.inputs['Distortion'].default_value = warp; return x.outputs[0]
    def image(s, path, P, data=False, box=True, clip=False):
        x = s.node('ShaderNodeTexImage'); x.image = bpy.data.images.load(path, check_existing=True); x.image.colorspace_settings.name = 'Non-Color' if data else 'sRGB'
        if box: x.projection = 'BOX'; x.projection_blend = .25
        if clip: x.extension = 'CLIP'
        s.put(x.inputs[0], P); return x
    def ao(s, dist, inside=False, n=7):
        x = s.node('ShaderNodeAmbientOcclusion', samples=n, inside=inside, only_local=inside); x.inputs['Distance'].default_value = dist; return x.outputs['AO']
    def lum(s, c): x = s.node('ShaderNodeRGBToBW'); s.put(x.inputs[0], c); return x.outputs[0]

def tex(name, kind):
    import glob
    f = glob.glob(TEX + '%s/*_%s.jpg' % (name, kind)); return f[0] if f else None
def look(name, kind, stamps=(), **over):
    """Names a material: a kind from KINDS with changes, plus stamps."""
    d = dict(KINDS[kind]); d.update(over); d['stamps'] = list(stamps); d['name'] = name; mats[name] = d; return name
def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    d = mats.get(name) or dict(KINDS[name], stamps=[], name=name); m = bpy.data.materials.new(name); m.use_nodes = True
    if 'maps' in d: _from_maps(m, d)
    elif d.get('see'): _see(m, d)
    else: _uber(m, d)
    return m
def _see(m, d):
    g = G(m); g.n.clear(); p = g.node('ShaderNodeBsdfPrincipled'); g.put(p.inputs['Base Color'], d['c']); p.inputs['Roughness'].default_value = .05; p.inputs['Transmission Weight'].default_value = .9; g.l.new(p.outputs[0], g.node('ShaderNodeOutputMaterial').inputs[0]); m['see'] = d['see']
def _uber(m, d):
    g = G(m); g.n.clear(); seed = (zlib.crc32(d['name'].encode()) % 97) * .137
    obj = g.node('ShaderNodeTexCoord').outputs['Object']; mp = g.node('ShaderNodeMapping'); g.put(mp.inputs[0], obj); mp.inputs['Location'].default_value = (seed, seed * .7, seed * 1.3); P = mp.outputs[0]
    sep = g.node('ShaderNodeSeparateXYZ'); g.put(sep.inputs[0], obj); gx, gz, gy = g.mul(sep.outputs[0], -1), g.mul(sep.outputs[1], -1), sep.outputs[2]
    big, mid, fine = g.noise(P, 14, 4), g.noise(P, 70, 6, .62), g.noise(P, 420, 4, .6)
    # what the surface is before anything happened to it
    col, rgh, hgt = d['c'], d['r'], 0
    if d.get('img'):
        sc = d.get('scale', 5)
        if d.get('wood'):   # the grain runs along the piece
            ax = d.get('along', 'z'); a, b, c = {'z': (gz, gx, gy), 'y': (gy, gx, gz)}[ax]; cb = g.node('ShaderNodeCombineXYZ'); g.put(cb.inputs[0], g.mul(a, d.get('scale', 1.6))); g.put(cb.inputs[1], g.mul(g.add(g.mul(b, .8), c), d.get('scale', 1.6) * 1.9)); V, bx = cb.outputs[0], False
        else:
            q = g.node('ShaderNodeMapping'); g.put(q.inputs[0], P); q.inputs['Scale'].default_value = (sc, sc, sc); V, bx = q.outputs[0], True
        ci = g.image(tex(d['img'], 'Color'), V, box=bx).outputs[0]
        if d.get('tintimg') or d['m'] > .5:   # only its light and dark, over our own colour
            k = g.m('DIVIDE', g.lum(ci), d.get('mean', {'Metal046A': .06, 'Metal062C': .30, 'Fabric061': .36, 'Fabric030': .22}.get(d['img'], .3))); k = g.m('MINIMUM', g.mixf(d.get('mottle', .5), 1, k), 2.0); cc = g.node('ShaderNodeCombineXYZ'); [g.put(cc.inputs[i], k) for i in range(3)]; col = g.tint(d['c'], cc.outputs[0])
        else: col = g.tint(ci, d['c'])
        rp = tex(d['img'], 'Roughness'); ri = g.lum(g.image(rp, V, True, bx).outputs[0]); rgh = g.m('ADD', d['r'], g.mul(g.sub(ri, .5), .45), clamp=True)
        dp = tex(d['img'], 'Displacement'); hgt = g.mul(g.lum(g.image(dp, V, True, bx).outputs[0]), d.get('relief', .00045 if d['m'] < .5 else .00006))
    if d.get('micro'): hgt = g.add(hgt, g.mul(g.noise(P, 1500, 2, .5), .00005 * d['micro'] * 2))
    col = g.mix(g.step(big, .3, .72, 0, .28), col, g.tint(col, (.55, .55, .57)))                     # hands, oil and weather make it uneven
    rgh = g.m('ADD', rgh, g.mul(g.sub(g.noise(P, 34, 5, .65), .5), .30), clamp=True)
    # where it has been knocked and rubbed
    edge = g.sub(1, g.ao(d.get('ew', .0062 if d['m'] < .5 else .0042), True)); hit = g.add(g.mul(edge, 2.9), g.add(g.mul(g.sub(mid, .5), 1.5), g.mul(g.sub(big, .5), 1.7)))
    rub = g.mul(g.step(g.add(g.mul(big, .7), g.mul(g.noise(P, 26, 6, .7), .5)), .62, .86), .55 * min(1, d['wear'])); col = g.mix(g.mul(rub, .45), col, g.mix(.55, col, d['u'])); rgh = g.mixf(rub, rgh, g.mul(rgh, .74))
    w = d['wear']; chip = g.step(hit, 1.02 - w * .60, 1.10 - w * .44) if not d.get('soft') else g.step(hit, .9 - w * .6, 1.5 - w * .4)
    spots = g.step(g.add(g.mul(big, .35), g.add(mid, g.mul(fine, .35))), 1.10 - w * .12, 1.13 - w * .12); chip = g.m('MAXIMUM', chip, spots)
    if d['scr']:
        q = g.node('ShaderNodeMapping'); g.put(q.inputs[0], P); q.inputs['Scale'].default_value = (4.3, 4.3, 4.3); q.inputs['Rotation'].default_value = (.5, .9, .3)
        s1 = g.lum(g.image(tex('Scratches005', 'Opacity'), q.outputs[0], True).outputs[0]); q2 = g.node('ShaderNodeMapping'); g.put(q2.inputs[0], P); q2.inputs['Scale'].default_value = (7, 7, 7)
        s2 = g.lum(g.image(tex('Scratches004', 'Opacity'), q2.outputs[0], True).outputs[0]); scr = g.mul(g.m('MAXIMUM', s1, g.mul(s2, .7)), g.step(big, .35, .65, .25, 1)); chip = g.m('MAXIMUM', chip, g.mul(scr, min(1, d['scr'] * 1.7)), clamp=True); hgt = g.sub(hgt, g.mul(scr, .00006 * d['scr']))
    met = g.mixf(chip, d['m'], d.get('um', 1)); col = g.mix(chip, col, d['u']); rgh = g.mixf(chip, rgh, g.add(d['ur'], g.mul(g.sub(mid, .5), .2))); hgt = g.sub(hgt, g.mul(chip, .00012 if d['m'] < .5 else .00003))
    glow = (0, 0, 0)
    if d.get('heat'):   # colours steel takes after getting hot, brown then violet then blue toward the end z
        z0, z1 = d['heat']; t = g.step(g.add(gz, g.mul(g.sub(mid, .5), .02)), z0, z1); r = g.node('ShaderNodeValToRGB'); g.put(r.inputs[0], t); e = r.color_ramp.elements; e[0].color = (1, 1, 1, 1); e[1].color = (.50, .52, .60, 1)
        for p, c in ((.35, (1.0, .87, .68, 1)), (.6, (.78, .62, .56, 1)), (.8, (.55, .52, .64, 1))): e.new(p).color = c
        col = g.tint(col, r.outputs[0]); soot = g.step(g.add(gz, g.mul(g.sub(mid, .5), .03)), z1 - .02, z1 + .01); col = g.mix(g.mul(soot, .75), col, (.02, .02, .02)); met = g.mixf(g.mul(soot, .6), met, 0); rgh = g.mixf(g.mul(soot, .6), rgh, .8)
    # stamps: pressed in, sometimes filled with paint or gold
    nrm = g.node('ShaderNodeNewGeometry').outputs['True Normal']; sn = g.node('ShaderNodeSeparateXYZ'); g.put(sn.inputs[0], nrm)
    for s in d['stamps']:
        cb = g.node('ShaderNodeCombineXYZ'); u = g.m('DIVIDE', g.sub(gz, s['z0']), s['z1'] - s['z0']); v = g.m('DIVIDE', g.sub(gy if s['plane'] == 'x' else gx, s['y0']), s['y1'] - s['y0'])
        if s['side'] == 0 and s['plane'] == 'x': u = u   # reads forward on the left, backward on the right; fine for pattern
        elif s['side'] == -1 and s['plane'] == 'x': u = g.sub(1, u)
        g.put(cb.inputs[0], u); g.put(cb.inputs[1], v); k = g.lum(g.image(s['img'], cb.outputs[0], True, False, True).outputs[0])
        face = g.mul(sn.outputs[0], -1) if s['plane'] == 'x' else sn.outputs[2]; face = g.m('ABSOLUTE', face) if s['side'] == 0 else g.mul(face, s['side']); k = g.mul(k, g.step(face, .55, .8)); hgt = g.sub(hgt, g.mul(k, s['depth']))
        if s['fill']: f = g.mul(k, g.sub(1, g.mul(chip, .55))); col = g.mix(f, col, s['fill']); met = g.mixf(f, met, s['metal']); rgh = g.mixf(f, rgh, .30 if s['metal'] else .6)
        else: col = g.mix(g.mul(k, .55), col, (.02, .018, .016)); rgh = g.mixf(g.mul(k, .5), rgh, .7)
        if s['glow']: x = g.node('ShaderNodeVectorMath', operation='SCALE'); g.put(x.inputs[0], s['fill']); g.put(x.inputs[3], g.mul(k, s['glow'])); glow = x.outputs[0]
    # dirt sits in corners, rust starts there
    cav = g.sub(1, g.ao(.012)); grime = g.m('MULTIPLY', g.step(g.add(cav, g.mul(g.sub(mid, .5), .7)), .22, .75), d['dirt'], clamp=True)
    if d.get('patina'): col = g.mix(g.mul(g.step(g.add(cav, g.mul(g.sub(mid, .5), 1.0)), .2, .6), .7), col, d['patina'])
    col = g.mix(g.mul(grime, .8), col, (.034, .027, .020)); met = g.mixf(g.mul(grime, .75), met, 0); rgh = g.mixf(g.mul(grime, .8), rgh, .82)
    if d['rust']:
        rs = g.m('MULTIPLY', g.step(g.add(g.mul(cav, .34), g.add(g.mul(mid, .8), g.mul(big, .7))), .98 - d['rust'] * .5, 1.16 - d['rust'] * .5), .9, clamp=True); rc = g.mix(fine, (.16, .055, .020), (.34, .13, .045)); col = g.mix(rs, col, rc); met = g.mixf(rs, met, 0); rgh = g.mixf(rs, rgh, .88); hgt = g.add(hgt, g.mul(g.mul(rs, fine), .00016))
    if d.get('smudge', 1):
        si = g.lum(g.image(tex('SurfaceImperfections003', 'Opacity') or tex('SurfaceImperfections003', 'Color'), P, True).outputs[0]); rgh = g.m('ADD', rgh, g.mul(si, .10), clamp=True)
    rgh = g.m('MAXIMUM', rgh, .10)
    if d.get('light'): x = g.node('ShaderNodeVectorMath', operation='SCALE'); g.put(x.inputs[0], d['light']); g.put(x.inputs[3], g.step(g.sub(g.add(mid, .8), g.mul(cav, .6)), .6, 1.3, .55, 1)); glow = x.outputs[0]
    bv = g.node('ShaderNodeBevel', samples=5); bv.inputs[0].default_value = d.get('bevel', .0007); bp = g.node('ShaderNodeBump'); bp.inputs['Strength'].default_value = 1; bp.inputs['Distance'].default_value = 1; g.put(bp.inputs['Height'], hgt); g.put(bp.inputs['Normal'], bv.outputs[0])
    _finish(g, m, col, met, rgh, bp.outputs[0], glow)
def _finish(g, m, col, met, rgh, nor, glow):
    p = g.node('ShaderNodeBsdfPrincipled'); g.put(p.inputs['Base Color'], col); g.put(p.inputs['Metallic'], met); g.put(p.inputs['Roughness'], rgh); g.put(p.inputs['Normal'], nor); g.put(p.inputs['Emission Color'], glow); p.inputs['Emission Strength'].default_value = 3
    o = g.node('ShaderNodeOutputMaterial'); o.name = 'OUT'; g.l.new(p.outputs[0], o.inputs[0]); p.name = 'PBR'
    cb = g.node('ShaderNodeCombineColor'); g.put(cb.inputs[0], met); g.put(cb.inputs[1], g.ao(.045, False, 10)); g.put(cb.inputs[2], g.sub(1, rgh))
    for n, v in (('col', col), ('mask', cb.outputs[0]), ('glow', glow)): e = g.node('ShaderNodeEmission'); e.name = 'E_' + n; g.put(e.inputs[0], v)
def _from_maps(m, d):
    """A scanned or painted model keeps its own pictures; tint and roughness may be nudged."""
    g = G(m); g.n.clear(); uv = g.node('ShaderNodeUVMap', uv_map=d['uv']).outputs[0]; f = d['maps']
    col = g.tint(g.image(f['d'], uv, box=False).outputs[0], d['c']); arm = g.node('ShaderNodeSeparateColor'); g.put(arm.inputs[0], g.image(f['arm'], uv, True, False).outputs[0])
    nm = g.node('ShaderNodeNormalMap', uv_map=d['uv']); g.put(nm.inputs[1], g.image(f['n'], uv, True, False).outputs[0]); nm.inputs[0].default_value = 1
    _finish(g, m, col, arm.outputs[2], g.m('ADD', g.mul(arm.outputs[1], d.get('rk', 1)), d.get('ra', 0), clamp=True), nm.outputs[0], (0, 0, 0))
def bring(asset, pick=None, name=None, c=(1, 1, 1), rk=1, ra=0):
    """Loads a Poly Haven model (CC0) as raw objects with their pictures. Returns objects in Blender space, not yet kept."""
    d = ROOT + '/Tools/dl/ph/' + asset; f = '%s/%s.blend' % (d, asset)
    with bpy.data.libraries.load(f) as (a, b): b.objects = [o for o in a.objects if not pick or pick in o]
    import glob
    def fnd(*k): return [p for q in k for p in sorted(glob.glob(d + '/textures/*' + q + '*'))][0]
    nm = name or asset; res = []
    for o in b.objects:
        if o is None or o.type != 'MESH': continue
        bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.update(); o.data = o.data.copy(); o.data.transform(o.matrix_world); o.parent = None; o.matrix_world = Matrix.Identity(4); o.modifiers.clear()
        o.data.uv_layers[0].name = 'src'; mats[nm] = dict(maps=dict(d=fnd('_diff_'), arm=fnd('_arm_', '_rough_'), n=fnd('_nor_gl_')), uv='src', c=c, rk=rk, ra=ra); res.append(o)
    return res

# ---------------------------------------------------------------- finishing: join, unwrap, bake, export
def assemble():
    """Joins shapes that move together and appear together, then unwraps the lot into one square."""
    sets = {}
    for o, t, g in parts: sets.setdefault((g, t, material_see(o)), []).append(o)
    out = []; print('LOOKED built', int(time.process_time()), 's cpu', flush=True)
    for (g, t, see), os_ in sets.items():
        for o in os_:
            if not o.data.uv_layers.get('bake'): o.data.uv_layers.new(name='bake')
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in os_]; bpy.context.view_layer.objects.active = os_[0]
        if len(os_) > 1: bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active; o.name = '%s@%s%s' % (g, t, '@' + see if see else ''); only(o); m = o.modifiers.new('t', 'TRIANGULATE'); m.keep_custom_normals = True; bpy.ops.object.modifier_apply(modifier='t'); o.data.uv_layers['bake'].active = True; o.data.uv_layers['bake'].active_render = True
        out.append((o, t, g, see))
    print('LOOKED joined', int(time.process_time()), 's cpu', flush=True); cull(out); solid = [o for o, t, g, s in out if not s]
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in solid]; bpy.context.view_layer.objects.active = solid[0]
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.001, area_weight=.2, correct_aspect=True); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(rotate=True, rotate_method='CARDINAL', scale=True, margin_method='FRACTION', margin=.0016, shape_method='CONVEX'); bpy.ops.object.mode_set(mode='OBJECT')
    return out
MOVES = ('bolt', 'mag', 'pump', 'cyl', 'crane', 'drum', 'handle', 'shell', 'hammer', 'round')
def cull(out):
    """Throws away faces nobody can ever see, inside other parts: they only waste texture."""
    from mathutils.bvhtree import BVHTree
    from mathutils.geometry import normal
    dirs = [Vector((math.cos(i * 2.4) * math.sqrt(1 - z * z), math.sin(i * 2.4) * math.sqrt(1 - z * z), z)) for i in range(46) for z in [1 - 2 * (i + .5) / 46]]; gone = 0
    trees = {}
    for o, t, g, see in out:
        if not see: trees[o.name] = (BVHTree.FromPolygons([v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]), set(t), g)
    for o, t, g, see in out:
        if see: continue
        block = [b for n, (b, tt, gg) in trees.items() if set(t) <= tt and (gg == g or (gg == 'body' and g not in MOVES))]; bad = []
        for p in o.data.polygons:
            n = p.normal; c = p.center + n * .00012; spots = [c] + [c + (o.data.vertices[v].co - p.center) * .8 for v in p.vertices]
            if not any(all(b.ray_cast(s, d, .5)[0] is None for b in block) for s in spots for d in dirs if d.dot(n) > .06): bad.append(p.index)
        if bad:
            bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.faces[i] for i in bad], context='FACES'); bm.to_mesh(o.data); bm.free(); gone += len(bad)
    print('LOOKED hidden faces removed', gone, flush=True)
def material_see(o): m = o.data.materials[0]; return m.get('see', '') if m else ''
def bake(out, name, folder, size=2048):
    sc = bpy.context.scene; sc.cycles.samples = 5; sc.render.bake.margin = 6; sc.render.bake.margin_type = 'EXTEND'; sc.render.bake.use_clear = False; sc.render.bake.use_pass_direct = sc.render.bake.use_pass_indirect = False
    solid = [q for q in out if not q[3]]; used = {m for o, *_ in solid for m in o.data.materials}; img = {}
    for k in ('col', 'mask', 'nor', 'glow'):
        s = size; im = img[k] = bpy.data.images.new(k, s, s, alpha=False, float_buffer=False); im.colorspace_settings.name = 'sRGB' if k in ('col', 'glow') else 'Non-Color'
        fill = {'nor': (.5, .5, 1, 1), 'col': (.1, .1, .1, 1), 'mask': (0, 1, .4, 1), 'glow': (0, 0, 0, 1)}[k]; im.pixels.foreach_set(np.tile(np.array(fill, np.float32), s * s))
    for m in used: t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.name = 'TARGET'; m.node_tree.nodes.active = t; t.select = True
    # one stand-in per tier set carries all its parts, so there are few bakes instead of dozens
    rigs = {}
    for t in sorted({q[1] for q in solid}):
        c = []
        for q in solid:
            if q[1] == t: d = q[0].copy(); d.data = q[0].data.copy(); bpy.context.scene.collection.objects.link(d); c.append(d)
        bpy.ops.object.select_all(action='DESELECT'); [d.select_set(True) for d in c]; bpy.context.view_layer.objects.active = c[0]
        if len(c) > 1: bpy.ops.object.join()
        rigs[t] = bpy.context.view_layer.objects.active
    for q in out: q[0].hide_render = True
    has_glow = any(mats.get(m.name, {}).get('light') or any(s['glow'] for s in mats.get(m.name, {}).get('stamps', ())) for m in used)
    t0 = time.time(); print('LOOKED start bake', int(time.process_time()), 's cpu', flush=True)
    for k in ('col', 'mask', 'nor') + (('glow',) if has_glow else ()):
        for m in used:
            n = m.node_tree.nodes; n['TARGET'].image = img[k]; m.node_tree.links.new(n['PBR' if k == 'nor' else 'E_' + k].outputs[0], n['OUT'].inputs[0])
        for t, o in rigs.items():   # parts of one tier only shade parts that are there with them
            [setattr(q, 'hide_render', not set(t) <= set(u)) for u, q in rigs.items()]; only(o); bpy.ops.object.bake(type='NORMAL' if k == 'nor' else 'EMIT', margin=2 if k == 'glow' else 6, use_clear=False)
    [bpy.data.objects.remove(o, do_unlink=True) for o in rigs.values()]
    print('LOOKED baked in', int(time.time() - t0), 's', flush=True)
    for m in used: m.node_tree.links.new(m.node_tree.nodes['PBR'].outputs[0], m.node_tree.nodes['OUT'].inputs[0])
    os.makedirs(folder, exist_ok=True)
    def px(k): im = img[k]; a = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(im.size[1], im.size[0], 4)
    def save(a, f, alpha=False):
        s = a.shape[0]; im = bpy.data.images.new('o', s, s, alpha=alpha); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; a = a.copy(); im.pixels.foreach_set(a.ravel().astype(np.float32)); im.filepath_raw = '%s/%s_%s.png' % (folder, name, f); im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
    k = px('mask'); save(np.dstack([k[..., 0], k[..., 1], np.ones(k.shape[:2]), k[..., 2]]), 'k', True)
    save(px('col'), 'd'); save(px('nor'), 'n')
    f = '%s/%s_g.png' % (folder, name)
    if has_glow: save(px('glow'), 'g')
    elif os.path.exists(f): os.remove(f)
def export(out, path, lod=.24):
    """One file with every part, a light copy of each (name ends in ~), and the points the game needs."""
    ms = {}
    def plain(n): ms[n] = ms.get(n) or bpy.data.materials.new('arms_' + n); return ms[n]
    objs = []
    for o, t, g, see in out:
        o.hide_render = False; o.data.materials.clear(); o.data.materials.append(plain(see or 'body')); [o.data.uv_layers.remove(l) for l in list(o.data.uv_layers) if l.name != 'bake']
        c = Vector(B(pivots.get(g, (0, 0, 0)))); o.data.transform(Matrix.Translation(-c)); o.location = c
        q = o.copy(); q.data = o.data.copy(); q.name = o.name + '~'; bpy.context.scene.collection.objects.link(q)
        if len(q.data.polygons) > 60: only(q); m = q.modifiers.new('d', 'DECIMATE'); m.ratio = lod; m.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier='d')
        objs += [o, q]
    for n, (p, f, u) in points.items():
        e = bpy.data.objects.new('+' + n, None); bpy.context.scene.collection.objects.link(e); e.empty_display_size = .01; f, u = Vector(f).normalized(), Vector(u); r = u.cross(f).normalized(); u = f.cross(r)
        # Blender axes that arrive in Unity as right, up, forward
        M = Matrix((-B(r), -B(f), B(u))).transposed(); e.matrix_world = Matrix.Translation(B(p)) @ M.to_4x4(); objs.append(e)
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active = objs[0]; os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH', 'EMPTY'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, bake_anim=False)
    tri = lambda k: sum(len(o.data.polygons) for o in objs if o.type == 'MESH' and k(o.name)); print('TRIS near', {t: tri(lambda n: not n.endswith('~') and t in n.split('@')[1]) for t in '0123'}, 'far', {t: tri(lambda n: n.endswith('~') and t in n.split('@')[1].rstrip('~')) for t in '0123'}, flush=True)

# ---------------------------------------------------------------- a quick look without leaving Blender
def studio(path, tier='0', view='r', w=1500, h=850, samples=48, zoom=1.0, at=None):
    sc = bpy.context.scene; [setattr(o, 'hide_render', tier not in t) for o, t, g in parts]
    if not sc.world:
        wd = sc.world = bpy.data.worlds.new('w'); wd.use_nodes = True; bg = wd.node_tree.nodes['Background']; bg.inputs[0].default_value = (.055, .065, .08, 1); bg.inputs[1].default_value = 1
        for n, p, e, s, c in (('key', (-.9, -.3, 1.3), 26, .7, (1, .86, .70)), ('rim', (1.2, .5, .7), 22, .5, (.62, .78, 1)), ('low', (-.8, .9, -.4), 7, 1.2, (.7, .8, 1)), ('front', (-.3, -1.6, .3), 9, .9, (1, .95, .9))):
            l = bpy.data.lights.new(n, 'AREA'); l.energy = e; l.size = s; l.color = c; o = link(n, l); o.location = p; o.rotation_euler = (-Vector(p)).to_track_quat('-Z', 'Y').to_euler()
        cam = link('cam', bpy.data.cameras.new('cam')); cam.data.lens = 85; sc.camera = cam; sc.view_settings.view_transform = 'AgX'
    lo, hi = Vector((9, 9, 9)), Vector((-9, -9, -9))
    for o, t, g in parts:
        if tier in t:
            for c in o.bound_box: v = o.matrix_world @ Vector(c); lo = Vector(map(min, lo, v)); hi = Vector(map(max, hi, v))
    mid = B(at) if at else (lo + hi) / 2; d = {'r': (-1, -.12, .16), 'l': (1, -.12, .16), 't': (-.35, -.05, 1), 'f': (-.75, -1.1, .35), 'b': (-.7, 1.0, .5), 'u': (-.6, -.3, -.8)}[view]; d = Vector(d).normalized(); size = max((hi - lo).length, .1) / zoom
    cam = sc.camera; cam.location = mid + d * size * 2.45; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); cam.data.clip_start = .01
    if view in 'rl': cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 88; sc.render.filepath = path; bpy.ops.render.render(write_still=True)
