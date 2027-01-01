# Latchkey

A gun that shoots two linked doorways: walk into one and out of the other. In the scene, tried in the editor only. Our own design,
drawn like the Frost Reins, boat and cart. Nothing in it copies another game's gun, doorways, names, rooms or sounds.

## What the SDK already does

From SDK 4.0.50 (`Docs/building-in-unity/easy-prefabs.md`, Walk-through portals, and `BSTeleporter*.cs`).
`GameObject > BS > Player > Portal Pair` is the base; its camera, travel and speed are never rebuilt in our graphs.

| Wanted | The SDK's Portal Pair |
| --- | --- |
| View through, for each eye | `Realtime When Nearby` draws the far side from the player's own eyes, before each frame, on PC and Quest |
| Cheaper on Quest | `Realtime Distance`, resolution per eye and refresh rate. Farther off it shows a still picture, which costs no drawing |
| Walk through and keep speed | `Walk Through`: same speed, turned the exit's way, with no fade |
| Hands and arms | Come out of the other side |
| Doorway in a doorway | Not drawn: the inner one is left out |
| Held things | Left behind, as on every teleport, so `CarryOnTeleport` brings them ([layout.md](layout.md), Teleports) |
| Loose crates and balls | Not carried |
| A player who sits | Would be set down 1.3 m under the floor, as a seated body hangs below it, so our graph shuts the opening for them |
| Floors and ceilings | The page says to keep a doorway upright. Measured: the view and the place come out right, the speed keeps its old direction. Ours does the rest: Floors And Ceilings |

**Depth.** The live view is stereoscopic: `BSTeleporter.Portal.cs` draws the far side once for each eye, from that eye's own
position and lens (`GetStereoViewMatrix`, `GetStereoProjectionMatrix`), and the surface shows each eye its own picture. The
SDK's BS Mirror draws for each eye too, but its component only reflects: it has no setting for another place. So the
Portal Pair does this job. The editor's flat view can't show depth between the eyes; a headset must.

A graph can move both ends while playing: they are ordinary objects, and `LinkedPortal` keeps them paired.

## Controls

| | Shoot the next doorway | Swap whose turn it is |
| --- | --- | --- |
| Headset, either hand | Trigger | B |
| Headset, left hand | Trigger | The left stick's press too, for who plays with that hand alone |
| PC | Left click | 4 |

- Grip holds the gun, as with the phaser. A stays jump. On PC the held-object buttons are Space (jumps) and Tab (teleports),
  and holding the right mouse button turns the view, so none of them swaps.
  X stays free for the app, which mutes the microphone with it, and F for its free fall.
- 4 reaches the page only (`key-press`), so the page passes it to the gun's graph (`page/src/gunSwap.ts`). `GunSwap.cs` holds the buttons and the
  block for this gun and the Resizer. The app teleports with B and runs with the
  stick's press, so a held gun sets the graph nodes Set Block Right Secondary and Set Block Left Thumbstick Click every frame and lifts them when let go. The held events' own block
  reaches only the hand that holds the gun. Each block is one switch for the whole player, so a gun still held in the other hand sets it again in the next frame.
  `GunSwapTrials` tries every button with both guns in both hands.
- Two grips like the other guns, one for headsets and one for flat screens, both with the barrel along the hand ([layout.md](layout.md), the frost gun).
- The top bars and the back screen show whose turn it is: one bar teal, two bars violet. The bars also stand over each
  doorway, so nobody has to tell the colours apart.

## Doorway

- The gun stands in the puzzle room (16), beside the wall at its way in. Only the gun is synced.
- While the gun is held, the aiming line shows beforehand whether a doorway fits: a ring its size where it would stand, a cross where it wouldn't. It asks the shot's own check five times a
  second, without moving the doorways' solids while the player is within 3 m of one.
- A shot reaches 40 m and needs a flat, upright, fixed wall with level floor at its foot, room for the frame and room to step out. It
  snaps to that floor. Level floors and ceilings take it too (Floors And Ceilings). Anywhere else, slopes too, it fizzles in amber and the turn stays. A window's pane, a cabinet, a loose thing and the
  other doorway all refuse; the doorway being moved doesn't stand in its own way. Nor does the gun, which its graph hides from the shot's own rays, so a player can shoot the floor at their feet.
- The opening is a circle 2.2 m across that dips 1 cm into the floor, so there is no step and nothing lies flush with the floor. The
  film stands 0.43 m out from the wall in a frame 0.46 m deep. The SDK's own portal is a round mesh over a box trigger too.
