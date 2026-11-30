# The map editor (in Unity)

Started 2026-11-30 on branch `feature/map-editor`. The user: "I want to create an actual map editor. Not just the
drawing. I want actual assets to place. In that way I can work faster and test directly"; "Lets go with unity. Lets go
with everything to be placed. I wouldnt mind being able to shape terrain as well... We can go for large ambitions here".
The way of working it serves: **Claude drafts a level as a blueprint (the level file), the user opens it in Unity and
adjusts it by hand with the real assets, Claude fine-tunes what they placed.**

## The principles

- **The level file stays the source of truth** (`game/Assets/_Project/Levels/<level>.json`, format "level/2", see
  [level-editor](level-editor.md)). The Unity editor reads it and writes it back; the browser editor, the Blender
  growers (hub_drawn.py, hold_drawn.py) and the scene builders keep working on the same file. Nothing lives only in a
  scene: a scene is still built from the file.
- **Every entry has a stable `id`** (markers, floors, props, terrain stamps), so a thing in the scene and its entry in
  the file find each other. New ids are given out on load where missing or duplicated (the browser editor's
  "duplicate" copies an id).
- **Nothing the editor doesn't know is lost**: the file is edited as a JSON tree (Newtonsoft's JObject), only the
  fields touched are changed; unknown fields and notes ride along.
- **The real thing, not a stand-in**: what you place is the model the game uses, from a catalogue of everything
  placeable; once saved, the builder rebuilds it with its behaviour (lights, colliders, interactions).

## The parts

1. **The level format, extended**
   - `id` on every entry; markers may carry `yaw` and `scale` (when absent, the builder derives them as now).
   - `props`: anything placed freely: `{id, model, e, n, u?, yaw, scale, note, settings{}}`, `model` a path under
     `Art/Models` ("Environment/hub_gen_boulder").
   - `terrain`: stamps the grower applies to the ground: `{id, kind: raise|lower|flatten|smooth|paint, e, n, r,
     amount, paint: turf|dirt|rock|shingle|way}`.
2. **The catalogue**: everything placeable, grouped (set pieces = the marker kinds with their stickers; props = every
   environment model; creatures; interactables), with thumbnails rendered from the models. Built by script, so a new
   generated model shows up by itself.
