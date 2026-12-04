"""The Apprentice's lantern, generated (2026-12-04, the user: "The lantern I pickup should have a distinct design"):
art/ai/apprentice_lantern (FLUX concept, TRELLIS.2), game-ready by genmesh at the hip lantern's size
(Art/Textures/lantern_gen.png). Its glass glows the soul lantern's cold light ("LanternGlass_Glow", by its painted
colour: the warm amber of the glass, never the iron). The builder hangs it from the Apprentice's "Lantern" bone in
place of the code-built one (MainSceneBuilder.HangGeneratedLantern) and stands it on the floor at the opening.
Origin at its foot."""
import os

import genmesh

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "lantern_gen.png")
HEIGHT = 0.3   # (ring to foot: the code-built hip lantern's, about)


def build():
    source = os.path.join(REPO, "art", "ai", "apprentice_lantern", "trellis.glb")
    ob = genmesh.game_ready(source, TEXTURE, triangles=4000, height=HEIGHT, voxel=0.003, lift=(1.0, 1.0, 1.05),
                            material="LanternGen")
    ob.name = "LanternGen"
    # (the glass: warm, its red well over its blue; the iron is grey or black, as blue as it is red)
    n = genmesh.glow_where(ob, TEXTURE, lambda c: c[0] > 0.35 and c[0] > c[2] * 1.6, "LanternGlass_Glow", "#cfe6ff")
    print(f"[lantern_gen] {n} faces of its glass glow")
    return [ob]
