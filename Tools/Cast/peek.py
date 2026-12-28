# Quick look at any model file: Blender -b --factory-startup -P peek.py -- out.jpg file [file...]
import bpy, sys, math, mathutils, os
a = sys.argv[sys.argv.index('--') + 1:]; out = a[0]
bpy.ops.wm.read_factory_settings(use_empty=True); x = 0
for f in a[1:]:
    before = set(bpy.data.objects)
    e = os.path.splitext(f)[1].lower()
    if e == '.fbx': bpy.ops.import_scene.fbx(filepath=f)
    elif e in ('.glb', '.gltf'): bpy.ops.import_scene.gltf(filepath=f)
    elif e == '.blend':
        with bpy.data.libraries.load(f) as (s, d): d.objects = s.objects
        for o in d.objects:
            if o and o.type in ('MESH', 'ARMATURE'): bpy.context.scene.collection.objects.link(o)
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    P = [o.matrix_world @ mathutils.Vector(c) for o in new if o.type == 'MESH' and not o.hide_render for c in o.bound_box]
    if not P: continue
    lo = [min(p[i] for p in P) for i in range(3)]; hi = [max(p[i] for p in P) for i in range(3)]
    print('PEEK', os.path.basename(f), [round(h - l, 2) for l, h in zip(lo, hi)], [(o.name, len(o.data.vertices), len(o.data.polygons), [m.name for m in o.data.materials if m]) for o in new if o.type == 'MESH'][:20])
    s = 1.8 / max(hi[2] - lo[2], .01)
    root = bpy.data.objects.new('r', None); bpy.context.scene.collection.objects.link(root)
    for o in new:
        if o.parent is None: o.parent = root
    root.scale = (s,) * 3; w = (hi[0] - lo[0]) * s
    root.location = (x - lo[0] * s, -(lo[1] + hi[1]) / 2 * s, -lo[2] * s); x += w + .2
sc = bpy.context.scene; cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(x, 2); cam.location = ((x - .2) / 2, -10, .9); cam.rotation_euler = (math.pi / 2, 0, 0)
sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'; sc.display.shading.show_cavity = True
W = 1500; sc.render.resolution_x = W; sc.render.resolution_y = int(min(W * 2 / max(x, 2), 1000)); sc.render.image_settings.file_format = 'JPEG'; sc.render.filepath = out
bpy.ops.render.render(write_still=True)
