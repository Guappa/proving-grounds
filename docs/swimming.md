# Swimming, redesign

All of it is in the scene and tried in Play mode. A headset and the app have not shown it yet, and they decide
the numbers. Numbers marked (calc) come from a one-line model of a 0.6 m pull in half a second.

## Why swimming felt off before 0.7.0

| Felt | Cause |
| --- | --- |
| No glide | Level drag of 1.2 a second: half the speed is gone 0.5 s after a pull, 1.4 m in all (calc) |
| Strokes up or down do nothing | The graph sets its own rise or sink and corrects to it at 5 a second: such a stroke is gone in 0.1 s (calc) |
| No resting under water | Below 0.4 m/s forward the graph always asks for 0.7 m/s up |
| Breaststroke half works | A pull counts only while the hand nears the hips, so the outward sweep gives nothing, and below 0.5 m/s no hand counts |
| Water answers head movement | Speed and float height are read from the head, so a nod or a duck pushes the body |
| The edge grabs you | Swimming at a rim starts a lift of up to 2.4 m/s without being asked, eyes up to 0.5 m over standing height |

## Design

| Part | Rule | Start value |
| --- | --- | --- |
| Hands | A hand moving back, out or down pushes the other way, each hand alone; coming forward costs nothing. Weak strokes count a little | Counts from 0.25 m/s, full at 0.75; push 2.2, half for pressing down and 0.6 of it for a sweep outwards; no push past 2.6 m/s |
| Glide | One drag in all directions, small when slow and larger when fast | 0.3 v + 0.3 v²: half speed after 1.1 s, 2.8 m in all (calc) |
| Under water | A still player stays at their depth and drifts up slowly | 0.05 m/s, free of the surface from 0.4 m under |
| Surface | A soft float for the body; a duck of the head goes under | Eyes 0.15 to 0.2 m over, spring with no bounce |
| Stick, W A S D | Swims where the player looks, up as well as down, sideways and back too, building up instead of starting at once. Adds to strokes under one top speed | 2 m/s, reached in about 0.8 s |
| Up | Holding jump (A, Space) rises | 1.2 m/s |
| Falling in | The fall carries the player under, is braked by the water and lets them up | Under for about 1 s from a jump |
| Out | Three ways to ask, one even lift: hold on to the rim with a grip, keep swimming at it, or jump there. Nobody is lifted without asking | Hand within 0.15 m of a level rim for 0.25 s, swimming on for 0.4 s; 1.2 m/s, feet 1.5 cm clear of the edge. The eyes pass standing height by up to 15 cm, as the app lets legs hang longer in the air |
| Heard | Water streaming past, louder and a little higher with the speed and silent at rest. Soft pulls, some with bubbles: by strength with the hands; with the stick or keys one every 2.9 s when slow and 1.6 s when fast, never by distance, which sounded frantic. Plunge and surfacing sounds. The controllers never buzz | |
| Comfort | The view never tilts, sways or bobs by itself, and nothing turns the player | |

## How

- Stays one graph on each player's own machine. Pushes by `Add Force To Player`, which needs Scripts may change physics on Any script.
- Speed and height come from the player's body, not the head. `PlayerSize.cs` already finds the walking ball; whether the app gives
  its speed is the first thing to try. If not, the head's speed is used with the head's own movement in the room taken out.
- The app's own steering would start and stop a swimmer at once, so `Set Can Move` turns it off in the water and the graph steers alone. It is
  on again the moment the player is out, sits or is teleported away.
- A keyboard sends no stick events, so W A S D and Space come through the page (`page/src/swimKeys.ts`).
- Feet that touch the floor grip it and stop a swimmer, so the water holds them 15 cm off it, and a dive at the floor runs along it. Where it is
  too shallow to float, with the eyes more than 0.25 m over the water, the app's own walking is back.
- Gripping the rim asks for the lift; it can't pull the body up hand over hand. A graph sees only the avatar's hand, which the deck stops,
  never how far the player's own hand moves on. A hand at something loose is picking that up and asks for nothing.
- Kept: sizes by `PlayerSize`, the stun and seat pauses, the teleport guard, no climbing for a diver at a doorway.
- Play mode takes pushes and a headset running through OpenXR.
- On a flat screen hands never push.
- `SwimTrials.Start("swim", "hands", "keys", "out", "seats", "sizes")` in Play mode tries the named parts with stand-in hands and keys, and
  writes one line a check to `Temp/swim.txt`.
