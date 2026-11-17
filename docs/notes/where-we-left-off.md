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
tutorial next session.** The hit effect hasn't been looked at from the game camera yet: ask how it reads. Only Lab_HoldLayout is rebuilt: the old Hold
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
