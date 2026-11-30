"""The townsfolk's skeleton (the friendly dead of the Hub: the Merchant, the Nailwright, the Lamplighter), 2026-11-21:
a standing figure's bones and a few clips, for a generated body to be rigged on (genrig: each character's
<name>_gen.py sets the joints below where its body has them, and which business it has, before the clips are worked
out). On its own it builds only the bones and a token mesh: the body is always the generated one.

Joints are constants (front -Y, -X its left, origin at the feet): HIP, CHEST, NECK, HEAD_TOP (heights on the middle);
SH, EL, WR, TIP (shoulders, elbows, wrists, fingertips: {-1: left, 1: right}); LEG_TOP, KNEE, ANKLE, TOE (likewise). A
figure in the concepts' A-pose: its arms out from its sides at rest, so every clip lowers them first (RELAX).

Clips (30 fps):
  Idle (4 s loop): standing, a slow breath, the weight shifting, a look round and back.
  Talk (3 s loop): speaking to you: the head nodding, the right hand turning as it talks, a shrug.
  Bow (1.6 s): a small bow of the head and shoulders.
  Work (3 s loop): its business, by WORK:
    "hammer": the great right arm raised high and brought down on the anvil, twice, the body heaving after it.
    "light": the right arm (its lighting pole: the Prop bone, in the right hand) reaching up high to a lamp, held,
      lowered; the head looking up after it.
    "rummage": turning to the drawers on its back, both hands reaching back over its shoulders, rummaging, a find held
      up before it.

How it's animated (the Laden's way: see laden.py): each bone keyed on its own timing (kit.bake: tracks), the body
leading (hips, spine, chest), the head a few frames late, the arms after; the skirt (Hem) swings after the hips. Rotations
are about world axes at each bone's head (+X leans an upright bone forward); an arm hanging out to its side is lowered
by turning it about Y (the left arm by -Y, the right by +Y: mirrored)."""
import bmesh

M, part = kit.M, kit.part  # `kit` is injected by build_model.py

HIP = 0.95
CHEST = 1.25
NECK = 1.5
HEAD_TOP = 1.75
SH = {-1: (-0.2, 0.0, 1.45), 1: (0.2, 0.0, 1.45)}
EL = {-1: (-0.4, 0.0, 1.2), 1: (0.4, 0.0, 1.2)}
WR = {-1: (-0.52, 0.0, 0.98), 1: (0.52, 0.0, 0.98)}
TIP = {-1: (-0.58, -0.02, 0.85), 1: (0.58, -0.02, 0.85)}
LEG_TOP = {-1: (-0.1, 0.0, 0.92), 1: (0.1, 0.0, 0.92)}
KNEE = {-1: (-0.11, -0.02, 0.5), 1: (0.11, -0.02, 0.5)}
ANKLE = {-1: (-0.11, 0.0, 0.08), 1: (0.11, 0.0, 0.08)}
TOE = {-1: (-0.11, -0.14, 0.02), 1: (0.11, -0.14, 0.02)}
RELAX = 35       # how far the arms come down from the concept's A-pose to hang at its sides (degrees)
WORK = "hammer"  # its business: "hammer", "light", "rummage"
SKELETON_ONLY = True  # (not exported on its own: build_model.py)

BONES = {
    "Root": ((0, 0, 0), (0, 0, 0.3), None),
    "Hips": ((0, 0, HIP), (0, 0, HIP + 0.12), "Root"),
    "Spine": ((0, 0, HIP), (0, 0, CHEST), "Hips"),
    "Chest": ((0, 0, CHEST), (0, 0, NECK), "Spine"),
    "Head": ((0, 0, NECK), (0, 0, HEAD_TOP), "Chest"),
    "Hem": ((0, 0, HIP), (0, 0, 0.1), "Hips"),     # a skirt's or a long coat's fall, from the hips: swung after them
}
for _s, _side in ((-1, "L"), (1, "R")):
    BONES["Arm" + _side] = (SH[_s], EL[_s], "Chest")
    BONES["Fore" + _side] = (EL[_s], WR[_s], "Arm" + _side)
    BONES["Hand" + _side] = (WR[_s], TIP[_s], "Fore" + _side)
    BONES["Leg" + _side] = (LEG_TOP[_s], KNEE[_s], "Hips")
    BONES["Shin" + _side] = (KNEE[_s], ANKLE[_s], "Leg" + _side)
    BONES["Foot" + _side] = (ANKLE[_s], TOE[_s], "Shin" + _side)
