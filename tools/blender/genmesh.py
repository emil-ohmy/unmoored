"""Generated models made game-ready (branch feature/ai-models): a mesh made by an image-to-3D model (TRELLIS.2: a GLB,
~300,000 triangles, a 2048 px painted texture) brought in at the game's size and budget.

    ob = genmesh.game_ready(source_glb, texture_png, triangles=12000, height=1.15)   # or width=6.0

The steps (each learned on the Apprentice, 2026-11-20):
  - only the model's own mesh (a GLB may carry a stray box), its transform baked in;
  - welded at its texture seams (positions only), reduced (collapse) to `triangles`: the painted texture carries the
    detail (a reduced mesh holds up well to ~12,000 for a character; much lower and it tears);
  - every face turned outward (the generated mesh's were partly inside out: culled as back faces, drawn by the outline
    pass in ink: black specks all over);
  - scaled to `height` or `width` (metres), stood on its feet at the origin, centred;
  - a clean texture layout of its own and the original's colour baked onto it (reduced with the original's layout,
    triangles stretched across the painting's pieces: specks again);
  - the texture's gaps filled from the colours round them, and its colours lifted (TRELLIS bakes some shading in);
  - saved to `texture_png`; the mesh gets one plain material `material` (the scene builder gives it the texture on
    MyGame/Toon's _BaseMap).
`drop` (optional) takes a predicate over a loose part's (centre, face count) and drops the parts it accepts (debris
the image-to-3D model kept: fallen leaves under a belly)."""
import math
import os

import bmesh
import bpy
import numpy as np

import kit


def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def import_glb(path):
    """The GLB's own mesh (the biggest; anything else it carried removed), its transform baked in."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    ob = max((o for o in new if o.type == "MESH"), key=lambda o: len(o.data.vertices))
    for o in new:
        if o is not ob:
            bpy.data.objects.remove(o)
    ob.parent = None
    ob.data.transform(ob.matrix_world)
    ob.matrix_world.identity()
    return ob


def outward(me):
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()


def drop_parts(me, drop):
    """Loose parts `drop(centre, faces)` accepts, removed."""
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    seen, doomed, parts = set(), [], 0
    for f in bm.faces:
        if f.index in seen:
            continue
        stack, island = [f], []
        while stack:
            g = stack.pop()
            if g.index in seen:
                continue
            seen.add(g.index)
            island.append(g)
            for e in g.edges:
                stack.extend(h for h in e.link_faces if h.index not in seen)
        centre = sum((g.calc_center_median() for g in island), island[0].calc_center_median() * 0) / len(island)
        if drop(np.array(centre[:]), len(island)):
            doomed += island
            parts += 1
    bmesh.ops.delete(bm, geom=doomed, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(me)
    bm.free()
    return parts


def bake(high, low, size=2048):
    """The high mesh's painted colour, baked onto the low mesh through a fresh layout of its own (Cycles)."""
    me = low.data
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    me.uv_layers.new(name="Baked")
    bpy.ops.object.select_all(action="DESELECT")
    low.select_set(True)
    bpy.context.view_layer.objects.active = low
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.003)
    bpy.ops.object.mode_set(mode="OBJECT")
    target = bpy.data.images.new("baked", size, size, alpha=True)
    mat = bpy.data.materials.new("BakeTarget")
    mat.use_nodes = True
    node = mat.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = target
    mat.node_tree.nodes.active = node
    me.materials.clear()
    me.materials.append(mat)
    # The high mesh's colour as emission (no lighting baked in).
    for m in high.data.materials:
        if not (m and m.use_nodes):
            continue
        tex = next((n for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image and n.image.colorspace_settings.name == "sRGB"), None)
        if tex is None:
            continue
        out = next(n for n in m.node_tree.nodes if n.type == "OUTPUT_MATERIAL")
        emit = m.node_tree.nodes.new("ShaderNodeEmission")
        m.node_tree.links.new(tex.outputs["Color"], emit.inputs["Color"])
        m.node_tree.links.new(emit.outputs["Emission"], out.inputs["Surface"])
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 1
    bpy.ops.object.select_all(action="DESELECT")
    high.select_set(True)
    low.select_set(True)
    bpy.context.view_layer.objects.active = low
    reach = max(high.dimensions) * 0.012
    bpy.ops.object.bake(type="EMIT", use_selected_to_active=True, cage_extrusion=reach * 0.4, max_ray_distance=reach, margin=16)
    return target


