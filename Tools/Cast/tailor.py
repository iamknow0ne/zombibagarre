"""Cuts a coat or jacket from a body's outline and lets Blender's cloth solver hang it, so the folds are real.
  Blender -b --factory-startup -P tailor.py -- body.npz out.npz '{"hem":..., ...}' [preview.jpg]
body.npz: V (body verts), F (body quads), TV, TF (MakeHuman 'tights'), SV, SF ('skirt'), W for both, P joints by name, all metres, y up."""
import bpy, sys, json, math, numpy as np
a = sys.argv[sys.argv.index('--') + 1:]; D = np.load(a[0]); o = json.loads(a[2]); bpy.ops.wm.read_factory_settings(use_empty=True)
P = {str(n): p for n, p in zip(D['names'], D['P'])}; B = lambda v: np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1); U = lambda v: np.stack([v[:, 0], v[:, 2], -v[:, 1]], 1)
sc = bpy.context.scene
def obj(n, V, F):
    m = bpy.data.meshes.new(n); m.from_pydata([tuple(x) for x in B(V)], [], [tuple(int(i) for i in f if i >= 0) for f in F]); m.update(); q = bpy.data.objects.new(n, m); sc.collection.objects.link(q); return q
def nor(V, F):
    N = np.zeros_like(V)
    for f in F:
        f = [i for i in f if i >= 0]; n = np.cross(V[f[1]] - V[f[0]], V[f[2]] - V[f[0]])
        for i in f: N[i] += n
    return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)

waist = P['spine'][1] + o.get('waist', .02); hem = o['hem']; neck = P['neck'][1] + o.get('collar', -.015); cuff = o.get('cuff', .96); gap = o.get('open', 0.)
TV, TF = D['TV'].copy(), D['TF']; N = nor(TV, TF); C = lambda V, F: np.array([V[[i for i in f if i >= 0]].mean(0) for f in F])
def along(p):  # 0 at the shoulder .. 1 at the wrist, for points on an arm
    s = 'L' if p[0] > 0 else 'R'; d0 = P['fore' + s] - P['arm' + s]; d1 = P['hand' + s] - P['fore' + s]; l0, l1 = np.linalg.norm(d0), np.linalg.norm(d1); u0 = (p - P['arm' + s]) @ d0 / l0; u1 = (p - P['fore' + s]) @ d1 / l1; return (u0 if u1 < 0 else l0 + u1) / (l0 + l1)
W = D['TW']; arm = W[:, [i for i, n in enumerate(D['names']) if str(n)[:3] in ('arm', 'for', 'han', 'thu', 'ind', 'mid', 'rin', 'pin')]].sum(1); al = np.array([along(p) if w > .3 else -1 for p, w in zip(TV, arm)])
long = o.get('skirt', False); low = waist if long else hem
cf = C(TV, TF); keep = []
for i, f in enumerate(TF):
    q = [k for k in f if k >= 0]; onarm = arm[q].mean() > .5
    if onarm: ok = al[q].max() < cuff
    else: ok = TV[q, 1].min() > low - .012 and cf[i, 1] < neck
    if ok: keep.append(q)
# ease: how much wider than the body, by place
ease = np.full(len(TV), o.get('ease', .014)); ease[arm > .5] = o.get('sleeve', .017); ease += .006 * np.clip((waist + .10 - TV[:, 1]) / .2, 0, 1)
V0 = TV + N * ease[:, None]; belly = np.abs(TV[:, 0]) < .07  # bridge the chest: cloth does not follow the cleavage or the navel
fr = (N[:, 2] > .3) & (arm < .3) & (TV[:, 1] > waist); mz = V0[fr, 2].max() if fr.any() else 0
for y0 in np.arange(waist, neck, .02):
    k = fr & (np.abs(TV[:, 1] - y0) < .02) & (np.abs(TV[:, 0]) < .13)
    if k.any(): z = np.percentile(V0[k, 2], 85); V0[k, 2] = np.maximum(V0[k, 2], z - .012 - 1.2 * np.abs(TV[k, 0]) ** 2)
