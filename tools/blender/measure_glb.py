"""Orthographic front and side views of a GLB at game size (as genmesh places it: centred, feet at 0), a 10 cm grid
(0.5 m lines stronger, labelled by tick marks), to read where its parts are.
Usage: "$BLENDER" -b --python tools/blender/measure_glb.py -- art/ai/<name>/trellis.glb <height> <out_prefix> [width]
(the generated-model pipeline: where a body's shoulders, elbows, wrists, eyes and lantern are, for its <name>_gen.py)"""
import math
import sys

import bpy
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
glb, height, out = argv[0], float(argv[1]), argv[2]
by_width = len(argv) > 3 and argv[3] == "width"
# (rotate=x,y,z degrees, any argument after: the mesh turned before it's measured, as genmesh's `rotate`)
ROT = next((tuple(float(v) for v in a.split("=")[1].split(",")) for a in argv[3:] if a.startswith("rotate=")), None)
for o in list(bpy.data.objects):
    bpy.data.objects.remove(o)
bpy.ops.import_scene.gltf(filepath=glb)
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
ob = max(meshes, key=lambda o: len(o.data.vertices))
for o in list(bpy.data.objects):
    if o is not ob and o.type != "MESH":
        pass
for o in meshes:
    if o is not ob:
        bpy.data.objects.remove(o)
ob.parent = None
ob.data.transform(ob.matrix_world)
ob.matrix_world.identity()
co = np.array([v.co[:] for v in ob.data.vertices])
if ROT:
    from mathutils import Euler
    co = co @ np.array(Euler([np.radians(r) for r in ROT]).to_matrix()).T
lo, hi = co.min(axis=0), co.max(axis=0)
s = (height / (hi[0] - lo[0])) if by_width else height / (hi[2] - lo[2])
c = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]])
ob.data.vertices.foreach_set("co", ((co - c) * s).ravel())
ob.data.update()
co = (co - c) * s
lo, hi = co.min(axis=0), co.max(axis=0)
print(f"[measure] size x {hi[0]-lo[0]:.2f} y {hi[1]-lo[1]:.2f} z {hi[2]-lo[2]:.2f}; x {lo[0]:.2f}..{hi[0]:.2f} y {lo[1]:.2f}..{hi[1]:.2f}")

scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
sh = scene.display.shading
sh.light = "FLAT"
sh.color_type = "TEXTURE"
R = 1000
scene.render.resolution_x = scene.render.resolution_y = R
cd = bpy.data.cameras.new("C")
cd.type = "ORTHO"
span = max(hi[2], hi[0] - lo[0], hi[1] - lo[1]) * 1.08
cd.ortho_scale = span
cam = bpy.data.objects.new("C", cd)
scene.collection.objects.link(cam)
scene.camera = cam
mid_z = hi[2] / 2
for name, loc, look in (("front", (0, -10, mid_z), (0, 1, 0)), ("side", (10, 0, mid_z), (-1, 0, 0))):
    cam.location = loc
    cam.rotation_euler = Vector(look).to_track_quat("-Z", "Y").to_euler()
    path = f"{out}_{name}.png"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    # metres -> pixels: horizontal axis is x (front) or -y (side: looking -X, right is -Y... measured: right = +Y? see label)
    per = R / span
    for k in range(-40, 41):
        m = k * 0.1
        strong = k % 5 == 0
        col = np.array([0.9, 0.2, 0.2, 1]) if strong else np.array([0.3, 0.6, 0.9, 1])
        a = 0.9 if strong else 0.35
        u = int(round(R / 2 + m * per))
        if 0 <= u < w:
            px[:, u] = px[:, u] * (1 - a) + col * a
        v = int(round(R / 2 + (m - mid_z) * per))  # (image rows go up from the bottom in Blender)
        if 0 <= v < h:
            px[v, :] = px[v, :] * (1 - a) + col * a
    img.pixels.foreach_set(px.ravel())
    img.filepath_raw = path
    img.save()
print("[measure] grid: blue every 0.1 m, red every 0.5 m; the centre column is x=0 (front) / y=0 (side); z=0 is",
      f"{int(R/2 - mid_z*per)} px from the bottom")
