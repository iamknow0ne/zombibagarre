"""A finished body in Blender with its painted sheets, before the game's editor is needed.
  Blender -b --factory-startup -P view.py -- <id> <set> out.jpg [light day|night] [scale] [view ...]     views: front top side back face; several go side by side"""
import bpy, sys, json, struct, math, os, numpy as np, mathutils
a = sys.argv[sys.argv.index('--') + 1:]; ID, SET, OUT = a[:3]; light = a[3] if len(a) > 3 else 'day'; K = float(a[4]) if len(a) > 4 else 1.; views = a[5:] or ['front']; H = os.path.dirname(os.path.abspath(__file__)) + '/../out/'
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
f = open(H + ID + '.zbm', 'rb'); f.read(4); h = json.loads(f.read(struct.unpack('<i', f.read(4))[0])); n = h['verts']; g = lambda k, t='<f4': np.frombuffer(f.read(n * k * np.dtype(t).itemsize), t).reshape(n, k)
P, N, U0, U1, U2 = g(3), g(3), g(4), g(4), g(4); C = g(4, 'u1') / 255.; g(4, 'u1'); g(4); T = np.concatenate([np.frombuffer(f.read(4 * k), '<i4') for k in h['tris']]).reshape(-1, 3)
me = bpy.data.meshes.new('b'); V = np.stack([-P[:, 0], -P[:, 2], P[:, 1]], 1) * K; me.from_pydata(V.tolist(), [], T[:, [0, 2, 1]].tolist()); me.update(); lp = np.array([l.vertex_index for l in me.loops]); uv = me.uv_layers.new(name='u'); uv.data.foreach_set('uv', U0[lp, :2].ravel()); col = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); ao = U2[lp, 2]; col.data.foreach_set('color', np.concatenate([C[lp, :3] * 2, ao[:, None]], 1).astype(float).ravel())
me.normals_split_custom_set(np.stack([-N[:, 0], -N[:, 2], N[:, 1]], 1)[lp].tolist()); kind = np.round(U2[:, 3]).astype(int); sl = np.round(U0[:, 2]).astype(int); keys = {}; pm = []
def mat(s, k):
    m = bpy.data.materials.new(f'{s}_{k}'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; L = nt.links.new; new = nt.nodes.new
    vc = new('ShaderNodeVertexColor'); vc.layer_name = 'c'; mul = new('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1; mul.inputs[6].default_value = (.5, .5, .5, 1); L(vc.outputs[0], mul.inputs[7]); aom = new('ShaderNodeMix'); aom.data_type = 'RGBA'; aom.blend_type = 'MULTIPLY'; aom.inputs[0].default_value = .75; L(mul.outputs[2], aom.inputs[6]); L(vc.outputs[1], aom.inputs[7]); L(aom.outputs[2], b.inputs['Base Color'])
    if s >= 0:
        def im(c, srgb):
            t = new('ShaderNodeTexImage'); t.image = bpy.data.images.load(next(q for q in (f'{H}tex/{k}_{c}_{s:02d}.png' for k in (SET, 'garden')) if os.path.exists(q))); t.image.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'; t.image.alpha_mode = 'CHANNEL_PACKED'; return t
        A = im('a', True); L(A.outputs[0], mul.inputs[6]); q = new('ShaderNodeMath'); q.operation = 'GREATER_THAN'; q.inputs[1].default_value = .5; L(A.outputs[1], q.inputs[0]); L(q.outputs[0], b.inputs['Alpha'])
        n_ = im('n', False); s_ = new('ShaderNodeSeparateColor'); L(n_.outputs[0], s_.inputs[0]); cb = new('ShaderNodeCombineColor'); L(s_.outputs[0], cb.inputs[0]); L(s_.outputs[1], cb.inputs[1]); cb.inputs[2].default_value = 1; nm = new('ShaderNodeNormalMap'); nm.inputs[0].default_value = 1.; L(cb.outputs[0], nm.inputs[1]); L(nm.outputs[0], b.inputs['Normal']); M = im('m', False); s2 = new('ShaderNodeSeparateColor'); L(M.outputs[0], s2.inputs[0]); L(s2.outputs[0], b.inputs['Metallic']); r = new('ShaderNodeMath'); r.operation = 'SUBTRACT'; r.inputs[0].default_value = .80 if light == 'night' else 1; L(M.outputs[1], r.inputs[1]); L(r.outputs[0], b.inputs['Roughness'])
    if k == 0: b.inputs['Subsurface Weight'].default_value = .25; b.inputs['Subsurface Radius'].default_value = (.06, .02, .01); 
    if k == 5: L(aom.outputs[2], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1.6 if light == 'night' else .9
    return m
for t in T:
    k = (sl[t[0]], kind[t[0]])
    if k not in keys: keys[k] = len(keys); me.materials.append(mat(int(k[0]), int(k[1])))
    pm.append(keys[k])
me.polygons.foreach_set('material_index', pm); me.polygons.foreach_set('use_smooth', [True] * len(pm)); me.update(); ob = bpy.data.objects.new('b', me); sc.collection.objects.link(ob)
def add(o): sc.collection.objects.link(o); return o
def lamp(t, at, aim, e, c, size=1., ang=1.2):
    l = bpy.data.lights.new('l', t); l.energy = e; l.color = c; o = add(bpy.data.objects.new('l', l)); o.location = at; o.rotation_euler = (mathutils.Vector(aim) - mathutils.Vector(at)).to_track_quat('-Z', 'Y').to_euler()
    if t == 'SPOT': l.spot_size = ang; l.shadow_soft_size = size
    if t == 'AREA': l.size = size
    if t == 'SUN': l.angle = .05
z = h['height'] * K; fl = bpy.data.meshes.new('f'); fl.from_pydata([(-40, -40, 0), (40, -40, 0), (40, 40, 0), (-40, 40, 0)], [], [(0, 1, 2, 3)]); fo = add(bpy.data.objects.new('f', fl)); fm = bpy.data.materials.new('f'); fm.use_nodes = True; fb = fm.node_tree.nodes['Principled BSDF']; fb.inputs['Base Color'].default_value = (.035, .035, .032, 1) if light == 'night' else (.16, .16, .155, 1); fb.inputs['Roughness'].default_value = .35 if light == 'night' else .8; fl.materials.append(fm)
mm = bpy.data.meshes.new('man'); B = lambda x, y, w, d, z0, z1: [(x + i * w, y + j * d, k) for k in (z0, z1) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; vs, fs = [], []   # a plain figure of 1.8 m for scale
for q in ((0, 0, .20, .11, .85, 1.5), (0, 0, .09, .10, 1.55, 1.8), (.10, 0, .07, .08, 0, .85), (-.10, 0, .07, .08, 0, .85), (.27, 0, .05, .06, .8, 1.45), (-.27, 0, .05, .06, .8, 1.45)): o_ = len(vs); vs += B(*q); fs += [[o_ + i for i in x] for x in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7))]
mm.from_pydata(vs, [], fs); mo = add(bpy.data.objects.new('man', mm)); mo.location = (z * .55, -z * .16, 0); mk = bpy.data.materials.new('man'); mk.use_nodes = True; mk.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.30, .30, .32, 1); mm.materials.append(mk)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']
if light == 'night': bg.inputs[0].default_value = (.10, .15, .22, 1); bg.inputs[1].default_value = .16; lamp('AREA', (-z * .9, -z * 1.1, z * 1.3), (0, 0, z * .5), z * z * 26, (1, .72, .45), z * .25); lamp('AREA', (z * 1.1, z * .9, z * 1.2), (0, 0, z * .6), z * z * 34, (.55, .72, 1), z * .4); lamp('AREA', (z, -z * .7, z * .5), (0, 0, z * .5), z * z * 4, (.5, .8, .6), z * .4)
else: bg.inputs[0].default_value = (.62, .70, .80, 1); bg.inputs[1].default_value = .55; lamp('SUN', (-4, -6, 9), (0, 0, 0), 3.2, (1, .95, .88)); lamp('AREA', (z, z, z * 1.2), (0, 0, z * .5), z * z * 14, (.85, .92, 1), z * .5)
hj = np.array(h['joints']).reshape(-1, 3); he = hj[h['bones'].index('head')] if 'head' in h['bones'] else hj[5]
if 'heart' in h['extraNames']:
    q = hj[59 + h['extraNames'].index('heart')] * K; l = bpy.data.lights.new('h', 'POINT'); l.energy = 60 if light == 'night' else 25; l.color = (1, .55, .20); l.shadow_soft_size = .15 * K; o = add(bpy.data.objects.new('h', l)); o.location = (-q[0], -q[2] - .24 * K, q[1])
cam = add(bpy.data.objects.new('c', bpy.data.cameras.new('c'))); sc.camera = cam; r = sc.render; r.engine = [e.identifier for e in type(r).bl_rna.properties['engine'].enum_items if 'EEVEE' in e.identifier][0]; r.resolution_x = 900; r.resolution_y = 900; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; r.image_settings.file_format = 'PNG'; ims = []
try: sc.eevee.taa_render_samples = 32; sc.eevee.use_raytracing = True
except Exception: pass
hp = mathutils.Vector((-he[0] * K, -he[2] * K, he[1] * K + .05 * K))
for i, v in enumerate(views):
    c = cam.data; c.lens = 50; m = (0, 0, z * .50)
    if v == 'front': at = (-z * .35, -z * 1.75, z * .42)
    elif v == 'top': d = math.radians(54); m = (0, 0, z * .25); at = (0, -z * 2.1 * math.cos(d), z * .25 + z * 2.1 * math.sin(d))
    elif v == 'side': at = (z * 1.8, -z * .2, z * .45)
    elif v == 'back': at = (z * .4, z * 1.75, z * .55)
    elif v == 'heart': m = (0, 0, z * .52); at = (-z * .15, -z * .62, z * .50)
    else: m = hp; at = hp + mathutils.Vector((-.10, -.62, -.10)) * K * 1.5
    cam.location = at; cam.rotation_euler = (mathutils.Vector(m) - mathutils.Vector(at)).to_track_quat('-Z', 'Y').to_euler(); r.filepath = f'{OUT}.{i}.png'; bpy.ops.render.render(write_still=True); ims.append(r.filepath)
print('VIEWED', len(T), ims)
