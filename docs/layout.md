# Layout

One facility players walk through: an arrival hall with eight test halls along its sides, a gallery of showcase rooms,
a lecture theatre and a puzzle room at its south end, and two outdoor areas past its north end. `Assets/TestField/FacilityLayout.json` holds every area's number, name, size and place; the generators build
from it and the sign painter letters from it, so change an area there and nowhere else. Sizes are in metres. North is
the way the spawn faces.

| No. | Area | Where | Size (across x deep) | Ceiling | Sized for |
| --- | --- | --- | --- | --- | --- |
| | Arrival hall | centre | 23.6 x 103.8 | 9.4 | Every numbered opening is seen from the spawn without turning round |
| 01 | Objects | west, 1st | 20 x 24 | 9.4 | Throws of 15 m or more, stacks and swinging objects side by side |
| 02 | Inventory items | west, 2nd | 12 x 24 | 6 | A drop spot, a throwing lane, a bump wall and a slope |
| 03 | Syncing | west, 3rd | 12 x 24 | 6 | Two players 20 m apart with a ball, a button and a door between them |
| 04 | Player movement | west, 4th | 20 x 24 | 8 | Climbing, jumping and slopes, with height to climb |
| 05 | Moving floors | east, 1st | 16 x 48 | 6 | Moving Floors: two lanes of trams, lifts and turntables, with and without a ride zone (`docs/moving-floors.md`) |
| 06 | Sound | east, 2nd | 16 x 24 | 6 | Hearing a sound fade over 20 m |
| 07 | Light and materials | east, 3rd | 12 x 24 | 6 | A row of samples; can be darkened, having no windows |
| 08 | Passthrough | east, 4th | 20 x 24 | 6 | Throws of 10 m at three walls |
| 09 | Vehicles | outdoors, north-east | 96 x 72 | open | An 88 x 52 loop, 8 wide, with a ramp and a rough patch |
| 10 | Water | outdoors, north-west | 36 x 36 | open | A 28 x 12 pool, 2.5 deep, with a slope to walk out |
| | Showcase gallery | west, south of 01 | 48 x 8 | 6 | The way to 11 to 14 |
| 11 | Layers | gallery, south side | 24 x 24 | 6 | Layer panels, Ghost Maze |
| 12 | Grabbing | gallery, south side | 23.8 x 18 | 6 | Vault Heist, hand-over table |
| 13 | Syncing up close | gallery, north side | 24 x 13 | 6 | Spot the Fake, shared or yours table |
| 14 | Triggers | gallery, north side | 22 x 22 | 6 | Trigger pads, Laser Hall |
| 15 | Lecture hall | east, south of 05 | 30 x 32 | 9.4 | Lecture theatre: 68 seats in six curved rows, the speaker 2.8 m down |
| 16 | Doorways | south, past the arrival hall | 21 x 48 | 9.4 | Three puzzles for the Latchkey and a cube, over pits 2.5 and 3 deep ([puzzle-room.md](puzzle-room.md)) |

Indoors are the areas that need still air, quiet, dark or a known floor. Vehicles need room for speed, and water sits
beside them under the same sky.

Areas 09 and 10 are one open ground: the pool's deck runs on as 3 m of the same tiles to a flush dark kerb, where the yard's
asphalt starts, so players and carts cross with no wall, step or guard between (`YardShells.Join`, `TrackGround.DeckSide`).
One low wall closes the outside of both, 1.06 m high and solid to 0.85 m, so players can hop over it both ways.

Players may go anywhere: there are no guards round the building, over it or at the edges. The roof and all the
land are ground to stand on. Only whoever falls past the land meets the one guard, below -6 m, which sends them to the spawn, so all
land stays above that. The kit's keep-players-in-bounds guards are left out on purpose.

## Finding the way

- The spawn is at the hall's south end and faces north down the hall. A walkway 4 m wide with amber edges runs its length.
- Every opening is 6 wide and 4 high in a wall 0.2 thick, with a slim steel frame and an amber post at each side. A sign
  standing out from the wall (halls) or over the opening (outdoor areas) carries its number and name, and the number is
  on the floor in front of it.
- The two outdoor openings are straight ahead of the spawn with daylight behind them and bigger signs.
- A directory board stands ahead of the spawn, to its right. Every area has its own board in the middle of the way in,
  4 inside and facing whoever enters, with 2.4 free on either side, and a sign over its way out.
  The way-out signs hang between the doorway's frame and the lamps, which start at 5 m, so no lamp rail crosses them.
  The lecture theatre's way-out sign is a walnut plate of its own, `Way out` in `MeetingHallFurniture.cs`.
  `StandingBoards.cs` builds these boards as pieces of their own.
  The lecture theatre has none: it holds no test and keeps its own look.
- Across the hall from the directory stands the board about AltspaceVR-Kit, the kit this world is built with. Only its two buttons, the amber one and the Ko-fi one, take a press,
  and the app then asks before it opens the kit's page or its maker's Ko-fi (`https://ko-fi.com/guappa`). `Bring Boards Up To Date` adds it where it is missing.

## Lecture hall

- A lecture theatre: way in and standing room at the top, six curved rows in three blocks round a point before the screen,
  the speaker's open floor lowest. `MeetingHall.cs` holds the plan and every number.
- **The sight line sets the numbers.** From every seat a short player (eyes 1.1 m over the row) sees the whole screen over tall
  avatars (heads 1.5 m) in all the other seats. That needs 0.56 m between rows 1.5 m apart, every other row moved half a
  seat, and the screen's foot 2.2 m over the speaker's floor. Change one of them and measure all 68 seats again.
- Two aisles climb each row in four steps of 0.14 m, cut into the row's front so the way behind the seats stays level. Players
  walk on a slope through the step edges.
- The way without steps drops 2.8 m at 1 to 12, which takes 33.6 m: along the entrance wall, round the corner and down the
  south wall. Low oak walls guard it and the open ends of the terraces.
- `TheatreShell.cs` builds floor, walls and ceiling, `TheatreSolids.cs` what players stand on (boxes, which may run on under a
  higher row but never over a lower one), `TheatreLights.cs` the baked lights. `MeetingHallFurniture.cs` places desks, seats,
  lectern, screen and question spots, modelled by `TheatreMeshes.cs`; they are built once and then edited in the scene.
- Its light is whiter than it looks as a colour value, because
  Bakery takes light colours in linear space. The speaker's floor and the wall round the screen are the brightest, and the
  rings dim toward the entrance and side walls they hang close to. Glow lights stand no further apart than from their wall and end
  before the next wall, and the lamps on the screen wall keep 3 m from the side walls, or they show as dots and spots.
- The paint is paler and less yellow than the wood looks: the warm light adds the rest. The mark over the screen shines by
  itself, with small baked lights before it for its glow on the walnut.
- Every step in the aisles carries a line of light on its riser and one on its tread, for who climbs and who comes down.
- Walls and ceiling are single faces. `StopDaylight` keeps solid pieces behind their outer edges, or daylight bakes into the rims.
- Its look is its own: calm, warm and matte. Oak, walnut, cream plaster, and sage cloth come from one sheet; the
  loop-pile carpet (2 m a tile) and the woven question mats have textures of their own, 1 px to a millimetre, so they stay
  crisp from standing height. All are painted by `python tools/theatre_textures.py`. No amber, slate or steel in here.
- Voices: `Speaker voice` and both `Question voice` boxes are Megaphone Volumes. The speaker's covers the stage round the lectern and the
  video desk, 11.4 m wide and 5.2 m deep, 8 m high for a player at four times their size. Crossing the stage turns it on, coming down into the hall
  doesn't: its front keeps 1.6 m to the question spots' boxes, and more to the feet of the aisles and the ramp. The question
  spots lie before the side blocks' front desks with a 1.1 m way between, and their boxes are as large as their mats. Each sign stands so far
  out that no seat in row A looks past it to the lectern.
- Two buttons on the lectern (`MegaphoneSwitch.cs`) turn the podium's and the question spots' megaphones off and on for the whole room, in the
  space state `try.lecture.podium` and `try.lecture.questions`, ON at rest. Off hides the holder of the boxes, and with it the line on the
  question signs that promises the room hears you. A player's own megaphone in the radial menu isn't touched. After changing any of it:
  `Take Joined Pieces Apart`, `Build Megaphones Again`, `Fit Sounds`, `Join Still Pieces`, then a bake.
- `Voice reach` holds the world's BS Settings:
  megaphones are at full strength to 18 m and silent at 45 m. The SDK cuts them by distance alone, so walls don't stop
  them: areas 05 and 06 lie partly within reach.
- The big screen is Fire's player, one per world, set in `Assets/WebRoot/index.html` between the snippet comments (kit skill
  add-fire-v-player). Its sound is full to 16 m and gone at 32 m, where the arrival hall starts. `untrusted-links` stays off.
  Refreshing the snippet in the Inspector brings back its author's settings, `untrusted-links` on among them: set them again.
- Its buttons lie on the `Video desk` beside the lectern, 1 m up and tilted toward who stands or sits there, and the playlist
  opens over the desk's back. `button-position` and `playlist-panel-position` follow the desk if it moves.
- `button-scale` is 0.65, as the row with its label is 2.08 m wide at 1 and the desk 1.7 m: it leaves 17 cm at each side, and the buttons are 13 cm.
  The row lies 1 cm off the slope.
- Every player also has their own volume, mute, reload and skip, anywhere in the world: on the left wrist in VR, small in the view's bottom
  right corner on PC (`hand-controls`, `hand-controls-place`). The playlist stays on the desk alone (`hand-controls-playlist`).
