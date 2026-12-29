# Blender -b --factory-startup -P make_car.py -- look saloon [views] [zoom] [x,y,z] [clay]    quick pictures in Tools/dl/look
# Blender -b --factory-startup -P make_car.py -- make saloon [size]                           bakes and writes what the game takes
import sys, os; sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from body import *; import paint, json
a = sys.argv[sys.argv.index('--') + 1:]; KEEP = ('bake',)

def model(name): reset(); random.seed(7); return __import__(name).build()
def groups():
    d = {}
    for o, t, g in parts: d.setdefault(g, []).append(o)
    return d
def slot(o): m = o.data.materials[0]; return m['see'] if m.get('see') else 'paint' if m.name.split('.')[0] in PAINTS else 'rest'
PAINTS = ('paint',)

def look(name, views='r', zoom=1, at=None, clay=False):
    info = model(name); d = ROOT + '/Tools/dl/look/'; os.makedirs(d, exist_ok=True); sc = bpy.context.scene; tint = (.105, .020, .016) if name == 'saloon' else (.50, .50, .47); wheels = [o for o, t, g in parts if g == 'wheel']
    for o in wheels: 
        for z in (info['zf'], info['zr']):
            for k in (-1, 1): q = o.copy(); sc.collection.objects.link(q); q.location = B((k * info['track'], info['R'], z)); q.rotation_euler = (0, 0, 0 if k > 0 else math.pi)
        o.hide_render = True
    for m in bpy.data.materials:
        if m.get('see'):
            m.node_tree.nodes.clear(); g = G(m); p = g.node('ShaderNodeBsdfPrincipled'); p.inputs['Base Color'].default_value = (.35, .40, .38, 1); p.inputs['Roughness'].default_value = .03; p.inputs['Transmission Weight'].default_value = 1; p.inputs['IOR'].default_value = 1.05; p.inputs['Coat Weight'].default_value = 1; g.l.new(p.outputs[0], g.node('ShaderNodeOutputMaterial').inputs[0])
        elif m.name.split('.')[0] in PAINTS and 'PBR' in m.node_tree.nodes:
            g = G(m); p = g.n['PBR']; l = p.inputs['Base Color'].links[0].from_socket; g.put(p.inputs['Base Color'], g.tint(l, tint)); p.inputs['Coat Weight'].default_value = .6
        if clay and 'PBR' in m.node_tree.nodes: g = G(m); p = g.n['PBR']; [m.node_tree.links.remove(l) for s in p.inputs for l in list(s.links)]; p.inputs['Base Color'].default_value = (.30, .30, .30, 1); p.inputs['Roughness'].default_value = .35; p.inputs['Metallic'].default_value = 0
    wd = sc.world = bpy.data.worlds.new('w'); wd.use_nodes = True; wd.node_tree.nodes['Background'].inputs[0].default_value = (.10, .12, .15, 1)
    for p, e, s, c in (((-3, -4, 4.5), 420, 2.5, (1, .88, .74)), ((4, -2, 3), 260, 2.5, (.66, .80, 1)), ((0, 5, 4), 300, 3, (.8, .88, 1)), ((0, 0, 6), 160, 4, (1, 1, 1))): l = bpy.data.lights.new('k', 'AREA'); l.energy = e; l.size = s; l.color = c; o = link('k', l); o.location = p; o.rotation_euler = (Vector((0, 0, .5)) - Vector(p)).to_track_quat('-Z', 'Y').to_euler()
    bm = bmesh.new(); bmesh.ops.create_grid(bm, size=14); me = bpy.data.meshes.new('fl'); bm.to_mesh(me); bm.free(); fl = link('fl', me); fm = bpy.data.materials.new('fl'); fm.use_nodes = True; fm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.06, .06, .062, 1); fm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .22; me.materials.append(fm)
    cam = link('cam', bpy.data.cameras.new('cam')); cam.data.lens = 60; sc.camera = cam; sc.view_settings.view_transform = 'AgX'; sc.cycles.samples = 40; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 1400, 760; sc.render.image_settings.file_format = 'JPEG'; mid = Vector(at) if at else Vector((0, .62, 0)); big = info['size'][0]
    D = dict(f=(.80, .30, 1), b=(.75, .32, -1), r=(1, .10, 0), l=(-1, .10, 0), t=(.02, 1, -.35), n=(.12, .22, 1), g=(.5, .75, -1))
    for v in views: q = Vector(D[v]).normalized() * big * 1.72 / zoom; p = B(mid + q); cam.location = p; cam.rotation_euler = (B(mid) - p).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = d + '%s_%s.jpg' % (name, v); bpy.ops.render.render(write_still=True)
    print('LOOKED', {g: sum(len(o.data.polygons) for o in l) for g, l in groups().items()}, flush=True)

