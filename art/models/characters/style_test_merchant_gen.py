"""Look development (2026-11-25): the Merchant redesigned in the Apprentice's style (art/ai/style_test_merchant: softly
stylised, painted, muted; a weathered, kindly face), made 3D by TRELLIS.2, game-ready by genmesh
(Art/Textures/style_test_merchant_gen.png), rigged by genrig on the townsfolk's skeleton and clips (townsfolk.py: Idle,
Talk, Bow, Work: rummaging), as merchant_soul_gen.py is. For the user to compare by the huts.

1.45 m to the top of her cabinet. Her body stood 0.16 m in front of the mesh's middle (the cabinet behind): shifted back
to stand her over her origin; the cabinet goes with her chest (pinned)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "style_test_merchant", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "style_test_merchant_gen.png")

# Where her joints are (measured off the mesh at 1.45 m, shifted back 0.16: front x, depth y (-y her front), z up).
CONSTANTS = {
    "HIP": 0.6, "CHEST": 0.78, "NECK": 0.96, "HEAD_TOP": 1.22,
    "SH": {-1: (-0.22, 0.03, 0.85), 1: (0.22, 0.03, 0.85)},
    "EL": {-1: (-0.38, 0.03, 0.73), 1: (0.38, 0.03, 0.73)},
    "WR": {-1: (-0.42, 0.03, 0.65), 1: (0.42, 0.03, 0.65)},
    "TIP": {-1: (-0.5, 0.03, 0.57), 1: (0.5, 0.03, 0.57)},
    "LEG_TOP": {-1: (-0.11, 0.0, 0.55), 1: (0.11, 0.0, 0.55)},
    "KNEE": {-1: (-0.11, -0.01, 0.3), 1: (0.11, -0.01, 0.3)},
    "ANKLE": {-1: (-0.11, 0.02, 0.09), 1: (0.11, 0.02, 0.09)},
    "TOE": {-1: (-0.11, -0.08, 0.02), 1: (0.11, -0.08, 0.02)},
    "RELAX": 30,
    "WORK": "rummage",
}
SKIN = ["Hips", "Spine", "Chest", "Head", "Hem", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR",
        "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR"]


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=1.45, material="StyleTestMerchantGen", voxel=0.006,   # (without voxel her face and skirt tore into shards: tried 2026-11-25)
                              shift=(0.0, 0.16, 0.0))
    body.name = "StyleTestMerchantBody"
    return genrig.build(
        "townsfolk.py", body, constants=CONSTANTS, skin=SKIN,
        pins={"Chest": lambda co: (co[:, 1] > 0.17) & (co[:, 2] > 0.55)},          # (the cabinet on her back)
        forbid={("Arm", "Fore", "Hand"): lambda co: ((abs(co[:, 0]) < 0.27) & (co[:, 2] < 0.84)) | (co[:, 2] < 0.5),
                ("Leg", "Shin", "Foot"): lambda co: co[:, 2] > 0.6})
