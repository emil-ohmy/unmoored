# Where we left off

_Updated 2026-11-16, on the PC (the first session there)._

## The work in progress: the Hold, the tutorial level

Branch `feature/level-editor` (not merged to `main`). The repo is github.com/emil-ohmy/unmoored (the project's
codename, "unmoored"; the game is The Ferryman's Apprentice; the code still says MyGame).

The Hold is the game's opening, the tutorial, and the first level built from the level editor (see
[level-editor](level-editor.md)): `game/Assets/_Project/Levels/the_hold_spiral.json` → `hold_drawn.py` (the living cave
grown round its floors) → `MainSceneBuilder.HoldLayout` → `Lab_HoldLayout.unity` (Build Lab (The Hold, the level)).
`HoldLayoutTests` walk it as it's played and read the level's own file, so they follow its edits.

What's in it: one path winding a turn and a third inward (~195 m) to the Boss's chamber at the centre; the start on
the stone; the floor messages (dodge and strike, the Mooring post, healing, the hidden path, "Boss ahead"); the Kept
alone, then in twos; the Mooring post (the first lantern); a narrow optional way north to a grotto with a Warm Stone and
Obols; the door of eyes (a hint of a future path, says "..."); a one-way shortcut from the antechamber back to the
post; the arena's seal; the Hold, That Would Not Let Go; the way out behind its face, up to the Hub.

Done last (2026-11-03, commit 4ca1afd), after the user's play-testing: the seal truly sinks; the Boss's name comes up
only once its face is on screen; the walk from the seal to it is 11.6 m (was 19 m); its fall gets BossFall.Moment.

**The user's view (2026-11-16): "not really finished, but it's getting there."**

Done 2026-11-16 on the PC, from the user's notes after play-testing:
- **The opening** (their idea): you lie still in complete darkness; a lantern on the floor before you kindles; the words
  "Apprentice. Take light."; a prompt; you take it and rise (TheOpening; the Lie and Wake clips). The cave's lights
  come back nearest first; the Hold is named once you stand. Not yet seen by the user in play.
- **Harder**: the Apprentice starts with 50 health and 60 stamina (was 100 each); a heal mends 22.5. Game-wide.
- **The shortcut gate** no longer floats between the walls: jambs of the living stone run from them to its posts.
- **The floor** isn't bare black: lichen, moss and fungus (a few glowing faint green) along the walls' feet, black
  puddles, and a few things the kept dropped (a shoe, a comb, coins...). The user chose these over roots/tendrils.