- The frame needs 2.5 m of bare wall and is checked at seven points round its rim. Most walls that took a narrower doorway take it; in the
  arrival hall about a quarter of the places between its cabinets, windows and ways don't.
- Upright posts stand in for the circle's sides and five short boxes for its top. They give a little, don't grip and the posts are round
  in front and stand 1.06 m out from the middle: a player who brushes a square, gripping post loses half their speed, and one with its
  side at 1 m catches a player who walks in 0.75 m off the middle. The low curve isn't solid, as a foot would catch on it.
- The SDK cuts the far view 1 cm in front of the exit's film, so nothing on a frame may lie nearer to it than that, or the cut
  shows its inside. The SDK also draws that view without smoothing its edges, so the ring overlaps the film's edge to hide the steps.
  Things inside the view can still have stepped edges from afar. The lamp line has a dark back for the same reason: it is seen from behind through the other doorway.
- A lone doorway leads nowhere and is shut. So is an open one for a player who sits: `LatchkeyDoorways` holds a list of every seat, so
  run `Tools > Test Field > Experiments > Refresh Latchkey Doorways` after adding or rebuilding one.
- Hands and held things trail the head into the wall behind the exit, so `LatchkeyWay`, one graph for both doorways, lets them through walls and the SDK's one-way
  panel at an open doorway in a wall, and for 0.1 s after a trip. It knows a hand by its tag, as only the hand's collider and not its body is on the hands' layer. It acts on the player's own hands and what they hold, never on a loose or thrown thing:
  a ball thrown at the film stays in the room, though it can come to rest behind the film. A wall on another layer than
  UserLayer10, where `ColliderRoles` puts them, would still catch them.
- State: `try.latchkey.one` and `.two` hold `-` or 25 digits (x, y, z in millimetres and the turn in thousandths of a degree,
  each plus 500000, six digits each, then 0 for a wall, 1 for a floor or 2 for a ceiling), `.next` whose turn it is. Every copy stands its own two doorways from them, so late joiners find them.
  An empty room puts all three back at rest.
- Sounds are clips the world has, and follow the shot's own message, so late joiners hear none: `GrappleFire` for a shot, `SpeedPad` where a
  doorway opens, `LaserTrip` for a refusal, `TorchClick` for a swap. Travel is heard through `PlayerSounds`.
- The live picture covers the player's whole view and not the opening alone, so its pixels run out from a few metres away. `Sharpen` sets the
  SDK's most, 1024 for each eye; only within 1.25 m does the SDK itself draw at the screen's full sharpness.
- A live doorway draws the scene again however far off it is, so the distance decides how long that costs and not how much. One graph,
  `LatchkeyViews`, runs once for each device with distances of its own (`Views` in `LatchkeyDoorways.cs`): on PC the nearest doorway is live within
  25 m and the other within 8 m, on Quest the nearest alone within 5 m. The rest of the time a doorway shows the SDK's still picture. The graph rests while no pair is open.
- A frost ride stops at an open doorway as at a wall, about 3.5 m short, as doorways are shut for a player who sits.
- A diver swims through a doorway in the pool's wall and comes out standing. It must be open: just after loading it isn't yet.

## Floors And Ceilings

Where a shot takes hold:

- A level floor at least 0.45 m thick, with bare floor all round the ring and 3 m free above it.
- A ceiling with 3 m free under it. Trusses, lamps, ducts and rooflights have no solids a shot could feel, so `LatchkeyCeilings.cs` lays out flat
  triggers beforehand (`Latchkey/Ceiling places`, on Ignore Raycast) that hold the middle of every place with room for the whole ring. A shot at a ceiling moves to
  the nearest one within 3.5 m. In the arrival hall they are strips 1.2 m wide beside the lamp rows. Purlins don't count: the housing covers them.
- A shot within 1.5 m of the other doorway's line, when that one lies flat, is moved onto the line, so that a floor and a ceiling meet without aiming.
- Refresh Latchkey Doorways lays the places again, in about 40 s with the editor standing still. Run it after moving anything that hangs from a ceiling.

How it lies: a ceiling's doorway stands as deep as a wall's. A floor's is sunk until its film is 6 cm up, so there is nothing to climb over. Every flat doorway has the same
heading, so a fall from floor to ceiling doesn't turn the view.

What `LatchkeyWay` does. The app's gravity does the falling. A frame at the ceiling throws no live shadow, which would lie as a ring on the floor below.

