# Resizer

A gun that makes players and loose things bigger or smaller. Our own design, drawn like the Latchkey, the boat and the cart. It hangs on the gun wall in
the arrival hall and works in the editor; what it does in the app and in a headset is not tried.

## Controls

| | Shoot | Swap between growing and shrinking |
| --- | --- | --- |
| Headset | Trigger | B, whichever hand holds the gun. The left stick's press too while the left hand holds it, for who plays with that hand alone |
| PC | Left click | 4, passed on by the page (`page/src/gunSwap.ts`) |

- Each hit doubles or halves: 0.25, 0.5, 1, 2, 4. The SDK allows no more and no less (Player Scale on Scene Settings, SDK 4.0.50).
- A shot at the floor by one's own feet resizes oneself.
- A shot at a loose thing or an empty vehicle resizes that. What changes and what doesn't is under Things.
- BACK TO NORMAL SIZE shows only to a player who isn't their own size: at the foot of the view on a screen, ahead and below the eyes in a
  headset. For 3 s after pressing it no shot changes them.
- Growing or shrinking is shared by everyone who holds the gun and kept for late joiners (`try.resizer.mode`).

## How it works

- `ResizerGraphs.cs`, on the gun: the shot, its beam and sounds, the horn and the lamps. A shot is told to everyone; the struck player's
  own copy changes their size, as no one can change anyone else's.
- `PlayerSize.cs`, an object of its own: the only graph that sets this player's size, also for the toy train. The train says that its
  player rides and has the last word until they get off; then they are as big as the gun left them.
- The size is written to `Player Scale` on the scene's one Scene Settings component, `Voice reach` in the meeting hall. The app ignores the Set
  Player Scale node and the page's `SetPlayerScale` from build 523 on (1 January 2027). A second component would write its own voice and jump
  values over the first one's. After `Build Meeting Hall Furniture` run `Tools > Test Field > Experiments > Fit Player Size`, which finds it again.
- The graph reads how big the player is from their walking ball, which grows with them. In any seat but the train's a player changes once they get
  up or leave the world.
- On arrival every player is asked for their own size, as another world may send them here small or large.
- What Scene Settings hold when the app stops the graphs goes along into the next world. So the leaving event itself writes the player's own size,
  seated or not.
- The SDK keeps a player small until there is room for them, and the line under the button says so.
- What a player holds, guns included, keeps its own size whatever size the player has, for the holder as for everyone else. To a player a
  quarter of their size a gun is therefore as big as it looks beside them.
- The SDK may open the hand itself as its player changes size (`FlexaMover.Resize`), mostly to or from a quarter, so also as they get on the toy
  train or press the button there. None of the world's graphs takes part. The thing keeps its size and can be picked up again.
- Swimming goes by the player's size too (`Swimming.cs`): the SDK scales a player's gravity with their size, so full-size pushes would hold
  a small swimmer up in the air. A player four times their size wades, as the pool is too shallow for them.
- The graph rests while its player is their own size: one comparison a frame.

## Things

| Thing | Sizes | Why |
| --- | --- | --- |
| Crates (the wrecking ball's ten too), balls, the mallet, room 12's rods, room 13's shared ball | 0.25 to 4 | Weight goes with the volume: twice as big weighs eight times as much |
| Carts and the boat | 0.5, 1 and 2, only with nobody in the seat | Their weight stays, as their drive and a rider's seat are made for it |
| The toy train | Its own | Its cars, track and 11 seats lie on one fixed circle, and the track is in the bake |
| Guns, gold bar, vault rod, ball and plug, treasures, golf ball, hot potato, humming ball, hand lamp, emblem cube, wrecking ball | Their own | Their games go by their size, or everyone needs them |
| Room 13's own ball | Its own | It isn't shared, so nobody else would see it change |

- `ThingSize.cs` is one graph for all of them. A synced object shares its place and never its size, so each size is a room value
  (`try.resizer.thing0` and on, in hundredths) that every copy follows and a late joiner is told.
- The shooter's copy does the change: every copy opens the hand that holds the thing, the shooter becomes its owner, and it changes about the
  middle of its foot. With a wall, a ceiling or a player's body in its way it doesn't grow, and a click tells the shooter.
- The size on screen follows the shared one over a second (`ThingSize.cs`), a little every frame, slow at both ends and by an equal share of the size each time. Only the
  end size is shared; every copy draws the way there itself, and whoever joins sees the end size at once. A second hit goes on from the size of that moment. The foot stays
  on the floor, a held thing stays in the hand and a vehicle stays level. Players change size at once, by `PlayerSize.cs`.
- Nobody is pushed by a thing that grows. A copy knows only its own player's body for sure, so each one checks that body against an upright box
  round the thing at its next size, down to where it can fall, and answers `noroom` if they meet. That hand stays shut. The shooter's copy waits
  0.55 s for an answer, less than the 0.6 s between two shots. An answer that comes later, or never because its player has left, stops nothing.
- Each shot has a number, told with the thing's (number times 100 plus the thing), so an old answer fits no later shot. The answer is a one-shot,
  which nobody who joins later hears. Shrinking waits for no answer.
- Coming within 0.3 m of a synced thing makes a player its owner, so what falls at the holder's feet is theirs again. The shooter's copy asks for
  it every 0.3 s for 2 s, then gives up with the click.
- A vehicle's rider keeps their pose at every size: hands on the grips, forward on a large seat, feet up to the floor of a small one. At half size a
  grown rider sticks out and their feet come through the nose.

- A few things a frame it also checks that everything players can carry still has the size it should. Whatever the app did to one under a small or a large
  hand is put right within a second, and the app's log says `Thing size: <name> was at <n>%, put right`. That line tells whether the app does it at all.
- A resized thing gets its own size back when it goes home, by START and RESET in the wrecking ball's game, and 15 s before the five minutes
  after which anything left lying goes home.
- Run `Tools > Test Field > Fit Thing Size` after adding, removing or moving anything players can carry. New names go into `ThingSize.cs`, and their count into
  `page/src/games.ts`.

## To find out in the app

Whether the `noroom` answer comes within 0.55 s between players far apart. The editor's stand-in for a second player never changes size, so how others see a resized player and the gun in their hand can only be
tried in the app, as can everything in a headset: the button ahead of the eyes, both grips and the hand on a gun at a quarter and at four
times. The Latchkey's doorways at a quarter and at four times are not tried.

## Only in the editor

SDK 4.0.50's own player in Play mode takes the walking ball's rotation for straight ahead at every size change, so walking there goes further off
with each one. The app did the same before build 523 and walks straight since. `ResizerTrials` writes the angles
down and doesn't judge them.
