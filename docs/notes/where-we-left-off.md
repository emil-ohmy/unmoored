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

2026-11-23 (branch feature/ai-models): **the Hold's Boss is now the First of the Kept** (FirstKept, first_kept_gen: a Kept
grown huge, 3.6 m; its Swipe, Backhand and two-handed Slam; held to its wall till half, then torn free and walking;
nothing shed: the user found the shed Kept annoying). It stands against the chamber's north wall before the way out
(hiding its tunnel; the way out opens when it falls). **The chamber grown** for it (the user: "very small, if this thing
is supposed to move around"): in the_hold_spiral.json the chamber circle is now r 10.5 at (0, 1.5) (was r 6 at 0, 0), the
HOLD marker (0, 5) (was 0, 1), the seal AG (0, -9.5) (was 0, -6.1); the editor's HOLD sticker renamed. The camera draws
back and leans to it as you come in (FirstKept.pullBack, lean); its name once it's on screen. The Hold, That Would Not
Let Go stays in Lab_Hold (its lab, its tests), "in the arsenal". **Not yet seen by the user in the level.**

2026-11-23 (later): **the Ferryman's hut rebuilt** (the user: "it might be too small really. it should feel like a
strange home"; "take your time... aim for perfection"): `ferryman_hut.py` (7.6 x 6 m and a lean-to east with his bed;
leaning, a lopsided sagging roof, a leaning chimney, a round window, a stovepipe, the Ferryman's mark as a weather vane),
the generated textures and 12 generated props (`hut_gen.py`); the south walls above 1.05 m fade with the roof so the
camera sees the room. Placed by `MainSceneBuilder.HubHutWithin` (both Hub scenes). the_hub.json's HUT note, hub_drawn's
LEVELLED/CLEAR and the door's way updated for its size. **Not yet seen by the user.**

2026-11-25: **looking for the art direction** (the user: the new hut "doesn't look very nice... the old jetty planks
actually look nicer"; "I really like the new characters"). Renders in the user's Desktop folder "Hut look development"
(MainSceneBuilder.Lookdev: LookdevHut A-H, LookdevCrisp, LookdevCompare, LookdevHutPlain). Found: the world reads best
simple, flat-toned and dark (the jetty, the old hut); generated things designed in the Apprentice's own style (text-only
prompts: pipeline.py's WORLD_STYLE; art/ai/style_test_*) fit far better than the first generated props, the deeper
sculpted (v3: style_test_merchant3_gen, style_test_chest3) better still, but the Apprentice is still crisper (a few big
simple shapes, hard edges, flat colour). The user's verdict: "the issue is the detailed things".
**The hut rebuilt plain** (the user: "make the house in the old version, with dark wooden planks that were simple. Just
like how the bridge/jetty"; planks not upright): ferryman_hut.py keeps its size and shape, gentler; lapped weatherboards
laid across (clinker, as a boat's strakes), the jetty's flat plank tones, a roof of long lapped boards in the old hut's
greys, the quay's stone; no textures. **Every generated thing taken out of it** (the user: "we'll take this step by step
later"): only code is left (the door, the windows, a stone hearth, the trapdoor's lid, two stools), its light the
hearth's (dimmer). The Merchant (style_test_merchant_gen) still stands by the hut. Next: find the things' style step by
step, starting with one object at a time.
Then (the user: "more rickety and not as symmetrical... a bit too perfect"): the hut racked and lopsided (leaning east,
its east end north; the north eave 0.4 m lower; the gables' overhangs unlike; the ridge sagging; courses not level,
boards' ends dropping and sticking out past the corners, a few missing or patched; the roof's boards warped, ragged at
the edges, one or two gone; the chimney leaning). The windows: warm glass outside only, dark night glass inside (the
two faces had shared a plane and flickered); their warmth outside goes off while you're inside (it shone in through the
walls). **The user checks looks in the game themselves: don't make screenshots for them each time** (render only to
check work, into the scratchpad).
Then: more planks missing (holes of one to three courses broken out of most walls, ragged; a hole in each roof slope;
the roof's deck black beneath); grass tufts at the hut's foot and a few on its roofs (ferryman_hut.py's tufts() into
places.json; hub_foliage's grass, swaying on the hut's own FoliageSway); a window box under the south window (code:
poppies, asphodel, leaves, a trailing plant).

**2026-11-25 (later): more grass; the Merchant as a creature; concepts from FLUX.2.** The hut's grass tripled
(ferryman_hut.py tufts(): 102: a clump at every corner, closer clumps along the walls, a looser ring of small single
tufts further out; 4 on the roofs); both Hub scenes rebuilt, Hub tests pass. The user, comparing concepts: the
Merchant (style_test_merchant3) is far more detailed than the Apprentice, with a real human face: "better that it's a
creature", simpler, rounder, more outlines. `art/ai/style_test_merchant4`: a round toad-like creature in a mustard
hooded shawl and plum robe, a small three-drawer cabinet on her back; four concepts from FLUX.2-dev (the new `flux`
choice in `tools/ai-model.sh concept`, see ai-models.md), two with the Apprentice as reference, two without, also in
the user's lookdev folder ("merchant creature (FLUX.2)"). Waiting for the user to pick one; then TRELLIS.2 and rigged
on townsfolk.py as merchant3 was. Their folds are softer than the Apprentice's (his catch the outline): push "deep
folds" harder if it reads blurry in the game.
Then the user picked concept 7 (grim, a backpack): `style_test_merchant4_gen.py` (TRELLIS.2, 1.35 m, rigged on
townsfolk.py), standing by the hut in Lab_HubLayout at a new level marker **STY** ("a style test", the_hub.json, west of
the door steps; a sticker in the editor's Souls group; MainSceneBuilder.HubLayout's StyleTestModel says which model).
Take the marker away once judged. LookdevCompare now shows her in merchant v2's place. Found on the way: **the
townsfolk never idled** (TownsfolkClips looked clips up as "Idle"; the FBX names them "TownsfolkRig|Idle"): fixed, and
HubLayoutTests.TheTownsfolk_Idle checks it. Hub and Main scene tests pass.
Later still: the hut's grass hugs its walls (tufts(): 90, all within 0.3 m of the wall foot, the outer ring gone); the
Ferryman's isle keeps about a third of its scattered flowers (hub_drawn.py growth(): `flower_kept`, by position, so no
other island moved). **FLUX is now the concept step's default**, with a house-style prompt in words (ai-models.md); the
first prop from it, the sea chest (style_test_chest4), stands in the hut by the north wall (ferryman_hut.py THINGS, a
box collider). A short film of running in and out of the hut: `HutFilmTests` (runs when HUT_FILM is set in the Editor's
process: `System.Environment.SetEnvironmentVariable` through `unity command script eval`), mixed by mix_recording.py
(music now optional), builds/film-hut/hut-film.mp4, also in the user's lookdev folder. The Apprentice has no footstep
sounds: the film's sound is the island's ambience and a rustle.

**2026-11-26: the Hub darker, lit by fires and lanterns; the hut furnished.** The user: "darken the environment
overall, and add some more light sources instead... a nicer looking fire inside the fireplace... a big bonfire a bit
south of the house and some lanterns"; "a desk, where we will add a book... the journal of the ferryman"; "be smart
when to use trellis + concept, and when to model stuff yourself". So:
- **Darker**: HubWideNight's moon 0.65 -> 0.38, its sky light and mist about a third darker (Lab_HubLayout only).
- **Fires**: `fire.py` (hearth, bonfire, candle: low-poly flame cones in the torch's Torch..._Glow materials, logs,
  stones); `MainSceneBuilder.FireAt` gives each its own MyGame/Flame material (its flame base and height: the shader
  sways by height above `_FlameBase`), a flickering light, embers and tongues (TorchFlame, now with `scale` and
  `tongues`) and the torch's crackle. The hearth's old embers and log are now its fire. **The bonfire** is a new level
  marker **FIRE** (the_hub.json, south of the hut's door and the way; a sticker in Places; hub_drawn CLEAR 2.6).
- **Lanterns**: two LT markers on the way's north side (to the jetty); a lantern on the hut's wall by the door (with the
  roof's part: from above, mostly its light shows, the eave hides it); a lantern hung in the lean-to.
- **His things** (ferryman_hut.py `furnish`, code, in the hut's planks): the desk under the south window (papers, an ink
  pot and quill, two candles: fire.py's candle) and a stool at it; a shelf of clay jars, bottles and a coil of rope on
  the north wall; two oars in the north-west corner; a red rug before the hearth; a cot in the lean-to. **His journal**
  is generated (art/ai/hut_journal, FLUX then TRELLIS: hut_gen.py journal) and readable (`Journal`: a page a reading,
  as a find; five pages in MainSceneBuilder.Hub's JournalPages: Claude's first draft from the brief's Story, for the
  user to rewrite). HubLayoutTests.TheHut_ItsFiresBurn_AndHisJournalReads.
- The film (HutFilmTests) now starts by the bonfire and reads the journal: "hut film 2 (fires, journal).mp4" in the
  user's lookdev folder.

**2026-11-26 (later): moss and ivy; a test of generated trees, bush and fire pit.** The user: "add some moss and vines
growing on the house / roof"; "what would happen if we used trellis to make the fire? Also the trees and bushes?... we
might have to revert it". So:
- **Moss and ivy** (ferryman_hut.py, code): ivy climbing the south-west corner (up the south wall and the west wall)
  and the lean-to's south wall, side shoots, pointed leaves both sides (`ivy_vine`, `ivy`, `leaf`; the south walls'
  ivy above the rail is the roof's part, fading inside); strands hanging from the south eave; flat moss in clusters
  on the roof boards (`moss`, `moss_cluster`), most in the sag and on the north side. First tries: domed dark pads read
  as stones on the roof (now flat and lighter); rectangular leaves read as grey tiles (now kites).
- **The test: generated growth** (`hub_gen.py`: art/ai/hub_willow, hub_cypress, hub_dead_tree, hub_bush, fire_pit;
  FLUX concepts with the default prompt, TRELLIS.2, at the code-built ones' sizes). **`MainSceneBuilder.HubLayout's
  GeneratedGrowth` (true now) swaps them in; false brings hub_foliage's back.** The fire: TRELLIS would make flames a
  still painted sculpture, so only the pit (stones, logs) is generated and fire.py's `bonfire_flames` (flames, embers,
  seats, no pit) burn in it. `MainSceneBuilder.LookdevGrowth` renders each pair side by side (the comparison is in
  the user's lookdev folder). Claude's view: the generated willow, cypress, dead tree and pit read far richer than the
  code-built (the cypress was a black faceted column, the willow dark balls with sticks); the bush a small gain.
  Waiting for the user's verdict in the game.

**2026-11-26 (later still): the hut rearranged; more generated things.** The user: "make the book 'Open', and place the
book + desk to the north wall... Its hard to see now"; "make the carpet a trellis object with some sort of motif (An
Oar perhaps)"; the chest "turned the wrong way"; "the bed more detailed in trellis"; "the boat in trellis... a
miniature version of a galleon... not too detailed"; "the road lamps... in trellis as well". So:
- **The desk on the north wall**, east of the trapdoor, the shelf hung higher over it, its stool before it, the candles
  at its east end (the south wall below the rail hid it from the camera). **His journal open** (hut_journal concept 3).
- **The chest** turned to face the room (ferryman_hut.py CHEST_YAW 184: at 4 its lock faced the wall).
- **The rug** (hut_rug: a red rug, an oar woven in; pressed flat, hut_gen.py FLAT) and **the bed** (hut_bed) are
  generated, in place of the code-built rug and cot; the bed has a box collider.
- **The boat** (ferry_boat, `boat_gen.py`: a little galleon, a raised stern deck with a carved rail, the bow curling up,
  a teal band; the bow lantern hangs off the curl) and **the road lamps** (hub_lamp, hub_gen.py's lamp: its amber panes
  made Lantern_Glow by their painted colour, genmesh `glow_where`, so LitWithPost still kindles them) in the Hub only:
  MainSceneBuilder.HubLayout's `BoatModel` / `LampModel` ("boat" / "street_lantern" bring the code-built back).
- HubLayoutTests' journal test now stands before the desk (south of it). `MainSceneBuilder.LookdevThings` renders the
  inside, the boat and a lamp for Claude's checks. Both Hub scenes rebuilt; Hub tests pass. Not yet seen by the user.

- Then: the desk's stool removed; the two by the hearth solid (box colliders; the user walked through them). **Rebuilding
  both Hub scenes, build Lab_Hub first and Lab_HubLayout last**: a build leaves its scene open in the Editor, and the
  user, pressing Play, got the old lab ("the wrong level altogether": no generated trees, the old boat in the south).
  **The same for any scene** (2026-12-04, the Orchard rebuilt last for its jetty bell, the user pressing Play in the
  Hub got the Orchard: "why are we loading the orchyard?"): after rebuilding any other scene, reopen the one the user
  is playing in (`EditorSceneManager.OpenScene`), and say which scene is open.
- Then (the user: the lamp "to other side of the little road to the dock... So it looks like it is there to light the
  way"; "the little road doesnt align very nicely with the dock/jetty"; the oar "clips a bit into the boat when its
  rowing"; "a thought bubble above his head... every 25 seconds he thinks something... random"):
  - **The way to a jetty** (hub_drawn.py `ways`) comes in straight along the jetty for its last 4 m (JETTY_RUN); a
    landing's spot ashore by a jetty's root is no longer a node of its own (the way had come in from the north to it).
  - **The three lamps along the way** (the_hub.json LT markers, notes say why): the jetty's from its south side to the
    way's north side at the jetty's foot (12.3, -27.8); the other two in beside the way's north edge (7.9, -27.0),
    (4.4, -23.7).
  - **The Row clip** (apprentice.py: ROW_DIP 110, was 128; ROW_BACK 108, was 128): the blade dips 20 degrees below level
    (was 38) and the pull ends beside him, not swept back over the generated boat's raised stern deck.
    `MainSceneBuilder.LookdevRowing` renders the stroke in the boat (it needs `forceMatrixRecalculationPerRender`, or
    every sample in one call shows the first pose).
  - **His thoughts while rowing** (`ThoughtBubble`, built and ticked by the Hud, in every scene with a boat): every 25 s
    at the oars a random line (never the same twice running) in an inked cloud over his head, two puffs down to him.
    The lines are `ThoughtBubble.RowingLines` (Claude's, three of them the user's): for the user to rewrite.
    HubLayoutTests.Rowing_HeThinks_EveryWhile.

**2026-11-26 (evening): the thought bubble fixed; Small Rock; the merchant; the archers; a Hook-gated Warm Stone.**
- **The thoughts never showed** (the user: "I never saw the thought bubbles"): the bubble was anchored at the canvas's
  middle while its point was measured from the HUD's corner (pivot 0,0): half a screen off, out of view. Fixed, and
  the time at the oars now adds up across rows (they're short: the first thought after 8 s, then every 25 s). The test
  now checks it's on screen over his head.
- **The merchant is the creature** everywhere (MerchantModel = style_test_merchant4_gen; the user: "I'm happy with the
  design"): caged, aboard, at the respite, and Main / Lab_Hub's MerchantAt. The STY marker, its sticker and its builder
  code are gone.
- **The archers stood up again while he talked** (the user's bug): the lab's Tester's Post (in Lab_HubLayout too) had
  LabSpawner re-form every Soured whenever any menu opened, his talk included; now only for the Tester's own menu
  (TesterMenu). And MerchantRescue takes guards that have scattered out of the world at once when the cage opens (the
  rest after 4 s). The rescue test checks they stay gone through his talk.
- **"The Merchant's Rock" is "Small Rock"** (hub_drawn CHART_NAMES, the dock's name, the test). An old save with it
  charted under the old name loses that.
- **Small Rock's look** (the user: "very grey and basic... take your time and add stuff"): its ground is rock on its
  swells and along its shore, turf and moss in its hollows (hub_drawn `rockness`), a faint worn way from its jetty to
  the cage; grass, ferns, a few flowers in the turf; generated boulders (hub_gen boulder) along its shore and in the
  shallows; the wreck generated (hub_gen wreck: tilted, holed, its torn sail), the cargo it spilled (hub_gen cargo)
  beside it; the merchant's cold campfire (a FIRE marker labelled "cold": the generated pit alone). Not yet: tufts
  hugging the cage and the wreck, if it still reads bare.
- **The Laden archer in the house style** (art/ai/laden_archer concept 2: round, an ochre robe, a pale beaked face, its
  pack and quiver high, a lantern at its hip; laden_archer_gen.py remeasured). Every scene with an archer rebuilt. Its
  build warns "the hands come off the bow by up to 75 cm": the old body warned 81 cm too (an artefact of genrig
  re-running the code-built clips); the clip sheet shows both hands on the bow.
- **A Warm Stone only the Hook reaches** (the user: "a health upgrade that is only accessible if you have the
  hookshot-upgrade (the one where you swing)": there's no swing in the game; the Hook's pull, an arc over the water,
  read as one): an islet (a new circle floor, r 2.6) 3.5 m off Small Rock's west shore, no landing; an HP hook post on
  each shore (the builder pairs HP markers within 10 m; landings set to the same side, the Hook reaching 9 m); the WS
  marker's Warm Stone. hub_drawn builds an islet within 8 m of a built island (SATELLITE) and charts it as part of
  that island (Together). The Tester's Post by the hut gives the Hook to try it. HubLayoutTests.SmallRock_TheHooksIslet...
  Markers added to the_hub.json: the islet's floor, two HP, a WS, the cold FIRE.

**2026-11-26 (late): the bubble dark; boarding from any side; generated hook posts; Small Rock all rock.**
- **The thought bubble** (the user: "smaller and dark... not so cloudy... dark instead with white text. And some fade
  effects"): a small dark rounded panel, pale words, three dark dots rising from his head to it; each fades in drifting
  up, all fade out drifting on. Seen through `THOUGHT_SHOT=<dir>` on HubLayoutTests.Rowing_HeThinks_EveryWhile (Play
  mode in the Editor doesn't advance frames while it lacks focus: pictures from a test instead).
- **Boarding and landing from any side** (the user: "I have to be positioned only one side... enough if im close"):
  "Row" is offered anywhere within ~2 m round the moored boat when nothing else is in reach (`IWideReach`, a second
  pass in Interactables.Nearest: a Mooring post or a soul by the landing still comes first); putting in works near the
  landing's spot ashore from any side (Boat.DockInReach); the Apprentice hops up onto the jetty (a longer hop goes
  higher, 0.8 s at most); if the boat isn't alongside its mooring it dissolves away and back there (Toon's _Dissolve, a
  pale edge) instead of gliding through the jetty. Tests that stood at `boat.InteractPosition` now stand at
  `boat.MooredAt.ashore` (Main, Orchard, Save, PlayCapture). HubLayoutTests.HisBoat_BoardedFromClose_PutsIn_FromTheJettysFarSide.
- **Hook posts generated** in the Hub (hub_gen.py hook_post; HookPostAt takes a model and its ring's height; the other
  scenes keep the code-built).
- **Small Rock all rock** (the user: its turf "feels more like poison"): the Ground shader's rock has four greys and
  lighter blotches (game-wide, where rock shows); generated formations round its edge and in its shallows (hub_gen.py
  rock_stack so far; hub_drawn FORMATION_KINDS grows only those meshed). **The cluster, shelf and spire are picked but
  not meshed: TRELLIS's ZeroGPU quota ran out** (back in ~16 h, or $1 per 10 min on Hugging Face: ask the user). Then:
  `tools/ai-model.sh mesh hub_rock_<kind> 1024`, `HUB_GEN_ONLY=rock_<kind> tools/build-models.sh hub_gen`,
  `tools/build-models.sh hub_drawn`, rebuild Lab_Hub then Lab_HubLayout. **The Soured lantern light** is paler and
  dimmer game-wide (#b2de8f at 1.2, was #9ee860 at 1.8): its pools were the "poison" green; only the Hub scenes are
  rebuilt with it so far (the rest at the next full rebuild).

- **The rescue film** (the user: "make a movie when you walk around on the first island, then row the boat to the
  second, fight the archers and rescue the NPC... You can use cheats"): `RescueFilmTests` (runs when RESCUE_FILM is a
  folder in the Editor's process; scripted input; cheats: postHitInvulnerability 1000, blows of 1000): round the hut,
  the bonfire, the lamps, the jetty; the oars (out east past the jetty's end first: it's moored on the north side);
  round the isle's south to Small Rock; both archers; the cage, his talk; back aboard with him. 90 s; mixed by
  mix_recording.py; "rescue film (the isle, the row, Small Rock).mp4" in the user's lookdev folder. It walks until each
  prompt shows, then acts, and fails at once if a stage doesn't happen (the first tries walked off the jetty's end and
  rowed into the jetty for a minute and a half).

**2026-11-30: the respite smaller and cosier; a smithy; the merchant talked to across his counter.** The user: "make the
respite a bit smaller... a blacksmithy, even if the blacksmith is missing still... smaller and more cosy, like a small
community-vibe"; "The lamppost shouldnt be on a strange castle-wall"; keep the ruined church and the merchant's shack;
"you can't talk to the merchant when he's standing infront of his stall, you need to move and talk to his back".
- **The respite** (the_hub.json, every note says why): 30 x 24 m (was 46 x 40); no raised square, no steps, no dais
  (the "castle-wall"): the lantern (MP) stands on the ground in a small green, the bench and the waiting souls by it;
  the roofless chapel west, the merchant's storehouse east (him before it), a **smithy** north, its open front to the
  lantern; four dark lamps lining the ways (lit with the lantern). The two houses, the boathouse and the fallen walls
  are gone. hub_drawn: RU's clearing 5 m (was 6.5); a way to the smithy's front.
- **The smithy**: a new marker **SM** (a sticker in Places) and a generated model (art/ai/hub_smithy concept 2, hub_gen.py
  smithy, 4.6 m; HubLayout's SmithyTurn); cold, its smith not come yet. Its forge was painted lit in every concept but
  no ember colour survived TRELLIS, so it has no glow.
- **The merchant across his counter**: Interactables' line of sight to him ran into his stall's counter (from the
  front only). `IHasParts`: an interactable's own things beside it don't hide it (Merchant.parts = his stall). The
  rescue test talks to him from before the counter.
- **Small Rock's other formations** meshed (the quota back): cluster, shelf, spire grow with the stacks.
- Both Hub scenes rebuilt; Hub tests pass. The Editor had closed on its own; relaunched.
- Then (the user: "a bonfire and some benches around it, near the lamppost"; "make the lamppost nicer looking using
  trellis"; "The roads are a bit messy on respite, lets keep stuff green with some brown. More like the initial
  island"; "decorations around the houses on the respite... Grass tufts around, vines, etc."):
  - **A bonfire on the green** (a FIRE marker, south-west of the lantern) with three benches round it (BN markers; a
    bench within 5 m of a fire faces it: HubLayout's BenchTurn); a lamp moved out of their way.
  - **The lantern post generated** (art/ai/hub_mooring_post concept 2: a big lantern on an iron crook, a stone foot,
    rope, a candle shelf; hub_gen.py mooring_post; `MooringPostAt` takes a model). Its glass is Lantern_Glow by colour
    *and height* (genmesh `glow_where(..., where=)`): its pole's wood is nearly the glass's orange.
  - **One way on the respite**, from its landing up to the lantern (hub_drawn `ways`: an island with an MP); and its turf
    greener: the ground's vertex **B** is now "greener" (hub_drawn GREENER 0.85 on the respite; the Ground shader's Turf
    lets less bare earth through). (B had always been written as 0: hub_drawn's vcol dropped weights[..., 2].)
  - **Its buildings dressed** as the hut is: the builder casts in at knee height from all round each "Ruin (...)" and
    "Smithy (...)" to find their walls; two grass tufts at each wall's foot (swaying), and ivy up a third of the walls
    (hub_foliage's new **ivy**: three climbing vines with flat leaves, a patch set against a wall; IvyTurn).
- Both Hub scenes rebuilt; Hub tests pass.

**2026-11-30 (later): the map editor** (branch `feature/map-editor`, from main after merging feature/ai-models; the
user: "I want actual assets to place... you creating a blueprint, then I can adjust stuff afterwards"; "We can go for
large ambitions here!!"). **Window > MyGame > Level Editor**, in Unity, on the Hub (`the_hub`) and the Hold
(`the_hold_spiral`): a palette of every set piece and prop with thumbnails, placed by clicking in the Scene view, moved,
turned, scaled, deleted with Unity's tools, saved into the level file (the source of truth, as ever); Save & Rebuild /
Save & Play; a Terrain mode (floors with handles, stamps brushed on, Regrow in Blender ~10-15 s). Everything about it,
its phases and Claude's blueprint workflow: [map-editor](map-editor.md). Phases 1-6 done and committed on the branch;
**not yet tried by the user**. Run `LevelEditorChecks` (Assets > MyGame > Level Editor Self-Check) after changing it.
Pushed 2026-12-01 for the user's laptop (a weekend at the cabin, adjusting the islands there).

**2026-12-03: the Hub's blueprint** (the user: "create some islands here, as a blueprint, which I can edit later. Make
them interesting. Also add the entrances to the various biomes"): every island in the_hub.json grown, about twenty, and
the three Areas' ways in (the Sunken Stair's arch west, the Orchard's gate east beyond the reef, the Hall's gatehouse
north up the current). See [map-editor](map-editor.md), "The Hub's blueprint". **Not yet seen by the user**: ask what
to keep, move or cut. Once, the editor's "an untouched save changes nothing" failed right after the blueprint was
written and then passed on every run since: watch for it.

**2026-12-03 (later): a new Mooring post** (the user: "the mooring posts / lanterns looks too much like the street
lamps"): three tarred piles lashed together, an iron fire basket of coals on the tallest, a ring, a rope coil
(art/ai/mooring_piles, concept A1 of twelve; hub_gen.py `mooring_piles`). Its coals are Lantern_Glow (dark till lit);
its flames are code (fire.py's `basket`), `MooringPost.flames`, out till you Rest. Then (the user: "replace it
everywhere but please doublecheck if it fits in all locations... Its ok to shrink"): **every scene's post** (MooringPostAt's
default; the Tester's Post keeps the code-built model, and the stale Lab.unity, which nothing builds, its old post).
On land at 80% (`PilesScale`: 2.1 m tall, 1.45 m across; at full size it stood twice the Apprentice); solid only round
the piles (a capsule, r 0.5: the stones and rope are walked over). A landing's post (`inWater`: Main's two, the Boss
arena's, the Hub lab's, the Title's) stands full size in the water 1.17 m off the landing's end, sunk 0.3 m (its
stones under the water), clear of the moored boat; it's reached from the landing's corner where the lantern post stood
(`MooringPost.reachFrom`), and you wake on the landing as before. Checked in every scene: footing, nothing in its way,
a picture each. **Not yet seen by the user in play.** TRELLIS.2's Space changed its API: pipeline.py's mesh now uses /start_generation
and /generate_glb (the old calls kept as a fallback).

**2026-12-04: the story** (docs/notes/story.md: the Apprentice was the first soul kept, hints to place; grief as a
process; the Witness; the Hold and a sky connecting the Areas) and **something in the Hub's water** (`WaterOmens`: now
and then while rowing, an enormous closed eye, a ring of them, something long passing beneath; see story.md). Only
Lab_HubLayout rebuilt (the water shader changed for every scene, with no effect elsewhere). **Not yet seen by the
user**: ask whether it's too faint, too clear, too rare.