BONES["Prop"] = (WR[1], (WR[1][0], WR[1][1] - 0.02, WR[1][2] + 0.5), "HandR")  # what the right hand holds (a lighting pole)


def arm(side, rot):
    """An arm's rotation (lowering it by RELAX first), mirrored for the right: (pitch forward, out/in, twist)."""
    x, y, z = rot
    return (x, side * (RELAX - y), side * z)


def track(points):
    return [(f, v) for f, v in points]


def clip(length, tracks, periodic):
    return ("LINEAR", kit.bake(tracks, length, periodic))


def hang(side, pitch=0, out=0, bend=8):
    """An arm hanging relaxed (its elbow a little bent)."""
    return arm(side, (pitch, -out, 0)), (bend, 0, 0)


# ---------------------------------------------------------------- the clips

def idle():
    t = {
        "Hips": [(1, ((0, 0, 0), (0, 0, 0))), (40, ((0, 1.5, 0), (0.012, 0, 0))), (80, ((0, -1.5, 0), (-0.012, 0, 0))), (120, ((0, 0, 0), (0, 0, 0)))],
        "Spine": [(1, (0, 0, 0)), (30, (1.5, 0, 0)), (60, (0, 0, 0)), (90, (1.5, 0, 0))],
        "Chest": [(5, (0, 0, 0)), (35, (1.5, 0, 0)), (65, (0, 0, 0)), (95, (1.5, 0, 0))],
        "Head": [(10, (0, 0, 0)), (50, (-2, 0, 18)), (62, (-2, 0, 18)), (85, (2, 0, -6)), (110, (0, 0, 0))],
        "Hem": [(1, (0, 0, 0)), (45, (0, -1.5, 0)), (85, (0, 1.5, 0))],
    }
    for s, side in ((-1, "L"), (1, "R")):
        a, f = hang(s)
        a2, f2 = hang(s, pitch=3, out=2, bend=12)
        t["Arm" + side] = [(1, a), (50 + 10 * s, a2), (110, a)]
        t["Fore" + side] = [(1, f), (55 + 10 * s, f2), (112, f)]
    return clip(120, t, True)


def talk():
    a, f = hang(-1)
    t = {
        "Spine": [(1, (0, 0, 0)), (30, (2, 0, 4)), (60, (0, 0, -3)), (90, (0, 0, 0))],
        "Chest": [(4, (0, 0, 0)), (34, (2, 0, 4)), (64, (0, 0, -3))],
        "Head": [(1, (0, 0, 0)), (12, (8, 0, 0)), (22, (-2, 0, 0)), (40, (6, 0, 6)), (52, (-3, 0, 6)), (70, (5, 0, -4)), (82, (0, 0, 0))],
        "ArmL": [(1, a), (45, arm(-1, (4, -3, 0))), (90, a)],
        "ForeL": [(1, f), (45, (14, 0, 0)), (90, f)],
        # (the right hand talking: raised before it, turning palm up, falling, raised again)
        "ArmR": [(1, arm(1, (30, 10, 0))), (20, arm(1, (40, 18, 0))), (45, arm(1, (26, 8, 0))), (70, arm(1, (44, 20, 0)))],
        "ForeR": [(3, (50, 0, 0)), (23, (65, 0, 20)), (48, (40, 0, -5)), (73, (70, 0, 25))],
        "HandR": [(6, (0, 0, 0)), (26, (-15, 0, 30)), (51, (10, 0, 0)), (76, (-20, 0, 35))],
        "Hem": [(1, (0, 0, 0)), (40, (0, 0, 3)), (70, (0, 0, -2))],
    }
    return clip(90, t, True)


