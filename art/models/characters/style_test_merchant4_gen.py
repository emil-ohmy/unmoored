"""Look development (2026-11-25): the Merchant as a creature (art/ai/style_test_merchant4, concept 7, made with FLUX.2-dev:
the user found the third style test too detailed beside the Apprentice, with a real human face): a grim little toad-like
soul in a mustard hood and a plum robe, a backpack with a rolled blanket. Made 3D by TRELLIS.2, game-ready by genmesh
(Art/Textures/style_test_merchant4_gen.png), rigged by genrig on the townsfolk's skeleton and clips (Idle, Talk, Bow,
Work: rummaging). Stands by the hut in Lab_HubLayout (the level's STY marker).

1.35 m to the top of her hood. Her body stood 0.2 m in front of the mesh's middle (the backpack behind): shifted back to
stand her over her origin; the backpack and its blanket go with her chest (pinned). Her colours hardly lifted: FLUX's
concept is evenly lit (the usual lift is for TRELLIS's baked shading)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "style_test_merchant4", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "style_test_merchant4_gen.png")

# Where her joints are (measured off the mesh at 1.35 m, shifted back 0.2: front x, depth y (-y her front), z up).
CONSTANTS = {
    "HIP": 0.48, "CHEST": 0.64, "NECK": 0.84, "HEAD_TOP": 1.34,
    "SH": {-1: (-0.28, 0.02, 0.7), 1: (0.28, 0.02, 0.7)},
    "EL": {-1: (-0.42, -0.01, 0.63), 1: (0.42, -0.01, 0.63)},
    "WR": {-1: (-0.5, -0.03, 0.59), 1: (0.5, -0.03, 0.59)},
    "TIP": {-1: (-0.63, -0.04, 0.51), 1: (0.63, -0.04, 0.51)},
    "LEG_TOP": {-1: (-0.11, 0.0, 0.44), 1: (0.11, 0.0, 0.44)},
    "KNEE": {-1: (-0.12, -0.01, 0.24), 1: (0.12, -0.01, 0.24)},
    "ANKLE": {-1: (-0.13, 0.0, 0.07), 1: (0.13, 0.0, 0.07)},
    "TOE": {-1: (-0.14, -0.14, 0.02), 1: (0.14, -0.14, 0.02)},
    "RELAX": 30,
    "WORK": "rummage",
}
SKIN = ["Hips", "Spine", "Chest", "Head", "Hem", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR",
        "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR"]


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=1.35, material="StyleTestMerchant4Gen", voxel=0.006, lift=(1.0, 1.0, 1.05),
                              shift=(0.0, 0.2, 0.0))
    body.name = "StyleTestMerchant4Body"
    return genrig.build(
        "townsfolk.py", body, constants=CONSTANTS, skin=SKIN,
        # (the backpack and the blanket rolled on it, not the robe's back below them)
        pins={"Chest": lambda co: (co[:, 1] > 0.22) & (co[:, 2] > 0.36)},
        forbid={("Arm", "Fore", "Hand"): lambda co: ((abs(co[:, 0]) < 0.27) & (co[:, 2] < 0.72)) | (co[:, 2] < 0.4) | (co[:, 2] > 0.8)
                | (co[:, 1] > 0.2),
                ("Leg", "Shin", "Foot"): lambda co: co[:, 2] > 0.5})
