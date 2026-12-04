"""The Hold's generated pieces (2026-12-04, the user: "The signs should be made using trellis, also the faces in the
walls. The giant door can be made using trellis as well"): FLUX concepts, TRELLIS.2 meshes (art/ai/hold_*), game-ready
by genmesh (Art/Textures/hold_gen_<variant>.png). MainSceneBuilder.HoldLayout places them where the code-built ones
were (signpost.py, hold.py's face reliefs, hold_pieces.py's eye_door); `HoldGenerated` there picks them (false: the
code-built ones back).

- signpost: a crooked post, one plank of scratched words, two nails. Origin at its foot, its face out to -Y (as
  signpost.py's).
- face_1..3: a kept soul's face pressing out of the stone (WallPresence pushes it out of the wall and back). The concept
  is a face on a slab; the slab is cut away (all behind its front), so only the face comes out of the living wall.
  Origin at the face's back, its middle; the face out to -Y.
- mushrooms_1, mushrooms_2 (2026-12-04, the user: "Perhaps add some mushrooms that stick up here and here and that sway
  when we walk on it. This place needs identity!"): tall pale stalks, cold blue-green caps that glow faintly (the
  Hold's glowing fungus's light); scattered by hold_drawn.py over the floor, swaying as you pass (FoliageSway).
  Origin at its foot.
- eye_door: the door of eyes, its dressed jambs and lintel, its two pale leaves, six shut eyes painted in them (the
  game's own eyes, hold.py's, set over them: they open as you come near). Origin at its foot, its back 0.45 m behind
  (as hold_pieces' wall), its face out to -Y."""
import os

import genmesh

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
TEXTURES = os.path.join(REPO, "game", "Assets", "_Project", "Art", "Textures")

FACE_H = 1.1        # (the face slab's height as generated: the face itself about 0.85 m of it)
DOOR_H = 6.7        # (the door, lintel to foot: hold_pieces' built wall was 6.7 m)


def _face(folder):
    # (the slab: everything behind its front, y > 1% of its height from the middle, the face before it)
    return (folder, dict(height=FACE_H, triangles=6000, voxel=0.006, lift=(1.0, 1.0, 1.05), shift=(0.0, 0.0, -FACE_H / 2),
                         cut=lambda c: c[1] > 0.01 * FACE_H))


THINGS = {
    "signpost": ("hold_signpost", dict(height=1.6, triangles=4000, voxel=0.006, lift=(1.0, 1.0, 1.05))),
    "face_1": _face("hold_wall_face"),
    "face_2": _face("hold_wall_face_2"),
    "face_3": _face("hold_wall_face_3"),
    "mushrooms_1": ("hold_mushrooms", dict(height=1.15, triangles=5000, voxel=0.006, lift=(1.0, 1.0, 1.05))),
    "mushrooms_2": ("hold_mushrooms_2", dict(height=1.15, triangles=5000, voxel=0.006, lift=(1.0, 1.0, 1.05))),
    # (its back 0.45 m behind the origin: the door's depth is 1.89 m of 7.91 as generated, centred on y = 0)
    "eye_door": ("hold_eye_door", dict(height=DOOR_H, triangles=14000, voxel=0.012, lift=(1.0, 1.0, 1.05),
                                       shift=(0.0, 0.45 - 0.945 * DOOR_H / 7.91, 0.0))),
}
VARIANTS = [v for v, (folder, _) in THINGS.items() if os.path.exists(os.path.join(REPO, "art", "ai", folder, "trellis.glb"))]
if os.environ.get("HOLD_GEN_ONLY"):   # (HOLD_GEN_ONLY=signpost,face_1 tools/build-models.sh hold_gen: just those)
    VARIANTS = [v for v in VARIANTS if v in os.environ["HOLD_GEN_ONLY"].split(",")]


def build(variant):
    folder, spec = THINGS[variant]
    source = os.path.join(REPO, "art", "ai", folder, "trellis.glb")
    ob = genmesh.game_ready(source, os.path.join(TEXTURES, f"hold_gen_{variant}.png"), material="HoldPieceGen", **spec)
    ob.name = "HoldGen" + "".join(w.capitalize() for w in variant.split("_"))
    if variant.startswith("mushrooms"):
        # (the caps: by their shape, not their paint (the second's came out grey): faces lying flat-ish, up where the caps
        # are, never the upright stalks; they glow the Hold's glowing fungus's cold green)
        me = ob.data
        me.materials.append(kit.mat("HoldMushroomCap_Glow", "#3f6f69"))
        glow = len(me.materials) - 1
        n = 0
        for poly in me.polygons:
            if poly.center.z > 0.42 and abs(poly.normal.z) > 0.5:
                poly.material_index = glow
                n += 1
        print(f"[hold_gen] {variant}: {n} faces of its caps glow")
    return [ob]
