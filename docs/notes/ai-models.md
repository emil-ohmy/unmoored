# Generated models (the AI pipeline)

## The recipe: remaking a creature in the round, cartoony style (the user, 2026-11-30)

The user: most creatures will be remade "in the more round cartoony style", one by one as we play; already right: the
tutorial's (the Hold's) and the overworld's (the Hub, the boat). The Laden archer (2026-11-26) is the worked example:
1. **Spec**: `art/ai/<name>/spec.json`: a two- or three-sentence `description` (round, heavy, a few big simple parts,
   what it carries; keep what the game reads: glowing eyes, a lantern), `pose` "standing upright in an A-pose, arms held
   out from the body, empty hands with fingers apart, nothing held", `style_refs: []`. Keep the old `description` as
   `old_description`.
2. **Concepts**: `tools/ai-model.sh concept <name> 4` (FLUX.2-dev, the house style in words). Pick the clearest A-pose:
   convert the webp (`ffmpeg -i x.webp x-picked.png`), `tools/ai-model.sh pick <name> x-picked.png`.
3. **Mesh**: `tools/ai-model.sh mesh <name> 1024` (TRELLIS.2: ZeroGPU quota; a RuntimeError is often passing: retry).
   The raw `trellis.glb` is git-ignored (too big for LFS): it stays on the machine that made it.
4. **Measure**: `"$BLENDER" -b --python tools/blender/measure_glb.py -- art/ai/<name>/trellis.glb <height> <out>`:
   shoulders, elbows, wrists, eyes, lantern, pack on the 10 cm grid (front: x; side: y, -y its front).
5. **Rig**: `art/models/characters/<name>_gen.py`: update LANTERN / EYES / BONES to the new body, `lift=(1.0, 1.0, 1.05)`
   (FLUX concepts are evenly lit); `tools/build-models.sh <name>_gen`. A "hands come off ... by N cm" warning is normal
   when the old body showed it too: check the clip sheet (`tools/blender/clip_sheet.py`) instead.
6. **In the game**: it's in `MainSceneBuilder.GeneratedVersions` already if a generated version existed; rebuild the
   scenes it's in (or all, `BuildAllFromCommandLine`), run their tests; then the user judges it in play.

Since 2026-11-20 (branch `feature/ai-models`) the user is trying to raise the models' fidelity by generating them:
concept art from an image model, a textured mesh from TRELLIS.2, made game-ready and rigged with the code-built model's
own skeleton and clips (so the game drives it exactly as before). The user's verdict on the first: "absolutely
fantastic". The code base and the code-built models stay; a builder constant picks which model a scene uses
(`ApprenticeModel`, `LadenModel` in MainSceneBuilder, `FatherMothModel` in MainSceneBuilder.Orchard).

