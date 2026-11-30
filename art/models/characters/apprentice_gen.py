"""The Apprentice, the generated one, rigged and animated (branch feature/ai-models, 2026-11-20: the user: "can we try
animating it now? I need to see it in action").

The body is environment/apprentice_ai.py's (the concept made 3D by TRELLIS.2, reduced, its colour baked onto a clean
layout: Art/Textures/apprentice_ai.png). Everything else is the code-built Apprentice's (apprentice.py): its skeleton,
every clip, the oar (all five steps), the bow lantern, the Hook, so the game drives it exactly as it drives that one.
Changed for this body:
  - the arm bones lie along its arms as it stands (an A-pose, the hands out at the hips' height), so the skin binds
    where the sleeves are; the clips bend the arms onto their targets every frame (kit.reach), so they still hold the
    oar and hang by the hips as before;
  - its own lantern and cord are cut off (the game's own lantern hangs at the other hip: it's the one the game hides
    on the boat's bow and lets gutter out);
  - its skin weights are set by where each part is, as the code-built cloak's are: the sleeves and hands to the arm
    bones along their length, the hood and mask to the Head, the hood's point to HoodTip, the cloak to the Body
    blending into the Hem (the skirt) below the waist."""
import os
import re
import runpy
import tempfile

import bmesh
import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ENV = os.path.join(HERE, "..", "environment", "apprentice_ai.py")

# Its arms as it stands: from the shoulder out and down to the wrist (the hand beyond). Bone names as apprentice.py's
# (its L is -x).
ARMS = {
    "L": ((-0.17, -0.07, 0.59), (-0.30, -0.10, 0.49), (-0.41, -0.11, 0.40)),
    "R": ((0.17, -0.07, 0.59), (0.30, -0.10, 0.49), (0.41, -0.11, 0.40)),
}
# Its own lantern (on its +x hip): cut off where it hangs (and isn't the red of the cloak).
LANTERN_BOX = ((0.16, 0.42), (-0.3, 0.08), (0.08, 0.46))
BODY_MATERIALS = ("Cloak", "CloakDark", "Mask", "MaskMark", "Ink")


def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def generated_body():
    """environment/apprentice_ai.py's body (it clears the scene as it imports: built first)."""
    module = runpy.run_path(ENV, init_globals={"kit": kit})
    return module["build"]()[0]


def rig_and_clips():
    """apprentice.py's skeleton, clips and parts, its arm bones laid along this body's arms."""
    src = open(os.path.join(HERE, "apprentice.py"), encoding="utf-8").read()
    for side, (s, e, w) in ARMS.items():
        line = f"SHOULDER_{side}, ELBOW_{side}, WRIST_{side} = {s}, {e}, {w}"
        src, n = re.subn(rf"^SHOULDER_{side}, ELBOW_{side}, WRIST_{side} = .*$", line, src, count=1, flags=re.M)
        assert n == 1, side
    path = os.path.join(tempfile.gettempdir(), "apprentice_gen_rig.py")
    with open(path, "w", encoding="utf-8") as f:
        f.write(src)
    module = runpy.run_path(path, init_globals={"kit": kit})
    armature, mesh = module["build"]()
    return armature, mesh


def cut_lantern(ob, img):
    """Its own lantern and cord off: what's in the box at its hip and isn't the cloak's red (by its baked colour)."""
    me = ob.data
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    uv = me.uv_layers.active.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uvl = bm.loops.layers.uv.active
    (x0, x1), (y0, y1), (z0, z1) = LANTERN_BOX
    doomed = []
    for f in bm.faces:
        c = f.calc_center_median()
        if not (x0 < c.x < x1 and y0 < c.y < y1 and z0 < c.z < z1):
            continue
        u, v = f.loops[0][uvl].uv
        r, g, b = px[min(h - 1, int(v * h)), min(w - 1, int(u * w)), :3]
        if r - max(g, b) < 0.18:  # (not the cloak's red: the lantern's metal and glass, the cord)
            doomed.append(f)
    bmesh.ops.delete(bm, geom=doomed, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(me)
    bm.free()
    print(f"[apprentice_gen] its own lantern cut off: {len(doomed)} faces")


def weights(ob):
    """Skin weights by where each part is (see the module's notes)."""
    me = ob.data
    co = np.array([v.co[:] for v in me.vertices])
    x, y, z = co[:, 0], co[:, 1], co[:, 2]
    groups = {name: ob.vertex_groups.new(name=name) for name in
              ("Body", "Hem", "Head", "HoodTip", "ArmL", "ForeL", "ArmR", "ForeR")}
    W = {name: np.zeros(len(co)) for name in groups}
    # The arms: out past the body's side, at the arms' height; along each, upper arm to forearm and hand.
    for side, (s, e, wr) in ARMS.items():
        s, e, wr = np.array(s), np.array(e), np.array(wr)
        sgn = np.sign(s[0])
        d = wr - s
        t = np.clip(((co - s) @ d) / (d @ d), -0.2, 1.4)
        out = smooth(0.13, 0.21, sgn * x) * smooth(0.28, 0.34, z) * (1 - smooth(0.64, 0.7, z))
        fore = smooth(0.42, 0.62, t)
        W["Arm" + side] += out * (1 - fore)
        W["Fore" + side] += out * fore
    arm = sum(W[k] for k in ("ArmL", "ForeL", "ArmR", "ForeR"))
    rest = 1 - arm
    # The head (the hood and the mask) above the shoulders; the hood's point (high and to the back) its own.
    head = smooth(0.63, 0.72, z)
    tip = smooth(0.98, 1.08, z) * smooth(0.0, 0.12, y)
    W["HoodTip"] = rest * head * tip
    W["Head"] = rest * head * (1 - tip)
    body = rest * (1 - head)
    # The cloak: the body above, blending into the skirt below the waist (as the code-built cloak's).
    hem = smooth(0.55, 0.1, z)
    W["Hem"] = body * hem
    W["Body"] = body * (1 - hem)
    for name, g in groups.items():
        for i in np.nonzero(W[name] > 0.001)[0]:
            g.add([int(i)], float(W[name][i]), "REPLACE")


def build():
    body = generated_body()
    body.name = "ApprenticeGenBody"
    cut_lantern(body, bpy.data.images["apprentice_ai"])  # (its colour, as baked and lifted)
    armature, mesh = rig_and_clips()
    # The code-built body off (its cloak, mask): the oar, the lantern and the Hook stay.
    bm = bmesh.new()
    bm.from_mesh(mesh.data)
    names = [m.name.split(".")[0] if m else "" for m in mesh.data.materials]
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if names[f.material_index] in BODY_MATERIALS], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(mesh.data)
    bm.free()
    # Its face tagged "Mask" (where the code-built mask was: the name the tests find its front by, MainSceneTests)
    import genrig
    genrig.tag(body, [("Mask_Painted", (0.0, -0.2, 0.85), 0.14)])
    # The generated body skinned into the same mesh (one skinned mesh, as the game expects).
    weights(body)
    kit.skin(body, armature)
    for o in bpy.context.scene.objects:
        o.select_set(False)
    body.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.join()
    print(f"[apprentice_gen] {sum(len(p.vertices) - 2 for p in mesh.data.polygons)} triangles, "
          f"{len(bpy.data.actions)} clips")
    return [armature, mesh]
