# Universal Animation Library (CC0) glb -> fbx that Unity can read as humanoid. Blender -b --factory-startup -P glb2fbx.py -- in.glb out.fbx
import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=a[0])
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
print('ARM', len(arm.data.bones), [b.name for b in arm.data.bones][:70])
for o in list(bpy.data.objects):
    if o.type not in ('ARMATURE', 'MESH'): bpy.data.objects.remove(o)
bpy.context.scene.render.fps = 30
bpy.ops.export_scene.fbx(filepath=a[1], object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0, apply_scale_options='FBX_SCALE_UNITS')
