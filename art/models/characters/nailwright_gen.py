"""The Nailwright, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini app
(art/ai/nailwright: a smith woman with one great right arm, nails in her lips and in her forearm), made 3D by TRELLIS.2
(tools/ai-model.sh mesh nailwright), game-ready by genmesh (Art/Textures/nailwright_gen.png), rigged by genrig on the
townsfolk's skeleton and clips (townsfolk.py: Idle, Talk, Bow, and her Work: the great arm raised and brought down on
the anvil). 1.75 m. Her great right arm has its own long bones (its hand reaches to her knee)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "nailwright", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "nailwright_gen.png")

# Where her joints are (measured off the mesh at 1.75 m: front x, depth y (-y her front), z up; +x her right, the
# great arm).
CONSTANTS = {
    "HIP": 0.97, "CHEST": 1.2, "NECK": 1.45, "HEAD_TOP": 1.74,
    "SH": {-1: (-0.26, 0.0, 1.36), 1: (0.25, 0.0, 1.37)},
    "EL": {-1: (-0.4, 0.0, 1.06), 1: (0.36, 0.0, 1.02)},
    "WR": {-1: (-0.48, -0.02, 0.83), 1: (0.41, -0.02, 0.76)},
    "TIP": {-1: (-0.51, -0.03, 0.68), 1: (0.43, -0.04, 0.33)},
    "LEG_TOP": {-1: (-0.15, 0.0, 0.9), 1: (0.07, 0.0, 0.9)},
    "KNEE": {-1: (-0.17, -0.02, 0.5), 1: (0.075, -0.02, 0.5)},
    "ANKLE": {-1: (-0.2, 0.0, 0.14), 1: (0.11, 0.0, 0.14)},
    "TOE": {-1: (-0.22, -0.16, 0.03), 1: (0.13, -0.16, 0.03)},
    "RELAX": 20,
    "WORK": "hammer",
}
SKIN = ["Hips", "Spine", "Chest", "Head", "Hem", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR",
        "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR"]


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=1.75, material="NailwrightGen", voxel=0.006)
    body.name = "NailwrightGenBody"
    return genrig.build(
        "townsfolk.py", body, constants=CONSTANTS, skin=SKIN,
        forbid={("ArmL", "ForeL", "HandL"): lambda co: (co[:, 0] > -0.3) & (co[:, 2] < 1.3),
                ("ArmR", "ForeR", "HandR"): lambda co: (co[:, 0] < 0.24) & (co[:, 2] < 1.3),
                ("Leg", "Shin", "Foot"): lambda co: co[:, 2] > 0.95})
