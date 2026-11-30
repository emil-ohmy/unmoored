"""The Lamplighter, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini app
(art/ai/lamplighter: a tall gentleman with a lamp for a head), made 3D by TRELLIS.2 (tools/ai-model.sh mesh
lamplighter), game-ready by genmesh (Art/Textures/lamplighter_gen.png), rigged by genrig on the townsfolk's skeleton and
clips (townsfolk.py: Idle, Talk, Bow, and his Work: reaching up with his lighting pole to a lamp). 2.1 m to his cap. His
lighting pole hangs from the Prop bone in his right hand (a model of its own: not made yet); the flame in his glass
wants a light of its own in the game (on the Head bone)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "lamplighter", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "lamplighter_gen.png")

# Where his joints are (measured off the mesh at 2.1 m: front x, depth y (-y his front), z up).
CONSTANTS = {
    "HIP": 1.1, "CHEST": 1.35, "NECK": 1.55, "HEAD_TOP": 2.08,
    "SH": {-1: (-0.23, 0.0, 1.44), 1: (0.23, 0.0, 1.44)},
    "EL": {-1: (-0.41, 0.0, 1.19), 1: (0.41, 0.0, 1.19)},
    "WR": {-1: (-0.52, -0.02, 1.0), 1: (0.52, -0.02, 1.0)},
    "TIP": {-1: (-0.59, -0.03, 0.82), 1: (0.59, -0.03, 0.82)},
    "LEG_TOP": {-1: (-0.1, 0.0, 1.02), 1: (0.1, 0.0, 1.02)},
    "KNEE": {-1: (-0.1, -0.02, 0.6), 1: (0.1, -0.02, 0.6)},
    "ANKLE": {-1: (-0.1, 0.0, 0.07), 1: (0.1, 0.0, 0.07)},
    "TOE": {-1: (-0.1, -0.15, 0.02), 1: (0.1, -0.15, 0.02)},
    "RELAX": 30,
    "WORK": "light",
}
SKIN = ["Hips", "Spine", "Chest", "Head", "Hem", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR",
        "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR"]


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=2.1, material="LamplighterGen", voxel=0.006)
    body.name = "LamplighterGenBody"
    return genrig.build(
        "townsfolk.py", body, constants=CONSTANTS, skin=SKIN,
        forbid={("Arm", "Fore", "Hand"): lambda co: (abs(co[:, 0]) < 0.28) & (co[:, 2] < 1.4),   # (his coat)
                ("Leg", "Shin", "Foot"): lambda co: co[:, 2] > 1.1})