def bow():
    t = {
        "Spine": [(1, (0, 0, 0)), (16, (14, 0, 0)), (30, (16, 0, 0)), (46, (0, 0, 0))],
        "Chest": [(3, (0, 0, 0)), (18, (10, 0, 0)), (32, (11, 0, 0)), (47, (0, 0, 0))],
        "Head": [(5, (0, 0, 0)), (21, (18, 0, 0)), (33, (20, 0, 0)), (48, (0, 0, 0))],
        "Hem": [(1, (0, 0, 0)), (20, (-4, 0, 0)), (40, (2, 0, 0)), (48, (0, 0, 0))],
    }
    for s, side in ((-1, "L"), (1, "R")):
        a, f = hang(s)
        t["Arm" + side] = [(1, a), (20, arm(s, (14, 0, 0))), (46, a)]
        t["Fore" + side] = [(1, f), (22, (20, 0, 0)), (47, f)]
    return clip(48, t, False)


def work_hammer():
    # Twice: the great right arm hauled up high behind the head (a gathering), brought down hard before her (the anvil,
    # about waist high, a little to her right), a jolt as it lands, lifted for the next. The body heaves after the arm.
    up, down = arm(1, (-40, 95, 0)), arm(1, (55, 30, 0))
    t = {
        "Hips": [(1, ((0, 0, 0), (0, 0, 0))), (18, ((0, 0, -6), (0, 0.02, 0))), (26, ((0, 0, 4), (0, -0.02, -0.03))), (30, ((0, 0, 2), (0, -0.01, -0.02))),
                 (63, ((0, 0, -6), (0, 0.02, 0))), (71, ((0, 0, 4), (0, -0.02, -0.03))), (90, ((0, 0, 0), (0, 0, 0)))],
        "Spine": [(1, (0, 0, 0)), (18, (-8, 0, -10)), (26, (14, 0, 8)), (32, (10, 0, 5)), (63, (-8, 0, -10)), (71, (14, 0, 8)), (90, (0, 0, 0))],
        "Chest": [(3, (0, 0, 0)), (19, (-6, 0, -8)), (27, (10, 0, 6)), (64, (-6, 0, -8)), (72, (10, 0, 6)), (90, (0, 0, 0))],
        "Head": [(6, (0, 0, 0)), (21, (-6, 0, 6)), (28, (12, 0, -2)), (66, (-6, 0, 6)), (73, (12, 0, -2)), (90, (0, 0, 0))],
        "ArmR": [(1, arm(1, (10, 15, 0))), (19, up), (25, down), (27, arm(1, (60, 28, 0))), (40, arm(1, (40, 30, 0))),
                 (64, up), (70, down), (72, arm(1, (60, 28, 0))), (90, arm(1, (10, 15, 0)))],
        "ForeR": [(2, (20, 0, 0)), (20, (70, 0, 0)), (25, (10, 0, 0)), (28, (14, 0, 0)), (41, (30, 0, 0)), (65, (70, 0, 0)), (70, (10, 0, 0)), (73, (14, 0, 0)), (90, (20, 0, 0))],
        "ArmL": [(1, arm(-1, (20, 10, 0))), (25, arm(-1, (35, 18, 0))), (45, arm(-1, (20, 10, 0))), (70, arm(-1, (35, 18, 0))), (90, arm(-1, (20, 10, 0)))],
        "ForeL": [(1, (40, 0, 0)), (45, (50, 0, 0)), (90, (40, 0, 0))],
        "Hem": [(1, (0, 0, 0)), (22, (-3, 0, -2)), (30, (5, 0, 3)), (40, (-2, 0, 0)), (67, (-3, 0, -2)), (75, (5, 0, 3)), (90, (0, 0, 0))],
    }
    return clip(90, t, True)


