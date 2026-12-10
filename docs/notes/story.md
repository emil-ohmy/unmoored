# Story

The user's directions for the story, beyond the brief's Story section: what's decided, what still needs hints placed
in the game, and what's still being explored.

## Decided

**The Apprentice is the soul the Ferryman couldn't let go** (the user, 2026-12-04). Long ago a small soul, a child
perhaps, came to his jetty and he couldn't bring himself to row it across. He kept it, gave it a mask and an oar, and
called it his apprentice. It was the first exception, and after it every soul was harder to let go, until keeping
became everything. So the Apprentice wakes in the Hold (it was one of the kept, the first), and the last fight cuts
both ways: he must let the Apprentice go, and the Apprentice must let him go.

**Hints to place** (the user: "so we can remember to add hints to this"), never said outright until the end:
- The memory of the Ferryman each Crossing gives: pieces of that first day (a small figure on the jetty, his hand on
  the oar, not rowing).
- The Hold: where the Apprentice wakes is where he kept the first one.
- The hut: things sized for a child that aren't the Apprentice's tools; the mask's maker.
- Lingerers who remember the jetty before the Apprentice was there, or who notice it doesn't eat, sleep or age.
- The Kept are child-sized: as the Apprentice is.

**Grief is a process; stopped, it corrupts** (the user, 2026-12-04: "grief being a process and once we wont allow it
to proceed, things get corrupt"). The Soured are souls whose passing was stopped. The Hall of the Last Hour is the
clearest case: the Widow Hale stopped the clock at the minute of a death, so the death never comes and can never be
mourned. Killing the One Who Waits in stopped time skips the loss instead of going through it: the bad ending (see
[the One Who Waits: two endings](one-who-waits-two-endings.md)). Starting the clock lets the death happen, and
the grief can run its course.

## How it's told

**Vague, never overexplained** (the user, 2026-12-04: "its a soulslike, it should be a bit vague. Its just the concept
the player should encounter. We shall never overexplain"). Lore comes in fragments: a line, an object, a place. The
player meets the ideas; the game never sets them out. No one ever explains the Witness, the gods or the Hold.

## Being explored

**Something very old opened its eyes: the Witness** (the user likes the concept, 2026-12-04; the details to be
fine-tuned). An ending is only real once it's seen; before the Witness, nothing could end. The Ferryman carries what it
has seen end. Hidden from its sight, the kept can't finish ending, and rot (the Soured). The eyes in the Hold's walls,
and its door of eyes ("..."), are where it's trying to see. Claude's further thoughts, not decided: the Apprentice,
kept from the first, has never been seen, so has never ended; the fully lit bow lantern opens the door of eyes (the
secret ending); a fight you can only win by standing in its gaze. Close to Bloodborne's eyes: keep it about witnessing
as a kindness, not insight and madness.

**In the Hub's water** (built 2026-12-04, the user: "sometimes you see something in the water very vaguely, perhaps a
enourmous closed eye? Perhaps something else as well? Its just vague and hinting of something beyond"): `WaterOmens`.
After half a minute to a minute in the boat, then every 1-2.5 minutes, right under the boat, only where there's open
water all round. One of three: an enormous eye (16 m across, a little up the screen from the boat so the hull doesn't
hide its iris) that comes up shut, opens (a pale cold iris, a dark slit of a pupil, the lashes lifting), looks up a
moment and shuts again before it fades; a ring of nine eyes opening one after another; or something long passing
beneath. 1.5 s up, 3.5 s there, 1.5 s gone. Deep down, it keeps nearly with the boat (`follow` 0.9), so it slides
slowly back beneath you as you row. Drawn into the water's surface by MyGame/Water (its Omen), wobbling with the
ripples. Its numbers are on the component (Lab_HubLayout's Water).

What the user said along the way (2026-12-04), so it isn't undone: every 5-10 minutes was too rare ("never saw it");
placed ahead off the boat it fell off the screen, then the boat rowed past it before it faded in (the camera takes in
only about 18 by 15 m of water; test what's on screen while rowing, in the real Game view); "It should fade in under the
apprentice"; shut, it read as "more like a circle": it must open; 3 + 9 + 6 s "lingered for too long".

**Falling: the death screen hints at the Witness** (2026-12-04, the user: "relate to the lore-talk we had earlier... hint to
something here, using the death"): "No One Saw You Fall"; now and then "Unwitnessed" or "As Below, Unseen" (2026-12-10, the user's pick of
the cosmic ones: "As above, so below") (Hud.DeathPhrase, DeathVariants). An ending is only real once it's seen, and no one has ever seen the Apprentice:
so it wakes again. Never explained.

**The strange place** (the user, 2026-12-04, to be worked on): **the Hold is the strange place that connects all the
Areas**, and perhaps **a sky that connects them too, where the gods dwell. "As above, so below."**
Tried in the Hold (2026-12-10, the user: "the walls being stars, or space-like in nature... remove the masks from the
walls and make the eyes more cosmic"): its walls are windows onto a starry sky below (Toon's _Space: the sky seen along
each ray, far off, so it holds still as you move), the floor an island over it; the eyes violet with a cold teal iris
and a void for a pupil; the masks off the walls (MainSceneBuilder.HoldLayout's HoldMasks, HoldSpace), kept for elsewhere.
Then (the user: "Instead of walls, perhaps make it a stony fence, which works with the signpost-design in coloring"):
no crest on the walls, a low fence of pale stone along every floor's edge (hold_drawn.py's fence, hold_gen.py's fence),
the shortcut gate and its jambs pale stone, the Mooring post the Hub's three lashed piles in pale stone (white flame).
Then ("the weird stuff on the walls can be removed, so we only keep the eyes"; "The faces we crafted... attach them
to a pole here and there around the fances"): no hands in or out of the walls, only the eyes; a mask hung on every
sixth fence section's rail, looking in over the floor, up 20 degrees (on poles they looked up at the sky); the fence along
every edge but the door's and the signs' (FENCE_CLEAR).
