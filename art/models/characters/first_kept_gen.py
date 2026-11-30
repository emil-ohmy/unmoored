"""The First of the Kept, the generated one (branch feature/ai-models, 2026-11-23): the Hold's Boss (in place of the
Hold, That Would Not Let Go: shelved). The concept made in the Gemini app (art/ai/first_kept), made 3D by TRELLIS.2 at
1536 (tools/ai-model.sh mesh first_kept 1536), game-ready by genmesh (Art/Textures/first_kept_gen.png), rigged by genrig
on the Kept's own skeleton and clips (kept.py: it is a Kept, the first, grown huge from all those clinging to it).

Rigged at the Kept's size, then scaled up (genrig.scale_up) to SIZE: the Kept's clips key where its wrists go, how far
its feet step and its hips lunge, in metres for a 1.1 m creature. Rigged at 5 m (the first try), every one of them fell
inside the body: the raised arm of the windup at its chest, the swipe's reach a stretched strand, the recovery tipping
it over. Measured at 5 m (the constants below), set at RIG, built, then made SIZE tall.

So it moves as its kin do: hunched, its claws all but dragging; Emerge is its tearing free of the wall it was pressed
into (phase two); Death its buckling and melting into the floor. Its blows: the Kept's Swipe (the right arm, from high
on its right down across); its mirror, the Backhand (the left arm: BackWindup, Backhand, BackRecover); and its own
Slam (SlamWindup, Slam, SlamRecover: both arms lifted high over its head and brought down on the floor in front, where
they stay a moment). Kept from the code-built Kept: its eyes' glow (moved into the face), the tar strands (hidden but in
Emerge). Its fingertips are tagged "KeptClaw" and its palms "KeptPalm" (its swipes: Swoosh, as the Kept's); its lantern
goes with its hips."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "first_kept", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "first_kept_gen.png")

MEASURED = 5.0   # (the height its joints were measured at)
RIG = 1.2        # rigged at: the Kept's size (1.12 m), so its clips fit
SIZE = 3.6       # in the game (the user, 2026-11-23: smaller than the first try's 5 m)
F = RIG / MEASURED


def at(x, y, z):
    return (x * F, y * F, z * F)


def sides(x, y, z):
    return {-1: at(-x, y, z), 1: at(x, y, z)}


# Where its joints are (measured off the mesh at 5 m: front x, depth y (-y its front), height z).
LANTERN = at(0.6, -0.32, 1.9)
EYES = at(0.0, -1.3, 3.96)
CONSTANTS = {
    "SH": sides(0.92, -0.1, 3.58),
    "EL": sides(1.54, -0.15, 2.61),
    "WR": sides(1.6, -0.2, 1.42),
    "KN": sides(1.6, -0.25, 0.77),
    "HIP": sides(0.54, 0.05, 2.2),
    "KNEE": sides(0.62, -0.1, 1.1),
    "ANK": sides(0.62, 0.0, 0.34),
    "TOE": sides(0.62, -0.49, 0.1),
    "EYE": sides(0.35, -1.3, 3.96),
    "TAR": {"TarHead": (at(0, -0.9, 4.3), "Head"), "TarBack": (at(0, 0.6, 3.2), "Chest"),
            "TarL": (at(-1.6, -0.2, 0.9), "HandL"), "TarR": (at(1.6, -0.2, 0.9), "HandR")},
}
BONES = {
    "Hips": (at(0, 0.1, 2.1), at(0, 0.1, 2.5), "Root"),
    "Spine": (at(0, 0.1, 2.3), at(0, 0.0, 3.0), "Hips"),
    "Chest": (at(0, 0.0, 3.0), at(0, -0.2, 3.55), "Spine"),
    "Head": (at(0, -0.3, 3.45), at(0, -1.1, 4.6), "Chest"),
    "Eyes": (at(0, -1.25, 3.96), at(0, -1.5, 3.96), "Head"),
}
# (the Kept's windup lifts its claw high over its head: on this body, its shoulders massive and grown into its chest,
# that tore the armpit open into a web; lifted to the height of its head instead, out to its side)
CONSTANTS["RAISED_TGT"] = (0.5, 0.02, 1.12)
LOWER_WINDUP = (
    "(17, g(0.44, -0.02, 1.0)), (24, g(0.41, 0.21, 1.36)),\n             (26, g(0.405, 0.205, 1.35))",
    "(17, g(0.46, -0.1, 0.86)), (24, g(0.5, 0.02, 1.12)),\n             (26, g(0.495, 0.025, 1.11))",
)

# Its own blows, added to the Kept's clips (in the Kept's space: at RIG). Every clip's tracks are kept as it's made,
# so the Swipe can be mirrored onto the left arm.
RECORD = (
    "ACTIONS = {}\n",
    "ACTIONS = {}\n"
    "TRACKS = {}\n"
    "_clip = clip\n"
    "\n"
    "\n"
    "def clip(name, length, tracks, *rest, **named):\n"
    "    TRACKS[name] = (length, tracks, rest, named)\n"
    "    return _clip(name, length, tracks, *rest, **named)\n",
)
BLOWS = '''

# ---------------------------------------------------------------- the First of the Kept's own (first_kept_gen.py)

_LIMBS = ("Arm", "Fore", "Hand", "Leg", "Shin", "Foot", "Tgt", "Ik", "Pole", "Step")
_PLACES = ("Tgt", "Pole", "Step")


def _other_side(track):
    if track[-1:] in "LR" and track[:-1] in _LIMBS:
        return track[:-1] + ("R" if track[-1] == "L" else "L")
    return track


def _mirrored(track, value):
    """A key mirrored left for right: places across (x), turns about the forward and up axes reversed."""
    if track.startswith(("Ik", "Melt", "EyesUp", "Tar")):
        return value
    if isinstance(value[0], (tuple, list)):
        r, o = value
        if track.startswith(_PLACES):
            return (tuple(r), (-o[0], o[1], o[2]))
        return ((r[0], -r[1], -r[2]), (-o[0], o[1], o[2]))
    return (value[0], -value[1], -value[2])


def mirror(tracks):
    return {_other_side(t): [(f, _mirrored(_other_side(t), v)) for f, v in ks] for t, ks in tracks.items()}


# The Backhand: the Swipe on the other side (the left arm, high on its left and down across to its right).
for _src, _dst in (("Windup", "BackWindup"), ("Swipe", "Backhand"), ("Recover", "BackRecover")):
    _n, _tracks, _rest, _named = TRACKS[_src]
    ACTIONS[_dst] = _clip(_dst, _n, mirror(_tracks), *_rest, **_named)


def both(right, track, *frames):
    """A track for both arms: `frames` [(frame, value)] for the right, mirrored for the left."""
    return {track + "R": list(frames), track + "L": [(f, _mirrored(track + "L", v)) for f, v in frames]} if right else {}


# The Slam: it gathers itself (a dip), rears up and lifts both arms high over its head, the claws spread back, the head
# still on you under them; a tremble at the top; then it throws itself forward and brings both down on the floor in
# front (the blow at frame 6.5), the left foot stamping forward; they stay there a moment, stuck (your opening), then it
# drags them back and rises into its hunch.
LIFTED_HIPS = ((-8, 0, 0), (0, 0.05, 0.04))
SLAMMED_HIPS = ((12, 0, 0), (0, -0.15, -0.09))
LIFTED = (0.26, -0.05, 1.16)
SLAMMED = (0.17, -0.6, 0.07)
BRACED = g(-0.01, 0.05, 0)
STAMPED = g(-0.01, -0.12, 0)

ACTIONS["SlamWindup"] = clip("SlamWindup", 33, keys(held(HUNCH, 1), {
    "Hips": [(6, ((5, 0, 0), (0, -0.02, -0.04))), (20, ((-6, 0, 0), (0, 0.04, 0.03))), (30, LIFTED_HIPS), (34, LIFTED_HIPS)],
    "Spine": [(7, (6, 0, 0)), (21, (-10, 0, 0)), (31, (-13, 0, 0)), (34, (-12, 0, 0))],
    "Chest": [(8, (6, 0, 0)), (22, (-14, 0, 0)), (32, (-18, 0, 0)), (34, (-17, 0, 0))],
    "Head": [(10, (8, 0, 0)), (24, (-2, 0, 0)), (34, (8, 0, 0))],
    "Eyes": [(1, Z), (34, Z)],
    "StepL": [(1, g(0, 0, 0)), (12, g(-0.01, 0.03, 0.04)), (16, BRACED), (34, BRACED)],
    "StepR": [(1, g(0, 0, 0)), (34, g(0, 0, 0))],
}, both(True, "Tgt", (1, g(*WRIST_R)), (8, g(0.34, -0.3, 0.3)), (20, g(0.32, -0.2, 0.9)), (28, g(0.265, -0.04, 1.14)),
        (30, g(*LIFTED)), (31, g(0.262, -0.054, 1.15)), (32, g(0.255, -0.044, 1.17)), (33, g(0.262, -0.05, 1.155)), (34, g(*LIFTED))),
   both(True, "Ik", (1, w(0)), (10, w(1)), (34, w(1))),
   both(True, "Pole", (1, g(1, 0.4, -0.1)), (20, g(1, 0.3, 0.3)), (34, g(1, 0.2, 0.5))),
   both(True, "Hand", (10, (-6, 0, 0)), (24, (-30, 0, 0)), (34, (-40, 0, 0)))))

ACTIONS["Slam"] = clip("Slam", 12, keys({
    "Root": [(1, Z)],
    "Hips": [(1, LIFTED_HIPS), (4, ((4, 0, 0), (0, -0.06, 0.0))), (6.5, SLAMMED_HIPS), (9, ((14, 0, 0), (0, -0.16, -0.1))),
             (13, SLAMMED_HIPS)],
    "Spine": [(1, (-12, 0, 0)), (4, (2, 0, 0)), (6.5, (13, 0, 0)), (9, (15, 0, 0)), (13, (13, 0, 0))],
    "Chest": [(1, (-17, 0, 0)), (3, (-14, 0, 0)), (5, (6, 0, 0)), (7, (17, 0, 0)), (9, (20, 0, 0)), (13, (17, 0, 0))],
    "Head": [(1, (8, 0, 0)), (5, (-4, 0, 0)), (8, (-14, 0, 0)), (13, (-10, 0, 0))],
    "Eyes": [(1, Z)],
    "StepL": [(1, BRACED), (3, g(-0.01, -0.02, 0.04)), (6.5, STAMPED), (13, STAMPED)],
    "StepR": [(1, g(0, 0, 0)), (13, g(0, 0, 0))],
}, both(True, "Tgt", (1, g(*LIFTED)), (3, g(0.28, -0.25, 1.08)), (5, g(0.22, -0.56, 0.62)), (6.5, g(*SLAMMED)), (13, g(*SLAMMED))),
   both(True, "Ik", (1, w(1)), (13, w(1))),
   both(True, "Pole", (1, g(1, 0.2, 0.5)), (6.5, g(1, 0.3, 0.6)), (13, g(1, 0.3, 0.6))),
   both(True, "Hand", (1, (-40, 0, 0)), (4, (-10, 0, 0)), (6.5, (16, 0, 0)), (8, (-8, 0, 0)), (13, (-8, 0, 0)))))

ACTIONS["SlamRecover"] = clip("SlamRecover", 30, keys(held(HUNCH, 31), {
    "Hips": [(1, SLAMMED_HIPS), (10, ((13, 0, 0), (0, -0.15, -0.1))), (18, ((4, 0, 0), (0, -0.06, -0.02))),
             (25, ((-2, 0, 0), (0, 0.0, 0.01)))],
    "Spine": [(1, (13, 0, 0)), (11, (14, 0, 0)), (19, (4, 0, 0)), (26, (-1, 0, 0))],
    "Chest": [(1, (17, 0, 0)), (12, (19, 0, 0)), (20, (5, 0, 0)), (27, (-2, 0, 0))],
    "Head": [(1, (-10, 0, 0)), (8, (-6, 4, 0)), (16, (6, -3, 0)), (24, (2, 0, 0))],
    "Eyes": [(1, Z)],
    "TgtR": [(1, g(*SLAMMED)), (11, g(*SLAMMED)), (18, g(0.3, -0.38, 0.2)), (31, g(*WRIST_R))],
    "TgtL": [(1, g(-SLAMMED[0], SLAMMED[1], SLAMMED[2])), (13, g(-SLAMMED[0], SLAMMED[1], SLAMMED[2])),
             (20, g(-0.3, -0.36, 0.2)), (31, g(*WRIST_L))],
    "IkR": [(1, w(1)), (18, w(1)), (28, w(0))],
    "IkL": [(1, w(1)), (20, w(1)), (29, w(0))],
    "PoleR": [(1, g(1, 0.3, 0.6)), (31, g(1, 0.4, -0.1))],
    "PoleL": [(1, g(-1, 0.3, 0.6)), (31, g(-1, 0.4, -0.1))],
    "HandR": [(1, (-8, 0, 0)), (12, (-8, 0, 0)), (20, (10, 0, 0))],
    "HandL": [(1, (-8, 0, 0)), (14, (-8, 0, 0)), (22, (10, 0, 0))],
    "StepL": [(1, STAMPED), (20, STAMPED), (23, g(-0.01, -0.05, 0.04)), (26, g(0, 0, 0))],
    "StepR": [(1, g(0, 0, 0)), (31, g(0, 0, 0))],
}))


def melt_keys(armature):'''
BLOWS_AT = ("\n\ndef melt_keys(armature):", BLOWS)


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=24000, height=RIG, material="FirstKeptGen", voxel=0.02 * F)
    body.name = "FirstKeptGenBody"
    tags = []
    for s in (-1, 1):
        tags += [("KeptClaw_Painted", at(s * 1.6, -0.3, 0.4), 0.35 * F), ("KeptPalm_Painted", at(s * 1.6, -0.2, 1.0), 0.25 * F)]
    skin = ["Hips", "Spine", "Chest", "Head"] + [b + s for s in "LR" for b in ("Arm", "Fore", "Hand", "Leg", "Shin", "Foot")]
    armature, mesh = genrig.build(
        "kept.py", body, bones=BONES, constants=CONSTANTS, patches=[RECORD, LOWER_WINDUP, BLOWS_AT],
        keep_bones=("TarHead", "TarBack", "TarL", "TarR"),
        keep_materials=("KeptEye_Glow",),
        moves={"KeptEye_Glow": (EYES, 1.0)},   # (its eyes already where EYE puts them: scaled, they spread off its face)
        tags=tags, skin=skin,
        pins={"Hips": (LANTERN, 0.3 * F)},   # (its lantern at its right hip, beside the forearm)
        # (its body, and the clinging Kept on it, kept off its arms; its legs off its body above the hips). The upper arm
        # takes only the arm itself, out beyond the shoulder: the hump over it, the Kept on its back and its shoulders'
        # tops stay with the chest (nearer the upper arm's bone than the chest's, they went with it: lifted, the whole
        # hump swung up off the body in sheets)
        forbid={("Arm",): lambda co: (abs(co[:, 0]) < 1.25 * F) | (co[:, 2] > 3.7 * F),
                ("Fore", "Hand"): lambda co: (abs(co[:, 0]) < 1.15 * F) | (co[:, 2] > 2.8 * F),
                ("Leg", "Shin", "Foot"): lambda co: co[:, 2] > 2.3 * F})
    # (its arms hang against its sides: rebuilt fused to them, and to its chest well below the shoulder)
    genrig.part(mesh, armpit=lambda c: c.z < 3.3 * F)
    genrig.scale_up(armature, [mesh], SIZE / RIG)
    return [armature, mesh]
