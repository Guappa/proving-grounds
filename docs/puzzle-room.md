# Puzzle room

Room 16, working name Doorways. Every number here comes from the PC editor: nothing has been tried in the app or a headset. The puzzles, look and names are our own.

## Place

- South of the arrival hall, through its shut south door (x 0, z -35.2). 21 across, 48 deep, 9.4 high: x -10.5 to 10.5, z -83.2 to -35.2.
- A screen wall inside the way in carries the name and rules and shuts the view from the spawn. The Latchkey's stand is behind it, on the left.
- The land round it is built again after the room (`LandShape.Plot` reaches z -100). The roof stands on trusses at d 8.4, 24.5 and 40, with no columns.
- `PuzzleRoomShell.cs` builds the hall, `PuzzleRoom.cs` what moves and is pressed, `PuzzleRoomGraphs.cs` their graph.
- Limits: 60 draws and 60,000 triangles for the whole room, and no windows. Outdoors stays under 200 draws and 500,000 triangles a view.

## Surfaces

White panels take a doorway. Dark slate steel refuses: it stands 6 cm proud, with its colliders under one kinematic Rigidbody, which the gun's shot already
refuses. Colour doesn't carry it alone: every white panel has a dark steel frame.

## Puzzles

Metres from the way in are `d`; heights are over the floor.

| | Where | What to do |
| --- | --- | --- |
| Free fall | d 4.6 to 7.6 | A white floor under a white ceiling 5.6 up, to fall through for fun |
| 1 Get across | d 0 to 17, pit d 8 to 13, 2.5 deep | A doorway on each side of the pit |
| 2 Get the cube down | d 17 to 32, ledge 3.5 up | The white panel over the ledge shows only from the right-hand wall. Go up, take the cube, step down with it in the hand and set it on the plate (2.2, d 22): the door stays open while it lies there |
| 3 Drop and fly | d 32 to 48, pit d 36 to 42.8, 3 deep | Go up to the 4.5 m ledge, shoot the pit's floor and the panel over the other ledge, step off and fly to the lamp. The low white panel to come back in by is on the far side of the wall at d 32 (x 1.7 to 4.7), as the right wall's had no room for the gun's rim |

A player's body passes through the cube and can't push it off its ledge, so it is carried.

The plate stands 10 m from the door, which takes 1.4 s to shut: a player who stands on it and sprints reaches d 31.8 when the door is down (8 of 8).

Puzzle 3's launch slab and its white panel start 6 m up, 3.2 across, over a pit 6.8 m long. Flown in Play mode with the gun's own shots:

| Off the ledge | Clears the pit by |
| --- | --- |
| Walking, stick let go, 5 of 5 | 1.29 to 1.55 m |
| Walking, stick held, 3 of 3 | 1.69 to 1.82 m |
| Sprinting, stick let go, 5 of 5 | 0.76 to 1.16 m |
| Sprinting, stick held, 3 of 3 | 1.63 to 1.94 m |
| Walking with the cube in the hand, 4 of 4 | 1.17 to 1.44 m |

Neither pit can be jumped at a sprint. Over pit 1 the furthest jump of three came to d 10.97 of 13, over pit 2 the furthest of six to d 42.2 of 42.8, 0.6 m short.
A sprinting jump goes about 3 m from the floor and 6.1 m from the ledge, so the second pit is the longer one.

## The cube

50 cm, 12 kg, off-white shell, a dark plate with the maker's emblem on each face in its exact shape, and a line of light that turns from amber to green while it holds
the door. There is one, shared. It comes home by RESET, when left lying away from the plate, or when it leaves the world.

## Rules

- The plate takes the cube, anything else heavy enough, or a player standing on it, whom their own copy reports. The door's state is shared, so late joiners see it right.
- The door never closes on anybody: it waits while someone stands in it.
- OUT, by each puzzle, takes only whoever presses it back to the start. Both pits have steps out.
- Whatever goes home is placed there (`Rigidbody.position`), never moved with `MovePosition`: over such a step a body held still, as every other player's copy
  is, gets hundreds of metres a second and throws whoever stands beside it.
- RESET (`try.puzzle.reset`) tells every copy to let go of the cube; the copy that has it puts it home 0.4 s later. Another copy takes it only when it is still
  away after 1.5 s, as when its owner has left. The presser never takes it from a hand: a cube that changes owner in a hand drags its holder along.
- RESET also closes both doorways (`try.latchkey.one` and `.two` to `-`, `.next` to `1`).
- The app's teleport is off inside the room (`enable_teleport` 0 in a Settings Zone), or it hops the pits.
- Graphs rest with nobody in the room, but never while the plate holds something.

## Open

- The app and a headset: all of it.
- The bake, then `Take Reflections`. `Measure Room Sight` and `Check Room Sight` after the last joining.
- Outdoors the room adds about 24,000 triangles to a view, against the 10,000 wanted; its draws are within limits.

Settled in the editor: grey steel refuses floor and ceiling shots too (21 of 21), and closing both doorways with a player halfway through leaves them free (7 timings).

## In the editor

After a change to the shell or what stands in it, in this order: `Build Hall` if the way in moves, `Build Puzzle Room Shell`, `Build Site`, `Build Land`,
`Free Mesh Copies`, `Experiments/Refresh Latchkey Doorways`, `Fit Left Lying`, `Lay Live Shadows`, `Lay Foot Shadows`, `Join Still Pieces`, `Set Sight Limits`, then
`Measure Room Sight` and `Check Room Sight`. `Experiments/Refresh Puzzle Room` writes its graph again without moving anything.

`PuzzleRoomTrials.StartFlights` flies puzzle 3 with the gun's own shots and `StartJumps` jumps at a pit. `PuzzleRoomRun.Start` plays all three puzzles in order on foot, and
`PuzzleRoomDoorTrials.Start` tries the door, sprint, RESET, OUT, lamp, stairs and panels. All run in Play mode, one at a time, with their results in `Temp`.
