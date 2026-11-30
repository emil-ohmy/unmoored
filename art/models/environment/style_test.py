"""Look development (2026-11-25): props from concepts designed in the Apprentice's style (art/ai/style_test_*: softly
stylised, painted, muted; prompts describing that style, no image attached), made 3D by TRELLIS.2, game-ready by
genmesh (Art/Textures/style_test_<name>.png). For the user to compare with the first generated props by the huts
(MainSceneBuilder.LookdevHutStyleTest): do things designed in the world's style fit it?"""
import os

import genmesh

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
TEXTURES = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures")

THINGS = {
    "chest": dict(width=0.95, triangles=8000, voxel=0.006),   # (without voxel it came out streaked and splintered: tried 2026-11-25)
    "chest3": dict(width=0.95, triangles=8000, voxel=0.006),  # (the third test: the shared WORLD_STYLE, deeper sculpted)
    # (the fourth, 2026-11-25: the default FLUX prompt, simple and chunky; in the hut by its north wall. FLUX's concept
    # is evenly lit: hardly lifted)
    "chest4": dict(width=0.9, triangles=8000, voxel=0.006, lift=(1.0, 1.0, 1.05)),
    # (TRELLIS laid it flat, a relief 6 cm thick: stood up a quarter turn, then tilted up from its slant to lean near upright; its poles thin: rebuilt as one shell)
    "boathook": dict(height=2.45, triangles=5000, voxel=0.006, rotate=(90.0, 47.0, 0.0)),
}
VARIANTS = [v for v in THINGS if v in os.environ.get("STYLE_ONLY", v) and os.path.exists(os.path.join(REPO, "art", "ai", "style_test_" + v, "trellis.glb"))]


def build(variant):
    source = os.path.join(REPO, "art", "ai", "style_test_" + variant, "trellis.glb")
    ob = genmesh.game_ready(source, os.path.join(TEXTURES, f"style_test_{variant}.png"), material="HutPropGen", **THINGS[variant])
    ob.name = "StyleTest" + variant.capitalize()
    return [ob]