| Part | How |
| --- | --- |
| Through the floor | The SDK carries the head, 1.7 m above the feet. So all five of the player's own bodies, and what the hands hold, leave the floor out while the feet are within 0.86 m of the hole's middle. All five are needed: with the ball and the torso alone the player stays up. Other players and loose things stand on the floor |
| Under the floor | A shaft of twelve solids (`Solids/Shaft`), 2 m deep, keeps the body in line with the film |
| Speed | The SDK keeps its old direction, so it is turned as the view through the doorway is |
| Out of a wall | The player is set down on the floor before it with the speed kept, so a fall flings them. Over 5 m/s they leave 0.3 m higher, or their feet scrape the opening and cost a third of the speed |
| Top speed | A fall enters each round at 22 m/s at most, so it peaks near 26. Much faster, and a player outruns what the SDK can catch |
| Out of a floor, slower than 6.5 m/s | The feet wouldn't get clear, so the player is stood on the closed floor. It opens again once they have stepped 1.25 m off its middle |
| Out of a floor, faster | They fly up out of it and fall back in |
| Too fast for the SDK | It misses a head that moves more than 0.75 m in a frame, near 29 m/s with 6 m between the doorways and 43 m/s with 9.4 m. Then the SDK's own teleport carries them on from where they are. This goes by the torso, as the camera is a frame late |
| A doorway shot elsewhere with someone in it | They are stood on the floor that is whole again |

Way out of an endless fall: steer aside, with empty hands too, or shoot either doorway elsewhere. No fade and no time limit.
The SDK's air drag is left out: the graph alone holds the speed, while drag needs a permission on altvr.app, can't be tried in Play mode and would have to be switched off after every fall.

What a player holds comes along, also a 50 cm cube of 12 kg. Let go halfway, it comes to rest on the floor of the room it was let go in.

A doorway in a doorway is left out of the view, so a player sees no endless shaft.

## Left To Build

1. **Crates and balls:** the owner's copy moves the object to the other side and turns its speed. Two players.
2. **A puzzle room,** once crates pass.

## What the app and a headset must answer

| Question | Passes when |
| --- | --- |
| Does the view hold still as the head moves, in both eyes? | No swimming, doubling or flat-screen look at 0.5, 2 and 6 m |
| Does travel show? | No black, wall or jump, walking and running, with either end against a wall |
| Is speed kept? | Speed 0.1 s after is within 10% of 0.1 s before |
| What does it cost? | Frame time on PC and Quest 2 away from it, near one, and near both; Quest 2 stays at 60 FPS or more |
| Does a held thing come along? | Gun in either hand, both hands on one thing, the arm stretched back while turning: it stays in the hand and the player walks on |
| Does it hold for others? | A second player sees the traveller leave one doorway and arrive at the other |

If Quest 2 misses 60 FPS: lower the resolution, then the live distance, then keep the still picture there.

## Checks

`LatchkeyTrials.Tell` places a doorway on one player's copy only; with two players, shoot (`WatcherTrials.Shoot`) to place it for both.

In Play mode, 15 s after the first player came, as the page puts the games at rest before that: `LatchkeyTrials.Start` shoots at 16
places and tries every way to swap, `DoorwayTrials.Start` walks and runs through at set angles, `CarryTrials.Start` carries things
through ahead, behind and to each side, `DoorwayCost.Start` counts what open
doorways add, `RideTrials.StartAtDoorway` drives at one, `WatcherTrials` notes what a second player sees and hears. Each writes to `Temp`, END last.

`DoorwayViews.Start` takes the player's view of a doorway from 3, 6 and 12 m, 1920 x 1080, once for each setting of the live picture it is given;
`DoorwayViews.Use` sets one before `DoorwayCost`. `FlatDoorwayTrials` lays the SDK's own pair flat 100 m up, away from the Latchkey's graphs and anything
solid: `StartDrops` for what the SDK does with place, turn and speed, `StartEndless` for the fall between floor and ceiling, `StartFreeFall` for the
player's own top speed. It measures and has no pass or fail. `LatchkeyFallTrials.Start` falls, walks and runs through the Latchkey's own doorways in the arrival
hall, with a pass or fail each; give it a part of a trip's name to make only that one, and an item to fall with it in hand. `StartFlings` drops into a floor and measures the throw out of a
wall. Shots leave the doorways on floors and ceilings, so put both back on walls with `Tell` before walking trials. `GunAimTrials.Start` measures where each gun's barrel points.

## Models

`tools/craft/build.py` builds `latchkey` (4,965 triangles) and `doorway` (3,884) like the other craft.
