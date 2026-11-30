"""Father Moth, the generated one, rigged and animated (branch feature/ai-models, 2026-11-20): the user's redesign, "a
nightmarish bug-like version of Santa": a sagging old Father Christmas grown into a moth, his rotten coat trimmed with
moth fur, a pointed cap the antennae grow through, green compound eyes, mandibles in his beard, leaf-wings, shears for
forearms, a bone cage in his chest holding the Drowned Moon, the autumn hollow in his belly (art/ai/father_moth:
concept.jpg, made 3D by TRELLIS.2: trellis.glb).

The body: tools/blender/genmesh.py (reduced to ~24,000 triangles, faces outward, colour baked and lifted,
Art/Textures/father_moth_gen.png), 6 m wing to wing as the code-built one, its fallen leaves dropped. Everything else
is the code-built Father Moth's (father_moth.py): its skeleton and every clip, its bones laid where this body has its
parts (it's built differently: an upright round belly, the old man's face at the top, the wings rising from his back,
the shear arms out to the sides; the legs stand where the old ones did). Kept from the code-built body, moved into
this one, only what the game lights: the Drowned Moon's glass (the fight flares it: "FatherMothLantern"), his green
eyes, the hollow's glow. His own shears are tagged with the code-built ones' materials (the blades' tips, the iron at
the grip), so his swipe trails are measured from them. Skin weights: each part follows its nearest bones."""
import os
import runpy

import bmesh
import bpy
import numpy as np
from mathutils import Vector

import genmesh

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "father_moth", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "father_moth_gen.png")

# This body's parts (metres; Blender's frame: -y is his front, +x his right as the code-built one names it).
SHOULDER, ELBOW = (0.75, -0.45, 1.85), (1.3, -0.5, 1.15)
JOINT, WRIST, TIP = (1.6, -0.53, 0.95), (1.85, -0.55, 0.72), (2.22, -0.52, 0.54)
PARTS = {
    "Body": ((0, 0.1, 1.55), (0, -0.4, 1.55)),
    "Abdomen": ((0, 0.3, 1.3), (0, 0.8, 1.05)),
    "AbdomenTip": ((0, 0.8, 1.05), (0, 1.0, 0.75)),
    "Legs": ((0, 0.1, 1.0), (0, 0.1, 0.6)),
    "Torso": ((0, -0.35, 1.75), (0, -0.55, 2.3)),
    "Head": ((0, -0.55, 2.3), (0, -0.62, 2.85)),
    "AntennaL": ((-0.12, -0.7, 2.8), (-0.33, -0.67, 3.0)),
    "AntennaR": ((0.12, -0.7, 2.8), (0.33, -0.67, 3.0)),
    "Hollow": ((0, -0.6, 1.11), (0, -0.9, 1.11)),
    "WingR": ((0.45, 0.1, 2.0), (1.7, -0.2, 2.35)),
    "WingTipR": ((1.7, -0.2, 2.35), (3.0, -0.49, 2.68)),
    "HindR": ((0.45, 0.2, 1.75), (1.3, 0.1, 1.35)),
    "HindTipR": ((1.3, 0.1, 1.35), (1.9, 0.0, 1.0)),
}
for _n in ("WingR", "WingTipR", "HindR", "HindTipR"):
    (_h, _t) = PARTS[_n]
    PARTS[_n[:-1] + "L"] = ((-_h[0], _h[1], _h[2]), (-_t[0], _t[1], _t[2]))
# Where the code-built lit parts go: their centres there, to here (read off the concept: the eyes under the cap, the
# moon in the cage under the beard, the glow inside the hollow).
LIT = {"FatherMothLantern_Glow": (0, -0.8, 1.69), "SouredEye_Glow": (0, -0.87, 2.31), "FatherMothHollow_Glow": (0, -0.75, 1.11)}
# The bones the generated body is skinned to (not the hub of the legs, the shears' moving blades, the hollow's).
SKIN = ("Body", "Abdomen", "AbdomenTip", "Torso", "Head", "AntennaL", "AntennaR", "ArmL", "ForeL", "ArmR", "ForeR",
        "WingL", "WingTipL", "WingR", "WingTipR", "HindL", "HindTipL", "HindR", "HindTipR",
        "LegFL", "ShinFL", "LegFR", "ShinFR", "LegBL", "ShinBL", "LegBR", "ShinBR")


