"""A generated body rigged on a code-built creature's own skeleton and clips (branch feature/ai-models). What the
Apprentice, the Laden and Father Moth each did by hand, for every creature after them:

    return genrig.build("laden_archer.py", body, bones={...}, keep_bones=("Bow", ...), moves={...})

  - `body`: the game-ready mesh (genmesh.game_ready);
  - the code-built script (art/models/characters/<script>) is run with its bones moved to where the new body has its
    parts (`bones`: {name: (head, tail, parent)}, merged into its BONES before its clips are worked out, so the clips
    that bend limbs onto what they hold (kit.reach) bend these bones);
  - of the code-built body only what the game drives is kept: the parts on `keep_bones` (a bow, a pole, a watch: by
    the bone they hang from) and the materials in `keep_materials` ("Material", or "Material@Bone": only on that
    bone); `moves` shifts a kept material's faces so their centre is a given point, `point` or `(point, scale)` (the
    eyes' glow to the new face, the belt lantern's glow into the new lantern's glass);
  - `tags`: faces of the new body given a material name the game looks up (a swipe's claw tip: "Claw_Painted"), each
    [(material, centre, radius)]; the scene builder paints them with the body's texture, keeping the name;
  - skin weights: each vertex to its nearest bones (`skin`: the bones the body may follow; up to three, by inverse
    distance); `pins`: {bone: (centre, radius)}: what's within the radius follows that bone alone (a lantern on a cord).
Returns [armature, mesh], as a model script's build() does."""
import os
import re
import runpy
import tempfile

import bmesh
import bpy
import numpy as np
from mathutils import Vector

import kit

CHARACTERS = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "art", "models", "characters"))


def run_script(script, bones, constants=None, patches=()):
    """The code-built script run with `bones` merged into its BONES before anything after them (its clips) is worked
    out, and each of `constants` ({name: value}) set in place of the script's own top-level `NAME = ...` line (for a
    skeleton built from its joints' places: the Kept's), and each of `patches` ((old, new) source text) replaced (what
    isn't a constant: the Wound's legs, made in a loop). Returns its globals."""
    with open(os.path.join(CHARACTERS, script), encoding="utf-8") as f:
        src = f.read()
    for old, new in patches:
        if src.count(old) != 1:
            raise RuntimeError(f"{script}: the patch's text is there {src.count(old)} times: {old[:60]!r}")
        src = src.replace(old, new)
    for name, value in (constants or {}).items():
        src, n = re.subn(rf"^{name} = .*?\n(?=\S)", f"{name} = {value!r}\n", src, count=1, flags=re.M | re.S)
        if n != 1:
            raise RuntimeError(f"{script}: no top-level {name} = ...")
    m = re.search(r"^BONES = \{.*?^\}\n", src, flags=re.M | re.S)
    if not m:
        # (a skeleton worked out by a function, the Hold's: right after that line, so what's derived from it after
        # (its heads, fingers, the great hand) follows the bones moved)
        m = re.search(r"^BONES = \S.*\n", src, flags=re.M)
    if not m:
        raise RuntimeError(f"{script}: no BONES = ... at the top level")
    src = src[:m.end()] + "BONES.update(__GEN_BONES__)\n" + src[m.end():]
    path = os.path.join(tempfile.gettempdir(), "genrig_" + script)
    with open(path, "w", encoding="utf-8") as f:
        f.write(src)
    return runpy.run_path(path, init_globals={"kit": kit, "__GEN_BONES__": bones})


def dominant_groups(ob):
    names = {g.index: g.name for g in ob.vertex_groups}
    out = []
    for v in ob.data.vertices:
        best = max(v.groups, key=lambda g: g.weight, default=None)
        out.append(names.get(best.group) if best else None)
    return out


def strip(mesh, keep_bones, keep_materials, moves):
    """The code-built body off but for what the game drives; `moves` shifts kept materials into place."""
    me = mesh.data
    names = [m.name.split(".")[0] if m else "" for m in me.materials]
    owner = dominant_groups(mesh)
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    own = {v: owner[v.index] for v in bm.verts}

    def kept(f):
        name = names[f.material_index]
        if name in keep_materials:
            return True
        if any(k == f"{name}@{own[f.verts[0]]}" for k in keep_materials):
            return True
        return all(own[v] in keep_bones for v in f.verts)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not kept(f)], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    for name, to in moves.items():
        to, scale = (to, 1.0) if not isinstance(to[0], (tuple, list)) else to
        if name.startswith("@"):  # (everything kept on that bone: a whole lantern)
            verts = {v for f in bm.faces for v in f.verts if own[v] == name[1:]}
        else:
            verts = {v for f in bm.faces if names[f.material_index] == name for v in f.verts}
        if verts:
            c = sum((v.co for v in verts), Vector()) / len(verts)
            for v in verts:
                v.co = Vector(to) + (v.co - c) * scale
    bm.to_mesh(me)
    bm.free()


