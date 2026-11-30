"""The Laden, the generated one, rigged and animated (branch feature/ai-models, 2026-11-20): the concept made in the
Gemini app, made 3D by TRELLIS.2 through the pipeline (tools/ai-model.sh mesh laden: art/ai/laden/trellis.glb).

The body: tools/blender/genmesh.py (~14,000 triangles, faces outward, colour baked and lifted,
Art/Textures/laden_gen.png), at the code-built Laden's height (1.77 m). Everything else is the code-built Laden's
(laden.py): its skeleton and every clip, and its heap of belongings (the chair, the clock, the bundle, the picture frame:
its shield and its weapon, its hands on it every frame) and its green eyes' glow, moved to the new face. Changed for
this body:
  - its arm bones lie along its arms as it stands (an A-pose): the clips bend them onto the heap every frame
    (kit.reach), as before; the grips on the heap stay where they were;
  - its own lantern (where the concept hangs it) is bound to the Lantern bone, which is moved to where it hangs: it
    swings on its cord as the code-built one did, the code-built one's glow set into its glass (the game hangs the
    lantern's light there, and the painted glass came out dull);
  - its skin weights by where each part is: the sleeves and hands to the arm bones along their length, the hood and face
    to the Head, the chest, the waist, the robe's skirt (Hem) below it blending with the hips."""
import os
import runpy

import bmesh
import bpy
import numpy as np
from mathutils import Vector

import genmesh

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "laden", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "laden_gen.png")
HEIGHT = 1.77

# Its arms as it stands (laden.py names -x its left): shoulder, elbow, wrist.
ARMS = {"L": ((-0.45, -0.05, 1.22), (-0.66, 0.0, 0.98), (-0.76, 0.02, 0.74)),
        "R": ((0.45, -0.05, 1.22), (0.66, 0.0, 0.98), (0.76, 0.02, 0.74))}
EYES = (0.0, -0.5, 1.4)  # (the eye glow, moved to its face under the hood)
KEEP = ("HeapMetal", "HeapWood", "HeapWoodDark", "HeapCloth", "ClockFace", "FrameGold", "SouredEye_Glow", "SouredLantern_Glow")


def smooth(e0, e1, x):
    return genmesh.smooth(e0, e1, x)


LANTERN = (0.24, -0.3, 0.66)  # (its lantern, read off the concept: at its right hip, in front; TRELLIS fused it into the robe)


def find_lantern(ob):
    """Its lantern: everything within a hand's breadth of where the concept hangs it (its glass came out too dull to
    find by colour, and it isn't a piece of its own)."""
    co = np.array([v.co[:] for v in ob.data.vertices])
    centre = np.array(LANTERN)
    near = np.linalg.norm((co - centre) * np.array([1, 1.2, 0.8]), axis=1) < 0.11
    top = co[near][:, 2].max() if near.any() else LANTERN[2] + 0.1
    print(f"[laden_gen] its lantern at {centre}: {int(near.sum())} vertices")
    return centre, near, top


def weights(ob, lantern):
    me = ob.data
    co = np.array([v.co[:] for v in me.vertices])
    x, y, z = co.T
    W = {}
    arm = np.zeros(len(co))
    for side, (s, e, wr) in ARMS.items():
        s, e, wr = np.array(s), np.array(e), np.array(wr)
        sgn = np.sign(s[0])
        d = wr - s
        t = np.clip(((co - s) @ d) / (d @ d), -0.2, 1.5)
        out = smooth(0.42, 0.52, sgn * x) * smooth(0.5, 0.58, z) * (1 - smooth(1.26, 1.34, z))
        fore = smooth(0.4, 0.62, t)
        W["Arm" + side] = out * (1 - fore)
        W["Fore" + side] = out * fore
        arm += out
    rest = np.clip(1 - arm, 0, 1)
    head = smooth(1.17, 1.27, z)
    chest = smooth(0.92, 1.0, z) - head
    spine = smooth(0.6, 0.68, z) - smooth(0.92, 1.0, z)
    lower = 1 - smooth(0.6, 0.68, z)
    hem = lower * smooth(0.55, 0.15, z)
    W.update(Head=rest * head, Chest=rest * chest, Spine=rest * spine, Hem=rest * hem, Hips=rest * (lower - hem))
    if lantern is not None:
        near = lantern[1].astype(float)
        for k in W:
            W[k] = W[k] * (1 - near)
        W["Lantern"] = near
    for name, w in W.items():
        g = ob.vertex_groups.new(name=name)
        for i in np.nonzero(w > 0.005)[0]:
            g.add([int(i)], float(w[i]), "REPLACE")


def build():
    # (its robe too open and layered to reduce as it was: rebuilt as one shell first, at 1 cm)
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=HEIGHT, material="LadenGen", voxel=0.01)
    body.name = "LadenGenBody"
    lantern = find_lantern(body)
    module = runpy.run_path(os.path.join(HERE, "laden.py"), init_globals={"kit": kit})
    g = module["build"].__globals__
    bones = g["BONES"]
    for side, (s, e, wr) in ARMS.items():
        bones["Arm" + side] = (s, e, "Chest")
        bones["Fore" + side] = (e, wr, "Arm" + side)
    if lantern is not None:
        c, _, top = lantern
        bones["Lantern"] = ((float(c[0]), float(c[1]), float(top)), (float(c[0]), float(c[1]), float(top) - 0.3), "Hips")
    armature, mesh = g["build"]()
    # The code-built body off but for the heap and the eyes' glow; the glow moved to its face.
    me = mesh.data
    names = [m.name.split(".")[0] if m else "" for m in me.materials]
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if names[f.material_index] not in KEEP], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # The eyes' glow to its face; the lantern's glow into its lantern's glass (the game hangs its light there, and
    # the painted glass came out dull).
    for name, to in (("SouredEye_Glow", EYES), ("SouredLantern_Glow", LANTERN)):
        verts = {v for f in bm.faces if names[f.material_index] == name for v in f.verts}
        if verts:
            c = sum((v.co for v in verts), Vector()) / len(verts)
            for v in verts:
                v.co += Vector(to) - c
    bm.to_mesh(me)
    bm.free()
    weights(body, lantern)
    kit.skin(body, armature)
    for o in bpy.context.scene.objects:
        o.select_set(False)
    body.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.join()
    print(f"[laden_gen] {sum(len(p.vertices) - 2 for p in mesh.data.polygons)} triangles, {len(bpy.data.actions)} clips")
    return [armature, mesh]