faces = [list(f) for f in keep]; V = V0
if long:   # the skirt of the coat hangs from the waist: its own rings, joined to the jacket at the belt
    n0 = len(V); K = 64; R = o.get('rows', 34); cen = np.array([0, 0, P['hips'][2]]); body = D['V']; ring = lambda y: body[(np.abs(body[:, 1] - y) < .02) & (np.abs(body[:, 0]) < .26) & (D['bodyarm'] < .3)] - cen
    prof = []; ys = np.linspace(waist + .012, hem, R); r_prev = None
    for y in ys:
        q = ring(max(y, P['thighL'][1] - .10)); an = np.arctan2(q[:, 0], q[:, 2]); rr = np.hypot(q[:, 0], q[:, 2]); t = np.linspace(-np.pi, np.pi, K, False); d = np.array([max([0.02] + [r * np.cos(b - s) for r, b in zip(rr, an) if np.cos(b - s) > .5]) for s in t])
        d = np.convolve(np.r_[d[-3:], d, d[:3]], np.ones(5) / 5, 'same')[3:-3] + o.get('ease', .014) + .010 + .024 * np.clip((waist - y) / .14, 0, 1);   # room for the trousers
        r_prev = d if r_prev is None else np.maximum(d, r_prev + o.get('flare', .10) * abs(ys[1] - ys[0])); prof.append(r_prev.copy())
    fl = o.get('pleats', 7); sk = []; H2 = K // 2 + 1; vent = o.get('split', .0); vy = waist - o.get('vent', .25)
    # two halves, each running from the front edge to the centre back; they meet at the back above the vent and part below it
    for sd in (1, -1):
        for j, (y, d) in enumerate(zip(ys, prof)):
            k = j / (R - 1); d = d * (1 + .05 * k * np.cos(t * fl) + .03 * k * np.cos(t * (fl * 2 + 1) + 1)); a0 = (gap * .5 + o.get('sweep', .5) * max(0, waist - y) ** 1.3) / .2 if gap > 0 else 0; a1 = np.pi - max(0, vy - y) * vent * .9; th = np.linspace(a0, a1, H2) * sd; r = np.interp(th, np.r_[t - 2 * np.pi, t, t + 2 * np.pi], np.r_[d, d, d]) + (.006 if sd > 0 and gap > 0 else 0); sk.append(np.stack([np.sin(th) * r, np.full(H2, y), np.cos(th) * r + cen[2]], 1))
    V = np.concatenate([V] + sk)
    for h_ in range(2):
        for j in range(R - 1):
            for i in range(H2 - 1): q = [n0 + (h_ * R + j) * H2 + i, n0 + (h_ * R + j + 1) * H2 + i, n0 + (h_ * R + j + 1) * H2 + i + 1, n0 + (h_ * R + j) * H2 + i + 1]; faces.append(q if h_ == 0 else q[::-1])
if gap > 0:
    faces = [f for f in faces if not (abs(V[f, 0].mean()) < gap * .5 * (1 + o.get('lapel', 0) * max(0, (V[f, 1].mean() - waist) / (neck - waist)) ** 1.5 * 3) and V[f, 2].mean() > P['hips'][2] and V[f, 1].mean() > (low - .02) and arm[f[0]] < .3 if f[0] < len(TV) else False)]
used = sorted({i for f in faces for i in f}); m = {v: i for i, v in enumerate(used)}; V = V[used]; faces = [[m[i] for i in f] for f in faces]
coat = obj('coat', V, faces); bpy.context.view_layer.objects.active = coat; coat.select_set(True)
b = coat.modifiers.new('w', 'WELD'); b.merge_threshold = .004; s = coat.modifiers.new('s', 'SUBSURF'); s.levels = o.get('sub', 2); s.subdivision_type = 'CATMULL_CLARK'
for x in ('w', 's'): bpy.ops.object.modifier_apply(modifier=x)
Y = np.array([v.co[:] for v in coat.data.vertices]); y = Y[:, 2]
# held at the collar, the shoulder seams and the belt; everything else is free to fall
pin = coat.vertex_groups.new(name='pin'); 
def off(q):   # distance from the bent line shoulder - elbow - wrist
    s_ = 'L' if q[0] > 0 else 'R'; J_ = [P['arm' + s_], P['fore' + s_], P['hand' + s_]]; return min(np.linalg.norm(q - (a_ + (b_ - a_) * np.clip((q - a_) @ (b_ - a_) / ((b_ - a_) @ (b_ - a_)), 0, 1))) for a_, b_ in zip(J_, J_[1:]))
armv = np.array([abs(q[0]) > abs(P['armL'][0]) + .02 and off(q) < .085 for q in U(Y)]); belt = o.get('belt', None)
for i in range(len(Y)):
    w = np.clip((y[i] - (neck - .045)) / .03, 0, 1)
    if belt is not None: w = max(w, np.clip(1 - abs(y[i] - (waist + belt)) / .022, 0, 1) * .96) if not armv[i] else w
    p = np.array([Y[i, 0], Y[i, 2], -Y[i, 1]]); 
    if armv[i]: w = max(w, np.clip((along(p) - (cuff - .035)) / .02, 0, 1) * .92)
    if w > 0: pin.add([i], float(w), 'REPLACE')
