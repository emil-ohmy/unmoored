"""A contact sheet of a rigged .blend's clips: each clip a row, at 4 frames through it; the body textured.
Usage: "$BLENDER" <model>.blend -b --python tools/blender/clip_sheet.py -- <abs path to texture.png> <MaterialPrefix> <out.png> [height] [yaw]
(texture paths absolute: Blender resolves relative ones from the .blend's folder)"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
tex, prefix, out = argv[0], argv[1], argv[2]
height = float(argv[3]) if len(argv) > 3 else 1.7
yaw = float(argv[4]) if len(argv) > 4 else 30
img = bpy.data.images.load(tex)
for m in bpy.data.materials:
    if m.name.startswith(prefix):
        m.use_nodes = True
        n = m.node_tree.nodes.new("ShaderNodeTexImage")
        n.image = img
        m.node_tree.nodes.active = n
        bsdf = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
        if bsdf:
            m.node_tree.links.new(n.outputs["Color"], bsdf.inputs["Base Color"])
for o in bpy.data.objects:
    if o.type == "MESH":
        names = [u.name for u in o.data.uv_layers]
        print("[sheet] uv layers", names)
        if "Baked" in names:
            o.data.uv_layers.active = o.data.uv_layers["Baked"]
            o.data.uv_layers["Baked"].active_render = True
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
sh = scene.display.shading
sh.light = "STUDIO"
sh.color_type = "TEXTURE"
T = 260
scene.render.resolution_x = scene.render.resolution_y = T
cd = bpy.data.cameras.new("C")
cd.type = "ORTHO"
cd.ortho_scale = height * 1.25
cam = bpy.data.objects.new("C", cd)
scene.collection.objects.link(cam)
scene.camera = cam
mid = Vector((0, 0, height * 0.5))
y = math.radians(yaw)
cam.location = mid + Vector((math.sin(y), -math.cos(y), 0.55)).normalized() * 8
cam.rotation_euler = (mid - cam.location).to_track_quat("-Z", "Y").to_euler()
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
arm.animation_data_create()
rows = []
tmp = os.path.join(os.path.dirname(out), "_tile.png")
for action in sorted(bpy.data.actions, key=lambda a: a.name):
    arm.animation_data.action = action
    a, b = action.frame_range
    tiles = []
    for t in (0.0, 0.33, 0.66, 1.0):
        scene.frame_set(int(round(a + (b - a) * t)))
        scene.render.filepath = tmp
        bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(tmp)
        px = np.array(im.pixels[:], dtype=np.float32).reshape(T, T, 4)
        bpy.data.images.remove(im)
        tiles.append(px)
    row = np.concatenate(tiles, axis=1)
    rows.append(row)
    print(f"[sheet] {action.name}")
sheet = np.concatenate(rows[::-1], axis=0)  # (pixel rows go up from the bottom: the first clip on top)
h, w = sheet.shape[:2]
o = bpy.data.images.new("sheet", w, h, alpha=True)
o.pixels.foreach_set(sheet.ravel())
o.filepath_raw = out
o.file_format = "PNG"
o.save()
print("[sheet] rows:", ", ".join(a.name for a in sorted(bpy.data.actions, key=lambda a: a.name)))