def work_light():
    # The pole raised: the right arm swinging up and forward till the hand is high above the head (the pole's hook at
    # a lamp), held there a while (a little fiddling: the wrist turning), then lowered; the head looks up after it.
    t = {
        "Spine": [(1, (0, 0, 0)), (24, (-6, 0, 0)), (60, (-6, 0, 0)), (84, (0, 0, 0))],
        "Chest": [(3, (0, 0, 0)), (26, (-8, 0, 0)), (62, (-8, 0, 0)), (86, (0, 0, 0))],
        "Head": [(6, (0, 0, 0)), (30, (-28, 0, 0)), (58, (-28, 0, 4)), (88, (0, 0, 0))],
        "ArmR": [(1, arm(1, (20, 8, 0))), (24, arm(1, (-20, 120, 0))), (60, arm(1, (-22, 122, 0))), (84, arm(1, (20, 8, 0)))],
        "ForeR": [(1, (30, 0, 0)), (26, (5, 0, 0)), (60, (5, 0, 0)), (86, (30, 0, 0))],
        "HandR": [(26, (0, 0, 0)), (36, (0, 0, 25)), (46, (0, 0, -15)), (56, (0, 0, 10)), (66, (0, 0, 0))],
        "ArmL": [(1, arm(-1, (5, 5, 0))), (30, arm(-1, (10, 12, 0))), (60, arm(-1, (10, 12, 0))), (88, arm(-1, (5, 5, 0)))],
        "ForeL": [(1, (15, 0, 0)), (30, (25, 0, 0)), (88, (15, 0, 0))],
        "Hem": [(1, (0, 0, 0)), (28, (2, 0, 0)), (62, (2, 0, 0)), (90, (0, 0, 0))],
    }
    return clip(90, t, True)


def work_rummage():
    # A look back over her shoulder, both hands up behind her into the drawers on her back, rummaging (the hands
    # bobbing, the head cocked), then a find brought round and held up before her eyes, admired, put away.
    t = {
        "Spine": [(1, (0, 0, 0)), (16, (6, 0, -18)), (50, (6, 0, -16)), (66, (-4, 0, 0)), (84, (0, 0, 0))],
        "Chest": [(3, (0, 0, 0)), (18, (4, 0, -14)), (52, (4, 0, -12)), (68, (-4, 0, 0)), (86, (0, 0, 0))],
        "Head": [(6, (0, 0, 0)), (20, (-6, 0, -40)), (30, (0, 6, -42)), (40, (-4, -6, -38)), (54, (-6, 0, -30)), (70, (10, 0, 0)), (80, (6, 0, 8)), (88, (0, 0, 0))],
        "ArmR": [(1, arm(1, (10, 10, 0))), (18, arm(1, (-60, 100, 0))), (28, arm(1, (-66, 104, 0))), (38, arm(1, (-58, 98, 0))), (50, arm(1, (-62, 102, 0))),
                 (66, arm(1, (50, 40, 0))), (80, arm(1, (48, 38, 0))), (90, arm(1, (10, 10, 0)))],
        "ForeR": [(1, (20, 0, 0)), (18, (110, 0, 0)), (28, (100, 0, 0)), (38, (115, 0, 0)), (50, (105, 0, 0)), (66, (90, 0, 0)), (80, (95, 0, 0)), (90, (20, 0, 0))],
        "ArmL": [(1, arm(-1, (10, 10, 0))), (20, arm(-1, (-55, 95, 0))), (32, arm(-1, (-60, 100, 0))), (44, arm(-1, (-52, 94, 0))), (56, arm(-1, (10, 10, 0))), (90, arm(-1, (10, 10, 0)))],
        "ForeL": [(1, (20, 0, 0)), (20, (100, 0, 0)), (32, (110, 0, 0)), (44, (100, 0, 0)), (58, (20, 0, 0)), (90, (20, 0, 0))],
        "Hem": [(1, (0, 0, 0)), (20, (0, 0, -6)), (52, (0, 0, -5)), (70, (0, 0, 3)), (90, (0, 0, 0))],
    }
    return clip(90, t, True)


ACTIONS = {"Idle": idle(), "Talk": talk(), "Bow": bow(),
           "Work": {"hammer": work_hammer, "light": work_light, "rummage": work_rummage}[WORK]()}


def build():
    """Only the bones and a token body (a generated body is always joined to it: genrig)."""
    token = part("Token", kit.cube(), kit.mat("TownsfolkToken", "#808080"), M((0, 0, HIP), scale=(0.05, 0.05, 0.05)), group="Hips")
    mesh = kit.join([token], "Townsfolk")
    armature = kit.rig("TownsfolkRig", BONES)
    kit.skin(mesh, armature)
    kit.animate(armature, ACTIONS)
    return [armature, mesh]
