"""A Punctual, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini app
(art/ai/punctual), made 3D by TRELLIS.2 (tools/ai-model.sh mesh punctual), game-ready by genmesh (Art/Textures/
punctual_gen.png), rigged by genrig on the code-built Punctual's skeleton and every clip (punctual.py).

At the code-built one's height (1.9 m to the top of its hair). Its skeleton is built from joint constants: replaced
with where the new body has its joints, before its clips are worked out. Kept from the code-built one: the great brass
key (the Key bone; its bit is what its swipe is found by), the watch's one black hand (WatchHand: the game turns it a
tick each beat; moved onto the new watch in its chest), its eyes' glow and its belt lantern's glow (moved into the new
lantern, which hangs at its right hip)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "punctual", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "punctual_gen.png")

# Where its joints are (measured off the mesh at 1.9 m: front x, depth y (-y its front), height z).
LANTERN = (0.2, -0.16, 0.95)
EYES = (0.0, -0.11, 1.73)
CONSTANTS = {
    "SHOULDER": 1.5,
    "HIP": 0.98,
    "WATCH": (0, -0.16, 1.45),
    "SH": {-1: (-0.2, 0.02, 1.5), 1: (0.2, 0.02, 1.5)},
    "EL": {-1: (-0.35, 0.02, 1.25), 1: (0.35, 0.02, 1.25)},
    "HA": {-1: (-0.47, -0.05, 0.97), 1: (0.47, -0.05, 0.97)},
    "HP": {-1: (-0.1, 0, 0.98), 1: (0.1, 0, 0.98)},
    "KN": {-1: (-0.13, -0.02, 0.5), 1: (0.13, -0.02, 0.5)},
    "AN": {-1: (-0.13, 0, 0.1), 1: (0.13, 0, 0.1)},
    "KEY_TIP": (0.47, -0.33, 0.25),
}
BONES = {
    "Head": ((0, 0, 1.55), (0, -0.02, 1.9), "Spine"),
    "Lantern": ((0.2, -0.16, 1.05), (0.2, -0.16, 0.86), "Spine"),
}


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=15000, height=1.9, material="PunctualGen", voxel=0.008)
    body.name = "PunctualGenBody"
    return genrig.build(
        "punctual.py", body, bones=BONES, constants=CONSTANTS,
        keep_bones=("Key",),
        keep_materials=("SouredEye_Glow@Head", "SouredLantern_Glow", "PunctualHand@WatchHand"),
        moves={"SouredEye_Glow": (EYES, 0.7), "SouredLantern_Glow": LANTERN},
        skin=["Root", "Hips", "Spine", "Head", "ArmL", "ForeL", "ArmR", "ForeR", "LegL", "ShinL", "FootL",
              "LegR", "ShinR", "FootR", "TailL", "TailR"],
        pins={"Lantern": (LANTERN, 0.1)},
        # (its coat's skirts hang beside its hands: kept off the arms)
        forbid={("Arm", "Fore"): lambda co: (abs(co[:, 0]) < 0.3) & (co[:, 2] < 1.15)})