def tag(body, tags):
    """Faces of the new body within each sphere given that material (named for the game's lookups)."""
    me = body.data
    for name, centre, radius in tags:
        me.materials.append(kit.mat(name, "#ffffff"))
        index = len(me.materials) - 1
        c, n = np.array(centre), 0
        for p in me.polygons:
            if np.linalg.norm(np.array(p.center[:]) - c) < radius:
                p.material_index = index
                n += 1
        print(f"[genrig] {n} faces tagged {name}")


def weights(body, bones, skin, pins, core=None, forbid=None):
    """Each vertex to its nearest bones in `skin` (up to three, by inverse distance); pinned spheres (or regions) to one
    bone.
    `core` (metres): no arm bone takes a vertex nearer the middle than that (a smock beside the arm stays on the body).
    `forbid`: {bone name prefixes: region(co) -> mask}: those bones take no vertex in the region (the Drowned's coat
    hanging beside its hands stays off its arms)."""
    me = body.data
    co = np.array([v.co[:] for v in me.vertices])
    D = []
    for name in skin:
        a, b = np.array(bones[name][0], float), np.array(bones[name][1], float)
        d = b - a
        t = np.clip(((co - a) @ d) / max(d @ d, 1e-9), 0, 1)
        dist = np.linalg.norm(co - (a + t[:, None] * d), axis=1)
        if core and name.startswith(("Arm", "Fore", "Hand")):
            dist = np.where(np.abs(co[:, 0]) < core, 10.0, dist)
        for prefixes, region in (forbid or {}).items():
            if name.startswith(prefixes):
                dist = np.where(region(co), 10.0, dist)
        D.append(dist)
    D = np.stack(D, axis=1)
    W = 1.0 / (D * D + 0.002) ** 2
    order = np.argsort(-W, axis=1)
    keep = np.zeros_like(W, bool)
    np.put_along_axis(keep, order[:, :3], True, axis=1)
    W = np.where(keep, W, 0)
    W /= W.sum(axis=1, keepdims=True)
    names = list(skin)
    for bone, pin in pins.items():
        # (a sphere, (centre, radius); or a region, region(co) -> mask: a wheel)
        near = pin(co) if callable(pin) else np.linalg.norm(co - np.array(pin[0]), axis=1) < pin[1]
        W[near] = 0
        if bone not in names:
            names.append(bone)
            W = np.concatenate([W, np.zeros((len(co), 1))], axis=1)
        W[near, names.index(bone)] = 1
        print(f"[genrig] {int(near.sum())} vertices pinned to {bone}")
    for j, name in enumerate(names):
        g = body.vertex_groups.new(name=name)
        for i in np.nonzero(W[:, j] > 0.01)[0]:
            g.add([int(i)], float(W[i, j]), "REPLACE")


def build(script, body, bones=None, keep_bones=(), keep_materials=(), moves=None, tags=(), skin=None, pins=None, constants=None, core=None,
          forbid=None, patches=()):
    g = run_script(script, bones or {}, constants, patches)
    armature, mesh = g["build"]()
    final = g["BONES"]
    strip(mesh, set(keep_bones), set(keep_materials), moves or {})
    tag(body, tags)
    weights(body, final, skin or [b for b in final if b not in keep_bones], pins or {}, core, forbid)
    kit.skin(body, armature)
    for o in bpy.context.scene.objects:
        o.select_set(False)
    body.select_set(True)
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.join()
    print(f"[genrig] {script}: {sum(len(p.vertices) - 2 for p in mesh.data.polygons)} triangles, {len(bpy.data.actions)} clips")
    return [armature, mesh]


def scale_up(armature, meshes, k):
    """A rig made bigger by `k` once it's built: the rest bones, the bodies, and every keyed bone position (each in its
    bone's own space, in metres). For a body rigged at the size its clips were written for (they key wrists' places,
    steps and lunges in metres: the First of the Kept is rigged at the Kept's size, then scaled up), so the clips fit
    it as they fit the original."""
    import bpy
    from mathutils import Matrix
    scale = Matrix.Scale(k, 4)
    for ob in meshes:
        ob.data.transform(ob.matrix_world.inverted() @ scale @ ob.matrix_world)
        ob.data.update()
    for o in bpy.context.scene.objects:
        o.select_set(False)
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode="EDIT")
    to_world, to_local = armature.matrix_world, armature.matrix_world.inverted()
    ends = {b.name: (to_local @ scale @ to_world @ b.head, to_local @ scale @ to_world @ b.tail) for b in armature.data.edit_bones}
    connected = {b.name: b.use_connect for b in armature.data.edit_bones}
    for b in armature.data.edit_bones:
        b.use_connect = False
    for b in armature.data.edit_bones:
        b.head, b.tail = ends[b.name]
    for b in armature.data.edit_bones:   # (as they were: a connected bone ignores its keyed position)
        b.use_connect = connected[b.name]
    bpy.ops.object.mode_set(mode="OBJECT")
    keyed = 0
    for action in bpy.data.actions:
        for layer in action.layers:
            for strip in layer.strips:
                for bag in strip.channelbags:
                    for fc in bag.fcurves:
                        if not fc.data_path.endswith(".location"):
                            continue
                        for kp in fc.keyframe_points:
                            kp.co.y *= k
                            kp.handle_left.y *= k
                            kp.handle_right.y *= k
                        fc.update()
                        keyed += 1
    print(f"[genrig] scaled up {k:.3f}: {len(ends)} bones, {len(meshes)} bodies, {keyed} keyed positions")