def fallen(centre, faces):
    """The leaves the concept had falling under his belly (and any other crumbs on the floor)."""
    return faces < 600 and centre[2] < 0.45 and abs(centre[0]) < 1.1 and centre[1] < 0.0


def tag_shears(ob):
    """His own shears given the code-built ones' materials: the blades out to the tips, the iron at the grip."""
    me = ob.data
    names = {}
    for name in ("ShearBladeL_Metal", "ShearBladeR_Metal", "ShearIron_Metal"):
        me.materials.append(kit.mat(name, "#ffffff"))
        names[name] = len(me.materials) - 1
    tagged = 0
    for p in me.polygons:
        x, y, z = p.center
        if z > 1.0:
            continue
        if abs(x) > 1.97:
            p.material_index = names["ShearBladeL_Metal" if x < 0 else "ShearBladeR_Metal"]
            tagged += 1
        elif abs(x) > 1.72 and z < 0.9:
            p.material_index = names["ShearIron_Metal"]
            tagged += 1
    print(f"[father_moth_gen] shears tagged: {tagged} faces")


def rig_and_clips():
    """father_moth.py's skeleton, clips and parts, its bones laid where this body has its parts."""
    module = runpy.run_path(os.path.join(HERE, "father_moth.py"), init_globals={"kit": kit})
    g = module["build"].__globals__
    g.update(SHOULDER=SHOULDER, ELBOW=ELBOW, JOINT=JOINT, WRIST=WRIST, TIP=TIP)
    mirror = g["mirror"]
    bones = g["BONES"]
    for name, (head, tail) in PARTS.items():
        bones[name] = (head, tail, bones[name][2])
    for s, side in ((-1, "L"), (1, "R")):
        bones["Arm" + side] = (mirror(SHOULDER, s), mirror(ELBOW, s), "Torso")
        bones["Fore" + side] = (mirror(ELBOW, s), mirror(TIP, s), "Arm" + side)
        bones["Snip" + side] = (mirror(WRIST, s), mirror(TIP, s), "Fore" + side)
    armature, mesh = g["build"]()
    return armature, mesh, bones


def keep_lit(mesh):
    """The code-built body off but for what the game lights, each moved to where this body has it."""
    me = mesh.data
    names = [m.name.split(".")[0] if m else "" for m in me.materials]
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if names[f.material_index] not in LIT], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    for name, to in LIT.items():
        verts = {v for f in bm.faces if names[f.material_index] == name for v in f.verts}
        if not verts:
            continue
        c = sum((v.co for v in verts), Vector()) / len(verts)
        for v in verts:
            v.co += Vector(to) - c
    bm.to_mesh(me)
    bm.free()


def weights(ob, bones):
    """Each vertex to its nearest bones (up to three, by inverse distance)."""
    me = ob.data
    co = np.array([v.co[:] for v in me.vertices])
    dist = {}
    for name in SKIN:
        a, b = np.array(bones[name][0], float), np.array(bones[name][1], float)
        d = b - a
        t = np.clip(((co - a) @ d) / max(d @ d, 1e-9), 0, 1)
        dist[name] = np.linalg.norm(co - (a + t[:, None] * d), axis=1)
    names = list(dist)
    D = np.stack([dist[n] for n in names], axis=1)
    W = 1.0 / (D * D + 0.004) ** 2
    order = np.argsort(-W, axis=1)
    keep = np.zeros_like(W, bool)
    np.put_along_axis(keep, order[:, :3], True, axis=1)
    W = np.where(keep, W, 0)
    W /= W.sum(axis=1, keepdims=True)
    for j, name in enumerate(names):
        g = ob.vertex_groups.new(name=name)
        for i in np.nonzero(W[:, j] > 0.01)[0]:
            g.add([int(i)], float(W[i, j]), "REPLACE")


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=24000, width=6.0, material="FatherMothGen", drop=fallen)
    body.name = "FatherMothGenBody"
    tag_shears(body)
    armature, mesh, bones = rig_and_clips()
    keep_lit(mesh)
    weights(body, bones)
    kit.skin(body, armature)
    for o in bpy.context.scene.objects:
        o.select_set(False)
    body.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.join()
    print(f"[father_moth_gen] {sum(len(p.vertices) - 2 for p in mesh.data.polygons)} triangles, {len(bpy.data.actions)} clips")
    return [armature, mesh]
