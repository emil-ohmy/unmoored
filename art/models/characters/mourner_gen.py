"""The Mourner, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini app
(art/ai/mourner), made 3D by TRELLIS.2 (tools/ai-model.sh mesh mourner), game-ready by genmesh (Art/Textures/
mourner_gen.png), rigged by genrig on the code-built Mourner's skeleton and every clip (mourner.py).

At the code-built one's height (2 m). Its skeleton is built from joint constants (as the Kept's): those are replaced
with where the new body has its joints, before its clips are worked out. Its left arm cradles the bundle (the clips
bend it there every frame: CRADLE, moved to where the new bundle is), the right hangs long: its fingertips are tagged
"MournerClaw" and its palm "MournerPalm" (its swipe: Swoosh on HandR). The bundle is the Bundle bone's (its faint light
hangs there). Its veil and robe fall to the floor over its legs: the robe goes with the hips, not the legs (it glides
under its veil, as the code-built one's Walk is planted for it)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "mourner", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "mourner_gen.png")


class Raw(str):
    """Source text written as it is (a constant that's an expression in the script: a Vector)."""
    def __repr__(self):
        return str(self)


# Where its joints are (measured off the mesh at 2 m: front x, depth y (-y its front), height z; -x its left).
BUNDLE = (0.1, -0.28, 1.25)
FACE = (0.0, -0.17, 1.74)
CONSTANTS = {
    "SH": {-1: (-0.22, -0.02, 1.48), 1: (0.22, -0.02, 1.48)},
    "EL": {-1: (-0.2, -0.2, 1.18), 1: (0.5, -0.12, 1.0)},
    "WR": {-1: (0.1, -0.26, 1.3), 1: (0.56, -0.28, 0.76)},
    "KN": {-1: (0.18, -0.27, 1.36), 1: (0.6, -0.33, 0.64)},
    "EYE": {-1: (-0.04, -0.17, 1.74), 1: (0.04, -0.17, 1.74)},
    "CRADLE": Raw("V((0.1, -0.27, 1.22))"),
}
BONES = {
    "Head": ((0, -0.05, 1.55), (0, -0.1, 1.95), "Chest"),
    "Eyes": ((0, -0.17, 1.74), (0, -0.23, 1.74), "Head"),
    "Bundle": ((0.1, -0.28, 1.12), (0.1, -0.28, 1.4), "Chest"),
}


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=15000, height=2.0, material="MournerGen", voxel=0.01)
    body.name = "MournerGenBody"
    return genrig.build(
        "mourner.py", body, bones=BONES, constants=CONSTANTS,
        keep_materials=("MournerEye_Glow",),
        tags=[("MournerClaw_Painted", (0.62, -0.34, 0.62), 0.08), ("MournerPalm_Painted", (0.57, -0.29, 0.75), 0.05)],
        skin=["Root", "Hips", "Spine", "Chest", "Head", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR"],
        pins={"Bundle": (BUNDLE, 0.13)},
        # (its robe hangs beside its long right hand: kept off the arms)
        forbid={("Arm", "Fore", "Hand"): lambda co: (abs(co[:, 0]) < 0.42) & (co[:, 2] < 1.05)})