def flatten(objs):
    """Sheets already lie flat in metres; everything else is unfolded, brought to the same scale, and all of it packed into one square."""
    todo = [o for o in objs if not o.get('flat')]
    for o in todo: o.data.uv_layers.new(name='bake') if not o.data.uv_layers.get('bake') else None
    if todo: bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in todo]; bpy.context.view_layer.objects.active = todo[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0, area_weight=.2, correct_aspect=True); bpy.ops.object.mode_set(mode='OBJECT')
def assemble():
    solid = [o for o, t, g in parts if slot(o) not in ('glass', 'lens')]; flatten(solid)
    for i, (o, t, g) in enumerate(parts): o['g'] = g
    out = {}
    for g, objs in groups().items():
        for o in objs:
            if not o.data.uv_layers.get('bake'): o.data.uv_layers.new(name='bake')
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active = objs[0]
        if len(objs) > 1: bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active; o.name = g; out[g] = o; only(o); m = o.modifiers.new('t', 'TRIANGULATE'); m.keep_custom_normals = True; bpy.ops.object.modifier_apply(modifier='t'); o.data.uv_layers['bake'].active = True
    # what is never seen well gets less of the picture: shrink before packing
    solid = [o for g, o in out.items() if not g.startswith('glass') and g != 'lens']; bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in solid]; bpy.context.view_layer.objects.active = solid[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
    for o in solid:
        k = np.array([{'under': .22, 'trim': .40, 'cloth': .45}.get(m.name.split('.')[0], 1) for m in o.data.materials], np.float32); k = k * (1.5 if o.name == 'wheel' else 1); f = np.empty(len(o.data.polygons), np.int32); o.data.polygons.foreach_get('material_index', f); u = o.data.uv_layers['bake'].data; q = np.empty(len(u) * 2, np.float32); u.foreach_get('uv', q); q = q.reshape(-1, 2) * np.repeat(k[f], 3)[:, None]; u.foreach_set('uv', q.ravel())
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in solid]; bpy.context.view_layer.objects.active = solid[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, rotate_method='CARDINAL', scale=True, margin_method='FRACTION', margin=.0012, shape_method='AABB' if 0 else 'CONVEX'); bpy.ops.object.mode_set(mode='OBJECT')
    return out
