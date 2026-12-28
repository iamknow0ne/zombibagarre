# Smoke and fire for the flipbooks: runs a gas simulation and saves the raw grids; flip.py turns them into sheets.
#   Blender -b --factory-startup -P sim.py -- <kind> <out folder> [resolution]
import bpy, sys, os, math, random, numpy as np
kind, out = sys.argv[sys.argv.index('--') + 1:][:2]
rest = sys.argv[sys.argv.index('--') + 3:]; res = int(rest[0]) if rest else 160; form = int(rest[1]) if len(rest) > 1 else 0
out = os.path.abspath(out); os.makedirs(out, exist_ok=True); random.seed(4)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.fps = 30 if kind != 'flash' else 120

# size of the box in metres, frames, buoyancy of density and heat, swirl, burning rate, dissolve time
K = {'fire':  dict(box=(1.5, 1.1, 1.7), end=130, alpha=.6, beta=3.4, vort=.45, burn=.44, dis=22),
     'lick':  dict(box=(1.6, 1.4, 2.2), end=70, alpha=.3, beta=1.3, vort=.35, burn=.42, dis=30),
     'blast': dict(box=(4.2, 4.2, 4.6), end=96, alpha=.25, beta=.75, vort=.32, burn=.27, dis=0),
     'puff':  dict(box=(2.4, 2.4, 2.4), end=90, alpha=.02, beta=.10, vort=.30, burn=0, dis=0),
     'flash': dict(box=(1.6, .8, .8), end=11, alpha=0, beta=.2, vort=.35, burn=1.15, dis=0),
     'plume': dict(box=(2.2, 2.2, 4.4), end=170, alpha=.35, beta=.8, vort=.25, burn=0, dis=0)}[kind]
bx, by, bz = K['box']

def obj(name, mesh):
    o = bpy.data.objects.new(name, mesh); sc.collection.objects.link(o); return o
def ball(name, at, r, squash=1):
    import bmesh
    m = bpy.data.meshes.new(name); b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=3, radius=r); b.to_mesh(m); b.free()
    o = obj(name, m); o.location = at; o.scale = (1, 1, squash); return o
def flow(o, kind='SMOKE', fuel=1, temp=1, dens=1, vel=None, rnd=0, on=(1, 999), noise=0):
    o.modifiers.new('f', 'FLUID').fluid_type = 'FLOW'; f = o.modifiers['f'].flow_settings
    f.flow_type = kind; f.flow_behavior = 'INFLOW'; f.fuel_amount = fuel; f.temperature = temp; f.density = dens; f.surface_distance = .6; f.volume_density = 1
    if vel or rnd: f.use_initial_velocity = True; f.velocity_coord = vel or (0, 0, 0); f.velocity_random = rnd
    if noise:
        t = bpy.data.textures.new('n%d' % len(bpy.data.textures), 'CLOUDS'); t.noise_scale = noise; t.contrast = 2.4; f.use_texture = True; f.noise_texture = t; f.texture_size = 1
        for fr in (1, 200): f.texture_offset = fr * .035; f.keyframe_insert('texture_offset', frame=fr)
    f.use_inflow = True; f.keyframe_insert('use_inflow', frame=on[0])
    if on[1] < 900: f.use_inflow = False; f.keyframe_insert('use_inflow', frame=on[1])

if kind == 'fire':   # tongues that wander, swell and die, so the fire never stands still
    for i in range(8):
        a = i * 2.4; r = .115 * math.sqrt(i); o = ball('s%d' % i, (0, 0, .05), random.uniform(.05, .10) * (1.25 - r), .7); flow(o, 'FIRE', random.uniform(1.0, 1.7), 1.9, .25, (0, 0, 1.0), .8, noise=.10); p = [random.uniform(0, 6.28) for _ in range(5)]
        for f in range(1, 140, 4):
            t = f / 30; o.location = (math.cos(a) * r * 1.25 + .09 * math.sin(t * 4.1 + p[0]) + .05 * math.sin(t * 9.3 + p[1]), math.sin(a) * r * .8 + .06 * math.sin(t * 5.3 + p[2]), .05); o.keyframe_insert('location', frame=f); q = max(.12, .75 + .65 * math.sin(t * 6.2 + p[3]) + .25 * math.sin(t * 13 + p[4])); o.scale = (q, q, q * .7); o.keyframe_insert('scale', frame=f)
elif kind == 'lick':
    for i in range(5): flow(ball('s%d' % i, (random.uniform(-.12, .12), random.uniform(-.1, .1), .25 + random.uniform(-.08, .08)), random.uniform(.10, .16)), 'FIRE', 1.5, 1.6, .15, (random.uniform(-.6, .6), 0, 1.4), 1.4, (1, 9), noise=.15)
elif kind == 'blast':
    for i in range(16):
        d = (random.gauss(0, 1), random.gauss(0, 1), abs(random.gauss(0, 1)) * .8); n = math.sqrt(sum(x * x for x in d)); d = [x / n for x in d]; s = random.uniform(7, 21)
        flow(ball('s%d' % i, [d[0] * .22, d[1] * .22, .35 + d[2] * .22], random.uniform(.12, .24)), 'BOTH', 2.2, 2.6, 1.6, [x * s for x in d], 2.5, (1, 5), noise=.3)
