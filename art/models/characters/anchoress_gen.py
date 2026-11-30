"""The Antediluvian Anchoress, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini
app (art/ai/anchoress), made 3D by TRELLIS.2 at 1536 (tools/ai-model.sh mesh anchoress 1536), game-ready by genmesh
(Art/Textures/anchoress_gen.png), rigged by genrig on the code-built Anchoress's skeleton and every clip (anchoress.py).

At 2.4 m to the crown of her veil (half again a Laden: her arms reach the anchor as the code-built one's do). Kept from the code-built one: the anchor and its lantern (the Anchor bone: the game
flies it on the chain it draws from her waist), the Ferryman's hook (the Hook bone: thrown in her second phase), moved
to where the concept hung its own (cut away) on the chain at her right side. Her arms' bones lie along her arms as
she stands (the concept's A-pose); the clips bend them onto the anchor's shank, the chain, or where they're keyed
(kit.reach), her shoulders and hands patched in anchoress.py before its clips are worked out. Her fingertips are tagged
"Claw" (where the game's hook line leaves her hands); the veil's drape down her back is the Drape bone's."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "anchoress", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "anchoress_gen.png")

# Where her parts are (measured off the mesh at 2.4 m: front x, depth y (-y her front), height z; -x her left).
OWN_HOOK = (0.37, -0.49, 0.75)
PATCHES = [
    ("SHOULDER_L, HAND_L = (-0.5, -0.1, 1.42), (-0.2, -0.72, 1.2)", "SHOULDER_L, HAND_L = (-0.51, -0.06, 1.71), (-0.73, -0.29, 0.99)"),
    ("SHOULDER_R, HAND_R = (0.5, -0.1, 1.42), (0.2, -0.72, 1.2)", "SHOULDER_R, HAND_R = (0.51, -0.06, 1.71), (0.73, -0.29, 0.99)"),
]
CONSTANTS = {"ARM": 0.46}
BONES = {
    "Spine": ((0, 0, 0.57), (0, -0.06, 1.37), "Hips"),
    "Chest": ((0, -0.06, 1.37), (0, -0.11, 1.77), "Spine"),
    "Head": ((0, -0.17, 1.85), (0, -0.29, 2.34), "Chest"),
    "Drape": ((0, 0.11, 1.99), (0, 0.4, 1.1), "Chest"),
    "ArmL": ((-0.51, -0.06, 1.71), (-0.72, -0.06, 1.38), "Chest"),
    "ForeL": ((-0.72, -0.06, 1.38), (-0.73, -0.29, 0.99), "ArmL"),
    "ArmR": ((0.51, -0.06, 1.71), (0.72, -0.06, 1.38), "Chest"),
    "ForeR": ((0.72, -0.06, 1.38), (0.73, -0.29, 0.99), "ArmR"),
    "Hook": ((0.37, -0.49, 0.98), (0.37, -0.49, 0.75), "Spine"),
}


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=18000, height=2.4, material="AnchoressGen", voxel=0.01,
                              cut=lambda c: sum((c[i] - OWN_HOOK[i]) ** 2 for i in range(3)) < 0.13 ** 2)
    body.name = "AnchoressGenBody"
    return genrig.build(
        "anchoress.py", body, bones=BONES, constants=CONSTANTS, patches=PATCHES,
        keep_bones=("Anchor", "Lantern", "Hook"),
        moves={"@Hook": (OWN_HOOK[0], OWN_HOOK[1], 0.82)},
        tags=[("Claw_Painted", (-0.75, -0.32, 0.91), 0.1), ("Claw_Painted", (0.75, -0.32, 0.91), 0.1)],
        skin=["Hips", "Hem", "Spine", "Chest", "Head", "Drape", "ArmL", "ForeL", "ArmR", "ForeR"],
        # (her robe hangs beside her hands: kept off her arms)
        forbid={("Arm", "Fore"): lambda co: (abs(co[:, 0]) < 0.57) & (co[:, 2] < 1.31)})
