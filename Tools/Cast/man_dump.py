# Adventure man -> npz (geometry, uv, skin, joints) and a textured look. Blender -b --factory-startup -P man_dump.py -- out.npz preview.jpg
import bpy, sys, os, math, numpy as np, mathutils
a = sys.argv[sys.argv.index('--') + 1:]
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'); T = R + '/Assets/ThirdParty/Adventure_Character/'
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=T + 'Mesh/Man_Mesh.FBX')
bpy.context.view_layer.update(); D = {}
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
print('BONES', [b.name for b in arm.data.bones])
D['bone_names'] = np.array([b.name for b in arm.data.bones]); D['bone_head'] = np.array([list(arm.matrix_world @ b.head_local) for b in arm.data.bones]); D['bone_tail'] = np.array([list(arm.matrix_world @ b.tail_local) for b in arm.data.bones])
names = []
for o in bpy.data.objects:
    if o.type != 'MESH': continue
    n = o.name.replace('Man_', '').replace('_Mesh', '').replace(' ', ''); names.append(n); m = o.data; M = o.matrix_world
    D[n + '_v'] = np.array([list(M @ v.co) for v in m.vertices]); D[n + '_f'] = np.array([list(p.vertices) + [-1] * (4 - len(p.vertices)) for p in m.polygons if len(p.vertices) <= 4])
    u = m.uv_layers[0].data; D[n + '_t'] = np.array([[u[i].uv[:] for i in p.loop_indices] + [(0, 0)] * (4 - len(p.vertices)) for p in m.polygons if len(p.vertices) <= 4])
    g = [x.name for x in o.vertex_groups]; D[n + '_g'] = np.array(g)
    W = np.zeros((len(m.vertices), len(g)), np.float32)
    for v in m.vertices:
        for q in v.groups: W[v.index, q.group] = q.weight
    D[n + '_w'] = W; print('MESH', n, len(m.vertices), sum(len(p.vertices) > 4 for p in m.polygons), D[n + '_v'].min(0).round(2), D[n + '_v'].max(0).round(2))
D['names'] = np.array(names); np.savez_compressed(a[0], **D)
def mat(n, alb, nor, col=(1, 1, 1)):
    m = bpy.data.materials.new(n); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .6
    i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(T + 'Textures/' + alb); t.links.new(i.outputs[0], b.inputs['Base Color'])
    k = t.nodes.new('ShaderNodeTexImage'); k.image = bpy.data.images.load(T + 'Textures/' + nor); k.image.colorspace_settings.name = 'Non-Color'
    q = t.nodes.new('ShaderNodeNormalMap'); t.links.new(k.outputs[0], q.inputs['Color']); t.links.new(q.outputs[0], b.inputs['Normal']); return m
B = mat('b', 'Man_Body_Albedo.tga', 'Man_Body_Normals.tga'); UP = [mat('u%d' % i, 'Man_Cloth_Up_Albedo_0%d.tga' % i, 'Man_Cloth_Up_Normals.tga') for i in (1, 2, 3)]; DN = [mat('d%d' % i, 'Man_Cloth_Down_Albedo_0%d.tga' % i, 'Man_Cloth_Down_Normals.tga') for i in (1, 2, 3)]
sets = [('Jacket Pants Shoes Arms Head Jaw Eyes Pullover_For_Jacket Bag'.split(), 0, 0), ('Pullover Pants Shoes Arms Head Jaw Eyes Balaclava'.split(), 1, 1), ('Body Pants Eyes Jaw'.split(), 2, 2), ('Jacket Pants Shoes Arms Head Jaw Eyes Cloth_Face'.split(), 2, 0)]
O = {o.name.replace('Man_', '').replace('_Mesh', '').replace(' ', ''): o for o in bpy.data.objects if o.type == 'MESH'}; x = 0
for S, u, d in sets:
  for yaw in (0, math.pi):
    for n in S:
        o = O[n]; c = o.copy(); c.data = o.data.copy(); c.modifiers.clear(); c.parent = None; bpy.context.scene.collection.objects.link(c)
        c.matrix_world = mathutils.Matrix.Translation((x, 0, 0)) @ mathutils.Matrix.Rotation(yaw, 4, 'Z') @ o.matrix_world
        k = o.data.materials[0].name; c.data.materials.clear(); c.data.materials.append(B if k == 'Body' else UP[u] if k.startswith('12') else DN[d])
        for p in c.data.polygons: p.use_smooth = True
    x += 1.25
for o in O.values(): o.hide_render = True
sc = bpy.context.scene; cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = x + .6; cam.location = ((x - 1.25) / 2, -10, .95); cam.rotation_euler = (math.pi / 2, 0, 0)
for r, e in (((.9, .2, .5), 3), ((1.2, 0, -2.2), 2.5)):
    l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = e; l.rotation_euler = r; sc.collection.objects.link(l)
sc.world = bpy.data.worlds.new('w'); sc.world.color = (.25, .25, .28)
sc.render.engine = 'BLENDER_EEVEE'; sc.render.resolution_x = 1600; sc.render.resolution_y = int(1600 * 2 / (x + .6)); sc.render.image_settings.file_format = 'JPEG'; sc.render.filepath = a[1]; sc.view_settings.view_transform = 'AgX'
bpy.ops.render.render(write_still=True)