def part(ob, limbs=("Arm", "Fore", "Hand"), body=("Spine", "Hips", "Leg", "Shin", "Foot"), armpit=None):
    """Limbs parted from the body where they were rebuilt fused to it (TRELLIS makes one shell: an arm hanging against
    the flank, a hand against the thigh): lifted, the arm pulled the side of the body up after it in long sheets (the
    First of the Kept). Every face joining a `limbs` vertex to a `body` one is cut (each vertex by its strongest bone;
    the shoulder, limb to chest, stays joined), each side's cut closed on its own (a fan to the middle of its edge:
    closed rings and the armpit's open slit alike, the new faces wound as their neighbours), and the weights split:
    the body's vertices lose the limbs' bones and the limbs' the body's."""
    import bmesh
    me = ob.data
    names = {g.index: g.name for g in ob.vertex_groups}
    def side_of(groups):
        if not groups:
            return 0
        n = names[max(groups.items(), key=lambda kv: kv[1])[0]]
        return 1 if n.startswith(limbs) else 2 if n.startswith(body) else 0
    bm = bmesh.new()
    bm.from_mesh(me)
    deform = bm.verts.layers.deform.verify()
    side = {v: side_of(dict(v[deform])) for v in bm.verts}
    old = {e for e in bm.edges if e.is_boundary}
    def parted(face):
        sides = {side[v] for v in face.verts}
        if sides >= {1, 2}:
            return True
        # (`armpit`: region(centre) -> bool, where a limb is cut from the chest too: below the shoulder joint)
        return armpit is not None and sides >= {0, 1} and armpit(face.calc_center_median())
    cut = [f for f in bm.faces if parted(f)]
    bmesh.ops.delete(bm, geom=cut, context="FACES_ONLY")
    bmesh.ops.delete(bm, geom=[e for e in bm.edges if not e.link_faces], context="EDGES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    uv_layers = list(bm.loops.layers.uv.values())
    # Each new edge of the cut, by the side its one face is on, in the direction that face runs it.
    edges = {1: [], 2: []}
    for e in bm.edges:
        if not e.is_boundary or e in old:
            continue
        loop = e.link_loops[0]
        s = 1 if any(side[v] == 1 for v in loop.face.verts) else 2
        edges[s].append((loop.vert, loop.link_loop_next.vert, loop))
    capped = 0
    for s, es in edges.items():
        # (in pieces: the edges joined at their ends)
        parent = {}
        def find(v):
            while parent.get(v, v) is not v:
                v = parent.get(v, v)
            return v
        for a, b, _ in es:
            ra, rb = find(a), find(b)
            if ra is not rb:
                parent[ra] = rb
        pieces = {}
        for a, b, loop in es:
            pieces.setdefault(find(a), []).append((a, b, loop))
        for piece in pieces.values():
            ring = {v for a, b, _ in piece for v in (a, b)}
            mid = bm.verts.new(sum((v.co for v in ring), piece[0][0].co * 0) / len(ring))
            weights = {}
            for v in ring:
                for gi, wt in v[deform].items():
                    weights[gi] = weights.get(gi, 0.0) + wt / len(ring)
            for gi, wt in weights.items():
                mid[deform][gi] = wt
            side[mid] = s
            for a, b, loop in piece:
                try:
                    f = bm.faces.new((b, a, mid))
                except ValueError:
                    continue
                for uv in uv_layers:   # (the texture where the cut was)
                    f.loops[0][uv].uv = loop.link_loop_next[uv].uv
                    f.loops[1][uv].uv = loop[uv].uv
                    f.loops[2][uv].uv = loop[uv].uv
                capped += 1
    # The weights split: neither side pulls on the other.
    limb_groups = {i for i, n in names.items() if n.startswith(limbs)}
    body_groups = {i for i, n in names.items() if n.startswith(body)}
    for v in bm.verts:
        drop = limb_groups if side.get(v) == 2 else body_groups if side.get(v) == 1 else set()
        d = v[deform]
        for gi in [gi for gi in d.keys() if gi in drop]:
            del d[gi]
        total = sum(d.values())
        if total > 0:
            for gi in list(d.keys()):
                d[gi] = d[gi] / total
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    me.update()
    print(f"[genrig] {ob.name}: limbs parted from the body: {len(cut)} faces cut, {capped} faces closing the cuts")