body = obj('body', D['V'], D['F']); c = body.modifiers.new('c', 'COLLISION'); body.collision.thickness_outer = .006; body.collision.cloth_friction = 12
k = coat.modifiers.new('cloth', 'CLOTH'); q = k.settings; q.quality = o.get('quality', 5); q.mass = o.get('mass', .45); q.vertex_group_mass = 'pin'; q.pin_stiffness = 1; q.tension_stiffness = q.compression_stiffness = o.get('stiff', 25); q.shear_stiffness = 8; q.bending_stiffness = o.get('bend', 1.2); q.tension_damping = q.compression_damping = 8; q.bending_damping = 1; q.air_damping = 2; q.shrink_min = -o.get('extra', .05)
k.collision_settings.collision_quality = 3; k.collision_settings.distance_min = .005; k.collision_settings.use_self_collision = o.get('selfhit', False); k.collision_settings.self_distance_min = .004
E = o.get('frames', 45); k.point_cache.frame_start = 1; k.point_cache.frame_end = E; sc.frame_start = 1; sc.frame_end = E
import time; t0 = time.time()
for f in range(1, E + 1):
    sc.frame_set(f)
    if f % 5 == 0: print('frame', f, round(time.time() - t0), flush=True)
dg = bpy.context.evaluated_depsgraph_get(); ev = coat.evaluated_get(dg); me = bpy.data.meshes.new_from_object(ev); fin = bpy.data.objects.new('fin', me); sc.collection.objects.link(fin); coat.hide_render = True
sm = fin.modifiers.new('sm', 'SMOOTH'); sm.factor = .35; sm.iterations = o.get('relax', 1); bpy.context.view_layer.objects.active = fin; bpy.ops.object.select_all(action='DESELECT'); fin.select_set(True); bpy.ops.object.modifier_apply(modifier='sm')
# seams: sleeves, sides, centre back; then flat pattern pieces in real size
me = fin.data; co = np.array([v.co[:] for v in me.vertices]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=.002, scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT')
F = [list(p.vertices) for p in me.polygons]; L = [list(p.loop_indices) for p in me.polygons]; uv = np.array([l.uv[:] for l in me.uv_layers[0].data]); 
a3 = sum(p.area for p in me.polygons); a2 = sum(abs(np.cross(uv[l[1]] - uv[l[0]], uv[l[2]] - uv[l[0]])) * .5 + (abs(np.cross(uv[l[2]] - uv[l[0]], uv[l[3]] - uv[l[0]])) * .5 if len(l) > 3 else 0) for l in L); uv = uv * math.sqrt(a3 / max(a2, 1e-9))   # one uv unit = one metre
np.savez_compressed(a[1], V=U(co), F=np.array([f + [-1] * (4 - len(f)) for f in F]), UV=uv, L=np.array([l + [-1] * (4 - len(l)) for l in L])); print('TAILOR', len(co), len(F))
if len(a) > 3:
    for p in me.polygons: p.use_smooth = True
    for p in body.data.polygons: p.use_smooth = True
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = 3.9
    f2 = fin.copy(); f2.data = fin.data.copy(); sc.collection.objects.link(f2); f2.rotation_euler = (0, 0, math.pi); f2.location = (1.3, 0, 0); b2 = body.copy(); b2.modifiers.clear(); b2.rotation_euler = (0, 0, math.pi); b2.location = (1.3, 0, 0); sc.collection.objects.link(b2); f3 = fin.copy(); f3.rotation_euler = (0, 0, math.pi / 2); f3.location = (-1.2, 0, 0); sc.collection.objects.link(f3); b3 = b2.copy(); b3.rotation_euler = (0, 0, math.pi / 2); b3.location = (-1.2, 0, 0); sc.collection.objects.link(b3)
    mid = (D['V'][:, 1].min() + D['V'][:, 1].max()) / 2; cam.location = (.05, -10, mid); cam.rotation_euler = (math.pi / 2, 0, 0); r = sc.render; r.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.show_cavity = True; sc.display.shading.show_shadows = True; r.resolution_x = 1400; r.resolution_y = 700; r.image_settings.file_format = 'JPEG'; r.filepath = a[3]; bpy.ops.render.render(write_still=True)
