# Moving Floors, area 05

Built by `MovingFloors.cs` (shapes) and `MovingFloorsGraphs.cs` (movement and the race). Played through in
Play mode, with a late joiner too; not tried in the app yet. `MovingFloorsTrial.Ride("A", 0)` rides a lane by script.

## The game

Ride to the far end of the hall without touching the floor. Two equal lanes run side by side, with
an open middle to walk along and watch from. Each lane is Start, tram, Stop 1, lift up, Stop 2, turntable, Stop 3, lift down,
Finish.

| Piece | Size | Moves |
| --- | --- | --- |
| Tram | 3 x 2.5 m deck, 0.3 m up | 6.6 m in 4 s (1.65 m/s) |
| Lifts | 2.7 x 2.5 m deck, 0.3 to 2.5 m up | 2.2 m in 4 s (0.55 m/s) |
| Turntable | 5.7 m across, 2.5 m up | One turn in 12 s, 1.5 m/s at its rim |

- Tram and lifts wait 2 s at each end, so every deck repeats every 12 s.
- Speeds are constant. Lifts and trams have rails 1 m high at their sides; the high stops have rails too.
- Touching the floor under a lane puts you back on your last stop. The clock runs on. The floor zones watch for the feet,
  as a player's body starts too high up for them. Whoever only crosses a lane on foot is left alone.

## What it shows

The SDK's Ride Zone (Attached Object, Avatar Attachment Type: Ride Zone). It moves nobody. While a player's body is inside
the zone, everyone else sees them where they stand on the deck. Without it they are drawn where the network last had
them, which trails a moving deck. Lane A's decks have a ride zone, lane B's do not. Nothing else differs.

- The zone is a trigger box over the deck, tall enough for a jumping player, on an object with a stable BS Object Id.
- The mode is set in Unity: the JavaScript library does not have it yet.
- Players on older app versions see riders trail in both lanes.

## Alone in the world

The real difference is only visible on another player. A lone creator gets three things:

- **A stand-in on each tram.** A dummy rides both trams, each with an outline that shows where other players would see it. In
  lane A the outline stays on the dummy. In lane B it trails by 0.2 s, about 33 cm, and catches up when the tram stops.
- **A label that says it is a stand-in:** "Shown with a made-up delay of 0.2 s. The real one depends on the connection."
- **A sign by each tram** with the recipe: which component, which mode, what the trigger must cover. Lane B's sign says
  what is left out.

The race itself works alone, against your own time or the best time on the board.

## Times, and more than one player

- START counts down to a moment the trams leave, 6 to 18 s away, for everyone at once. Every race therefore meets the decks at the same
  point, so times from different races can be compared. A tram that leaves before zero doesn't count, and the board says so.
  A race ends by itself after 120 s.
- Each player's own app times only its own player: from the shared start to that player's first step on Finish. No copy judges another
  player's body.
- A time counts only if its player rode all four decks in order, so a teleport to the far end gives none.
- Each lane's best time has a key of its own, with the name of its player. If two finish at once and the slower time is
  stored last, the faster player's copy stores its own again.
- The board shows your own time large and the best times of each lane below it. RESET ends the race and clears the times.

## Who can play, and how

- **Seated:** a ramp of 1 in 12 leads up to each Start, and the lifts do the rest of the climbing. Gaps between decks and stops are 0.2 m or less, so no jump is needed.
  Buttons sit 0.9 m up. The board and signs are checked from a seated eye height.
- **One hand, either hand:** nothing is held. Moving and pressing START are all there is.
- **PC:** W, A, S and D to walk and a click on START. The game takes no keys of its own.
- **Teleporting in VR:** you can teleport onto a deck. The deck must be ridden for the time to count.
- **Colour:** the lanes also carry the letters A and B and the words "ride zone" and "no ride zone".
- **Joining mid-ride:** the decks' places come from the shared clock, so a newcomer sees them where they are at once. They can ride straight away, but
  get a time only from the next START. The board shows them the times so far.
- **Leaving mid-ride** ends that player's own run and nobody else's.

## Cost

- About 27,000 triangles, no new textures and no live lights. The stops, ramps, frames and rails are one mesh; each deck is one more.
- `Count Draws` gives 189 draws at worst from inside the room, against a limit of 200. Not measured in a headset.
- The decks' graphs work out their place from the shared clock; nothing is sent while they move.
- The turntables turn in place, so their round shadow is in the bake. Trams and lifts have an `OutlineShadow`.

## Carrying a rider

Friction carries the rider on every deck, up and down too: a kinematic body moved with `MovePosition` or `MoveRotation` in
Fixed Update. In Play mode the feet stayed on the deck through a whole round on a lift, a tram and a turntable.
No deck needs to teleport its rider.

## Still to try

1. In the app: the same rides, and whether the turntable is comfortable in a headset.
2. With two players in the app: whether the difference between the lanes is easy to see. If not, the trams go faster.