- The player has no setting for "only the host". The host picks it on that panel, behind the menu button.
- The speaker's low screen before the front row shows the same picture because its object's name starts with `Fire-V-Player`.

## The mark

`BrandMarks.cs` reads the facility's own mark, two chevrons, from `docs/brand/facility-mark.png` and puts it on the north wall, on a panel in the
arrival hall, small and shining over the lecture theatre's screen, and on the boat and cart, whose marks are pieces of their own under
`Look` so `tools/craft` stays free of it.

The one on the north wall (`BacklitMark.cs`) stands 0.3 m off the wall on brackets, lit from behind when it is built and baked again (`Build Brand Marks`; delete the old ones first). As it stands here it has no lamps yet:

- 64 small baked lights follow the strokes' middle lines, 5 cm behind the sign, white and soft: a calm halo that follows the outline. Nothing
  live and no glow card. The wall is in the building's own shade all day, so the light shows in daylight.
- The wall's lightmap is too coarse for it. `MarkNorthPanels` is the building's own panels round the sign, 2 cm before the wall
  and ending on its joints, with a lightmap of their own. Move or resize the sign and they must still hold the whole glow.
- The sign keeps much of the sky's blue light off the wall behind it, so a weak white glow turns yellow and vanishes. The lamps are
  strong enough that their own white outweighs what the sign hides: about 0.85 beside a stroke against the wall's 0.36.
- Before the bake the light doesn't show in the editor, and a preview from live lights leaves that shade out.

## Vehicles

- Loop: 8 wide, the south straight 56 long and clear for speed, four round bends of 12 radius at the lane's middle line.
  The dashes follow the bends, and the link roads and the pad meet the loop in rounded corners.
- Ramp on the north straight: 12 up at 1:8, 6 flat at 1.5 high, 12 down, 5 wide, so there is a way past it.
- Rough patch on the east straight: 8 x 16, bumps up to 0.18.
- Paved apron 96 x 12 at the entrance for parking, and a 24 x 20 pad in the middle for turning.
- The boat and the cart (09) are modelled by `tools/craft`: `blender -b --factory-startup --python tools/craft/build.py --
  <boat|cart|toytrain> <review folder> [quick]` draws one from numbers in Unity's own axes, bakes its shading into one set of maps and
  writes the FBX. `boat.py`, `cart.py` and `toytrain.py` hold what is their own, `fittings.py` what they share. The seat and the grips
  lie where `RiderPost.Fit` holds the rider, so move both together. Each has a triangle limit the build stops at.
- `blender -b --factory-startup --python tools/craft/joints.py -- <boat|cart>` names every part that hangs loose, rests on an edge, comes out
  through a panel or the windscreen, touches a wheel, or belongs to the dash and shows past the rim round the cockpit from straight ahead; the axles only roll, so it turns each wheel past a whole row of its tread. Run it after
  changing a drawing and before the build: it has to find nothing. What is meant to go through a panel stands in the craft's `THROUGH`. It can't
  judge looks, so look at `render.py`'s pictures as well. The cart's bonnet swells out to the rim (`draw_cowl`), as the body is narrower than the screens. A curved sheet the unwrap cuts across shows its cuts in the baked shading: `Model.lay_flat` keeps it in one piece. Small fittings lie on the panel as it is drawn (`Model.land`), not on the hull's curve.
- `GunWall` (arrival hall, west wall before 01) holds the posts and signs of the phaser and the Resizer, each under its sign. The doorway gun and the frost gun have the same sign beside them where they are: [gun-wall.md](gun-wall.md).
- `Latchkey` is the gun that shoots two linked doorways: [latchkey.md](latchkey.md). Its doorways are moving objects outside the bake, with
  soft shadows of their own.
- `ToyTrain` (09), in the grass inside the loop's bend, goes round a circle of 2.5 radius in 26 s on the shared clock, so every copy has it in the same
  place. Its four cars are ours, drawn by `tools/craft/toytrain.py` at their riders' own scale and made a quarter as big at the end. 11 places: the driver's in the engine, two benches in the open wagon, two that face each other over the table and one
  that looks back from the last wagon. Clicking the part of a car round a place seats the player there at a quarter of their size, the smallest the SDK allows.
- One graph on the train (`ToyTrainRider`) watches all its seats and nothing else sets the size: whichever way a rider gets off, they are at full size outside the track in
  the next moment, and one who goes straight to another place stays small. The seats are plain ones without the kit's drive, so Backspace does nothing there; a
  jump and the app's teleport get off. A seat's pose shrinks with its player, so it is given in full-size metres. A new place goes into `ToyTrain.Cars` and the model together.
- A bench place has two click boxes: a low one, so a click on the far cushion passes over the near one, and one round its backrest. In the editor the cars' solids stop a click too, so they
  stay no larger than what is drawn.
- When a rider grows back, the graph holds their walking ball straight until the ball is full size again, or the SDK turns their controls.
- Keep about 2.5 m free round the track: riders get off 1.1 or 1.7 outside its middle line, spread out so a full train can empty at once, and growing waits where there is no room.
- `Tools > Test Field > Experiments > Replace Toy Train On Its Track` puts a changed train on the baked track and redraws its board. Run Refresh Latchkey Doorways and
  Refresh Swimming after it, as they ask every seat, then Lay Live Shadows.

## Water

- The pool falls 2.5 over 16 from its east end, then stays level for 12. The coordinates of its water are
  in `Assets/ThirdParty/AltPlay/Pool/PoolShape.hlsl`; `Tools > Test Field > Build AltPlay Pool Water` builds it.
- The water is AltPlay's, held inside the pool's walls. It moves only while the player is within 24 m.
- The water's sheet stands on the floor by the water's depth and ends where the depth does, with 7 cm corners along the
  shoreline, so no edge hangs over the slope. Waves keep their full height at the slope, and at the walls up to 12 cm over the
  rim; there two outer rings run out over the deck as thin, broken foam. `PoolEdgePictures.Take("name")` in Play mode
  pictures every edge at its highest wave.
- Spray flies where a wave hits a wall, breaks on the slope or runs into a player or prop standing in it, in bursts of 64
  drops that each break into four beads. At most 512 drops are up at once, in the same single draw as the players' own
  splashes, and none on calm water. PC adds one draw of soft mist at the foot of a burst (`Mist`, left out on Quest by its
  Platform Filter). `POOL_SPRAY 0` in `PoolShape.hlsl` switches both off. `PoolSprayPictures.Take()` in Play mode takes the
  wall, the slope, a crate and a player at the moment most drops are up, and counts them.
- `PoolThings.cs` tells the water where up to four grabbable props cross the surface, five times a second.
- Only a wave that breaks is white all over. Elsewhere the foam stays open lace, so the water shows blue however many
  splash.
- Swimming is one graph (`Swimming.cs`) and one trigger box on the Water layer whose top is the still surface. Another pool
  needs only its own such box under `Swimming`. Run `Refresh Swimming` after adding or rebuilding a seat, and build the Latchkey again: it holds every seat
  in the world, so that nobody floats out of one, and a seat that is gone stops the whole graph with an error each frame.
- A swimmer floats at the surface and weighs nothing from 0.4 m under it, so they stay where they stop. Hands push by how they move back, out and
  down as the eyes see it, never on a flat screen. The left stick or W, A, S and D swim where the player looks, in every direction, and holding
  jump rises. Speed is the player's own body's, found by its tag. Why: `docs/swimming.md`.
- In the water the app's own steering and jump are off (`Set Can Move`, `Set Can Jump`) and the graph steers alone, until the floor carries the player
  (`WalksOver`). Nothing else in this world may use those two: they would undo each other.
- Nobody is lifted out without asking: a grip that holds on to the rim, swimming on at it for 0.4 s, or a jump there, and only with the eyes within
  0.4 m of the surface (`ClimbsUnder`), so a diver can swim through a doorway in the pool's wall. At a bare wall a diver stays down until they rise. All its distances and pushes go by the player's size (`PlayerSize`), as the SDK
  scales a player's gravity with it: a small swimmer floats by the same share of their height, and one too tall for the pool wades.
- For half a second after leaving any seat (`SettlesIn`) no hand counts as a stroke and no edge lifts the player out: their hands swing from the
  seat's pose back to their own, which looks like a pull through the water.
- The boat (`TestBoat.cs`) floats by four points that each feel for a box on the Water layer above them, so it floats in any
  such box and lies still on land. It floats wherever a copy moves by physics, ridden or owned or not: tied to either, it sinks for a
  moment as its rider gets off. `Shore`, a trigger box of its own on UserLayer15, cuts its forward push while the nose is over it, and
  on the way there it never goes faster than it can still stop from before the shore or a wall.
- Whatever a player sits on and that moves by physics weighs `Mounts.Kilograms`. The seated player's hidden body strikes it: at 120 to 150 kg
  the blow throws the cart sideways and drops the boat. So a mount is pushed by acceleration, never by a set force.
- A seated rider's body still hangs down to the floor below. In shallow water it drags along the bottom, so a ride there follows
  a wanted speed instead of pushing with a set force.
- Seen from above, `PoolLining` draws the floor and walls at their real depth and `PoolSurface` lays a clear layer of
  sky, foam and tint over them, so players, hands and props show in the water. The surface never paints the floor itself and never
  writes depth: either one hides everything in the water. It reads no camera colour or depth, because the app gives Quest neither.
- `PoolSurface` mirrors the yard with area 10's reflection picture (`Area10WaterReflection.exr`), wired to its material by the builder, in one read and
  with no probe. The picture holds finished colours, so it never goes through AltPlay's `Tone`. Land and sky stand still in it; towards the building the
  look is led to the place on its wall, or the boards and the mark would mirror in the wrong spot. `YARD_EYE` in the shader is where the picture was
  taken: move it with area 10's reflection probe. It blurs with distance, or it sparkles at flat angles. From under water the window still shows the worked-out sky.
