"""The Apprentice, a test of a new way of making models (branch feature/ai-models, 2026-11-20): not built from code
but generated. A concept painted by an image model (art/ai/apprentice/concept.jpg), turned into a textured mesh by
TRELLIS.2 (art/ai/apprentice/trellis.glb: ~293,000 triangles, 1 m tall, a 2048 px painted texture), made game-ready
by tools/blender/genmesh.py: reduced to ~12,000 triangles, its faces outward, its colour baked onto a clean layout and
lifted, at the Apprentice's height (1.15 m to the hood's tip).

The still figure (no skeleton); characters/apprentice_gen.py rigs it with the code-built Apprentice's skeleton and
clips. Its texture: Art/Textures/apprentice_ai.png; its material ("ApprenticeAI") plain white: the scene builder gives
it the texture (MyGame/Toon's _BaseMap)."""
import os

import genmesh

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
SOURCE = os.path.join(REPO, "art", "ai", "apprentice", "trellis.glb")
TEXTURE = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures", "apprentice_ai.png")


def build():
    ob = genmesh.game_ready(SOURCE, TEXTURE, triangles=12000, height=1.15, material="ApprenticeAI")
    ob.name = ob.data.name = "ApprenticeAI"
    return [ob]
