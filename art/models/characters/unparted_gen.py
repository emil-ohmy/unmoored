"""The Unparted (the husband, who carries his wife), the generated one (branch feature/ai-models, 2026-11-21): the
concept made in the Gemini app (art/ai/unparted: the pair together for the look, then him alone), made 3D by TRELLIS.2
(tools/ai-model.sh mesh unparted), game-ready by genmesh (Art/Textures/unparted_gen.png), rigged by genrig on the
code-built Unparted's skeleton and every clip (unparted.py).

At the code-built one's height (2 m to his hat's crown). His joints are replaced with where the new body's are (the
shoulders, elbows, hands, the ribbon's wrist) before the clips are worked out: he knuckle-walks on his long arms as the
code-built one does (his hands keyed where they're planted: kit.reach). He has legs under his coat's tails, which the
code-built one hadn't (its robe dragged on the floor): they go with that robe's bone (Hem, kept on the floor). His
wife rides on his back (the Back bone, at the hollow worn there: a model of her own, unparted_fast). His fingertips are
tagged "HoldClaw" (right) and "Claw" (left), his palms "SouredGrey" (his sweep's and slam's swipes: Swoosh on ForeR
and ForeL); the ribbon's loose end goes with his forearm; his belt lantern takes the code-built one's glow."""
import os

import genmesh
import numpy as np
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "unparted", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "unparted_gen.png")

# Where his parts are (measured off the mesh at 2 m: front x, depth y (-y his front), height z; -x his left).
LANTERN = (0.12, -0.12, 0.83)
CONSTANTS = {
    "SHOULDER_Z": 1.6,
    "SHOULDER": {-1: (-0.42, -0.17, 1.6), 1: (0.38, -0.17, 1.6)},
    "ELBOW": {-1: (-0.58, -0.12, 1.06), 1: (0.46, -0.12, 1.06)},
    "HAND": {-1: (-0.6, -0.28, 0.33), 1: (0.36, -0.28, 0.33)},
    "WRIST": (0.41, -0.17, 0.62),
    "LANTERN_HOOK": (0.12, -0.12, 0.98),
    "LANTERN_FOOT": (0.12, -0.12, 0.7),
    "CHEST_HEAD": (0, 0.0, 1.25),
    "FLOOR_HAND": 0.3,
}
# (his arms are shorter for his height than the code-built one's: his knuckles are planted nearer before him)
PATCHES = [("PLANT = {-1: (-0.46, -1.0, FLOOR_HAND), 1: (0.46, -1.0, FLOOR_HAND)}",
            "PLANT = {-1: (-0.5, -0.5, FLOOR_HAND), 1: (0.4, -0.5, FLOOR_HAND)}")]
BONES = {
    "Pivot": ((0, 0.05, 0.9), (0, 0.05, 1.0), "Root"),
    "Spine": ((0, 0.05, 0.85), (0, -0.17, 1.6), "Pivot"),
    "Head": ((0, -0.26, 1.45), (0, -0.5, 1.78), "Chest"),
    "Back": ((0, 0.22, 1.62), (0, 0.22, 1.72), "Chest"),
    "Hem": ((0, 0.08, 0.9), (0, 0.08, 0.05), "Root"),
}


def segment_distance(co, a, b):
    a, b = np.array(a), np.array(b)
    d = b - a
    t = np.clip(((co - a) @ d) / (d @ d), 0, 1)
    return np.linalg.norm(co - (a + t[:, None] * d), axis=1)


def off_arms(co):
    """How far each point is from the nearer arm (shoulder, elbow, hand, fingertips)."""
    near = []
    for side in (-1, 1):
        sh, el, ha = CONSTANTS["SHOULDER"][side], CONSTANTS["ELBOW"][side], CONSTANTS["HAND"][side]
        tip = (ha[0], ha[1] - 0.04, 0.08)
        near.append(np.minimum.reduce([segment_distance(co, sh, el), segment_distance(co, el, ha), segment_distance(co, ha, tip)]))
    return np.minimum(*near)


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=16000, height=2.0, material="UnpartedGen", voxel=0.008)
    body.name = "UnpartedGenBody"
    return genrig.build(
        "unparted.py", body, bones=BONES, constants=CONSTANTS, patches=PATCHES,
        keep_materials=("SouredLantern_Glow",),
        moves={"SouredLantern_Glow": (LANTERN, 0.45)},
        tags=[("HoldClaw_Painted", (0.32, -0.3, 0.12), 0.13), ("Claw_Painted", (-0.55, -0.3, 0.12), 0.13),
              ("SouredGrey_Painted", (0.36, -0.25, 0.4), 0.07), ("SouredGrey_Painted", (-0.58, -0.25, 0.4), 0.07)],
        skin=["Pivot", "Spine", "Chest", "Head", "ArmL", "ForeL", "ArmR", "ForeR", "Hem"],
        pins={"Lantern": (LANTERN, 0.1),
              # (the ribbon's trailing end goes with his forearm: it lies behind his hand, where his arms take nothing)
              "ForeR": lambda co: (co[:, 0] > 0.44) & (co[:, 2] < 0.66) & (co[:, 1] > -0.1)},
        # (his arms take nothing further than 25 cm from the arm itself, nor his legs behind his hands: his coat and legs
        # stay off them)
        forbid={("Arm", "Fore"): lambda co: (off_arms(co) > 0.25) | ((co[:, 1] > 0.0) & (co[:, 2] < 1.0)),
                ("Hem",): lambda co: co[:, 1] < -0.15})                             # (his hands, before his legs)
