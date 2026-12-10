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
    # (2026-12-04, later, the user: "Perhaps we should find some other look for the hold when it comes to signposts and
    # lanterns and such? ... a pale sort of ore or rock"; "the walls... doesnt look like running sludge"): the signs as
    # pale ore tablets leant on the walls, the Mooring post a pale torch (white flames: the builder's), tar runs hung on
    # the walls (TarRun). Origins at their foot.
    "tablet": ("hold_stone_tablet", dict(height=1.25, triangles=4000, voxel=0.008, lift=(1.0, 1.0, 1.05))),
    # (the torch 1.25 m: at 2.1 m it was "way too big", the user, 2026-12-04)
    "torch": ("hold_pale_torch", dict(height=1.25, triangles=5000, voxel=0.008, lift=(1.0, 1.0, 1.05))),
    # (2026-12-10, the user: "Instead of walls, perhaps make it a stony fence, which works with the signpost-design in
    # coloring"; "the gate which we open should be stone as well"; the Mooring post "a version of the one we use above,
    # but a stone version"): the fence a section 2.2 m long (hold_drawn.py's FENCE_STEP), laid end to end; the gate's
    # leaf, swung as the wooden one; the Hub's three piles in pale stone.
    "fence": ("hold_stone_fence", dict(width=2.2, triangles=3000, voxel=0.008, lift=(1.0, 1.0, 1.05))),
    "gate": ("hold_stone_gate", dict(height=2.2, triangles=5000, voxel=0.008, lift=(1.0, 1.0, 1.05))),
    "piles": ("hold_stone_piles", dict(height=2.1, triangles=6000, voxel=0.008, lift=(1.0, 1.0, 1.05))),
    "tar": ("hold_tar_drips", dict(height=1.6, triangles=5000, voxel=0.008, lift=(1.0, 1.0, 1.05))),
    # (its back 0.45 m behind the origin: the door's depth is 1.89 m of 7.91 as generated, centred on y = 0)
    "eye_door": ("hold_eye_door", dict(height=DOOR_H, triangles=14000, voxel=0.012, lift=(1.0, 1.0, 1.05),
                                       shift=(0.0, 0.45 - 0.945 * DOOR_H / 7.91, 0.0))),
}
VARIANTS = [v for v, (folder, _) in THINGS.items() if os.path.exists(os.path.join(REPO, "art", "ai", folder, "trellis.glb"))]
if os.environ.get("HOLD_GEN_ONLY"):   # (HOLD_GEN_ONLY=signpost,face_1 tools/build-models.sh hold_gen: just those)
    VARIANTS = [v for v in VARIANTS if v in os.environ["HOLD_GEN_ONLY"].split(",")]


def drop_painted(ob, texture, test):
    """Faces whose painted colour (at their UVs' middle, 0..1) `test` accepts, gone: the brick ledge the tar's concept drew
    it pouring over (brown: its red well over its blue), so only the tar hangs on the wall."""
    import bmesh
    import bpy
    import numpy as np
    img = bpy.data.images.load(texture, check_existing=True)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    me = ob.data
    uv = me.uv_layers.active.data
    doomed = set()
    for poly in me.polygons:
        u = sum(uv[i].uv[0] for i in poly.loop_indices) / poly.loop_total
        v = sum(uv[i].uv[1] for i in poly.loop_indices) / poly.loop_total
        c = px[min(h - 1, max(0, int(v * h))), min(w - 1, max(0, int(u * w))), :3]
        if test(c):
            doomed.add(poly.index)
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in doomed], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(me)
    bm.free()
    return len(doomed)


def build(variant):
    folder, spec = THINGS[variant]
    source = os.path.join(REPO, "art", "ai", folder, "trellis.glb")
    ob = genmesh.game_ready(source, os.path.join(TEXTURES, f"hold_gen_{variant}.png"), material="HoldPieceGen", **spec)
    ob.name = "HoldGen" + "".join(w.capitalize() for w in variant.split("_"))
    if variant == "tar":
        n = drop_painted(ob, os.path.join(TEXTURES, "hold_gen_tar.png"), lambda c: c[0] > 0.16 and c[0] > c[2] * 1.5 and c[0] > c[1] * 1.15)
        print(f"[hold_gen] tar: its ledge's {n} faces cut away")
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