def lifted(img, path, levels=0.82, gamma=0.92, colour=1.08):
    """The painted colours: gaps filled from the colours round them; lifted (levels, gamma, a touch more colour);
    saved to `path`."""
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    rgb = px[..., :3]
    empty = (px[..., 3] < 0.5) | (rgb.sum(axis=-1) < 0.03)
    for _ in range(24):
        if not empty.any():
            break
        acc = np.zeros_like(rgb)
        cnt = np.zeros(empty.shape, np.float32)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ok = ~np.roll(empty, (dy, dx), axis=(0, 1))
            acc += np.roll(rgb, (dy, dx), axis=(0, 1)) * ok[..., None]
            cnt += ok
        fill = empty & (cnt > 0)
        rgb[fill] = acc[fill] / cnt[fill][:, None]
        empty = empty & ~fill
    rgb = np.clip(rgb / levels, 0, 1) ** gamma
    grey = rgb.mean(axis=-1, keepdims=True)
    rgb = np.clip(grey + (rgb - grey) * colour, 0, 1)
    px[..., :3] = rgb
    px[..., 3] = 1.0
    name = os.path.splitext(os.path.basename(path))[0]
    out = bpy.data.images.new(name, w, h, alpha=True)
    out.pixels.foreach_set(px.ravel())
    out.filepath_raw = path
    out.file_format = "PNG"
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save()
    return out


def game_ready(source, texture, triangles, height=None, width=None, material="Generated", drop=None, lift=(0.82, 0.92, 1.08),
               voxel=None, mirror=False, sink=0.0, cut=None, rotate=None, shift=(0.0, 0.0, 0.0), strays=False):
    """(see the module's notes) `voxel` (metres): first thicken it a little and rebuild the surface as one closed shell at
    that resolution, then reduce it: for a mesh of thin open sheets (the Laden's robe: reduced as it was, it tore into
    spikes; rebuilt without thickness, it crumbled); the colour still comes from the original, so the detail is kept.
    `mirror`: flipped left to right (a concept that holds things in the other hands from the skeleton's).
    `sink` (metres): lowered by this much once sized (the Drowned: its origin is the waterline at its waist, its rags
    hang below). `cut(centre)`: faces whose centre (metres, sized and sunk) it accepts are removed before anything else
    (a part the game has as a model of its own: the Watchman's post, the Thresher's wheels). `rotate` (x, y, z degrees):
    turned first (the Moth, drawn from above: its wings stood in the picture's plane). `shift` (x, y, z metres): moved by
    this once sized (the Widow: her train trails far behind her, so her body stood ahead of the middle)."""
    ob = import_glb(source)
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
    bm.to_mesh(me)
    bm.free()
    if strays:
        # (loose pieces far off the body, before it's sized: the Ferryman's chest came with a fragment metres away, and
        # sized with it, the chest was a speck; the body: its vertices between the 2nd and 98th percentiles, half again)
        co = np.array([v.co[:] for v in me.vertices])
        lo, hi = np.percentile(co, 2, axis=0), np.percentile(co, 98, axis=0)
        mid, half = (lo + hi) / 2, (hi - lo) / 2 * 1.5 + 1e-6
        print(f"[genmesh] {drop_parts(me, lambda c, n: bool(np.any(np.abs(c - mid) > half)))} stray pieces dropped")
        # (and spikes: vertices far out of it, joined to it by a sliver; gone with their faces)
        bm = bmesh.new()
        bm.from_mesh(me)
        far = [v for v in bm.verts if np.any(np.abs(np.array(v.co[:]) - mid) > half)]
        bmesh.ops.delete(bm, geom=far, context="VERTS")
        bm.to_mesh(me)
        bm.free()
        print(f"[genmesh] {len(far)} stray vertices dropped")
    # Its size and place first (the drop predicate and the bake work in metres).
    co = np.array([v.co[:] for v in me.vertices])
    if rotate:
        from mathutils import Euler
        co = co @ np.array(Euler([math.radians(r) for r in rotate]).to_matrix()).T
    lo, hi = co.min(axis=0), co.max(axis=0)
    s = height / (hi[2] - lo[2]) if height else width / (hi[0] - lo[0])
    centre = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]])
    flip = np.array([-1.0 if mirror else 1.0, 1.0, 1.0])
    me.vertices.foreach_set("co", ((co - centre) * s * flip - np.array([0.0, 0.0, sink]) + np.array(shift)).ravel())
    me.update()
    if cut:
        bm = bmesh.new()
        bm.from_mesh(me)
        doomed = [f for f in bm.faces if cut(np.array(f.calc_center_median()[:]))]
        bmesh.ops.delete(bm, geom=doomed, context="FACES")
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(me)
        bm.free()
        print(f"[genmesh] {len(doomed)} faces cut")
    if drop:
        print(f"[genmesh] {drop_parts(me, drop)} loose parts dropped")
    high = ob.copy()
    high.data = me.copy()
    bpy.context.scene.collection.objects.link(high)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    if voxel:
        # (its cloth given a little thickness first: a sheet with no inside can't be wrapped, it crumbles into bits)
        so = ob.modifiers.new("Thick", "SOLIDIFY")
        so.thickness = voxel * 1.5
        so.offset = 0.0
        bpy.ops.object.modifier_apply(modifier=so.name)
        rm = ob.modifiers.new("Shell", "REMESH")
        rm.mode = "VOXEL"
        rm.voxel_size = voxel
        rm.adaptivity = 0.0
        bpy.ops.object.modifier_apply(modifier=rm.name)
        print(f"[genmesh] rebuilt as one shell at {voxel * 1000:.0f} mm: {len(me.polygons)} faces")
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    mod = ob.modifiers.new("Reduce", "DECIMATE")
    mod.ratio = min(1.0, triangles / tris)
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=mod.name)
    outward(me)
    for p in me.polygons:
        p.use_smooth = True
    lifted(bake(high, ob), texture, *lift)
    bpy.data.objects.remove(high)
    me.materials.clear()
    me.materials.append(kit.mat(material, "#ffffff"))
    print(f"[genmesh] {os.path.basename(source)}: {tris} -> {sum(len(p.vertices) - 2 for p in me.polygons)} triangles")
    return ob