3. **The builder's entries**: every marker and prop the builder makes is one object under its level's root, with a
   `LevelEntry` component (its id and kind) holding all the pieces made for it (a bonfire's pit, flames, light), so
   moving it moves all of them and saving reads it back.
4. **The editor window** (Window > MyGame > Level Editor): open a level (builds its scene if needed); the palette
   (search, groups, thumbnails); place by clicking in the Scene view (snapped to the ground, rotate with the wheel,
   scale with shift-wheel); select, move, rotate, duplicate, delete with Unity's own tools and undo; an inspector for
   an entry (its label, note, settings); **Save** (write the file); **Save & Play** (write, rebuild, play from where
   the Scene view looks).
5. **Terrain**: floors (islands, paths, rects) drawn and edited in the Scene view with handles (outline, radius,
   points, height); terrain stamps brushed on (raise, lower, flatten, smooth, paint the ground's kind); **Regrow**
   reruns the grower (Blender, headless, ~1 min) and rebuilds. Later, if it's too slow to work with: the ground's
   mesh made in C# for a live preview.

## The phases (one branch; each phase ends tested and is committed: the user, 2026-11-30, "yes, you can keep committing this")

1. The format (ids, props, yaw/scale) and the builder's entries (LevelEntry; props placed) for the Hub. Tests: a prop
   in the file is in the scene; a marker's entry moves as one.
2. The catalogue and its thumbnails.
3. The editor window: open, palette, place, select/move/rotate/delete, save; round trip tested (save, reload, same).
4. Save & Play; per-kind settings; Claude's blueprint workflow written down.
5. Terrain: floors with handles, stamps, Regrow.
6. The Hold's level (hold_drawn.py) the same way.

## Where it stands

- 2026-11-30: branch made from main (after the merge of feature/ai-models); this design.
- 2026-11-30, **phase 1 done** (not committed yet): `LevelFile` (Editor: the level as a Newtonsoft JObject, edited in
  place, written as the tools write it: a save of the_hub.json changed nothing but what was edited); every entry of
  the_hub.json has an id (`EnsureIds`: 124 given); hub_drawn passes `id`, `yaw` (spots' `hasYaw`) and `scale` into the
  spots; `LevelEntry` (Runtime/World): the builder makes each marker's pieces one entry (`Entry(m)`: the lantern,
  lamps, benches, smithy, ruins, walls, fires, hook posts, Warm Stones, rocks) or tags a composite's own objects
  (`Tag`: the hut, the merchant's rescue: her figure, cage, guards, wreck, lamp, her shop; the colossal oar); a
  marker's own `yaw`/`scale` win over the builder's derived ones. **Props** (`props` in the level file: `{id, model, e,
  n, u?, yaw, scale}`) are built (`HubProps`); the first: a heap of cargo by the merchant's shack (prop-1). Not entries
  yet: the landings and the boat (made from the jetties' floors: the terrain phase), the waiting souls (nothing built
  for them), hub_drawn's pier. HubLayoutTests.TheLevelsEntries_EachBuiltOnce_WithItsId. Newtonsoft is a direct package
  now (3.2.2).
- 2026-11-30, **phases 2 and 3 done** (the catalogue and the window):
  - **The builder reads set pieces from the level file** (HubFileMarks), not hub_drawn's spots: one placed or moved in
    the editor is built at once on a rebuild (a few seconds), its height from the spots while it hasn't moved, else a
    ray down onto the islands (off every built island: left out). Regrowing the islands (Blender, ~1 min) is only
    needed for the ground round things (growth cleared, ground levelled, ways).
  - **Anything placeable is built**: MainSceneBuilder.LevelPieces' `GenericPieces` (code -> builder: every Soured kind
    with a factory, Warm Stones, Ferry Nails, Held Breaths, Embers, provisions); the Hub builds every marker it doesn't
    handle itself from there (and a Laden or an archer that isn't the merchant's guard). `PieceModels`: the model
    standing for each code in the palette.
  - **LevelCatalogue**: 86 set pieces (the browser editor's sticker sheet, read from tools/level-editor/index.html, with
    variants where a word in the label changes the build: a lamp lit/dark/guttering, a fire lit/cold, a ruin's kind,
    the merchant caged/at home), 288 props (every environment model, by family). Thumbnails rendered with
    PreviewRenderUtility, cached per machine in game/Library/LevelEditorThumbs (rigged bodies framed by their mesh).
  - **LevelEditorWindow** (Window > MyGame > Level Editor): open the level; the palette (search, groups,
    thumbnails, "not built here" for kinds no builder makes yet); pick and click in the Scene view to place on what's
    under the mouse ([ ] turn, - = scale, Esc/right-click stop); clicking any piece selects the whole entry ("Whole");
    the selected entry's label and note edited in place; Save (only what changed: an untouched save leaves the file
    byte for byte the same), Save & Rebuild, Save & Play (plays from the ground under the Scene view's pivot).
  - **The yaw rule**: an entry remembers the yaw it was built with (`builtYaw`) and its turn then (`turnAtBuild`); a
    save writes built + turned since. A composite's tagged objects (the hut, the cage...) are moved, not turned.
  - Checked by driving the window from scripts: an untouched save changes nothing; a bench moved and turned, a rock
    deleted, a boulder and a Laden placed: the file had exactly those; rebuilt, the scene had them (the Laden alive).
  - The window's check: see phase 4.
- 2026-11-30, **phase 4 done**: **Save & Play** checked (rebuilt, played, the Apprentice set on the ground under the Scene
  view's pivot). **`LevelEditorChecks.RoundTrip()`** (menu Assets > MyGame > Level Editor Self-Check, or
  `unity command script eval 'return LevelEditorChecks.RoundTrip();'`): the window driven as a person would on the real
  level (an untouched save changes nothing; a bench moved and turned, a rock deleted, a boulder and a Laden placed: the
  file has exactly those; rebuilt, the scene has them, the Laden alive), everything put back after. The test assemblies
  can't reach the editor's code (Assembly-CSharp-Editor), hence a self-check: **run it after changing the editor**.
  **Claude's blueprint workflow** (below).

## Claude's blueprint workflow

1. Claude drafts or changes a level in its file (`Levels/<level>.json`): floors, markers (with notes saying why), props
   (`{id, model, e, n, yaw, scale}`); `LevelFile.EnsureIds` (or the editor's Open/Save) gives new entries ids.
2. If floors changed: regrow the islands (`tools/build-models.sh hub_drawn`, or the editor's Regrow), then rebuild the
   scene (`MainSceneBuilder.BuildHubLayoutLabFromCommandLine()`); markers and props alone: just rebuild.
3. The user opens it in the Level Editor, moves, adds, deletes, saves (their saves keep every note).
4. Claude reads what changed (`git diff` on the level file), fine-tunes (lights, dressing, tests), says what moved.

