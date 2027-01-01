# Gun wall

In 0.6.0, built by `Tools > Test Field > Experiments > Build Gun Wall` (`GunWall.cs`). It stands in the scene.

## The guns

| Gun | Now | Needed in a room of its own |
| --- | --- | --- |
| Latchkey, "Doorway gun" on its sign | Arrival hall, x 9.6, z 16.5 | It moves to the entrance of 16, the portal puzzle room; set `StandSpot`, `StandTurn` and `SignSpot` in `Latchkey.cs` and run `Put Latchkey On Its Stand` |
| Phaser | On the wall's first stand, x -10.85, z -3.85 | Its dummy, STUN ME and YOUR LAST STUN stay in 01, next door to the wall |
| Frost gun | Outdoors, x 12, z 76.5 | It stays there, with its sign beside it: its ride is 20 m/s and needs the open ground |
| Resizer | New in 0.6.0 | On the wall's second stand, x -10.85, z -2.15; `Put Resizer On Its Stand` after moving it |

## The place

The arrival hall's west wall between the columns at z -7 and z 1, the first bare wall past the gallery's opening and just before 01. The
wall opposite is bare too, 23 m off, for doorways. The walkway's edge is 9 m from the stands, so nobody shoots across it by standing there.

- Two stands of the frost gun's kind, the gun upright by its grip, at x -10.85: the phaser at z -3.85 and the Resizer at -2.15. Each barrel points along the wall.
- The doorway gun and the frost gun have the same sign on a board of its own beside them (`GunSign.Stand`), and none here.
- On the wall behind each stand a sign, 1.55 x 1.0, middle at 2.02: name, what it does, PC, VR. Over them one board, 3.25 x 0.62, middle at 3.0.
- A hanging GUNS sign at z 1, like the rooms' own, as the boards ahead of the spawn hide the wall from there.

## Its lamps

`GunWallLamps.cs`, part of `Build Gun Wall`; `Build Gun Wall Lamps` puts them up again alone. All baked, no live light.

- A rail 1.5 m before the wall at 5.95 m, on four arms with stays. It hangs higher than the GUNS and room signs, so from the floor it never comes before one.
- Three lamps under it, aimed under the boards, wash the wall. Each is a wide cone with a long fade: 1.5 m from the wall a lamp's plain light burns the panels white near the rail. A narrow spot over each gun lights it and the floor round its foot.
- A line of light along the header's top edge, with a warm glow on the wall over it. It wears the buttons' glow material.
- Light probes of their own stand in and beside the two pools (`Lamp probes`), as the guns take their light from probes.

## How it stands

- `GunDock.cs` makes the post of every gun, the frost gun's too, and `GunDock.Seat` sets a gun upright in its ring. The solid part ends
  3 mm under the foot, so a gun that comes home stands on it. The frost gun's ends lower, as nothing may touch it when a ride starts.
- A gun goes home to where it lies in the saved scene. After moving one, run `Fit Left Lying`.
- `Build Gun Wall` also moves the phaser, takes its old stand out and gives the dummy in 01 a note of its own.

## After building it

- Delete `Boards/Area01` and `Boards/Mix` and run `Bring Boards Up To Date`: 01's status, the phaser's place and the directory's line for the guns are new.
- `Put Up Frost Gun Sign` puts the frost gun's sign in the place of its old note, `Put Latchkey On Its Stand` stands the doorway gun and its sign.
- `Fit Left Lying`, `Fit Hands In Use`, `Join Still Pieces` (the phaser's old stand is part of 01's joined metal), then Check Signs Are Clear,
  Check Shadows, Check Fighting Faces and Check Open Shapes.
- Drop each gun and see it come home upright, and pick each up with either hand.
- A bake lights the posts, the signs and the hanging sign.
- Read every changed text in a picture: a line too many runs onto the amber line under it, and no check finds that.
- The hanging sign covers part of 01's sign for a player within about 1.2 m of the west wall, south of it. From the walkway both are clear.
