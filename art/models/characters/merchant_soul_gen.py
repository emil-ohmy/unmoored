"""The Merchant, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini app
(art/ai/merchant_soul: a round, grinning pedlar woman with a cabinet of drawers on her back), made 3D by TRELLIS.2
(tools/ai-model.sh mesh merchant_soul), game-ready by genmesh (Art/Textures/merchant_soul_gen.png), rigged by genrig on
the townsfolk's skeleton and clips (townsfolk.py: Idle, Talk, Bow, and her Work: rummaging in her drawers).

1.45 m to the top of her cabinet. The cabinet sticks out behind her, so the mesh is shifted back 0.12 m to stand her
over her origin; it goes with her chest (pinned). The code-built merchant was a still model: this one moves."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "merchant_soul", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "merchant_soul_gen.png")

# Where her joints are (measured off the mesh at 1.45 m, shifted back 0.12: front x, depth y (-y her front), z up).
CONSTANTS = {
    "HIP": 0.55, "CHEST": 0.7, "NECK": 0.84, "HEAD_TOP": 1.13,
    "SH": {-1: (-0.19, 0.05, 0.83), 1: (0.19, 0.05, 0.83)},
    "EL": {-1: (-0.41, 0.04, 0.69), 1: (0.41, 0.04, 0.69)},
    "WR": {-1: (-0.47, 0.03, 0.61), 1: (0.47, 0.03, 0.61)},
    "TIP": {-1: (-0.51, 0.02, 0.53), 1: (0.51, 0.02, 0.53)},
    "LEG_TOP": {-1: (-0.11, 0.0, 0.5), 1: (0.11, 0.0, 0.5)},
    "KNEE": {-1: (-0.11, -0.02, 0.3), 1: (0.11, -0.02, 0.3)},
    "ANKLE": {-1: (-0.11, 0.0, 0.08), 1: (0.11, 0.0, 0.08)},
    "TOE": {-1: (-0.11, -0.12, 0.02), 1: (0.11, -0.12, 0.02)},
    "RELAX": 30,
    "WORK": "rummage",
}
SKIN = ["Hips", "Spine", "Chest", "Head", "Hem", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR",
        "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR"]


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=1.45, material="MerchantSoulGen", voxel=0.006,
                              shift=(0.0, 0.12, 0.0))
    body.name = "MerchantSoulGenBody"
    return genrig.build(
        "townsfolk.py", body, constants=CONSTANTS, skin=SKIN,
        pins={"Chest": lambda co: (co[:, 1] > 0.06) & (co[:, 2] > 0.6)},          # (the cabinet on her back)
        forbid={("Arm", "Fore", "Hand"): lambda co: ((abs(co[:, 0]) < 0.24) & (co[:, 2] < 0.82)) | (co[:, 2] < 0.48),
                ("Leg", "Shin", "Foot"): lambda co: co[:, 2] > 0.55})
