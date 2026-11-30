"""The One Who Waits, the generated one (branch feature/ai-models, 2026-11-21): the concept made in the Gemini app
(art/ai/the_hour), made 3D by TRELLIS.2 at 1536 (tools/ai-model.sh mesh the_hour 1536), game-ready by genmesh
(Art/Textures/the_hour_gen.png), rigged by genrig on the code-built One Who Waits' skeleton and every clip (the_hour.py).

Sized 7.24 m from its lantern's foot to its hood's top: its dial stands where the code-built mask does (6.48 m up), its
shoulders at the code-built ones'. Its body (the hood, the dial, the robe, the works and their pendulum, the lantern) is
the generated one; its arms are the code-built ones, kept with the hammer and the crescent blade (its fight is built
round them: the slam lands 4.6 m out, the sweep passes low; the concept's arms, 2.2 m long, couldn't reach), and the
concept's own arms are cut away. Kept too: the cables it hangs from, and the dial's two hands (DialHour, DialMinute: the
game turns them), set on the new dial (MASK)."""
import os

import genmesh
import genrig

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "the_hour", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "the_hour_gen.png")

# Where its parts are (measured off the mesh at 7.24 m, shifted 0.2 m back: x across, y depth (-y its front), z up).
SHIFT = (0.0, 0.2, 0.0)
LANTERN = (0.0, -0.14, 0.3)
CONSTANTS = {"MASK": (0, -0.8, 6.48)}
BONES = {
    "Torso": ((0, 0, 4.4), (0, 0, 6.05), "Hang"),
    "Head": ((0, 0, 6.05), (0, 0, 7.24), "Torso"),
    "Lantern": ((0, -0.14, 0.69), (0, -0.14, 0.25), "Works"),
}


def arms(c):
    """The concept's arms and what they hold: outside the robe's flare, between its hem and its shoulders."""
    if not 2.0 < c[2] < 5.4:
        return False
    return abs(c[0]) > 0.8 + (5.5 - c[2]) * 0.23


def build():
    body = genmesh.game_ready(SOURCE, TEXTURE, triangles=20000, height=7.24, material="TheHourGen", voxel=0.02,
                              shift=SHIFT, cut=arms)
    body.name = "TheHourGenBody"
    return genrig.build(
        "the_hour.py", body, bones=BONES, constants=CONSTANTS,
        keep_bones=("ArmL", "ForeL", "ArmR", "ForeR", "Cables", "DialHour", "DialMinute"),
        keep_materials=("SouredLantern_Glow",),
        moves={"SouredLantern_Glow": (LANTERN, 1.5)},
        skin=["Hang", "Torso", "Head", "Works"],
        pins={"Lantern": (LANTERN, 0.25)})