elif kind == 'puff':
    for i in range(22):
        z = 1 - 2 * (i + .5) / 22; q = math.sqrt(1 - z * z); d = [math.cos(i * 2.4) * q, math.sin(i * 2.4) * q, z]; s = random.uniform(2.5, 5.5)
        flow(ball('s%d' % i, [d[0] * .10, d[1] * .10, 1.15 + d[2] * .1], random.uniform(.07, .13)), 'SMOKE', 0, .6, 1.4, [x * s for x in d], 1.5, (1, 4), noise=.2)
elif kind == 'flash':   # gas leaving a barrel at the left: form 0 brake with side jets, 1 plain, 2 shotgun, 3 revolver
    jets = {0: [(0, 34, .040), (62, 24, .030), (-62, 24, .030), (118, 15, .022), (-118, 15, .022)], 1: [(0, 40, .040), (9, 28, .034), (-12, 26, .034)], 2: [(0, 40, .06), (16, 34, .05), (-15, 34, .05), (30, 24, .04), (-28, 24, .04)], 3: [(0, 44, .055), (24, 26, .045), (-22, 28, .045), (75, 14, .03), (-80, 14, .03)]}[form]
    for i, (a, sp, r) in enumerate(jets):
        a = math.radians(a + random.uniform(-6, 6)); tw = random.uniform(-.5, .5) if i else 0; d = (math.cos(a), math.sin(a) * math.sin(tw), math.sin(a) * math.cos(tw)); flow(ball('s%d' % i, (-.68 + d[0] * .04, d[1] * .05, .4 + d[2] * .05), r), 'FIRE', 1.9, 2.0, .05, [x * sp for x in d], 5, (1, 3), noise=.05)
elif kind == 'plume':
    for i in range(5): flow(ball('s%d' % i, (random.uniform(-.2, .2), random.uniform(-.2, .2), .12), random.uniform(.10, .2), .6), 'SMOKE', 0, 1.2, 1.2, (0, 0, .7), .6, noise=.2)

import bmesh
m = bpy.data.meshes.new('dom'); b = bmesh.new(); bmesh.ops.create_cube(b, size=1); b.to_mesh(m); b.free()
dom = obj('dom', m); dom.scale = K['box']; dom.location = (0, 0, bz / 2)
dom.modifiers.new('f', 'FLUID').fluid_type = 'DOMAIN'; d = dom.modifiers['f'].domain_settings
d.domain_type = 'GAS'; d.resolution_max = res; d.cache_directory = out + '/cache'; d.cache_type = 'REPLAY'; d.cache_frame_end = K['end']
d.alpha, d.beta, d.vorticity = K['alpha'], K['beta'], K['vort']; d.use_adaptive_timesteps = True; d.cfl_condition = 3; d.timesteps_max = 10 if kind == 'flash' else 6; d.time_scale = 1
for s in ('front', 'back', 'left', 'right', 'top'): setattr(d, 'use_collision_border_' + s, False)
d.use_collision_border_bottom = kind in ('fire', 'blast', 'plume')
if K['burn']: d.burning_rate = K['burn']; d.flame_smoke = .6 if kind == 'blast' else .25; d.flame_vorticity = .6; d.flame_max_temp = 2.6; d.flame_ignition = 1.3
if K['dis']: d.use_dissolve_smoke = True; d.dissolve_speed = K['dis']; d.use_dissolve_smoke_log = False
if kind in ('fire', 'plume', 'lick'):  # a restless wind, so flames lean and break up
    e = bpy.data.objects.new('w', None); sc.collection.objects.link(e); bpy.context.view_layer.objects.active = e; e.location = (0, 0, 1)
    with bpy.context.temp_override(object=e, active_object=e): bpy.ops.object.forcefield_toggle()
    e.field.type = 'TURBULENCE'; e.field.strength = 9 if kind == 'fire' else 2.2 if kind != 'plume' else 1.2; e.field.size = .5; e.field.noise = 1; e.field.flow = .4
sc.frame_start, sc.frame_end = 1, K['end']
for f in range(1, K['end'] + 1):
    sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); q = dom.evaluated_get(dg).modifiers['f'].domain_settings
    n = tuple(q.domain_resolution); c = n[0] * n[1] * n[2]
    def grid(name):
        a = np.zeros(c, np.float32); g = getattr(q, name)
        if len(g) == c: g.foreach_get(a)
        return a.reshape(n[2], n[1], n[0])
    D, F = grid('density_grid'), grid('flame_grid')
    np.savez_compressed(out + '/f%03d.npz' % f, d=(np.clip(D, 0, 4) * 60).astype(np.uint8), f=(np.clip(F, 0, 2) * 120).astype(np.uint8))
    if f % 10 == 0 or f < 3: print('FRAME', f, n, round(float(D.max()), 2), round(float(F.max()), 2), flush=True)