- The light lines on the tiles are one pattern above and under water, down to eyes just over the surface: a swimmer's float 15 to 20 cm over it, below
  the deck. `Light lines seen from above` on `PoolLiningLook` sets them for eyes in the air. Near by, at 1 they have nine tenths of their contrast under water, at 0.5
  about half, and things in the pool then show stronger lines than the tiles. A rebuild sets it to `LinesFromAbove` in `PoolWaterBuilder.cs`.
  Far off and at a flat look they grow softer and fainter towards their mean (`NetKept` in `PoolDraw.hlsl`), so the tiles stay as bright. The water's coat
  on things in the pool takes the same fade.
- The point between the eyes chooses the look above or under water for both, but the surface also asks each eye: with the head tilted, an eye still
  over the water looks down through a clear surface, never onto its underside.
- Waves catch the light by their own shape: their tops mirror the bright sky over the wall and the land, and the small ripples on a stirred surface
  break the sun into glints. Both are nothing on calm water and on the deck, and a glint spreads out where the ripples get smaller than a pixel.
- The water's textures load empty and the simulation fills them at its first step, also while it rests. Outside Play mode nothing steps them, so after a
  reload the pool can look empty in the Scene view; that is not a fault in the scene.
- `PoolReflectionPictures.Take("name")` pictures the reflection and the light lines from eleven spots, calm and in waves, without Play mode. Its
  second number moves the waves on by so many seconds, to compare frames for flicker.
- The tiles waver with the ripples but are not bent by the water: players and props can't be bent, so bent tiles lie over a metre away
  from where a thing on them is seen.
- `WetLook.cs` lays the water's coat (`InWater.shader`) over the solid parts of every grabbable thing in the pool, wherever it came from: the
  tint for its own depth and the light ripples. That is one more draw for each part, only in the water and a metre over it. See-through parts,
  a mesh of several materials and the players' own bodies get none: a body's tint follows how deep the pool is there.
- A weight printed on a loose thing is made with `ExperimentParts.Weight`, which draws it before the coat; other words glow through the water.
- The drawn tiles lie 2 mm over the real floor, up the slope to the shallow end too, and shadows 4 mm, so shadows show on them.
- `PoolItemPictures.Take("name")` pictures one of each kind of loose thing in the pool without Play mode.

## Groups

- Each area is a scene root of its own (`Area01Objects` to `Area10Water`) holding only its shell, signs and board. Its
  test content goes in a separate prefab that starts switched off, so the shell and way in are always there.
- `Hall` holds the arrival hall and spawn, `Site` the building's outside, sky and sun, `Land` the ground, oaks, bushes, stones
  and grass round it, `Bounds` the one guard under the land. `Build Outdoor Solids` renews what is solid outdoors without touching what the bake has lit.
