"""The Hold, That Would Not Let Go, the generated one (branch feature/ai-models, 2026-11-21): the concepts made in the
Gemini app (art/ai/the_hold: the face and arms of living stone; art/ai/the_hold_turned: turned inside out), made 3D by
TRELLIS.2 at 1536, game-ready by genmesh (Art/Textures/the_hold_gen.png, the_hold_turned_gen.png), rigged by genrig on
the code-built Hold's skeleton and every clip (the_hold.py).

The user's design (2026-11-21): the boulder (8 m, its face 4.6 m up) stands in the chamber's north wall before the way
out, hiding it; its arms tear out of its sides as the code-built one's do out of the wall (its shoulders slide along
the wall's normal: ShoulderL/R), knuckle down on the floor before it at rest. Dying, it crumbles back into the wall and
the tunnel behind it shows (the game: TheHoldWall). Both forms are in this one model on the one skeleton: the first
(the face, its hands) and, hidden till the turn, the second ("TurnedBody": the face sunk to a hollow and the great hand
out of it, the FaceHand bone's; a screaming head at each arm's end, the HeadL/HeadR bones'): the game shows it at the
scream. The arms' bones are moved to the new arms (inserted after the code-built skeleton is worked out, so the heads
and fingers derived from the hands follow); the fingers go with the hand (no grip shown)."""
import collections
import os

import numpy as np

import genmesh
import genrig
import kit

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
FIRST = os.path.join(REPO, "art", "ai", "the_hold", "trellis.glb")
TURNED = os.path.join(REPO, "art", "ai", "the_hold_turned", "trellis.glb")
TEXTURES = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures")

# Where its parts are (measured off the first form at 8 m, shifted 0.5 m back into the wall: x across, y depth (-y out
# of the wall), z up; -x its left).
HEIGHT, SHIFT = 8.0, (0.0, 0.5, 0.0)
BONES = {}
for s, side in ((-1, "L"), (1, "R")):
    shoulder, elbow, wrist, tip = (s * 2.9, -0.1, 3.5), (s * 3.2, -1.2, 2.3), (s * 3.3, -2.5, 0.9), (s * 3.3, -3.0, 0.4)
    BONES["Shoulder" + side] = ((s * 2.9, 0.4, 3.5), (s * 2.9, -0.2, 3.5), "Root")
    BONES["Arm" + side] = (shoulder, elbow, "Shoulder" + side)
    BONES["Fore" + side] = (elbow, wrist, "Arm" + side)
    # (pointing straight ahead and level, as the code-built hand bone does at rest: its clips key the hand's turn in the
    # world from that; along the new hand, every keyed turn came out up to half a turn wrong, the wrist torn into strips)
    BONES["Hand" + side] = (wrist, (wrist[0] - s * 0.08, wrist[1] - 0.48, wrist[2]), "Fore" + side)


# (the turn's heads are worked out from the code-built wrist: from the moved hands' instead, where the new heads are)
PATCHES = [(
    '    _J, _E0, _W0 = arm_rest(_side)\n'
    '    BONES["Head" + _side] = (tuple(_W0), tuple(_W0 + Vector((0, -0.5, 0))), "Fore" + _side)',
    '    _W0 = Vector(BONES["Hand" + _side][0])\n'
    '    BONES["Head" + _side] = (tuple(_W0), tuple(_W0 + Vector((0, -0.5, 0))), "Fore" + _side)',
)]


def segment_distance(co, a, b):
    a, b = np.array(a), np.array(b)
    d = b - a
    t = np.clip(((co - a) @ d) / (d @ d), 0, 1)
    return np.linalg.norm(co - (a + t[:, None] * d), axis=1)


def arm_region(side):
    """One arm and its hand: within 1 m of the arm itself (the boulder's rim, beside it, stays on the boulder), and all
    that lies on the floor before the boulder's side, out of reach of its rim (its fingers, spread on the floor: left on
    the boulder, they stretched from the floor to the hand as it rose, like glue)."""
    name = "L" if side < 0 else "R"
    def region(co):
        lower = np.minimum(segment_distance(co, *BONES["Fore" + name][:2]), segment_distance(co, *BONES["Hand" + name][:2]))
        upper = segment_distance(co, *BONES["Arm" + name][:2])
        # (the upper arm only what's out before the boulder: its rim, behind the shoulder, swung up with it as a sheet)
        return ((lower < 1.0) | ((upper < 0.6) & (co[:, 1] < -0.3))) & (co[:, 0] * side > 1.9)
    return region


ARMS = {"ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR", "HeadL", "HeadR"}


