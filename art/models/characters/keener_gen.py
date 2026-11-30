"""The Keener, the generated one (branch feature/ai-models, 2026-11-20): the concept made in the Gemini app
(art/ai/keener), made 3D by TRELLIS.2 (tools/ai-model.sh mesh keener), game-ready by genmesh (~16,000 triangles,
Art/Textures/keener_gen.png), rigged by genrig on the code-built Keener's skeleton and every clip (keener.py).

Mirrored: the concept holds its handkerchief in the hand the skeleton gives the watch, so the body is flipped left to
right (the handkerchief to the right hand, which carries it to the veil). Kept from the code-built one: the stopped
watch and its chain (the clips hold it up and out at you: the left hand is bent onto it every frame), the eyes' glow
(moved behind the new veil), and the belt lantern whole (TRELLIS left the concept's out), hung on the new skirt. The
new handkerchief swings on the Kerchief bone; the veil's fall down the back on the Veil bone; the bell skirt on the
Skirt and Hem bones."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "keener", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "keener_gen.png")

# Where its parts are (measured off the mesh at 1.9 m, mirrored: front x, depth y (-y its front), height z).
EYES = (0.0, -0.36, 1.71)
KERCHIEF = (0.52, -0.05, 0.87)
LANTERN = (-0.4, -0.26, 0.92)
BONES = {
    "Spine": ((0, 0, 0.95), (0, -0.05, 1.15), "Root"),
    "Chest": ((0, -0.05, 1.15), (0, -0.08, 1.35), "Spine"),
    "Head": ((0, -0.08, 1.35), (0, -0.2, 1.85), "Chest"),
    "Veil": ((0, 0.05, 1.6), (0, 0.1, 1.2), "Chest"),
    "ArmL": ((-0.18, -0.08, 1.3), (-0.37, -0.06, 1.17), "Chest"),
    "ForeL": ((-0.37, -0.06, 1.17), (-0.5, -0.06, 1.0), "ArmL"),
    "ArmR": ((0.18, -0.08, 1.3), (0.37, -0.06, 1.17), "Chest"),
    "ForeR": ((0.37, -0.06, 1.17), (0.5, -0.06, 1.0), "ArmR"),
    "Kerchief": ((0.5, -0.06, 0.98), (0.52, -0.06, 0.76), "ForeR"),
}


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=16000, height=1.9, material="KeenerGen", voxel=0.01, mirror=True)
    body.name = "KeenerGenBody"
    return genrig.build(
        "keener.py", body, bones=BONES,
        keep_bones=("Watch", "Chain"),
        keep_materials=("SouredEye_Glow", "SouredLantern_Glow", "KeenerIron@Spine"),
        moves={"SouredEye_Glow": (EYES, 0.9), "@Spine": LANTERN},
        skin=["Skirt", "Hem", "Spine", "Chest", "Head", "Veil", "ArmL", "ForeL", "ArmR", "ForeR"],
        pins={"Kerchief": (KERCHIEF, 0.09)})
