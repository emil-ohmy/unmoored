"""Look development (2026-11-25): the Merchant's third style test (art/ai/style_test_merchant3: the shared WORLD_STYLE,
deeply sculpted, a little brighter), kept beside the second (style_test_merchant_gen.py) to compare. Made 3D by
TRELLIS.2, game-ready by genmesh (Art/Textures/style_test_merchant3_gen.png), rigged by genrig on the townsfolk's
skeleton and clips (Idle, Talk, Bow, Work: rummaging).

1.45 m to the top of her cabinet; her head is larger than the second's (her scarf's top at 1.32 m). Her body stood
0.1 m in front of the mesh's middle (the cabinet behind): shifted back to stand her over her origin; the cabinet goes
with her chest (pinned)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "style_test_merchant3", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "style_test_merchant3_gen.png")

# Where her joints are (measured off the mesh at 1.45 m, shifted back 0.1: front x, depth y (-y her front), z up).
CONSTANTS = {
    "HIP": 0.6, "CHEST": 0.8, "NECK": 0.98, "HEAD_TOP": 1.32,
    "SH": {-1: (-0.27, 0.02, 0.86), 1: (0.27, 0.02, 0.86)},
    "EL": {-1: (-0.41, -0.02, 0.75), 1: (0.41, -0.02, 0.75)},
    "WR": {-1: (-0.46, -0.05, 0.67), 1: (0.46, -0.05, 0.67)},
    "TIP": {-1: (-0.51, -0.06, 0.56), 1: (0.51, -0.06, 0.56)},
    "LEG_TOP": {-1: (-0.12, 0.0, 0.55), 1: (0.12, 0.0, 0.55)},
    "KNEE": {-1: (-0.13, -0.01, 0.3), 1: (0.13, -0.01, 0.3)},
    "ANKLE": {-1: (-0.14, 0.01, 0.08), 1: (0.14, 0.01, 0.08)},
    "TOE": {-1: (-0.14, -0.12, 0.02), 1: (0.14, -0.12, 0.02)},
    "RELAX": 30,
    "WORK": "rummage",
}
SKIN = ["Hips", "Spine", "Chest", "Head", "Hem", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR",
        "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR"]


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=1.45, material="StyleTestMerchant3Gen", voxel=0.006,
                              shift=(0.0, 0.1, 0.0))
    body.name = "StyleTestMerchant3Body"
    return genrig.build(
        "townsfolk.py", body, constants=CONSTANTS, skin=SKIN,
        # (the cabinet on her back, not the skirt's back below it)
        pins={"Chest": lambda co: ((co[:, 1] > 0.17) & (co[:, 2] > 0.74)) | ((co[:, 1] > 0.3) & (co[:, 2] > 0.55))},
        forbid={("Arm", "Fore", "Hand"): lambda co: ((abs(co[:, 0]) < 0.3) & (co[:, 2] < 0.84)) | (co[:, 2] < 0.5),
                ("Leg", "Shin", "Foot"): lambda co: co[:, 2] > 0.6})