def tear(ob, armature):
    """Where it tears: made one surface when it was rebuilt (its arms fused to the boulder), the faces joining what
    moves apart stretched into long sheets as an arm swung up. Every clip is played through (four moments of each) and
    every face joining an arm to the boulder whose edge grows past three times its length, and by half a metre, is cut
    away, and each cut closed: the arms tear out of the stone, and nothing else is touched."""
    import bmesh
    import bpy
    me = ob.data
    rest = np.array([v.co[:] for v in me.vertices])
    edges = np.array([e.vertices[:] for e in me.edges])
    worst = np.zeros(len(edges))
    restlen = np.linalg.norm(rest[edges[:, 0]] - rest[edges[:, 1]], axis=1)
    scene = bpy.context.scene
    for action in bpy.data.actions:
        armature.animation_data.action = action
        a, b = (int(x) for x in action.frame_range)
        for f in sorted({a + (b - a) * k // 4 for k in range(1, 5)}):
            scene.frame_set(f)
            dg = bpy.context.evaluated_depsgraph_get()
            ev = ob.evaluated_get(dg)
            posed = ev.to_mesh()
            co = np.array([v.co[:] for v in posed.vertices])
            ev.to_mesh_clear()
            if len(co) != len(rest):
                continue
            length = np.linalg.norm(co[edges[:, 0]] - co[edges[:, 1]], axis=1)
            worst = np.maximum(worst, length - np.maximum(3 * restlen, restlen + 0.5))
    torn = {tuple(sorted(e)) for e, w in zip(edges.tolist(), worst) if w > 0}
    # (only where an arm meets the boulder: an arm's own bends, its elbow, stay whole)
    names = {g.index: g.name for g in ob.vertex_groups}
    def on_arm(v):
        best = max(v.groups, key=lambda g: g.weight, default=None)
        return best is not None and names[best.group] in ARMS
    arm = [on_arm(v) for v in me.vertices]
    bm = bmesh.new()
    bm.from_mesh(me)
    cut = [f for f in bm.faces if len({arm[v.index] for v in f.verts}) > 1
           and any(tuple(sorted((e.verts[0].index, e.verts[1].index))) in torn for e in f.edges)]
    bmesh.ops.delete(bm, geom=cut, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # (each cut closed: the arm's stump and the boulder's side both whole stone, nothing to see into)
    filled = bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=64)
    bmesh.ops.triangulate(bm, faces=filled["faces"])
    bm.to_mesh(me)
    bm.free()
    armature.animation_data.action = None
    scene.frame_set(1)
    print(f"[the_hold_gen] {ob.name}: {len(cut)} faces cut where it tears (of {len(me.polygons) + len(cut)})")


def bones_of(armature):
    return {b.name: (tuple(b.head_local), tuple(b.tail_local), b.parent.name if b.parent else None) for b in armature.data.bones}


def build():
    first = genmesh.game_ready(FIRST, os.path.join(TEXTURES, "the_hold_gen.png"), triangles=24000, height=HEIGHT,
                               material="TheHoldGen", voxel=0.02, shift=SHIFT)
    first.name = "TheHoldGenBody"
    arms = {"ArmL": arm_region(-1), "ArmR": arm_region(1)}
    armature, mesh = genrig.build(
        "the_hold.py", first, bones=BONES, patches=PATCHES,
        # (its fingertips: its swipes are found by its nails, TheHoldNail)
        tags=[("TheHoldNail_Painted", (-3.06, -2.6, 0.35), 0.45), ("TheHoldNail_Painted", (2.9, -2.55, 0.3), 0.45)],
        skin=["Root", "Face", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR"],
        forbid={("ArmL", "ForeL", "HandL"): lambda co: ~arms["ArmL"](co), ("ArmR", "ForeR", "HandR"): lambda co: ~arms["ArmR"](co),
                ("Face",): lambda co: (np.abs(co[:, 0]) > 2.0) | (co[:, 2] < 2.2) | arms["ArmL"](co) | arms["ArmR"](co),
                # (nor the boulder's bones the arms: shared, an arm rising left half of itself behind, a flat sheet)
                ("Root",): lambda co: arms["ArmL"](co) | arms["ArmR"](co)})
    # The second form: on the same skeleton, its own body (hidden till the turn).
    turned = genmesh.game_ready(TURNED, os.path.join(TEXTURES, "the_hold_turned_gen.png"), triangles=24000, height=HEIGHT,
                                material="TheHoldTurnedGen", voxel=0.02, shift=SHIFT)
    turned.name = "TurnedBody"
    bones = bones_of(armature)
    head_l, head_r = bones["HeadL"][0], bones["HeadR"][0]
    genrig.weights(turned, bones, ["Root", "ArmL", "ForeL", "ArmR", "ForeR"], {
        "FaceHand": lambda co: (np.abs(co[:, 0]) < 2.4) & (co[:, 1] < -0.6) & (co[:, 2] > 3.0),   # (the great hand, out of the hollow)
        "HeadL": lambda co: np.linalg.norm(co - np.array(head_l), axis=1) < 1.1,
        "HeadR": lambda co: np.linalg.norm(co - np.array(head_r), axis=1) < 1.1,
    }, None, {("ArmL", "ForeL"): lambda co: ~arms["ArmL"](co), ("ArmR", "ForeR"): lambda co: ~arms["ArmR"](co),
              ("Root",): lambda co: arms["ArmL"](co) | arms["ArmR"](co)})
    # (what its turned blows are found by: each head's pale face, HoldKept_Breathe, smeared to its forearm's stone,
    # HoldWall_Breathe; the great hand's nails, TheHoldNail, to its palm, HoldKept_Breathe)
    genrig.tag(turned, [("HoldKept_Breathe_Painted", head_l, 0.9), ("HoldKept_Breathe_Painted", head_r, 0.9),
                        ("HoldWall_Breathe_Painted", (-3.25, -1.9, 1.5), 0.45), ("HoldWall_Breathe_Painted", (3.25, -1.9, 1.5), 0.45),
                        ("TheHoldNail_Painted", (-0.6, -1.8, 5.0), 2.2), ("HoldKept_Breathe_Painted", (0.0, -1.0, 4.6), 0.7)])
    kit.skin(turned, armature)
    tear(mesh, armature)
    tear(turned, armature)
    return [armature, mesh, turned]
