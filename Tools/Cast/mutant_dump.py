# MonsterMutant 7 -> npz (geometry, uv, skin, joints). Blender -b --factory-startup -P mutant_dump.py -- out.npz
import bpy, sys, os, numpy as np
a = sys.argv[sys.argv.index('--') + 1:]; R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..')
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=R + '/Assets/ThirdParty/MonsterMutant 7/Base mesh/Base mesh MonsterMutant7.fbx'); bpy.context.view_layer.update(); D = {}; names = []
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]; D['bone_names'] = np.array([b.name for b in arm.data.bones]); D['bone_head'] = np.array([list(arm.matrix_world @ b.head_local) for b in arm.data.bones]); D['bone_tail'] = np.array([list(arm.matrix_world @ b.tail_local) for b in arm.data.bones]); D['bone_parent'] = np.array([b.parent.name if b.parent else '' for b in arm.data.bones])
for b, h in zip(D['bone_names'], D['bone_head']): print('B', b, h.round(3).tolist())
for o in bpy.data.objects:
    if o.type != 'MESH': continue
    n = o.name; names.append(n); m = o.data; M = o.matrix_world; P = [p for p in m.polygons if len(p.vertices) <= 4]
    D[n + '_v'] = np.array([list(M @ v.co) for v in m.vertices]); D[n + '_f'] = np.array([list(p.vertices) + [-1] * (4 - len(p.vertices)) for p in P]); u = m.uv_layers[0].data; D[n + '_t'] = np.array([[u[i].uv[:] for i in p.loop_indices] + [(0, 0)] * (4 - len(p.vertices)) for p in P])
    g = [x.name for x in o.vertex_groups]; D[n + '_g'] = np.array(g); W = np.zeros((len(m.vertices), len(g)), np.float32)
    for v in m.vertices:
        for q in v.groups: W[v.index, q.group] = q.weight
    D[n + '_w'] = W
D['names'] = np.array(names); np.savez_compressed(a[0], **D)