def bake(out, name, folder, size):
    sc = bpy.context.scene; sc.cycles.samples = 4; b = sc.render.bake; b.margin = 6; b.margin_type = 'EXTEND'; b.use_clear = False; b.use_pass_direct = b.use_pass_indirect = False; solid = [o for g, o in out.items() if not g.startswith('glass') and g != 'lens']; used = {m for o in solid for m in o.data.materials}
    for g, o in out.items(): o.hide_render = g not in [q.name for q in solid]
    w = out.get('wheel'); 
    if w: w.location = (0, 0, -20)      # out of the way: the car must not shade it, nor it the car
    print('LOOKED start', int(time.process_time()), 's cpu', flush=True); img = {}; t0 = time.time()
    for k in ('col', 'mask', 'nor'):
        im = img[k] = bpy.data.images.new(k, size, size, alpha=False); im.colorspace_settings.name = 'sRGB' if k == 'col' else 'Non-Color'; im.pixels.foreach_set(np.tile(np.array({'nor': (.5, .5, 1, 1), 'col': (.1, .1, .1, 1), 'mask': (0, 1, .4, 1)}[k], np.float32), size * size))
        for m in used:
            n = m.node_tree.nodes; t = n.get('TARGET') or n.new('ShaderNodeTexImage'); t.name = 'TARGET'; t.image = im; n.active = t; t.select = True; m.node_tree.links.new(n['PBR' if k == 'nor' else 'E_' + k].outputs[0], n['OUT'].inputs[0])
        for o in solid: only(o); bpy.ops.object.bake(type='NORMAL' if k == 'nor' else 'EMIT', margin=6, use_clear=False)
        print('LOOKED', k, int(time.time() - t0), 's', flush=True)
    if w: w.location = (0, 0, 0)
    os.makedirs(folder, exist_ok=True)
    def px(k): a = np.empty(size * size * 4, np.float32); img[k].pixels.foreach_get(a); return a.reshape(size, size, 4)
    def save(a, f, alpha=False): im = bpy.data.images.new('o', size, size, alpha=alpha); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; im.pixels.foreach_set(a.ravel().astype(np.float32)); im.filepath_raw = '%s/%s_%s.png' % (folder, name, f); im.file_format = 'PNG'; im.save()
    k = px('mask'); save(np.dstack([k[..., 0], k[..., 1], np.ones(k.shape[:2]), k[..., 2]]), 'k', True); save(px('col'), 'd'); save(px('nor'), 'n')
def export(out, name, info):
    """Every part with two slots at most (paint, rest), and one light body for parked cars far off (car~)."""
    mats = {k: bpy.data.materials.new('car_' + k) for k in ('paint', 'rest', 'glass', 'lens')}; objs = []; far = []
    for g, o in out.items():
        old = [slot_name(m) for m in o.data.materials]; idx = np.empty(len(o.data.polygons), np.int32); o.data.polygons.foreach_get('material_index', idx); names = sorted(set(old[i] for i in set(idx.tolist()))); o.data.materials.clear(); [o.data.materials.append(mats[n]) for n in names]; o.data.polygons.foreach_set('material_index', np.array([names.index(s) for s in old], np.int32)[idx]); o.hide_render = False
        c = Vector(B(pivots.get(g, (0, 0, 0)))); o.data.transform(Matrix.Translation(-c)); o.location = c; objs.append(o)
        if g != 'helm':
            for z, k in ([(0, 0)] if g != 'wheel' else [(z, k) for z in (info['zf'], info['zr']) for k in (-1, 1)]):
                q = o.copy(); q.data = o.data.copy(); bpy.context.scene.collection.objects.link(q)
                if g == 'wheel': q.matrix_world = Matrix.Translation(B((k * info['track'], info['R'], z))) @ Matrix.Rotation(0 if k > 0 else math.pi, 4, 'Z')
                if len(q.data.polygons) > 400 and not g.startswith('glass'): only(q); m = q.modifiers.new('d', 'DECIMATE'); m.ratio = .30 if g != 'wheel' else .22; m.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier='d')
                far.append(q)
    bpy.ops.object.select_all(action='DESELECT'); [q.select_set(True) for q in far]; bpy.context.view_layer.objects.active = far[0]; bpy.ops.object.join(); f = bpy.context.view_layer.objects.active; f.name = 'far'; only(f); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); objs.append(f)
    path = ROOT + '/Assets/ZB/Art/Drive/Mesh/%s.fbx' % name; bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False); info['name'] = name; json.dump(info, open(ROOT + '/Assets/ZB/Resources/Drive/%s.json' % name, 'w')); print('MADE', name, {o.name: len(o.data.polygons) for o in objs}, flush=True)
def slot_name(m): return m['see'] if m.get('see') else 'paint' if m.name.split('.')[0] in PAINTS else 'rest'

if a[0] == 'look': look(a[1], a[2] if len(a) > 2 else 'r', float(a[3]) if len(a) > 3 else 1, tuple(map(float, a[4].split(','))) if len(a) > 4 and a[4] != '-' else None, len(a) > 5)
else:
    for n in a[1].split(','): info = model(n); o = assemble(); bake(o, n, ROOT + '/Assets/ZB/Art/Drive/Tex', int(a[2]) if len(a) > 2 else 2048); export(o, n, info)
