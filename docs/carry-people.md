# Picking people up

Whoever is half their size or less can be picked up, carried and thrown by a player at least twice as big. It works in every area.

Riding on somebody works in the editor with three players; the app and a headset have not tried it. A fourth player is needed to fill all three places at once.

## Rules

| What | How |
| --- | --- |
| Pick up | Either hand's grip in a headset, E on PC, on their body. Only for a player at least twice their size |
| Being carried | They move with the hand. Their view is never turned or tilted |
| Getting down | Jump (A in a headset, Space on PC) or teleport, at any time. For 3 s after that nobody can pick them up |
| Letting go | With a still hand they come down slowly, at 1.5 m/s. From a swing faster than 1.5 m/s beside the holder's head they fly on with it, at 9 m/s at most |
| Putting them on yourself | Let go gently at the top of your head or at a shoulder, within 25 cm for a holder of size 1. On PC, where a held player stays out in front: look up more than 35 degrees and let go. That takes the head, then the left shoulder, then the right |
| Riding | One rider to a place, three in all. They face the way their bearer looks, and a nod doesn't swing them. Their own view is never turned. They stay on while the bearer walks, grows, sits, drives, swims or teleports |
| Getting off | Jump or teleport, as from a hand: they stand beside their bearer. Or a hand takes them, the bearer's own or another big enough player's, and carries on as from the floor |
| Coming off by themselves | The bearer leaves (after 3.5 s), is stunned or shrinks under twice their size: they come down slowly, pushed a little to the side. The rider is stunned or changes size: they stand beside the bearer |
| Landing | On the first floor they meet, standing. Walls throw them back. After 8 s, or below the land, they are put where they were let go |
| Set down by themselves | The holder leaves (after 3.5 s), is stunned or shrinks; the carried player is stunned or changes size |

## How it works

- `CarryPeople.cs` builds six invisible bodies with a grip and six seats, parked under the floor. `CarryGraphs.cs` is the one graph for them all.
- A small player's copy takes a free body over and keeps it round them while they walk. Its size goes into space state (`try.carry.slot0` to
  `slot5`, hundredths, 0 for free), and every copy of a big enough player opens its grip.
- The grip closes round the body's middle (a Ball handle). A Cylinder closes anywhere along the line, over their head too.
- Whoever grabs it owns it, as with any synced thing. Of two who grab together the app opens one hand, and only the owner's hand can drop them. Their copy says so every second as a one-shot (`lift`), and once more with the hand's
  speed when they let go.
- The seat isn't part of the body and isn't synced: sitting on a synced thing takes it over, which would pull it out of the hand. Every copy moves
  its own seat after the body, level.
- At a let-go the other copies show the body where it was picked up for about a tenth of a second. The seat waits 0.3 s before it follows a leap of
  more than 0.5 m, so nobody starts their flight from there.
- A seat stays for 1 s after its rider got up: the app sets a rider down a frame later, and not at all once the seat is far away.
- A stun has a seat of its own. A stunned player hangs where the hand held them until it ends, then stands on the floor below.
- A place is looked after while it is offered and for 2 s after its last use. With nobody small the graph rests.
- The flight is worked out by the thrown player's own copy, which sweeps a standing body along, so wherever it ends there is room to stand.
- While they are carried it keeps the last place with room to stand, and a jump out of a hand that is inside a wall ends there.
- A body whose player has gone is sent back under the floor by whoever owns it, after 3 s.
- A bearer keeps owning the rider's body and puts it on themselves every step, so it stays there to be grabbed. Once a second they say where it rides and how
  big they are (kind `r` of the same one-shot).
- Each of the six bodies has an anchor: an empty object with a BS Attached Object. The bearer's copy attaches it to their head or upper arm, and the app hangs it on
  the same bone of their avatar on every other copy, for late joiners too. There the seat follows the anchor, not the synced body, so a rider doesn't trail
  the avatar they sit on. While the anchor isn't on the avatar yet, the seat follows the body.
- A shoulder's anchor hangs on the upper arm, which starts at the shoulder's joint. An avatar may lack the shoulder bone itself.
- On their own copy the bearer's head is the camera, on every other the head bone. So there are two sets of heights, `OverEyes` and `OverHeadBone` in `CarryPeople.cs`.
- An anchor stays where it last hung after a ride. Whether it counts is told by what it hangs under, so it needs no parking.
- A pose is read as somebody sits down, and going from hand to head is no new sitting down. So one pose serves both: knees drawn up, out of the bearer's view.
- `Tools > Test Field > Experiments > Fit Carry People` adds the anchors where they are missing, sets the pose, writes the graph again and tells `Swimming`, `PlayerSize` and `LatchkeyDoorways` about the
  seats.

## Trying it in the editor

`CarryPeopleTrials.Play(file, steps)` runs steps for two players in Play mode, such as `2 become 0.25`, `1 lift`, `1 throw 0 2 5.6`, `2 check <words>`,
and writes `Temp/<file>.txt`. `CarryPeopleTrials.PlayRide(place, size, off)` puts player 2 on this player's `head`, `left` or `right`, walks, turns and nods, then ends
the ride the way `off` says; both copies' gaps between seat and anchor go to `Temp/watcher-told.txt`. The PC rule is tried with `1 look 50` and `1 drop`. After a change to the scene or the graph, close player 2's editor and open it again, or it plays the new graph in the old scene.