def glow_where(ob, texture, test, material, colour, where=None):
    """Faces of a game-ready model whose painted colour `test(rgb)` accepts (sampled at each face's UVs' middle, 0..1)
    get the material `material` (a "..._Glow": the game makes it emissive, as a code-built lantern's glass): a generated
    lamp's amber panes (2026-11-26: TRELLIS paints the glass; only a _Glow material lights). `where(centre)`: only faces
    whose middle (metres, x y z) it accepts (the respite's lantern post, 2026-11-30: its pole the same orange as its
    glass, the lantern a height band of its own). Returns how many."""
    img = bpy.data.images.load(texture, check_existing=True)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    me = ob.data
    uv = me.uv_layers.active.data
    me.materials.append(kit.mat(material, colour))
    index = len(me.materials) - 1
    n = 0
    for p in me.polygons:
        u = sum(uv[i].uv[0] for i in p.loop_indices) / p.loop_total
        v = sum(uv[i].uv[1] for i in p.loop_indices) / p.loop_total
        rgb = px[min(h - 1, max(0, int(v * h))), min(w - 1, max(0, int(u * w))), :3]
        if test(rgb) and (where is None or where(tuple(p.center))):
            p.material_index = index
            n += 1
    print(f"[genmesh] {n} faces made {material}")
    return n


def stylise(objects, texture_in, texture_out, colours=7, triangles=None, blur=5, darker=0.88, duller=0.18, seed=7, flat=True):
    """A generated model pulled into the world's style (look development, 2026-11-24: painted, finely textured models
    sat pasted-in on the flat-toned, faceted world; the Apprentice, simple and boldly coloured, fit): its mesh reduced to
    a coarse faceted shape (`triangles`, flat-shaded: the game's toon light does its shading), its painted texture
    smoothed of fine detail (a box blur of `blur` px, twice) and cut to a few flat tones (`colours`: k-means), pulled a
    little darker and duller (towards the world's deep, quiet colours)."""
    import bpy
    for ob in objects:
        if ob.type != "MESH":
            continue
        if triangles:
            now = sum(len(p.vertices) - 2 for p in ob.data.polygons)
            if now > triangles:
                mod = ob.modifiers.new("Stylise", "DECIMATE")
                mod.ratio = triangles / now
                bpy.context.view_layer.objects.active = ob
                for o in bpy.context.scene.objects:
                    o.select_set(o is ob)
                bpy.ops.object.modifier_apply(modifier=mod.name)
        if flat:
            for p in ob.data.polygons:
                p.use_smooth = False
    img = bpy.data.images.load(texture_in)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    rgb = px[:, :, :3]

    def box(a, r):
        c = np.cumsum(np.pad(a, ((r + 1, r), (0, 0), (0, 0)), mode="edge"), axis=0)
        a = (c[2 * r + 1:] - c[:-2 * r - 1]) / (2 * r + 1)
        c = np.cumsum(np.pad(a, ((0, 0), (r + 1, r), (0, 0)), mode="edge"), axis=1)
        return (c[:, 2 * r + 1:] - c[:, :-2 * r - 1]) / (2 * r + 1)
    for _ in range(2):
        rgb = box(rgb, blur)
    flat = rgb.reshape(-1, 3)
    rng = np.random.default_rng(seed)
    sample = flat[rng.choice(len(flat), min(60000, len(flat)), replace=False)]
    centres = sample[rng.choice(len(sample), colours, replace=False)]
    for _ in range(14):
        d = ((sample[:, None, :] - centres[None]) ** 2).sum(-1)
        near = d.argmin(1)
        for k in range(colours):
            if np.any(near == k):
                centres[k] = sample[near == k].mean(0)
    grey = centres.mean(1, keepdims=True)
    tones = np.clip((centres + (grey - centres) * duller) * darker, 0, 1)
    out = np.empty_like(flat)
    for i in range(0, len(flat), 262144):
        chunk = flat[i:i + 262144]
        out[i:i + 262144] = tones[((chunk[:, None, :] - centres[None]) ** 2).sum(-1).argmin(1)]
    px[:, :, :3] = out.reshape(h, w, 3)
    res = bpy.data.images.new(os.path.basename(texture_out), w, h)
    res.pixels = px.ravel()
    res.filepath_raw = texture_out
    res.file_format = "PNG"
    res.save()
    print(f"[genmesh] stylised: {colours} tones -> {texture_out}")
