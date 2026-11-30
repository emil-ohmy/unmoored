"""The Watchman (and the scarecrows he stands among: the same figure), the generated one (branch feature/ai-models,
2026-11-21): the concept made in the Gemini app (art/ai/watchman), made 3D by TRELLIS.2 (tools/ai-model.sh mesh
watchman), game-ready by genmesh (Art/Textures/watchman_gen.png), rigged by genrig on the code-built Watchman's skeleton
and every clip (watchman.py).

Sized so his arms are where the code-built one's are (along the stake's crossbar, 1.52 m up): 1.95 m with the concept's
post, which is cut away below his coat (the game has a stake of its own: he tears free of it), and so is the concept's
lantern at his hip (his lantern is the code-built one, hanging from his left hand: the game lights its glass when he's
found). Kept from the code-built one: the reaping hook (on ArmR: its swipe is found by its iron), moved in to his new
hand, and the lantern on its cord (the Lantern bone), moved in to his left hand. No legs, as the code-built one: his coat
hangs to his knees (the Hem bone, sprung)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "watchman", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "watchman_gen.png")


class Raw(str):
    """Source text written as it is (a constant that's an expression in the script: a Vector)."""
    def __repr__(self):
        return str(self)


# Where his parts are (measured off the mesh at 1.95 m with its post: front x, depth y (-y his front), height z).
HAND = 0.55             # (x: where his sleeves end, either side)
HIP_LANTERN = (0.24, -0.06, 0.98)   # (the concept's: cut away)
CONSTANTS = {
    "HAND_L": (-HAND, 0, 1.43),
    "GLASS": Raw(f"Vector((-{HAND}, 0, SHOULDER - 0.45))"),
}
BONES = {
    "Body": ((0, 0, 0.6), (0, 0, 1.52), "Root"),
    "Head": ((0, 0, 1.52), (0, 0, 1.95), "Body"),
    "ArmL": ((-0.14, 0, 1.49), (-HAND, 0, 1.46), "Body"),
    "ArmR": ((0.14, 0, 1.49), (HAND, 0, 1.46), "Body"),
    "Hat": ((0, 0.01, 1.74), (0, 0.03, 1.95), "Head"),
    "Hem": ((0, 0, 1.15), (0, 0, 0.45), "Body"),
    "Lantern": ((-HAND, 0, 1.43), (-HAND, 0, 1.0), "ArmL"),
    "CuffL": ((-HAND, 0, 1.46), (-0.75, 0, 1.46), "ArmL"),
    "CuffR": ((HAND, 0, 1.46), (0.75, 0, 1.46), "ArmR"),
}


def cut(c):
    below = c[2] < 0.38                                                  # (the post)
    lantern = sum((c[i] - HIP_LANTERN[i]) ** 2 for i in range(3)) < 0.13 ** 2  # (its own lantern)
    return below or lantern


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=14000, height=1.95, material="WatchmanGen", voxel=0.008, cut=cut)
    body.name = "WatchmanGenBody"
    return genrig.build(
        "watchman.py", body, bones=BONES, constants=CONSTANTS,
        keep_bones=("Lantern",),
        keep_materials=("HookIron@ArmR", "OrchardWood@ArmR"),
        moves={"@ArmR": (HAND + 0.0, -0.27, 1.06), "@Lantern": (-HAND, 0, 1.1)},
        skin=["Root", "Body", "Head", "Hat", "Hem", "ArmL", "ArmR", "CuffL", "CuffR"])