- `AltPlayPool` (area 10), `AltPlayFrost` (the west end of area 09's asphalt strip) and `AltPlayPlayers` (hands, bodies and the wave belt both need) hold
  AltPlay's water and frost gun. They are always on, so their graphs run as they do in AltPlay.
- `PhaserRange` (area 01), `DeepBoxes` (07, with one box in the arrival hall's floor and one in 08's south wall), `Swimming` and `TestBoat` (10) are small experiments, each with its own note stand, always on and not switched bays. `Tools > Test Field > Experiments` builds one once and
  refuses if it exists; after that the scene holds it and it is edited there.
- How the ice grows, carries, melts and sounds is AltPlay's. How it looks is ours: `FrostIce.shader` lays a closed slab with rounded edges, broken ends and
  icicles along the places AltPlay's graphs write, in one draw, and the sled's floe wears the same ice. On PC it bends the picture behind it. Quest has no such picture, so there the view
  shows through unbent. Its light comes from a map of the grounds (`FrostIceLight.asset`), as one mesh runs through many rooms: run
  `Tools > Test Field > Experiments > Light Frost Ice` after every bake, and `Dress Frost Ice` after changing the mesh.
- The ice melts over its last 6 s (from 19 s to 25 s of age, when AltPlay's own ice shrinks too), thinning from below, as riders stand on its top. Its water is `FrostWater.shader`: drops off the
  icicles and the slab's edge, rings, splashes and wet spots, all worked out from the ice's age and place in the vertex shader, so there are no particles to step and nothing to send. `FrostTrack.hlsl`
  holds the track's shape for both shaders. One draw, 40,960 triangles at most on PC and 18,432 on Quest (set by Platform Filters), seen from 30 m and 14 m, and switched off once the last spot has dried. Drops land by
  a height map (`FrostGround.asset`): run `Tools > Test Field > Experiments > Map Frost Ground` after changing a floor, the pool or the land, and `Build Frost Water` after changing the cards.
  The sled's floe, the gun's puffs and the frost on things don't drip.
- The frost gun's ride and sleds are AltPlay's; only its shell is ours (`FrostGun.cs`, modelled by `tools/craft/reins.py` under the
  name FrostReins). `Dress Frost Gun` puts the shell on it, fits its two grips (`GunGrips.cs`: one for headsets, one for flat screens, as on the phaser and the Latchkey) and writes the graph that moves the lever and lets
  frost creep over the housing while the gun is ridden. It settles at 20 m/s, so its one stand (`FrostGun.PutOnStand`) faces the strip's
  85 m of clear ground: keep that lane open.
- Every gun's barrel lies along the hand's own forward line, on both grips (`Rake` is 0 in `GunGrips.cs`): the app's pointer leaves a hand along that
  line. Run `Fit Gun Grips` after changing it, the hand fit or a gun's model, and `GunAimTrials.Start` to measure it. `PistolFit.cs` closes the hand on the gun's own faces and
  warns when any of its skin is over 1 mm inside, when bare handle shows above it, when the index misses the trigger or when another finger
  doesn't close on the handle; `GunGrips.Picture` shows the hands from six sides. A guard's bar meets the handle right under the index, as on the Latchkey: lower down it keeps the middle finger from closing.
- `GunAim.cs` decides where every gun shoots, and a new gun uses it through `GunAim.Fit` and `GunAim.Sight`. In a headset a shot follows the barrel. On a flat screen it lands at the
  middle of the view, whatever the barrel's own line would meet, and the gun's look turns up to 25 degrees to point there. Run `Fit Gun Aim` after changing it.
- A held gun is drawn in its holder's own size, on their copy alone and about the spot their hand closes on, so it fits the hand and the view
  at every size (`GunAim.Grow`). Its body, its colliders and its grip stay full size. A small player on a screen holds it with both hands, as
  the SDK goes by its size against theirs; it then shows in the right one.
  - Only the holder's copy turns the look: others see the gun as the hand holds it, while its beam ends at the true spot, as the shot's message carries that spot.
  - The aiming line (`AimLook.cs`, `AimLine.shader`) is a thin round line of light, 12 mm through and see-through, soft at its outline from every side and fading in over its first 20 cm.
    Far away it stays wide enough not to break up. It is for the holder alone, gone while a teleport is aimed, and ends where the shot lands. On the
    Latchkey it has the next doorway's colour, with a ring where that doorway would stand or a cross where none fits. The frost gun hits nothing, so it has no line: `GunAim.Fit` without a look gives a gun the aim alone.
  - A new gun gets all three parts like this. Model it with its origin at the grip, the barrel along +Z and the trigger as a part of its own; make its two grips with `GunGrips.Fit`, giving
    it the parts a hand must not enter and the front face of the trigger, and read the console, where `PistolFit` names what is wrong. Then call `GunAim.Fit` with the muzzle, the reach and every part that
    turns with the barrel. In its own graph, shoot from `GunAim.Sight`, set `end`, send it with `GunAim.Told`, read it with `GunAim.Heard` and draw the beam with `GunAim.Stretch`. Add it to
    `FitAll` in both files, to `MovingPartsCheck.cs` and to `GunAimTrials.cs`, then run `Fit Left Lying`.
- `LayerPanels` (11) has one stand for each layer or group of layers: a sign with what the SDK's table says, a pane and a block to try it on. Two crates
  and a ball lie on the bench. What a thrown thing hits is not in the SDK's docs, so that row says TRY IT until the app has shown it.
- UserLayer14 is the objects-only layer: a graph lets bodies and hands through it (`LayerPanels.LetPlayersThrough`, in
  `ObjectsOnly.asset`). Put nothing else on it.
- What players can pick up meets their hands and never their bodies: guns, crates, balls, tools, keys and the games' pieces, held, thrown,
  lying or on a stand, at any size and whoever owns it. It still lands on floors, tables, vehicles and other things, and nobody can stand on it.
  - Each solid collider on the Grabbable layer with a Rigidbody leaves the players' body layer out (`Exclude Layers`). Run `Tools > Test Field >
    Keep Things Off Players` after adding one; `Check Upload` names any that still push. For what arrives in play, such as a player's own items,
    the graph above turns the pair off for the whole layer.
  - A pane and a block on the Grabbable layer's stand (11) have no Rigidbody, so nobody can pick them up. They stay solid (`Include Layers`), as they show what the layer does.
  - Hands are tied to the body, so what they can't push along would stop, drag or lift the player. `ThingSize` therefore lets a player's hands
    pass what weighs over 30 kg times the square of their size: a big crate for a normal player, an ordinary one for a small player. It can still be grabbed.
  - The view dips by about 7 cm for half a second when a thing passes under or through a player: the SDK's feeler for the ground takes it for floor, and nothing in a world can change that.
  - `HandsOnlyTrials` walks through, stands in, drops, throws and carries any thing named, in Play mode.
- `WreckingBall` (01) hangs a ball from the roof truss at x -32 by one Configurable Joint; the chain is part of the ball's body, so
  a copy that only watches needs no joint of its own. One player's copy works out the whole crash: whoever holds, pushes or
  starts takes the ball and all ten crates, asking again every half second until all have come, and the tower goes up in one go.
  Being near or bumping them changes no owner. The ball weighs 3 kg while held, so an arm can aim it, and 30 kg from the moment
  it is let go. Each START draws another of three towers. While the clock runs no hand can hold a crate. The three push buttons
  swing the ball for seated, one-handed and PC players; a push counts most as the ball comes toward the tower.
- A graph that puts an interpolated body somewhere calls Move Position and Move Rotation as well as setting the transform, or
  the next frame puts it back. Setting a Rigidbody's `position` isn't on the SDK's list.
- `MoonRun` (04) is three Settings Zones in a row: gravity 2.2 over the drums, walking speed 6 for 2.5 s from the pad, and the
  grapple over the gap. The app reads zones from the published world alone, so Play mode shows none of them. Teleporting is off in
  the first and the last, as it would hop past the course; it comes back on leaving. The hall's beams have no collider, so the
  rope holds the amber beam and the walls alone. The grapple is off until a player turns it on in their own settings: the
  ramp behind the gap is the way without it.
  A walking speed set by a script beats every zone's, so a graph that sets one clears it again (`ClearPlayerPhysics`), never writes the normal value back.
- `CartTrial` (09) is a lap of the loop through five gates, driven eastward from the south straight. It holds the cart, parked
  between the finish and the start, and counts a gate only for the player its graph says rides. A boosted lap takes about 36 s
  of the 75. `HillCart.cs` is the cart itself; it climbs slopes, so the ramp under gate 3 needs nothing of its own.
- Four carts share one mesh, material and graph (`HillCart.cs`); what tells them apart is in their variables, and `page/src/vehicles.ts`
  lists the same names. They stand just before the start gate, noses east, two in the middle of each half of the road, with 2.5 m free
  between them for a lap. `Park Carts` adds a missing cart and puts every cart and its home on its spot; Cart Trial follows whichever cart its player drives.
  A cart or the boat goes home five minutes after its rider left it (`HOME_AFTER_SECONDS` in `page/src/mounts.ts`), never with anyone in its seat.
  The Cart Trial's RESET calls every empty cart and the boat home at once, at their own size (`Mounts.CallHome`); it still ends the round for everyone, as before.
  A called one waits while another vehicle stands on its place. Run `Fit Way Home` after adding a vehicle.
  `HomewardTrial.Start` drives one off in Play mode and notes when it comes home.
- From about 15 m on a Quest a cart is one simple part, `HillCartFar`, made from the finished cart by `tools/craft/build.py` and its `far`
  word. Its label goes from about 10 m, its headlights from 40 m and its soft shadow from 60 m (`HillCart.FitLevels`). Checks and shadows
  skip the far part through `FarLevels.cs`. The boat and the toy train's cars have one too, from as far away (`Fit Far Vehicles`).
- A cart's horn (`CartHorn.cs`) and headlights (`CartLamps.cs`) are small graphs of their own, shared by every cart and told by
  variables which cart they sit on; `Fit Carts` puts them on. A click, or a press of the right stick, honks once;
  held down it goes over into a steady tone. The horn is space state (`try.horn.<cart>`), a count that is odd while the horn is held, so
  a late joiner hears a horn that is held and no old honk. It lets go by itself when nobody rides the cart.
  Honk and steady tone are one recording, cut by `tools/sounds/horns.py` with `soft`.
- The dash (`CartDash.cs`) shows the cart's speed in km/h with a bar, and a headlight symbol that is lit with the headlights. It is one
  draw, reads the cart's own graphs five times a second while it is seen, and is left out of the far cart.
- The page passes on what no graph hears, the click and 2 (`page/src/rideKeys.ts`), and the graph of the ridden cart decides. The right stick reaches the graph itself.
  A gun in either hand keeps the click, and nothing else does: a click honks also while the pointer rests on a button. `HandsInUse.cs`
  looks at what hangs on the hand's joint at that moment, never at a note from a grab, which stays wrong when a letting go isn't told.
  Run `Fit Hands In Use` after adding a gun.
- The headlights are no live light: a glow on the lamps and a band laid on the ground ahead that brightens what is there and stops
  at a wall, two draws while lit and none while off. 2 switches them, or two quick
  squeezes of the same grip; one squeeze, however short, only brakes. Lit or not is space state (`try.lamps.<cart>`). They stay as the rider
  leaves them and go off when the cart goes home. The right stick's press is kept from recentring the view on a cart only.
- Where a craft's lamps and grips lie comes from its model: `tools/craft/build.py` writes `<craft>Spots.json` beside the FBX
  and `CraftSpots.cs` reads it.
- A player's hands are solid, so a craft's collider that reaches round the grips leaves out layer 24 (`HillCart.Shape`), or it pushes them off.
- On a flat screen the driver's palms rest on the grips of the cart and the boat (`RiderPost.cs`): a seat pose places the wrist, so it is
  worked out from the grip. Run `Fit Riders' Hands` after moving a grip. In VR the hands follow the controllers, and no
  world can curl a seated player's fingers.
- Boards' words are drawn joined, one mesh a room. After changing what a board says, run `Tools > Test Field > Redraw Joined Words`.
- The far ends of two deep boxes are open (`DeepBoxView.cs`): the tunnel in 07 ends in the room behind its cabinet, and the box in 08's south wall
  in 07, as a way through the wall. A camera, the SDK's Camera Feed, films 07 from the cabinet's back and from a door of the wall cabinet behind the box in 08,
  and a Feed Monitor hands each picture to its panel. The shader lays that one flat picture over the room's walls, floor and ceiling and looks
  out of the opening from each eye's own place, so it shifts like a real opening with one small camera. A player or a thing standing free in the
  room is painted on the wall behind it, so it shifts a little less than it should. The box in 08 ends where its camera is, so 07 shows where it truly lies. The feed renders only in the app, at most 15 times a
  second, and only while the player can see the panel, stands in front of it and is within 6.5 m: a graph that looks four times a second switches
  each camera's object, so the two never run at once. At other times, and in Play mode, a box shows the still picture `Fit Deep Box View` takes. Run that
  again after changing 07. `Replace Deep Box Corridor` makes the box in 08 anew after a change of its numbers.
- `CatapultGolf` (02) throws whatever loose thing lies in its cup, a player's own item too, at three rings. The cup stands still
  and the frame turns about it. Aim, power and the shot are space state under `game.golf.`; every copy tries to throw, and only
  the copy whose body is free to move does. That copy watches the rings and lays the thing back in the cup after 3 s. A ring
  lies on the way of a throw its steps can make: work out a new one's height from `SlowestThrow` and `LiftDegrees`.
- `HotPotato` (03) counts a pass each time the ball is grabbed by someone other than its last holder; a player on their own may
  grab it again after a second. The passes, the holder's id and name are space state under `game.potato.`, written by the grabber's copy
  once it owns the ball. The fuse is worked out by every copy from the time of the last pass and gets shorter with each one. The
  holder's copy calls the pop, the others only 2 s later, so a pass made in the last moment still counts.
- `HumBall` (06) belongs to whoever pressed START (`game.hum.by`): that player's copy reads its own voice level, owns the ball and
  moves it, and every copy works out the ring, its glow and the hum's pitch from where the ball is. A level counts against the loudest the
  player has been this round, as microphones differ. The hum is quiet, so a microphone beside loudspeakers doesn't lift the ball.
- `SecretTorch` (07): the hand lamp is lit wherever it is but on its stand, so its light needs no state of its own. Each frame a graph gives
  `SecretSign.shader` the lamp's place and aim as two global values (`_TorchSpot`, `_TorchWay`), and the round's number tells every copy which
  numbers the panels hide and where. The lock's wheels are space state (`game.torch.wheel0` to `2`); whoever turned one this round judges the win.
  The signs' picture is painted by `python tools/experiment_textures.py`. The lamp's light shows on the three panels alone: it lights nothing else.
- `BreakTheWalls` (08): 36 panels stand in a steel frame 7 cm off three walls. One breaks when a thing hits it at 2.5 m/s or more, counting only the
  level speed into the wall, as what drops off a broken panel lands on the edge of the one below, or the
  phaser's shot ends on it; only the copy that owns the thing or the gun writes it. A broken panel's value (`game.walls.panel0` to `35`) holds the stamp
  of the walls it was broken in, and START and RESET write a new stamp (`game.walls.built`), so building the walls again is one write.
  Behind the panels lies one sheet with the SDK's Passthrough, and behind that a plain one in its fallback colour. An open window costs battery and turns
  HDR and post-processing off in the whole world, so the graph switches the sheet on only while a panel is gone and the player is in 08 or within 3 m of its
  way in, and fades it over 0.6 s. PC and headsets linked to a PC see the plain colour, and so do cameras and mirrors. Things stop at the
  frame, so nothing flies into a player's own room. The SDK marks a window's pixels with stencil bit 128: no shader here writes that bit.
- `Homecoming.KeepLoose` sends things home that are loose all the time and need nothing else, such as the crates in 08.
- `SharedMarks.cs` holds what Treasure Dive and Catapult Golf share: three things to get done in any order by anyone.
- `TreasureDive` (10) has three gold pieces on the pool's deep floor, moved to new places each round. A piece within 1.5 m of
  the boat and near the surface is aboard: its owner's copy parks it 8 m under the pool, frozen and without its collider,
  and every copy shows its double on the boat's right side deck, so nothing loose rides along. Their gold is made as Rubber Duck Idle's: a drawn shine
  (`GoldShine.png`) added over a gold base, which needs no reflection probe and holds under water. The doubles hang under
  `TestBoat/Boat/Treasure hold`: build Treasure Dive again after rebuilding the boat.
- `CourseGates.cs` is what every course through gates shares: arches passed in order, the next one lit, each player's own copy
  judging its own player and winning a `TimedGame` round at the last one.
- `GhostMaze` (11): 59 walls that look alike. START draws one of twelve mazes for everyone and puts its solid walls on UserLayer9 and the rest
  on UI, which lets a body pass. At rest every wall lets players through, so nobody is shut in.
- `LaserHall` (14) is a lane of six gates. Each curtain is a trigger zone half the lane wide under one still body, so the graph listens to one
  object for all ten. Some slide, some blink, some take turns, all by the shared clock. `LaserLight.cs` draws them in one draw a curtain: ten thin beams with a
  white core and a red glow, from a lens in the gantry to a spot on the floor. A curtain about to come back shows thin dashed lines instead for 0.75 to 1 s,
  so warning and danger differ in shape and not in colour alone. A touch disarms the player until they stand on the start line again; the game
  never moves anyone. A line from the last frame's head to this one's catches a teleport past a curtain. Nothing needs ducking.
- `TriggerPads` (14) are two plates with one graph: one names the player who walks in, the other weighs the thing that lands on it.
  A player is noticed by their own copy alone, which tells the room through space state. Build every game that way: never count on one
  player's copy to notice another player's body.
- `VaultHeist` (12) has a rod, a ball and a plug, each with another grip type, and a gold bar with the soft grip. A piece within
  reach of its place is let go of (Release Grab), frozen there and loses its collider until the next START or RESET. Every copy works
  out from where the pieces are which locks are filled, so a late joiner sees the right door with nothing stored. Only a piece's
  owner moves it. The locks and door work without a round too. The gold's
  shelf is deep in the vault so its soft shadow doesn't show on the floor in front.
- `HandOver` (12) has two rods that differ in Take From Hand alone, and a button that lets go of whatever its presser holds.
- `SpotTheFake` (13) turns six hands by the shared clock, so every copy draws the real ones alike with nothing sent. Which dial is
  fake is shared; how far aside it points is picked on each device, so two players see it point differently. The count of fakes
  found carries its round's start, so a late press from the last round counts for nothing. A wrong press locks out its presser alone.
- `SharedAndYours` (13) has a lamp and a ball everyone shares beside a lamp and a ball each player has to themselves. The own ball
  has no Synced Object; its graph brings it home when left lying.
- `TimedGame.cs` is what every game with a clock shares: the board, START and RESET, the round, the best time and the start, count, win
  and lose sounds. The round is one space state value, so a late joiner finds the game as it stands. A game's builder adds only its own
  steps, and its id goes in `GAMES` in `page/src/games.ts`, which puts it at rest for the first player to arrive. A graph that listens to
  space state skips the event with `deleted` set: a room deletes the old value before it writes the new one.
- `Homecoming.cs` is how a carried thing goes home by START or RESET. A thing that is moved or changes owner in another player's hand
  drags that player along. So every copy lets go of it first, and its owner's copy puts it home 0.4 s later. Another copy takes it only
  when it is still away after 1.5 s, as when its owner has left. Vault Heist, Treasure Dive, Hot Potato, Secret Torch, Wrecking
  Ball and room 16's cube follow it. On other players' copies a body crosses a jump in a few large steps and throws whoever stands beside it, so
  the copy that held a thing is the one that moves it. A press never takes ownership at once: in Wrecking Ball the presser needs every crate, and asks 0.7 s after the press. A push of the wrecking
  ball opens hands on the ball and on crates at the stand in the same way, a grab of it those on the crates alone; crates carried
  elsewhere stay with their holder. What goes home is placed by its Rigidbody as well as its transform: with the transform alone the smoothed body stays where it lies, and other players get the body's place.
- The project's collision matrix (`ProjectSettings/DynamicsManager.asset`) follows the SDK's layer table for bodies and hands. It is not shipped;
  it makes Play mode stop and pass players as the app does.
- A seat that rides on something else needs a collider of its own: `Mounts.TieToBody` gives it a tiny trigger. Without one the
  SDK gives the seat a loose body, which falls and takes the rider along. Check a new ride by the height of the rider's eyes
  over time, not by whether the seat is taken, and start only once `BSScene.Instance().state` is `UNITY_READY`: the editor
  places the player once more at that moment, some 22 s into Play mode.
- A seat only a graph fills takes `Mounts.KeepUnclickable`: a switched-off click box, which no laser or mouse can hit and which satisfies the
  SDK checklist's rule that a seat has one. `Tools > Test Field > Experiments > Keep Graph Seats Unclickable` gives it to all of them.
- `PhaserRange` also holds the four seats that stun players anywhere, parked under the floor until one is needed.
  `PlayerStun.asset` moves a seat to whoever is hit and sets where they stand up by feeling for the ground as it lets go. In water it sets the
  feet at most 1.3 m under the eyes (`FloatingHeight`): the legs hang bent there, and any deeper takes the view under with them.
  Just before it seats them it opens both their hands, whatever they hold: a held thing keeps its arm straight out, whatever the seat's pose. The
  pose is `PhaserRange.Stunned`; after changing it, `Tools > Test Field > Experiments > Refit Stun` puts it and the graph in place and leaves the
  rest of the range alone.
- What a player rides comes from `Mounts.cs` (body, seat, the graph's side of the ride), `RiderPost.cs` (the seat, handlebar and
  button every ride with a flat floor shares) and `page/src/mounts.ts` (the kit's
  `wireMounts`, one rider at a time). A new mount is a name in `MOUNTS` there and the same name on its body, with `Ride` and
  `Off` after it on what players press. `page/src/fieldRoom.ts` holds the room's host for every feature that needs one.
- `LiveShadows` holds what throws real-time shadows on PC (Light, below).
- `Tools > Test Field` builds each part. Built so far: the first objects in area 01, and AltPlay's gun and water.

## Teleports

- The SDK's teleports (pad, graph node, page, spawn, leaving a seat, the fall safety net, a walk-through) move the player's body and hands,
  not what a hand holds. Left alone, the grip hauls the thing after them, off the landing and into walls.
- `CarryOnTeleport` at the scene's root, one graph for the whole world, remembers each physics step how a held thing lies in the hand, and
  puts it back so on `On Player Teleported`, with the hand's speed. It knows nothing of where the player came from, so a new teleport needs
  nothing of its own and no other graph moves held things. `Tools > Test Field > Fit Carry On Teleport` writes it again.
- It leaves alone what is kinematic or hangs from a joint of its own, such as the wrecking ball.
- The player's own hop sends no event, so there a heavy thing trails for one physics step. Sitting down on a cart lets a held thing trail
  up to 1.7 m for a moment, and it stays in the hand.
- `TeleportTrials.Start` holds a thing in Play mode and teleports the player every way.

## Works Everywhere

Everything players carry, shoot, ride or spawn works in every area (AGENTS.md). These parts can't, or don't yet:

| What | Where it works | Why |
| --- | --- | --- |
| The launch plate | Where it stands in 02 | It is fixed. It throws anything loose laid on it, whichever area it comes from |
| The wrecking ball | Under its beam in 01 | It hangs from a joint. Its crates can go anywhere while no round runs |
| The syncing ball and door | Where they stand in 03 | They are fixed to their dial and frame, so that every player compares the same thing |
| Swimming | Water with a box on the Water layer: the pool | The box is how the graph finds a surface; there is no other water to swim in |
| The boat | Water with a box on the Water layer: the pool | It needs water under it. On land it lies still, and its waves come only from the rider's own body |
| The deep boxes | Where they stand | What is inside is drawn, not there: nothing can be thrown in, and the pieces stay behind their own panel |
| AltPlay's water | The pool | Its waves are worked out on a grid laid over the pool, and only while someone is within 24 m |
| Mats for teleports and for sound | Where they lie | They are fixed places to step on |
| Voice panels | Read near their wall in area 06 | They move only for players close enough to see them, to save frame time |
| Live shadows | PC, on floors, ramps and benches | Walls and steep faces catch none, and Quest keeps soft shadows until a headset has measured the cost |
| Mirrors on items built for Forward+ | Show the room the viewer stands in, not the one the item is in | Such an item reads one picture for the whole world, and only the viewer's device can change it |
| Windows to a player's own room | The walls of 08, on standalone headsets | A PC has no camera to show it with, and a window open elsewhere would cost battery for nothing |
| Doorways on the panel walls in 08 | Nowhere on them | A panel may be gone the next moment. The bare parts of its walls take one |
| Stunning | Four players at a time | Each stunned player takes one of four seats. A fifth player struck stays free, and YOUR LAST STUN tells them why |
| Picking people up | Six small players at a time, on foot | Each walks in one of six bodies; a seventh can't be picked up until one is free. In any seat a player is left alone: [carry-people.md](carry-people.md) |
| Riding the frost gun's ice | Up to a wall or a solid prop | The ride ends up to 3 m before it, by speed, and sets its rider on the ground, the roof or the land below, up to 8 m back along the ride where a wall or prop leaves no room, else at the spawn; the sleds have no collision of their own |
| The cart | Ground on the Floor layer | Its wheels feel for the Floor layer, so ice from the frost gun doesn't make it slip |
| The toy train | Its circle in 09 | It turns about a fixed middle and has room to grow back all the way round, for all 11 riders |
| The Latchkey's doorways | Flat, upright walls with level floor at their foot, level floors and ceilings, in any area and under water in the pool's deep end | A slope, a thin deck, a window, a cabinet, a loose thing or a moving floor can't hold one, and a ceiling holds one only between its lamps and trusses |
| The Resizer | Players on foot, loose things and empty vehicles | A size change needs the walking ball, which is away while its player sits, so a player hit in a seat changes when they get up. The toy train, guns, keys and the games' own pieces keep their size: [resizer.md](resizer.md), Things |
| Things through a doorway | Players on foot only | The SDK carries nobody's crates or balls. For a player in any seat (cart, boat, train, ice sled) it is shut, as the SDK would set them down under the floor; the cart stops at it |
| Skipping a course through a doorway | Moon Run, Laser Hall and Ghost Maze | Nothing stops a doorway from standing past part of a course: a shortcut, not a fault |
| Doorways in 16 | White panels only | Which wall takes one is the puzzle. A surface refuses when its collider belongs to a still Rigidbody |
| The app's teleport in 16 | Off in the whole room | It would hop the pits. OUT takes a player back to the way in |
| Splash, strokes and teleport of a player | Heard only by that player | The graph follows the player on its own device; no node tells where another player's strokes are |

Loose props and the phaser work in every area. The frost gun and its ice have no area limit in their graphs. The
frost gun and the Latchkey go home 30 seconds after they are dropped, other loose things after five minutes.
The SDK counts that time only for the player who let go, and forgets it when someone else walks up to the thing or that player
leaves. So `LeftLying.cs` counts on every copy, 5 s longer, and whoever owns the thing by then puts it back once it lies still. It
never takes a thing from a hand. A thing that keeps moving, such as one afloat, has the SDK's count alone. Run `Fit Left Lying` after
adding, removing or moving anything with a `resetAfterSeconds`.

## Resting Graphs

Every graph runs on every player's device in every room, whether or not anyone is there: the engine hides what can't be seen but never
stops a graph. So a graph with nothing to do rests. `Resting.cs` in `Assets/TestField/Editor/Experiments` is the one way to do it.

How it works:

- A resting graph looks around every 0.25 s, from a random first moment, so that not all of them look in the same frame. In between it waits in a
  coroutine and has no frames at all: over 200 graphs even one comparison a frame adds up.
- A look that finds a reason to be awake keeps the graph running every frame for 6 s, and every later look renews that. The first look
  after loading always counts as a reason but buys only 1 s, as every graph takes it in the same frame and joining is the
  heaviest moment there is.
- Events are always heard, resting or not: clicks, grabs, triggers, messages from the page and changes in space state. A round, its clock
  and its result run on those and on `TimedGame`'s own step, never on the resting part.

What a new or changed graph does:

1. Leave out the frame step where an event or a sum can do it. Where a value only has to be checked, check it a few times a second, as
   `KeepClock` in `MovingFloorsGraphs.cs` does with `ClockDue`.
2. Start the steps that remain from `Resting.Frames(writer, nearMetres, atLook, from)` and not from an `Update` node. What runs on another
   beat, such as the physics steps, uses `Resting.Ticks` with the same arguments:

| Argument | What it is | Example |
| --- | --- | --- |
| `nearMetres` | Awake while the player's head is this near. As far as its movement can be seen or heard; 0 for a graph that needs nobody near | 22 m for the vault, 40 m for the deep boxes |
| `atLook` | Asked at each look: whatever has to go on with nobody near | A round runs, a thing is on its way home, a sound is still fading |
| `from` | Where near is measured from, when that isn't the graph's own object | The pool's middle for Treasure Dive |

   What can't wait for a look, such as a grab or a hit, calls `Resting.Wake`, from the graph's own events or from another graph.
   `Resting.FramesWhile` runs steps each frame from `Begin` until its condition fails. `FramesOnceWoken` never looks at all: another graph watches for it.
   Many alike share one watcher: `SledStops` one for the nine sleds, `HitSounds` one for every loose thing.
   Keep the steps out of the coroutine itself, where each costs several times one outside; `Resting.Every` does.
3. Awake whatever happens: what this player holds, rides or owns on its way somewhere, a running round, anything on its way home. A graph
   whose state others see must work that state out from what is shared, not from what it did last frame.
4. Give steps that add up time the time since they last ran, or let them start afresh. Nothing may jump or play its sound again when the
   graph wakes.
5. One resting graph to an object, as its variables belong to the object: a second one gets a child object of its own.
6. After writing a graph again, run `Tools > Test Field > Experiments > Declare Resting Variables` and save the scene. In the app a graph
   stops with an error at a variable nobody declared. `ExperimentParts.Run` declares them for a graph that is new.
   After changing `Resting.cs` itself run `Write Resting Graphs Again` there: it finds every graph, writes it and declares its variables.

These run every frame on purpose: `PlayerSize` while its player isn't their own size, `RoomSight` wherever it hides something, which would else let
rooms pop into view, the vehicles' and `ThingSize`'s first comparison in a physics step, `CarryOnTeleport`, `LiveShadows` on PC, and AltPlay's own ice and swell.
The pool's thirteen helpers (AltPlay's touch, hands and sea level) are switched off as a whole while their player is over 52 m from its middle
(`WaterRests.cs`): run `Build Water Rests` after changing them.

Even an idle Script Machine costs time, as the engine calls it several times a frame. The app refuses nodes that aren't on the SDK's list: a machine is
switched with `ScriptMachine.enabled`, as `Behaviour.enabled` isn't on it. The console names a refused node as the graph is read.

To measure, press Play, stand where it matters (the arrival hall is the reference) and run `Tools > Test Field > Measure Frame Cost`.
After four to eight minutes `Temp/frame-cost.txt` lists what each kind of graph costs. Compare before and after a change from the same spot,
with no build or bake running and no other editor at work, which moves single graphs by up to 0.3 ms. The editor runs graphs at another
speed than the app, so these numbers rank and compare; a frame rate comes only from the app.

To test, stand at the spawn for 8 s so that the graph rests, press START, walk away for 10 s, come back and press RESET; then a full round.
`PlaySteps.Run` plays such steps and writes what changed.

## Sounds

`Tools > Test Field > Fit Sounds` gives everything in the open scene its sound (`Editor/Sounds`). Run it again after adding anything: what
has its sounds only gets its values again, so change a volume or a range in `WorldSound.cs`, never in the scene. The Console says what
was fitted and which loose things are still silent.

- **Loose things**: a knock by how hard they hit, a splash in water, a grab. A copy another player moves is heard from its own sudden
  change of pace, read every 0.2 s at its centre of mass: it moves in steps, so from frame to frame it would seem to crash all the time.
  The price: others don't hear a drop from under about 0.8 m, and miss some from 1 to 1.5 m.
  A new kind gets its clips in `HitSounds.cs`; until then it knocks like a light crate if it can be grabbed.
- **The cart and the boat**: silent with nobody in the seat, afloat or pushed too. A ride winds up, hums at one level and winds
  down, and the boost does the same on top. Each copy works it out from the vehicle's own pace, so everyone hears it, and a watcher's
  copy reads it over 0.25 s. The driver's copy tells the others each real bump by one-shot, at most one each 0.4 s; they never guess one. Tyres or
  wash follow the speed. All of it fades when the rider gets off.
- **Controls**: every push button on the UI layer, fixed holds, and any door whose moving part is named `Leaf`.
- **No indoor hum and no footsteps of its own**: indoors only things make a sound. Don't add either back.
- **No background sound outdoors either**: no wind and no birds. Don't add them back. Under water has its own sound; the
  pool and the deep boxes are silent by themselves.
- **Voices in the arrival hall**: a faint echo for whoever has their head in the hall; none in rooms 01 to 16, outdoors or on the
  roof. `HallEcho.cs` holds its values in one block at the top: change them there, delete `HallEcho` in the scene and run `Build Hall Echo`. The one reverb zone
  reaches everywhere and a graph turns it on by where the head is, ten times a second, fading over 0.6 s. Every source of the world has
  Bypass Reverb Zones on, set by whatever makes it and by `Build Hall Echo`, and `Check Upload` names one that hasn't. The video player's sound
  and the app's own can't be kept out from here; the video is silent from the arrival hall on.
- **The player on this device alone**: water streaming past by the swimmer's speed, strokes, louder the harder the hand pulls or the faster the stick swims, their own splash, going under and coming up, and a teleport of more than 3 m.

A game plays its own sounds from its own graph. In its builder: `WorldSound.GateChime.SourceOn(parent, "Sound", spot)` makes the source,
`SoundGraphs.GiveTakes(variables, "chimes", WorldSound.GateChime)` hands over the clips, and `SoundGraphs.Play(writer, from, "source", "chimes",
WorldSound.GateChime.Volume)` plays one. A loop runs from the start at volume 0; the graph only turns it up and down. Call `WorldSound.ImportAll()`
before the first of them.

`python tools/sounds/generate.py` makes the clips from the prompts in `tools/sounds/sounds.json`, levels them and cuts the silence before
each hit. To make a take again, delete its file first. `python tools/sounds/loops.py` lays out the motors and evens the other loops:
a loop holds one level from end to end, so nobody hears it start over. A new loop goes into its lists.

## Fewer Draws

- Quest 3 should draw 200 objects or fewer from any spot. `Tools > Test Field > Count Draws` counts eight directions from
  34 spots, outdoors and in the air too, as Quest draws them and names every view where something a player would see is hidden.
- Outdoors the player's own device stops drawing what can't be seen through the ways in, the windows and the rooflights
  (`RoomSight.cs`): one measured list for each of seven parts of the outdoors. Loose things hide only within 1 m of where they
  belong. Everything draws within 1.5 m of the building outside. It also draws, indoors too, while a Latchkey doorway is live for that player, and for
  1.5 s after one is shot or stops being live, as its still picture is taken then. A doorway that only shows its still picture stops nothing from hiding.
- Indoors each room has its own list (`RoomSightIndoors.cs`): what the occlusion culling still draws there, as the land and each room's joined metal
  reach round every wall in one mesh, and no spot in the room sees. A part a graph moves counts with 3 m round it; loose things always draw. The arrival hall counts as six rooms.
- After moving walls, openings, rooms' contents or the ground outside, and after joining still pieces or laying the live shadows, which both
  make their objects anew: `Tools > Test Field > Measure Room Sight` (about five minutes), then `Check Room Sight`, which looks
  from other spots, draws again whatever it finds, names the spot beside it and must end with a clean run. Then the same indoors, about as long:
  `Measure Sight Indoors` and `Check Sight Indoors`.
- Room sight is measured from a shell 1.5 m round every hall in `FacilityPlan.Halls`, as each line of sight from outdoors
  crosses it. A new room or hall goes into that list, or nothing looks into it and nothing in it stops drawing.
- `Tools > Test Field > Join Still Pieces` draws each room's still metal and still words as one mesh apiece, under the
  root `Joined`. The originals keep their colliders and only stop drawing. Whatever a graph changes, moves or hides stays apart.
  A piece under three texels across, such as the ring round a button, reads the baked light of the flat face it stands on (`LentLight.cs`): with
  scraps of the map of its own, every triangle shows a different light. `Lend Small Pieces Light` does it to joined pieces that are baked already.
- An upright wall seen only from above, such as the gap round a button's cap, mirrors the room along its edge as a light sliver: lean its light up with
  `wallsLean` in `MeshDraft.Turned`.
- `Tools > Test Field > Set Sight Limits` stops drawing words, button caps, soft shadows and parts under half a metre from where nobody can make
  them out, with an LOD Group on each. Aim lines and dots always draw. Run it after adding anything small. The distances are Quest's; a PC draws them from twice as far.
- Occlusion culling: shells, floors, the roof and the ground hide what is behind them, since walls alone let a view slip under
  a floor. The smallest occluder is 2 m, as at 5 m the walls between doors and windows hide nothing, and the root
  `OcclusionArea` keeps the data to where players can stand, 20 m past the building. Bake it again after joining, or a new room draws what its walls hide.
- Each glowing look has its own material, set in its builder. `Tools > Test Field > Merge Glows` can put them on two shared ones, but the world
  doesn't use it: it stays within its draws without.
- To change a board's words, a stand or a console: `Take Joined Pieces Apart`, make the change, join again, set the sight
  limits, then bake. Joined metal needs its own baked light, so joining is the last step before a bake.

## Waiting For The Bake

Nothing.

List here what is built after a bake and stands still; `Check Shadows` names the pieces.
The next bake is asked for once, with the whole list.

## Light

- A build leaves out the baked lamps themselves (`BakedLampsStayHome.cs`), as their light is in the lightmaps and the probes. The
  scene keeps them for the next bake. The sun ships, since shaders take a highlight from it.
- All light is baked with Bakery: lamps, sun and sky. No live light adds any light, and loose props take theirs from
  the light probes around them.
- A soft shadow lies under each loose prop in the prop's own outline, whichever way it lies. `ContactShadows.AddTo` draws the
  outline and the height of the underside from 169 directions into one picture all props share (`ShadowViews.cs`; 31 props at most at Quest's 2048 px, never scaled down), and lays
  one card, one draw. The shader blends the three directions nearest to down, is dark where the piece touches, and paler
  and wider with height. The card lies on the ground of a height map (`ShadowSurfaces.MapGround`: floors, ramps, tiers and the yard)
  or on one of sixteen tables `Lay Live Shadows` finds in the scene; a new kind of table goes in `ShadowSurfaces.cs`. After changing
  a prop's model run `Tools > Test Field > Lay Contact Shadows Again`; after changing the ground, `Lay Live Shadows`. Then `Picture
  Props Lying Down` and look at the pictures.
- `Check Shadows` renders every soft shadow alone and holds it against the prop's outline in five poses (`ShadowOutlines.cs`): it
  names one put together from several cards and one that is dark where the prop doesn't stand.
- A piece that stays upright, such as a vehicle or the catapult's frame, takes `OutlineShadows.AddTo` instead: its own
  outline from beneath, worked out once when it is built and drawn as one card. Build the piece again after changing its model. On PC the card
  keeps only the dark spots where the piece touches, under the live shadow. The cart passes `onGround: true` and a deeper `shadeDepth`, as Quest has no other shade under its light frame; the boat passes its pool, and its
  shadow lies on the water.
- On PC everything that moves throws a real-time shadow, and under a piece whose top is more than about 0.4 m over the
  floor the soft one shrinks to a dark line where it touches; a smaller or flatter piece hides its live shadow beneath itself, so it
  keeps the soft one too (`LIVE_HIDDEN`, `LIVE_SHOWS` in `ContactShadow.shader`) (`LiveShadows.cs`): one directional light too dim to see, aimed like the lamps indoors and like the sun once the player is outdoors, because Quest
  draws real-time shadows from the main directional light alone, and `LiveShadowCatcher`, a see-through copy of every upward
  face in an area and of the props' tops, one mesh and one draw an area, because the BS/Mobile shaders receive no shadows. The baked surfaces stay as they are. The
  Platform Filter on `LiveShadows` is the one switch: PC takes real-time shadows and Quest keeps the soft ones, until a
  headset test says otherwise. Every caster is one more draw, and
  see-through things keep a lighter soft shadow. Run `Tools > Test Field > Lay Live Shadows` after adding something that
  moves or changing what stands still, then `Set Sight Limits`; it finds movers by their `ContactShadow` or `OutlineShadow`. Still scenery throws none,
  so a piece that slides into a wall would leave its own on the floor with nothing in sight above it: it goes in `SlidesIntoWalls` and keeps the soft one.
  `Check Live Shadows` names every caster with half its corners inside still scenery at rest, halfway or at the end of the travel `MovingPartsCheck.cs` gives it.
- `ShadowCards.Lay` gives a large piece outside the bake a shadow in its own shape: rays from the floor, the wall behind and the
  piece's own shelves to the hall's lamps and into the room, saved as one picture and drawn in one call. It is worked out when the piece
  is built, so build the piece again after moving it or its lamps. A strip
  reaches as far as the lamps throw the shadow. A strip's `Depth` darkens the wide
  thrown shadow alone, which many lamps wash out.
- What makes a thing look placed under rows of lamps is the dark where it meets the floor, not its thrown shadow. The bake has
  it as Bakery's ambient occlusion, 0.5 m at 4.5 with the softer blend (openness to the power of the strength; the plain blend
  clips narrow gaps to black). `ShadowCards` uses the same two numbers, so unbaked pieces match.
- A board's feet are thinner than a texel of the floor's lightmap, so `FootShadows` lays a thin soft line round the feet of every
  standing board, 4 cm wide and never near black, all in one draw. The baked shadow does the rest. Each experiment's build lays them again; after moving a board or taking one out run
  `Tools > Test Field > Lay Foot Shadows`. `Check Shadows` names every shadow with nothing standing on it.
- Marks painted on a floor (arrows, rings, the lines round a game) are laid with `FloorPaint`: one flat layer 3 mm up in the lane
  lines' amber, lit by the bake and never throwing a shadow in it. Arrows point the way the player goes and sit on the hall's
  own line where there is one. `Check Shadows` names paint that throws a shadow or stands up.
- Outdoors the sun's shadow is crisp where a post stands and softer further out. `BakeryLights.SunSpread` is a little over the real sun's half width,
  as the real one draws a thin post's shadow in steps. It needs a fine lightmap: `Tools > Test Field > Cut Sunlit Ground` cuts the flat ground of the
  pool deck and the near part of the yard (40 x 36 m) out as `NearGround`, at 40 texels a metre against 6 for the land further off. All 72 m of the yard
  that fine would take about two maps more. Building a yard cuts it too.
- The sky's own light (`FacilityBuilder.SkyLight`) is a slightly cool grey, so shade on concrete doesn't turn blue. `Tools > Test Field > Build Daylight`
  sets the sun and the sky's light alone.
- Judge every shadow by eye at full size, from standing height 5 m away, with a baked piece in the same frame.
- `FacilityTextureImport` compresses the lightmaps on import: BC6H on PC, 4x4 ASTC blocks on Quest (the 8-bit format,
  as Android Lightmap Encoding is Low; the HDR one turns them to coloured noise, seen only with Unity on Android). A block that spans pitch
  black and bright light loses its colour precision and shows as a pink, yellow or blue square, so before compressing it
  gives black texels, which lie hidden behind columns and cabinets, the light beside them, and lifts the darkest texels of
  a block to a sixth of its brightest. It runs again on every bake's files.
- Quest's Lightmap Encoding is Low by the creator's choice, where the kit's rule is Normal. Normal leaves faint blotches on
  the lecture hall's plaster, and Low holds light up to 4.59. The import dims up to 16 lone dots beside lamps to 4.2 on both devices (`DimLoneDots`), as compressing them brightens them again; all else stays under that. Both are only simulated in the editor so far: look at the hall on a
  Quest. `Check Upload` fails when a bake goes more than 1% over, the least a player could see. To go back: Project Settings > Player > Android > Lightmap
  Encoding > Normal, then upload again; no bake is needed, and PC keeps its own setting.
- The Builder's texture figure counts the editor's own copy of each texture too, so it reads about twice what a PC player
  loads.
- `Picture.Take` takes one eye-height picture, in the editor or while playing; `PlaySteps.Run` plays a game by a list of waits and
  presses once the world is ready and notes each change of its board in `Temp/`. Its `Stand` and `Press` leave the player's hidden physics
  ball behind, which tears the body for the rest of that Play session. A test of the body moves the player by the app's own teleport
  (`BSScene.Instance().events.OnTeleport`) in a fresh session, and turns the look with `InputSimSystem.TurnBy`, not the camera.
- Pictures are taken with 4x anti-aliasing switched on in the render pipeline while shooting: without it, thin edges on
  columns and pipes look dotted.
- Test halls 01 to 08 have closed roofs. Their light comes only from lamps hung in rows from the roof beams, so a test
  looks the same at any time. Floors and walls are matte; only the steel has a soft sheen.
- The arrival hall also has rooflights: raised kerbs up through the building's roof, with glazing bars and glass, open to
  the sky. Its floor is the only polished one.
- `BakerySettingsGuard` holds the bake's settings and `BakeryLights` pairs every light with its Bakery light. A lightmap
  keeps 10 texels a metre in the halls, fewer outdoors (`FacilityBuilder`'s detail shares).
- A light probe inside something solid bakes black. `FacilityBuilder.InOpenAir` moves it to open air beside it; the few inside
  closed meshes without a collider are named in `ClosedMeshSpots`. Run `Tools > Test Field > Free Buried Probes` before a bake
  when an experiment has been built or moved since the last one.
- All of `Land` takes the light probe over the vehicle yard (`Site/OpenAir`), which holds sun and sky, and has no lightmap.
  Its ground is in the bake only to bounce light onto the building.
- A floor's pieces and painted marks lie flush and share every corner (`HallParts.CoatedFloor`); a corner in the middle of
  a neighbour's edge opens hairlines the sky shows through. A thin underlay 2 cm down closes the line under the walls.
- Fixed parts of an experiment, its note stand included, are lightmapped (`ExperimentParts.LightByBake`); words, pads and
  anything players move take light probes.
- Rebuilding any part of the facility drops its lightmaps, so every rebuild needs a bake after it.
- A lamp bakes as four Bakery point lights along its panel (`FacilityBuilder.PlaceLampLights`, `BakeryLights.MatchLamp`), shaped by
  `Lighting/FlatPanel.ies` so the light falls with the cosine of the angle, as a flat panel's does. Bakery runs all 816 in one
  launch per lightmap. Each takes one shadow sample: more spread over a ball that reaches into the lamp's housing, and the lamp
  loses a quarter of its light.
- Lamps are never Bakery Light Meshes with the batch limit on (`LightMeshBatchLimit` stays 0). A shared launch gives a wall the
  light of the lamps behind it too, up to 16 times too much.
- A bake should take about two minutes. If one runs much longer, look at the times on the `light_*` files in Bakery's temporary
  folder before anything else.
- After every bake run `Tools > Test Field > Take Reflections`: the bake puts its own empty pictures in the halls' probes,
  which turns the steel and the polished floor blue. Then delete the `ReflectionProbe-*.exr` files it leaves.
- Each hall has a reflection probe fitted to the room, showing a still picture shot from the middle of it: 256 pixels a
  side for the polished floor and the two yards, 128 for the other rooms, so a mirror a player brings in shows the room clearly. The two yards have one each, at eye height in their middle and
  without box projection, so what shines on a vehicle doesn't slide as it drives. The pool's water mirrors area 10's picture
  through its own shader (Water, above). The pictures are HDR, so lamps glint, and leave out everything without the batching static flag, as a
  loose prop would stay in them where it stood; the sky and the land are in them all the same. An editor in the background keeps old probes until `ReflectionProbe.UpdateCachedState()` runs.
- An item built in a project whose PC renderer is Forward+ never reads the probes here: it mirrors the world's one default picture. `RoomReflections.cs`
  therefore sets that picture, on each player's device, to that of the room or yard the player stands in, and to the outdoors (256 pixels a side) anywhere
  else. `Take Reflections` places its graph.
- The glass of every window and rooflight is `TestField/Window Glass` on the one material `WindowGlass`: clear, with a faint reflection and fine scratches.
  A window is two faces back to back. The arrival hall and the gallery hold the side seen from them, each room its own, and every
  piece's Anchor Override is its own room's reflection probe, so no side mirrors the wrong room. A rooflight mirrors the hall from below and
  the outdoors from above. `Tools > Test Field > Build Windows` makes the glass alone, without touching the light.
- The glass's `Softness` and `Brightest` keep the lamps from showing as twinkling white dots in the scratches. After changing either, compare two pictures
  taken a few millimetres apart, close to a pane.
- A room's side of its windows stops drawing beyond the room's own length, as it faces nobody outside it. Without that the longest view of the arrival hall is over 200 draws.

### How bright the halls are

Light on the floor and on the walls between 1.2 and 3 m, against the arrival hall (floor 0.53, walls 0.25 in the lightmap's own
units), with `LampStrength` at 40:

| Area | Floor | Walls |
| --- | --- | --- |
| 01 Objects | 92% | 123% |
| 02 Inventory items | 114% | 180% |
| 03 Syncing | 113% | 179% |
| 04 Player movement | 100% | 146% |
| 05 Moving floors | 146% | 214% |
| 06 Sound | 139% | 206% |
| 07 Light and materials | 116% | 179% |
| 08 Passthrough | 115% | 179% |
| 16 Doorways | 94% | 143% |

Room 16's lamps have twice the strength (`HallParts.LampShare`), as its dark steel sends little light back; no other hall needs stronger lamps. On every lightmap the bake gives each hall's walls, floor and steel the light of the lamps
launched one by one, within 1 percent on average.

- A free-standing board's shadow falls in faint steps, one for each of a lamp's four points. More points a lamp smooth it, at a
  longer bake.
- Clear the `$G` entry in `ftLightmapsStorage.sectors` after a bake that writes fewer lightmaps: it is Bakery's copy of the bake
  before, and it keeps that bake's extra maps in the world.

## Land

- `Tools > Test Field > Build Land` makes everything under `Land` in about 20 seconds (`Editor/Land`): `LandShape` the height,
  `LandGround` the ground, `LandMaps` its painted pictures, `LandPlants` where oaks, bushes and stones stand, `LandGrass` the
  grass. Moved ground changes what bounces onto the building, so it needs a bake.
- Oaks, bushes and stones stand on the ground as it is drawn, not on `LandShape.Height`: the far ground's wide faces pass metres from it. On a
  slope an oak stands deep enough for its roots to reach the ground on the downhill side.
- After every build run `Free Mesh Copies`, the checks in `AGENTS.md`, `Count Draws` and `Check Room Sight`.
- The near ground and the far ground are one mesh each. The stones and the bushes are eight each, by direction from the building
  (`LandPlants.BySector`): a player sees two or three of them at a time. The parts have no lightmap, so splitting them needs no bake.
- The ground wears one colour picture for all the land and one for the 320 m round the building, with real grass and soil only
  near the viewer. It stops at the building's walls and rises 4 cm against them; no ground or grass lies under paving.
- The shade of oaks, bushes, stones and walls is painted into those pictures from the sun's direction, so nothing on the land throws a shadow.
- An oak has three models by its share of the view's height, then a shape of about 160 triangles, merged with its neighbours'
  into eight meshes: a solid crown with loose leaves, one triangle each, standing out of it so its outline is leafy without a cut-out. The far shape is always the same oak in the same spot, never a tree of its own.
- An oak's trunk, roots and limbs are one skin with rounded forks, and its bark is grown on that skin along the grain
  (`tools/landscape/oak_wood.py`), so no fork has a seam. The two nearest models wear the oak's own page (`OakABark.png` and so on),
  the last one shares `Tree.png`. Colours for both are in `bark_colour.py`. `BarkGrain.png` repeats over the pages to
  keep them crisp up close, at one more texture read a pixel (`_BARK` in `LandThings.shader`). Run `ground_textures.py`, then each oak, then `far`.
- The far shape grows out of the crown while the last model still draws. Both sides go by height, zoom and Lod Bias (`_Seen` in
  `LandThings.shader`, `OakLevels` in `LandBuilder.cs`): change them together, and look at the switch from the side and from above.
- The grass is one 32 m patch that follows the viewer in its shader and thins out from 6.5 m. Its heights are read from the ground without
  the boulders, so none grows out of a stone.
- Models and pictures come from `tools/landscape` (`trees.py`, `oak_wood.py`, `rocks.py`, `ground_textures.py`, `grass_texture.py`), all our own.
- `LandHeight.asset` stays uncompressed, because the grass stands on its exact values. It is 1000 pixels a side: the SDK checklist asks for
  compression from 1024 up, and at 19 spots of 20 the smaller map moves the grass 2 mm or less.
- The yard's lawn wears the land's grass picture through `SiteAtlas` and carries the same tufts cut short (`LandLawn`), read from the yard's
  mesh. None grow on asphalt, by the toy train and its board or under anything of the Cart Trial, so build the land again after moving those.

## Sky

- One dome that follows the viewer (`FarSky.shader`), so nobody can fly up to it, wears `FacilitySky.jpg`, painted by `python tools/sky_texture.py` (about four minutes). There
  is no Unity skybox. The painting is 4096 across and shipped at 2048, which looks the same from the ground.
- The painted sun stands where `FacilityBuilder.PlaceSun` points the sun from; move both together. The sky's light in the
  bake is the picture's mean colour, which the painter prints.
