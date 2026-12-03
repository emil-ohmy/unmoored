"""A test (2026-11-26, the user: "what would happen if we used trellis to make the fire? Also the trees and bushes?
Those details might bring more to life. We can test it, but we might have to revert it"): the Hub's trees, its bush
and the bonfire's pit generated (art/ai/hub_<name>, fire_pit: FLUX concepts, TRELLIS.2), game-ready by genmesh at the
code-built ones' sizes (hub_foliage.py; Art/Textures/hub_gen_<name>.png). MainSceneBuilder.HubLayout's GeneratedGrowth
swaps them in for hub_foliage's (false: the code-built ones back). The bonfire's flames stay code (fire.py's
"bonfire_flames" in the generated pit: TRELLIS would make them a still, painted sculpture)."""
import os

import genmesh

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
TEXTURES = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures")

# variant: (its art/ai folder, genmesh's options). Thin parts (the willow's strands, twigs) tear when reduced: `voxel`.
# FLUX's concepts are evenly lit: hardly lifted.
THINGS = {
    "willow": ("hub_willow", dict(height=6.0, triangles=14000, voxel=0.012, lift=(1.0, 1.0, 1.05))),
    "cypress": ("hub_cypress", dict(height=8.0, triangles=8000, voxel=0.012, lift=(1.0, 1.0, 1.05))),
    "dead": ("hub_dead_tree", dict(height=5.0, triangles=8000, voxel=0.01, lift=(1.0, 1.0, 1.05))),
    "bush": ("hub_bush", dict(height=1.2, triangles=5000, voxel=0.006, lift=(1.0, 1.0, 1.05))),
    "fire_pit": ("fire_pit", dict(width=1.75, triangles=6000, voxel=0.006, lift=(1.0, 1.0, 1.05))),
    # (2026-11-26, later, the user: "Perhaps the road lamps can be made in trellis as well": the LT markers' lamps; its
    # amber panes made Lantern_Glow by their painted colour, so it lights as the code-built one did: LitWithPost)
    "lamp": ("hub_lamp", dict(height=2.6, triangles=6000, voxel=0.008, lift=(1.0, 1.0, 1.05))),
    # (Small Rock, 2026-11-26, the user: "very grey and basic... Perhaps the shipwreck needs some trellis? Etc.": the
    # merchant's wrecked boat (the WRK marker), what it spilled, the boulders on its bare rock)
    "wreck": ("hub_wreck", dict(width=4.2, triangles=12000, voxel=0.012, lift=(1.0, 1.0, 1.05))),
    "cargo": ("hub_cargo", dict(width=1.7, triangles=6000, voxel=0.008, lift=(1.0, 1.0, 1.05))),
    "boulder": ("hub_boulder", dict(height=1.2, triangles=3000, voxel=0.012, lift=(1.0, 1.0, 1.05))),
    # (2026-11-26, the user: "the hookshot poles... should be trellis, so they stick out": a pile banded with iron, its
    # ring on top; the builder's HookPostRing says where the ring is)
    "hook_post": ("hook_post_gen", dict(height=2.7, triangles=4000, voxel=0.008, lift=(1.0, 1.0, 1.05))),
    # (2026-11-30, the respite's lantern post, the user: "make the lamppost nicer looking using trellis": a pole on a
    # stone foot, a big lantern on an iron crook; its panes Lantern_Glow as the road lamp's, so Resting lights it)
    "mooring_post": ("hub_mooring_post", dict(height=2.7, triangles=6000, voxel=0.008, lift=(1.0, 1.0, 1.05))),
    # (2026-12-03, the user: "the mooring posts / lanterns looks too much like the street lamps": the Mooring post anew,
    # three tarred piles lashed together, an iron fire basket of coals on the tallest; its coals Lantern_Glow, dark
    # until you Rest; the flames code (fire.py's basket), lit with it)
    "mooring_piles": ("mooring_piles", dict(height=2.6, triangles=8000, voxel=0.008, lift=(1.0, 1.0, 1.05))),
    # (2026-11-30, the respite's smithy: "We need a blacksmithy, even if the blackssmith is missing still": open-fronted,
    # a stone forge and chimney, an anvil on a stump, a quench barrel; cold: TRELLIS kept no ember colour to make glow)
    "smithy": ("hub_smithy", dict(width=4.6, triangles=12000, voxel=0.012, lift=(1.0, 1.0, 1.05))),
    # (2026-11-26, Small Rock all rock: "various types of rocks and formations")
    "rock_stack": ("hub_rock_stack", dict(height=3.0, triangles=4000, voxel=0.015, lift=(1.0, 1.0, 1.05))),
    "rock_cluster": ("hub_rock_cluster", dict(height=1.9, triangles=4000, voxel=0.015, lift=(1.0, 1.0, 1.05))),
    "rock_shelf": ("hub_rock_shelf", dict(width=3.0, triangles=4000, voxel=0.015, lift=(1.0, 1.0, 1.05))),
    "rock_spire": ("hub_rock_spire", dict(height=2.6, triangles=3000, voxel=0.015, lift=(1.0, 1.0, 1.05))),
}
GLOW_WHERE = {"mooring_post": lambda c: 1.3 < c[2] < 1.95, "mooring_piles": lambda c: c[2] > 2.15}   # (only faces whose middle is here: x y z, metres)
GLOWS = {   # (variant: its glowing faces' test on their painted colour, the material, its colour)
    # (its panes: deep orange to yellow, no blue at all, r 0.5-1, b < 0.05; its iron and rust always some blue, b 0.15+)
    "lamp": (lambda c: c[0] > 0.45 and c[2] < 0.1, "Lantern_Glow", "#ff9a3c"),
    # (its glass: orange, r up to ~0.72; its pole's wood nearly the same (r ~0.5): the glass told by its height, the
    # lantern hanging 1.3-1.95 m up: `where` below)
    "mooring_post": (lambda c: c[0] > 0.53 and c[2] < 0.1, "Lantern_Glow", "#ff9a3c"),
    # (its coals: red to orange, little blue; the basket's iron grey, blue as much as red; only in the basket, 2.15 m up)
    "mooring_piles": (lambda c: c[0] > 0.4 and c[0] > c[2] * 2.0, "Lantern_Glow", "#ff6a28"),
}
VARIANTS = [v for v, (folder, _) in THINGS.items() if os.path.exists(os.path.join(REPO, "art", "ai", folder, "trellis.glb"))]
if os.environ.get("HUB_GEN_ONLY"):   # (HUB_GEN_ONLY=willow,bush tools/build-models.sh hub_gen: just those)
    VARIANTS = [v for v in VARIANTS if v in os.environ["HUB_GEN_ONLY"].split(",")]


def build(variant):
    folder, spec = THINGS[variant]
    source = os.path.join(REPO, "art", "ai", folder, "trellis.glb")
    ob = genmesh.game_ready(source, os.path.join(TEXTURES, f"hub_gen_{variant}.png"), material="HubPlantGen", **spec)
    ob.name = "HubGen" + "".join(w.capitalize() for w in variant.split("_"))
    if variant in GLOWS:
        genmesh.glow_where(ob, os.path.join(TEXTURES, f"hub_gen_{variant}.png"), *GLOWS[variant], where=GLOW_WHERE.get(variant))
    return [ob]