**Where things stand: `art/ai/STATUS.md`** (written by `tools/ai-model.sh status`): every model in the project and the
stages it has reached (Spec, Concepts, Picked, 3D mesh, Game-ready, Rigged, In the game, Approved). Each generated model
has `art/ai/<name>/spec.json` (what it is, how to prompt it, what stays code-built, what's next, its history),
`concepts/` (every candidate), `concept.*` (the one picked), `trellis.glb` (its mesh).

## The steps

1. **Concept.** `tools/ai-model.sh concept <name>` (Gemini API, Nano Banana Pro) needs billing on the user's Google
   AI Studio project (the free tier allows no image requests; Google AI Pro includes ~$10/month of credits once
   billing is set up with a $5 prepayment). Until then the user makes concepts in the Gemini app from the spec's prompt
   and saves them to Downloads; Claude files them in `concepts/` and picks with `tools/ai-model.sh pick <name> <file>`.
   Every concept carries the style references (`art/ai/style/`: concepts the user approved). Rules for 3D: one
   subject, A-pose (arms out, fingers apart), front three-quarter, plain grey background, even light, no outlines.
   What the game drives (an oar, a heap, glowing parts) is left out: it stays code-built.
   **The default since 2026-11-25: `tools/ai-model.sh concept <name> [4]` is FLUX** (`pro`/`flash` for Gemini). Its prompt
   is pipeline.py's `FLUX_CREATURE`/`FLUX_PROP` + `FLUX_STYLE` (the user: "keep it simple. Outlines are important"):
   the subject first, a few big chunky parts with deep grooves between them (the game's outline traces each), clear
   earthy colour blocks, no fine detail, no drawn outlines; no image attached. Keep a spec's description to two or three
   sentences. The first made with it: the sea chest (style_test_chest4).
   FLUX.2-dev (from 2026-11-25): FLUX.2 [dev] on Black
   Forest Labs' own Hugging Face Space, through gradio_client like TRELLIS (free on the Pro account's GPU time, about a
   minute an image, 768x1024 webp). It needs a **short prompt, subject first** (the spec's own `prompt`): given the
   long Gemini prompt it painted a night scene from its first sentence and ignored the rest. A spec's `style_refs`
   (paths under art/ai/) replace the style folder's references; with the Apprentice attached FLUX copies his hood, so
   name what to take from it (or attach nothing). Hugging Face's paid route (Inference Providers) gives Pro only $2 a
   month, so Spaces it is. A FLUX concept is evenly lit with no shading baked in: game-ready it with
   `lift=(1.0, 1.0, 1.05)` (the usual lift is for TRELLIS's baked shading). Seen from the game camera high above, a
   figure shows mostly its lit tops and looks paler than it is: judge colour in LookdevCompare's close shots.
2. **Mesh.** `tools/ai-model.sh mesh <name> [512|1024|1536]`: TRELLIS.2 on Hugging Face (Microsoft's Space, through
   gradio_client in `.ai-deps/`; the user's account is Pro), ~2 minutes. 1024 for characters, 1536 for a big boss.
3. **Game-ready.** `tools/blender/genmesh.py` `game_ready()`: the GLB's own mesh, welded, reduced (12-24k triangles),
   faces outward, scaled to the code-built model's size, a clean texture layout with the original's colour baked onto
   it, the gaps filled and the colours lifted (TRELLIS bakes some shading in), saved to `Art/Textures/<name>.png`.
   **Thin open sheets** (cloth: the Laden's robe) tear into spikes when reduced: pass `voxel=0.01` (thickened 1.5 cm,
   rebuilt as one closed shell, then reduced). Check the vertex count: about half the faces for a whole mesh; more
   vertices than faces means it came apart.
4. **Rigged.** A short script per creature, `art/models/characters/<name>_gen.py`, calling **`tools/blender/genrig.py`**
   (since the second batch; the Apprentice, the Laden and Father Moth were done by hand before it): the code-built
   script run with its bones moved to where the new body has its parts, *before its clips are worked out* (the clips
   bend arms onto what they hold with kit.reach from the rest bones: patching BONES after the script has run leaves
   the clips bending the old arms); for a skeleton built from joint constants (the Kept) the constants are replaced
   instead. Of the code-built body only what the game drives is kept (by bone: a bow, a pole, a watch; by material:
   glows, moved into the new eyes and lantern); faces of the new body the game finds by name are tagged
   (`Claw_Painted`: a swipe's tip); skin weights to the nearest bones (`core` keeps a smock off the arms, `pins` bind a
   lantern to one bone). Measure first (`tools/blender/measure_glb.py`: front and side views at game size on a 10 cm
   grid: shoulders, elbows, wrists, eyes, lantern), then check every clip (`tools/blender/clip_sheet.py`).
   **Unity:** `MainSceneBuilder.GeneratedVersions` lists the creatures whose generated version `Place()` uses
   everywhere; `PaintGenerated` gives every material named `...Gen` or `..._Painted` the texture (keeping the name's
   start, so Swoosh and GlowCentre still find them). Take a name out of the list to have the code-built one back.
5. **In the game**, judged by the user; `tools/ai-model.sh mark <name> approved` when they say so.

The second batch (2026-11-20, while the user was away): the Laden archer, the Gleaner, the Clinger, the Keener, the
Kept, from the user's concepts (`art/ai/PROMPTS.md`). Lessons: a mesh with thin parts (rags, long fingers) tears into
blades when reduced: `voxel=` (6 mm for a small creature's fingers, 1 cm for robes); check the rest render, not just the
triangle count (the Clinger reduced to only 41,000 of the 12,000 asked: a sign). A concept holding things in the other
hands from the skeleton's: `mirror=True` (the Keener). Keep the code-built size when the game depends on it (the
Clinger rides the Apprentice's back: 1.05 m, not the concept's tall figure). TRELLIS can drop a small part (the
Keener's lantern): keep the code-built one.

The third batch (2026-11-21): the Drowned, the Moth, the Mourner, Punctual, the Watchman, the Wound, the Thresher, the
Unparted (husband and wife: the wife a Clinger with her own body, `Clinger(..., model: "unparted_fast")`), the
Anchoress, the Widow, the One Who Waits. New options: genmesh `rotate` (a concept drawn from above or side-on: the
Moth, the Thresher), `sink` (an origin that isn't the feet: the Drowned's waterline), `shift` (a body off the mesh's
middle: the Widow's train), `cut(centre)` (what the game has as its own model: the Watchman's post, a duplicate
lantern); genrig `forbid` ({bone prefixes: region}: a robe hanging beside the hands kept off the arms, the usual fix for
slabs stretching up with raised arms), `patches` ((old, new) source text: joints set on a shared line or in a loop),
`pins` taking a region (a wheel bound to its bone). Lessons: print each bone's vertex bounds when slabs appear (a
mismeasured joint leaves part of a limb unbound); when the concept's limbs are much shorter than the code-built ones
the fight is built round (the One Who Waits' 6 m lever arms), keep the code-built limbs; size a Boss by the brief (the
Anchoress, half again a Laden: 2.4 m) so its arms reach what its clips hold. The friendly characters (the Merchant, the
Nailwright, the Lamplighter) had no code-built skeleton that fits a figure with empty hands (the souls' clips grip what
they carry): they're rigged on **`townsfolk.py`**, a skeleton and clips made for generated bodies (Idle, Talk, Bow, and
Work by its WORK constant: "hammer", "light", "rummage"; joints are constants each `<name>_gen.py` sets; it declares
SKELETON_ONLY, so build-models.sh doesn't export it alone). **The new Hold** (the user's decision, 2026-11-21): the
generated face and arms stand before the way out (they hide it); dying, it crumbles back into the wall and the tunnel
shows. Its turned form (phase two) gets a concept of its own (`art/ai/the_hold_turned`), swapped in at the scream. Not
done yet: both Holds' rigs; the Soul (its picked concept is the old hooded one the user wanted changed).

Lessons: a body built like the code-built one (the Apprentice, the Laden) rigs well; one built differently (Father
Moth's upright Santa body on the old horizontal moth's skeleton) moves but needs its clips adapted. The concept's pose
should match the skeleton's rest pose (arms out where its arms are, a boss's shears forward if its attacks reach
forward). Specks of black on a generated model are faces inside out (the outline draws them): genmesh turns them.

See [where we left off](where-we-left-off.md).

**The First of the Kept** (2026-11-23, the Hold's new Boss, on kept.py) taught two lessons, both now in genrig:
- **Rig at the size the clips were written for.** The code-built clips key places in metres (where a wrist reaches,
  how far a foot steps, a lunge): rigged at 5 m on the Kept's 1.1 m clips, its windup's raised arm landed in its chest
  and its swipe stretched into a strand. Now it's rigged at 1.2 m and `genrig.scale_up(armature, [mesh], k)` scales the
  finished rig, body and every keyed position (3.6 m in the game).
- **Part limbs fused to the body.** TRELLIS makes one shell: arms hanging against the flanks were joined to them, and
  a lifted arm pulled the side up in sheets. `genrig.part(mesh, armpit=region)` cuts every face joining an arm to the
  body (and to the chest below the shoulder, `armpit`), caps each side, and splits the weights. Check for it: count the
  edges joining arm-weighted to body-weighted vertices below the shoulder.
Also: a kept glow's `moves` scale spreads a pair of eyes apart as well as enlarging them (keep it 1 when the
constants already place them).

**The Ferryman's hut** (2026-11-23, the first thing that isn't a creature): a house you walk in, come up into through
its floor, and whose roof fades when you're inside can't be one generated model. So **the building is code**
(`art/models/environment/ferryman_hut.py`: every board its own, bowed, twisted, tapered, chipped, gapped, a few patched
or missing; the frame leaning; a lopsided sagging roof), **painted with generated textures** (`kind: "texture"` specs:
a flat, seamless, evenly lit painting; the hut's boards each take one of six painted boards, the roof and footing are
mapped by where they are; `MainSceneBuilder.PaintHut`), and **its things are generated props** (`kind: "prop"`:
`hut_gen.py`, placed by the hut's script, which writes `ferryman_hut.places.json` for the builder and builds their
glows where they go). Lessons:
- **Small props often come apart** (reduced, they tear into shards with the texture ripped across): `voxel` at about
  1% of their size (5 mm for a 0.5 m jar). Check the triangle count: far over the target is the sign.
- **A reduction can grow a spike** metres long out of a sound mesh (the chest): `voxel` fixes it; genmesh `strays`
  drops loose pieces and vertices far off the body before sizing.
- **A concept's stray floor or crate** comes with it: `sink` then `cut` below the floor (the rope and net).
- **Measure a prop before placing it** (its front, its pane, its bracket's plate, its wicks): a window's panes may be
  solid dark geometry at its back, not a hole.
- **Code what TRELLIS can't read**: a lid drawn lying at an angle came out a slab on a stand; a "boathook" concept drew
  someone holding it; a coarse rebuild lost a stool's colour. Simple things (a lid, poles, a stool) are better as code
  in the building's own textures anyway.

**Generated growth** (2026-11-26, a test: hub_gen.py, see where-we-left-off): trees and a bush from FLUX + TRELLIS read
far richer than the code-built ones from the game camera. A willow's thin strands came through at voxel 12 mm reduced to
14,000 triangles (from 5 million). Things that move by their shape (flames) stay code: TRELLIS freezes them; generate
what holds them (the fire pit) and burn code flames in it.

**More props from the default prompt** (2026-11-26, later): the open journal, a rug, a bed, the boat, a road lamp.
Lessons: a rug's concept draws its motif raised (an oar lying on it): press the mesh flat (hut_gen.py FLAT) and the
texture keeps the motif. Check a prop's proportions at the size you give it (the bed, sized by height, was 1.37 m
long). A vessel's hull came twice as deep as the code-built one: sink it so its rim rides where the game expects
(the seats, the water's lid). **Glowing parts** (a lamp's panes) come painted: genmesh `glow_where` gives the faces of
a painted colour a `_Glow` material (sample the texture's colours first: the panes had no blue, the iron always some).
A concept's front (the chest's lock, the journal's reading side, the bed's foot) faces the room at a yaw of about 180.


**The Hold's pieces** (2026-12-04, the user: "the overall vibe is too basic compared to all work we did with the hub...
The signs should be made using trellis, also the faces in the walls. The giant door can be made using trellis as
well"): `hold_gen.py` (signpost, face_1..3, eye_door; MainSceneBuilder.HoldLayout's `HoldGenerated`). Lessons:
- **A relief on a slab** (the faces): cut the slab away with genmesh `cut` (everything behind the slab's front), so
  only the face pushes out of the living wall. Measure the side view first: the face lay in front of y = 0.01 x height.
- **Seen from high above**, a face looking straight out and an upright sign are edges: the faces turned up 20° and
  1.6x bigger, the signs leant back 22° (as the wall eyes are tilted).
- **Painted near white** (the door's leaves, the faces) glares under the Hold's lamps: the material's _BaseColor tints
  it back to the kept's grey-violet.
- **A generated prop on the way** gets a simple collider, not its mesh's (the sign's plank leaning over the path caught
  the Apprentice): a thin pole, as thin as the old post, since the tests walk right up to read it.
- **The game's moving parts over painted ones**: the door's six painted eyes, each with a real WallEye over it, sunk to
  the leaf by a ray (EyeDoorEyesGen).
The floor and walls got their detail in the shader, not as textures: Toon's `_Mottle` (flat-toned plates of the rock,
broad damp and dry stretches, seeps down the walls, a wet foot), by material name in ModelImportRules' HoldPatches.

**The Hold, given identity** (2026-12-04, later, the user: "It still doesn't look great... This place needs identity!"):
- **The mushrooms** (hold_gen.py's mushrooms_1/2, scattered by hold_drawn.py's GROWTH, swaying: FoliageSway): their caps
  glow, picked **by shape, not paint** (flat-ish faces up where the caps are): the second's caps came out grey in the
  texture, and a colour test found none of them.
- **The carved faces**: hold.py's reliefs were most of the faces you see (43 along the walls, besides the FACE markers'
  five): hold_drawn.py's GEN_FACES leaves them out of the wall and writes their places (spots' "reliefs") for the
  generated faces. The hands stay carved.