Then (same day, the user's next notes):
- **The Mourner** on the hidden way (at the grotto's mouth, the MRN marker): see the brief. Its sounds are the Kept's,
  pitched down, for now: it wants its own (art/audio). The grotto's own Kept is still there too: both at once is hard
  for a tutorial's side way; ask the user whether to keep it.
- **Stamina** comes back slower (25/s after 0.9 s): spamming runs you dry.
- **Information in pale gold** (UiKit.Info; *marked* words): Ledger names, keys in hints, the voice's key words.
- **The tutorial is a voice** (VoiceLine, VOICE markers; subtitles low on the screen); one floor message left, "Try
  finger." The hint lines have a dark band behind them now (they read into the cave before).

Then (same day, the user's next notes):
- **The opening, slower and smooth**: the Wake clip is 6.6 s (was 3.3 s), keyed sparsely so the hands sweep; the
  lantern is taken by its ring and carried in the hand (TheOpening hangs it, swaying), held up out to the left, and
  hung at the hip, where it's handed over to the hip lantern (no jump). Darkness 4 s, the kindling 5 s.
- **Harder still**: 40 health, 50 stamina (a heal 18).
- "Try finger." moved down the way to just before the Boss.
- **The level editor stays in sync** (level-editor.md, "Keeping the editor in sync"): the level file is the source of
  truth; the editor reloads on outside changes, the server refuses stale saves.

2026-11-17: **the Hold (the Boss) reworked** after play-testing: its second phase is the turn (inside out: a great hand
where the face was, a head on each arm; your blows do nothing, its heads breaking on the stone kill it; to reach
you anywhere its arms slide out of the wall and the great hand lunges; stretching the forearms was tried and looked
wrong, so the chamber was shrunk to r 6 instead). **The Souls homage** in the level: signposts, four illusory walls
down a corridor west of the grotto (IW markers, hold_drawn.py's IllusoryWall0-3, IllusoryWall; a dark lid over the
corridor hides what's behind each till it's struck), floor messages, an Obol cache; the old
"Try finger." by the Boss is gone. Tests run silent now (Settings.Muted). Then: the "Boss is ahead" voice line is gone; a blow
landing on the Hold shows (its skin flashes pale, flakes and black ooze burst: Effects.Wound); a hand hanging idle
between blows can be struck, for half (HoldPart.Idle, idleVulnerability). Unity no longer takes input while
another window has focus (InputSystem.inputsettings.asset). **End of the 2026-11-17 session: the user will finish the
tutorial next session.** The hit effect hasn't been looked at from the game camera yet: ask how it reads.

2026-11-18: **impact** (the user: fighting lacks it; tutorial first, the rest of the game later). Every blow sounds of
what it lands on (Soured.impactSound over a softer oar hit: kept_impact on the Kept and the Mourner, the_hold_impact on
the Hold). **The Hold's scream** as it turns: the_hold_scream (4.5 s, four surges); the world freezes a breath
(HitStop), you're held braced (Apprentice.Cower), the camera and the pad shake with each surge (Rumble), rings and
streaks burst from its mouth (Effects.ScreamRing). The other areas' enemies still have only the oar's hit: give them
their own textures when the user moves on from the tutorial.
**The next steps (the user, 2026-11-18):** phase two's own music, building up through the scream; **one Healing
charge at the start, game-wide** (Embers and the merchant's upgrade raise it). Then leaving the Hold for the next
scene (Claude's view, unanswered: each Area its own scene, a fade and a short dark loading card while it loads in the
background, saved at the crossing). Then **the hub, much bigger** (its map first, drafted by Claude in the level
editor, the user edits it; not built yet). The user's answers:
- **~600 x 600 m** of water and islands; **free rowing** between them (some islands gated by the Hook's posts or the
  Stroke's currents).
- **The Ferryman's hut is one island** (you still climb up into it from the Hold); **a respite, Firelink-like**, on an
  island of its own: dilapidated, empty buildings, a lantern to light (the Mooring post).
- **The merchant**: found by boat, his boat wrecked on a far islet, Soured circling him; clear them, he gets into your
  boat, you row him to the respite, where he sells Pitch Pots and a healing upgrade.
- **Some islands have Soured**; the hut and the respite are safe. Some islands are secrets, some progression.
- **The Areas' ways are landings at the hub's edges** (the Drowned City west, the Orchard east, the Hall north),
  marked by their lanterns, placeholders for now. The Far shore's light still south-east.
This changes the brief's small Hub island (the brief still describes it): update the brief when the map is agreed.

Done the same day, while the user was at work: phase two's music (music_the_hold_turned, a 40 s loop at 96 bpm) comes
in on a build-up under the scream (music_the_hold_rise: MusicPlayer plays a Boss's IBossPhaseIntro, then starts the
phase's loop as it ends); one Healing charge at the start (Apprentice, SaveData, the lab's reset; only Lab_HoldLayout
rebuilt: the other scenes keep 3 till the full rebuild). **The hub's first draft** is `Levels/the_hub.json` (Claude's,
for the user to edit; not built): the Ferryman's isle south of the middle, the respite north-west of it, the merchant's
islet far south-west, the colossal oar (the landmark), secret islands (the bell tower's Ember, the hidden cove's
Charm, the sunken chapel, the stilt houses, the sandbar, the isle of graves, the dark lighthouse), the Hook's high
rocks and the reef strait east, the Stroke's whirlpool and the current north (cliffs either side of both), reed
shallows west, the Areas' quays and the Far shore. New stickers: HUT, BOAT, FAR, RU, WRK.

Then (same day, the user back: "build this in increments... start with the respite, where you begin, and the rescuing
of the merchant"; "make it possible to enter the tutorial boss's mouth and enter the new zone that way"; "think of
foliage and overall design. We need to create a vibe"):
- **Into the Hold's mouth** (SceneExit, behind the way out's unseen wall): walked on into the dark as the picture and
  the sound fade (SceneFader, longer), up into the Ferryman's hut in **Lab_HubLayout**. What you carry comes with you
  (SaveSystem.Cross: the slot written with the next scene; with no slot, SaveSystem.Carried); a slot remembers its
  scene (SaveData.scene; the title continues there) and keeps what was done in other scenes. **The user is to try
  this crossing; once it feels right, the tutorial is closed.**
- **The Hub, increment 1** (Lab_HubLayout, Build Lab (The Hub, the level)): hub_drawn.py grows the islands holding
  HUT, MP, WRK (BUILT) from the_hub.json; hub_foliage (asphodel, poppies, grass, ferns, bushes, willows, cypresses,
  dead trees, stumps, reeds, lilies) and hub_ruins (house_a/b, chapel, boathouse, storehouse, the merchant's stall,
  his wreck, the lantern's dais, the colossal oar) are new models. The respite's street lamps kindle from its lantern
  (LitWithPost); the merchant's rescue is MerchantRescue (his shop: Pitch Pots and one Ember for 600: the brief's one
  bought stat). The water goes with
  the camera (WaterFollow); rowing here, the camera pulls back and looks ahead of the bow (Boat.rowingZoom,
  leadSeconds; other scenes unchanged), the boat a little faster (5). Every landing has a stage out to deep water and
  a bell. Changed in the_hub.json (notes say why): the three Drowned round the merchant's rock moved out into open water;
  a landing (DK) added on his rock's north-east. Names: "The Ferryman's Isle", "The Waiting Hamlet" (ask the user).
- The user then: smaller, closer ("a bit of rowing should be enough", no far glow): the respite moved in ~20 m of water
  off the Ferryman's isle, his jetty turned west to face it (~35 m row), the merchant's rock ~40 m of water beyond; the
  Beacon (his lamp's glow at the screen's edge) removed. The rest of the map (the Areas' landings ~290 m out) still
  to be drawn in tighter when those increments come.
- The user again: "everything is too big now. Things need to be tighter"; stumps walked through; grass and bushes
  don't move. So: **the whole map drawn in to half** (~300 x 300 m: every distance halved, the
  Ferryman's isle r 28 → 15 with the hut its own size, the respite 0.6 of itself (66 x 42 m, the square r 12), the
  merchant's rock r 10; the jetty, its lamp, landing and boat redrawn; every note says why). The row to the respite is
  ~18 m, to his rock ~25 m. The camera pulls back less while rowing (rowingZoom 1.35, lead 1.6 s). **The growth
  moves** (FoliageSway: one manager; grass, asphodel, poppies, ferns, bushes and reeds lean in the wind and bend away
  from you and the boat, springing back with a wobble; lilies drift aside; pushing in rustles: foliage_brush, 4
  variants). Stumps are solid like the trees. Not checked from the game camera by the user yet: ask how it reads.
- The user: "decrease the distances between islands as well, it's a lot of rowing through nothing"; "a stylized
  minimap when you are on the boat... unexplored things as '?', when found, it highlights it". So: the respite 4 m
  south (its east end trimmed: it nearly touched his isle), the merchant's rock in to ~14 m of water off his jetty
  (was ~22); the stilt houses (a later increment) 12 m west (the respite had taken one in: a ruin in the water). The
  boat's water ends a little past the built islands' margins (Boat.lagoon from the spots' boxes: no rowing off into
  nothing). **The chart** (ChartMap, MyGame/Chart): out only while you row, bottom right above the Obols, north up,
  centred on the boat: an ink night-chart baked by hub_drawn.py (tools/blender/chart.py: parchment land, inked
  coast, hachures, ripple rings, dotted ways, ruins cross-hatched, trees, jetties; Art/Textures/hub_chart.png, and
  hub_chart_ids.png: which island, how far from its shore). An island not found is a dark smudge with a "?" (on the
  rim, pointing, if it's off the chart); come within 7 m of its shore, by boat or on foot, and it's found: when the
  chart's next out its ink spreads from where you found it (a gold front; chart_ink: a quill and a soft chime), its
  coast glows gold a while, its name is written in. Lit lanterns show as flames. Saved (SaveData.charted). His isle
  is known from the start. Not seen by the user yet: ask how it looks, its size and corner.
- The user: the islands' ground "very low resolution and boxy, extra ugly on the merchant isle" (the planks look
  nice); the merchant's landing buggy (the boat at a strange angle, then snapping into the ground: "the bridge needs
  to be longer"); the Drowned round him too hard without a ranged attack: "put the merchant in a cage, with some other
  enemy guarding it. Maybe an archer and a regular one". So: **the ground** is one material coloured per vertex
  (HubGround_Vertex; the Toon shader's _VertexColor, set on import for "_Vertex" materials; off everywhere else),
  smoothly shaded with normals from the height field (no seams between tiles), its kinds blending softly (turf, worn
  ways, shingle, wet stones, mud, steep rock), mottled at two scales; it was a material per 0.5 m square, shaded flat.
  The squares are real flagstones (a running bond, ~1.1 m, dark joints). His rock: rounded swells, darker hollows,
  lichen; dead trees only along its edge. **His rock's jetty** (a path floor, east, ~11 m, like the Ferryman's) out to
  deep water; every landing now moors on the side facing his hut (where you row in from), unless too shallow.
  **The rescue**: he's in an iron cage (hub_ruins "cage", CG marker, a new sticker), a Laden by it and a Laden archer
  behind; beat them, "Open the cage" (its door swings wide), then as before. The Drowned are gone from his rock.
- The user then: two archers instead (done: the Laden's now an archer); the turf greener, it was "very milky"
  (done); stuck in a house on the respite (the boathouse: its caved-in roof's planks and fallen ridge made wedges;
  every ruin is now its walls (solid) and what lies about (hub_ruins' "...Loose": no colliders); a test walks into
  each and out); the respite too big, "a lot of walking to see anything" (redrawn: 46 x 40 m, the square r 8 up a few
  steps from the beach, the storehouse by the landing, the ruins round the square; each marker now belongs only to
  its nearest island: the respite had taken the Ferryman's landing in); **a real map**: the character screen's Map
  page (M; Select on a gamepad, where there's a chart; elsewhere Select is still the character screen), the whole
  chart large, you on it (a hull rowing, a ringed dot on foot); ChartMap.View draws both it and the corner chart.
- The user: stuck in the merchant's house (the storehouse) again; the ground "slimy... blends... no distinctness".
  The storehouse: a probe test (every 0.6 m of its floor, walk out) found his shop and stall in its doorway (shut in,
  once he's home: the shop's now 2.4 m out in front) and a pocket by its shelves and a roof post (the shelves don't
  block now, higher and shallower; the posts a metre off the walls). **The ground** has its own shader, MyGame/Ground:
  the mesh says only what the ground is per vertex (worn way, shingle, turf / stone / bare rock), the shader cuts
  each edge crisp along a world-space noise and draws each kind's detail per pixel (turf in three-tone patches with
  blade strokes and speckle, dry patches; worn earth with a few stones; shingle as pebbles; rock in cracked plates
  with lichen; wet above the waterline, mud below, rock where it's steep), lit as Toon. Its colours are the
  material's properties (tune them in the Inspector on hub_drawn's HubGround_Ground). Not yet seen by the user.
- The user: "better, but... find our art style back": the shingle drawn on the ground looked like tiles, "human made
  rather than natural"; more on the other ground; the islands spread out again, "medium range". So: MyGame/Ground is
  flat colour in two or three tones per kind, in crisp patches (no pebbles, cracks or strokes drawn on it: the
  world's flat-toned, faceted look; the detail lies on it as objects, as in the Hold); the stones are objects:
  hub_foliage "pebbles" (faceted, a hand across, no outline: "ShoreStone" materials) strewn thick along every shore
  and into the shallows, a few on the ways, and "stones" (knee-high), scattered over the merchant's rock too. The
  respite 10 m north and 4 m west, the merchant's rock 6 m west and 8 m south: ~20-25 m of water between the islands.
- 2026-11-19, the user: "move the initial boat post to the right, and north-east will be the respite instead. That
  way, the western stuff is off the beaten path and requires exploration, to find the merchant"; the ground darker
  ("doesn't quite match the dark and moody vibe"), mixed with dirt patches and whole areas of dirt. So: his jetty on
  the east of his isle, his boat moored on its north side (facing the respite: hub_drawn's RESPITE_AT); the respite
  north-east of his isle (~30 m row); the merchant's rock stays south-west, behind his isle; the colossal oar (and
  the two Drowned by it, not built yet) moved west into the open water where the respite was (it stood where the
  respite now is). The turf darker, and bare earth breaks through it, in patches and now and then whole stretches
  (MyGame/Ground's _Dirt, _DirtDark). The small pebbles kept off the waterline (the water swallowed them).
- Open: the other islands (secrets, gates, the Areas' landings, the Far shore) are the next increments; the Kept-style
  enemies on the hub islands; the merchant's own sounds; whether 300 x 300 m is right (5 m/s: ~1 min across).

A cancelled test run can leave Time.timeScale at 0, which the Editor saves (ProjectSettings/TimeManager.asset): every
test then hangs. HoldLayoutTests resets it now; if tests ever hang, check that first. Only Lab_HoldLayout is rebuilt: the old Hold
lab and the gallery still have the Boss's old form till the full rebuild before merging.

**End of the 2026-11-16 session: the user says the tutorial (the Hold) is nearly done.** Open questions left with
them: keep the grotto's Kept next to the Mourner?; the Mourner's own sounds; delete the stale Lab.unity (nothing
builds or loads it).

Next session: ask how the opening, the Mourner and the harder numbers feel in play, and whether the floor wants more or less (the
densities are GROWTH / DROPPED_PER_M2 in hold_drawn.py). Also check the level file for edits they made in the editor
(`git diff` on the json; their notes on floors and markers say what they want).

## On the PC

- Set up 2026-11-16: Unity 6000.6.8f1 (Unity CLI, `C:\Program Files\Unity\Hub\Editor\`), Blender 5.2.4, Git for
  Windows with LFS, ffmpeg 9.0, clone at `C:\Users\emile\Projects\unmoored`, on this branch.
- The `tools/*.sh` scripts now run on both machines (Git Bash on Windows): `tools/env.sh` finds Blender, its Python
  and Unity per OS. Checked on the PC: build-models, build-audio (byte-identical output), preview-poses, unity.sh
  open. Not yet re-checked on the Mac.
- The project has com.unity.pipeline (2026-11-16): Claude rebuilds scenes in the user's open Editor through the Unity
  CLI (CLAUDE.md, Workflow), so the user never has to run a Build menu item. On the Mac: install the Unity CLI
  (`curl -fsSL https://unity.com/install.sh | bash`) if it isn't there, and pull; the package comes with the project.
- On the Mac, port 8765 is the user's own watcher.py; the level editor uses 8777.