- **Pools** (hold_drawn.py's POOL_*; MyGame/Pool; HoldPools: rings where anything wades, hold_wade a stride): a flat pool
  catches a light all at once and glares white: tiny glints and enough stir to break them into sparkles.
- **Sludge down the walls** (Toon's _Sludge, on HoldWall_* by ModelImportRules): first too little (a hairline: check
  coverage by painting it red), then its glints too big (the streams read as pale birch bark): small hard glints, a
  faint pale bead on each lump, long thin streams, and the wall's own patches quieter.
- **A ShaderLab [Header()] can't hold a colon**: the shader stops loading, and every model imported meanwhile loses
  its shader (reimport them all once it's fixed).

**The Hold, round three** (2026-12-04, later still, the user: "The walls still look strange... doesnt look like running
sludge. The light casts weirdly against it... I want the walls to look distinct from the floor"; the user chose painted
walls + real tar):
- **Effects drawn on a surface don't read as matter.** The shader's sludge had no shape, and the bumps it faked by bending
  the normal lit oddly. What worked: a **generated painting** of the wall (art/ai/hold_wall_texture, made to tile by
  `tools/blender/tileable.py`: its middle square, blended with itself shifted by half) wrapped round the walls from the
  side they face (Toon's `_WallMap`, MainSceneBuilder.PaintHoldWalls on copies of the cave's wall materials), and the
  sludge as **3D tar runs** (hold_gen.py's tar, hung where hold_drawn.py's TAR_APART says, sagging: TarRun).
- A concept's stray support (the tar poured over a brick ledge): hold_gen.py's `drop_painted` cuts faces by their paint.
- The Hold's own pale pieces: signs as pale ore tablets leant on the nearest wall (read from the floor in front), the
  Mooring post a pale torch with white flames (fire_basket recoloured: M_PaleFlame_*), the Apprentice's lantern
  generated (lantern_gen.py) and hung from its Lantern bone, the code-built one drawing nothing (MyGame/Nothing).

**The Hold's walls, round four** (2026-12-10; the painted walls were "too detailed compared to the floor"): told from
the floor by **value and edge, not detail** (MainSceneBuilder.ShadeHoldWalls, on copies of the cave's materials): the
floor a little lighter (the lit stage), the walls near-black violet, darker toward a wet, glinting foot, a thin pale
crest where each turns over, its top beyond dark (Toon's _Crest: what the camera sees of a wall is mostly its top, so a
crest on everything facing up turned whole tops pale), the veins glowing faintly with the breath (_BreathPulse).
Tune by stages, live, from the game camera, then write it down. Colours set from code here are linear.
