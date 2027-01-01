# AltPlay files

From https://github.com/Ladypoly/AltPlay at commit 1df5741df8ad8fca1e54cf51f08bf3e425cfd355. They are AltPlay's work, here with its
developer's yes, and so are the parts of `Pool/` made from it. This repository's own licences don't cover anything in this folder: for
any use outside this world, ask AltPlay's developer. `LICENSE-Swash.txt` is the licence of the water solver AltPlay builds on.

| File here | Path in AltPlay | Changed |
| --- | --- | --- |
| LICENSE-Swash.txt | Assets/QuestWater/LICENSE-Swash.txt | no |
| Props/Hut.png | Assets/QuestWater/Props/Hut.png | no |
| Props/Ice.png | Assets/QuestWater/Props/Ice.png | no |
| Shaders/QuestLook.hlsl | Assets/QuestWater/Shaders/QuestLook.hlsl | sun direction and sky colours set to this world's |
| Shaders/Swell.hlsl | Assets/QuestWater/Shaders/Swell.hlsl | no |
| Shaders/World/FireConst.hlsl | Assets/QuestWater/Shaders/World/FireConst.hlsl | no |
| Shaders/World/FrostWorld.shader | Assets/QuestWater/Shaders/World/FrostWorld.shader | no |
| Shaders/World/IceWorld.shader | Assets/QuestWater/Shaders/World/IceWorld.shader | no |
| Shaders/World/PropWorld.shader | Assets/QuestWater/Shaders/World/PropWorld.shader | no |
| Shaders/World/SeaSet.hlsl | Assets/QuestWater/Shaders/World/SeaSet.hlsl | no |
| Shaders/World/StoneConst.hlsl | Assets/QuestWater/Shaders/World/StoneConst.hlsl | no |
| Shaders/World/SwellConst.hlsl | Assets/QuestWater/Shaders/World/SwellConst.hlsl | no |
| Shaders/World/Touch.hlsl | Assets/QuestWater/Shaders/World/Touch.hlsl | no |
| Shaders/World/TouchGlobals.hlsl | Assets/QuestWater/Shaders/World/TouchGlobals.hlsl | no |
| Shaders/World/Under.hlsl | Assets/QuestWater/Shaders/World/Under.hlsl | no |
| Shaders/World/Weather.hlsl | Assets/QuestWater/Shaders/World/Weather.hlsl | no |
| Sounds/Frost.wav | Assets/QuestWater/Sounds/Frost.wav | no |
| Sounds/Ice.wav | Assets/QuestWater/Sounds/Ice.wav | no |
| Sounds/Water stirs.wav | Assets/QuestWater/Sounds/Water stirs.wav | no |
| Textures/Detail.png | Assets/QuestWater/Textures/Detail.png | no |
| Textures/Pattern.png | Assets/QuestWater/Textures/Pattern.png | no |
| World/Belt.physicMaterial | Assets/QuestWater/World/Belt.physicMaterial | no |
| World/Drifts in the waves.asset | Assets/QuestWater/World/Drifts in the waves.asset | no |
| World/Follows the ice.asset | Assets/QuestWater/World/Follows the ice.asset | no |
| World/Frost.mat | Assets/QuestWater/World/Frost.mat | no |
| World/Ice carries players.asset | Assets/QuestWater/World/Ice carries players.asset | no |
| World/Ice grows.asset | Assets/QuestWater/World/Ice grows.asset | no |
| World/Ice slide.asset | Assets/QuestWater/World/Ice slide.asset | no |
| World/Ice solid.mat | Assets/QuestWater/World/Ice solid.mat | no, and not shown |
| World/Ice track 1.asset | Assets/QuestWater/World/Ice track 1.asset | no |
| World/Ice.mat | Assets/QuestWater/World/Ice.mat | no, and not shown |
| World/Icicles.mat | Assets/QuestWater/World/Icicles.mat | no, and not shown |
| World/Meshes/Ice puff.asset | Assets/QuestWater/World/Meshes/Ice puff.asset | no |
| World/Meshes/Ice ribbon.asset | Assets/QuestWater/World/Meshes/Ice ribbon.asset | no, and not shown |
| World/Meshes/Mist.asset | Assets/QuestWater/World/Meshes/Mist.asset | no |
| World/Meshes/Moving Frostgrip.asset | Assets/QuestWater/World/Meshes/Moving Frostgrip.asset | no, and not shown |
| World/Meshes/Moving Frostshards.asset | Assets/QuestWater/World/Meshes/Moving Frostshards.asset | no, and not shown |
| World/Meshes/Moving Icefloe.asset | Assets/QuestWater/World/Meshes/Moving Icefloe.asset | no |
| World/Moving wood.mat | Assets/QuestWater/World/Moving wood.mat | no |
| World/Open sea under a float.asset | Assets/QuestWater/World/Open sea under a float.asset | no |
| World/Place of this player.asset | Assets/QuestWater/World/Place of this player.asset | no |
| World/Players.asset | Assets/QuestWater/World/Players.asset | no |
| World/Shared hand 1.asset | Assets/QuestWater/World/Shared hand 1.asset | no |
| World/Shared hand 2.asset | Assets/QuestWater/World/Shared hand 2.asset | no |
| World/Shared hand 3.asset | Assets/QuestWater/World/Shared hand 3.asset | no |
| World/Shared hand 4.asset | Assets/QuestWater/World/Shared hand 4.asset | no |
| World/Shared hand 5.asset | Assets/QuestWater/World/Shared hand 5.asset | no |
| World/Shared hand 6.asset | Assets/QuestWater/World/Shared hand 6.asset | no |
| World/Shared hand 7.asset | Assets/QuestWater/World/Shared hand 7.asset | no |
| World/Shared hand 8.asset | Assets/QuestWater/World/Shared hand 8.asset | no |
| World/Sound stir.asset | Assets/QuestWater/World/Sound stir.asset | no |
| World/SwellClock.asset | Assets/QuestWater/World/SwellClock.asset | no |
| World/Touch_QWHand0.asset | Assets/QuestWater/World/Touch_QWHand0.asset | no |
| World/Touch_QWHand1.asset | Assets/QuestWater/World/Touch_QWHand1.asset | no |
| World/Touch_QWMe.asset | Assets/QuestWater/World/Touch_QWMe.asset | no |
| World/Trigger 2.asset | Assets/QuestWater/World/Trigger 2.asset | no |
| World/Waves push players.asset | Assets/QuestWater/World/Waves push players.asset |on dry land it lets go of the walking speed and its acceleration, so the Settings Zones under it count |

The four textures are capped at 1024 and compressed as ASTC on Android (import settings only).

`Pool/` is written for this world from AltPlay's water (`Shaders/Swell.hlsl` and `Shaders/World/`): the same solver, foam,
caustics and drops with closed pool walls instead of an open sea. AltPlay draws the sea and what lies under it as one solid
surface; here the floor and the clear surface are two layers, so that players and props show in the water. AltPlay's
surface mirrors a sky it works out; this one mirrors a picture of area 10 (`Assets/TestField/Textures/Area10WaterReflection.exr`), and works out the sky only as seen from under water and on the tops of waves. `Pool/Generated/` is written by `PoolWaterBuilder`.

The scene objects under `AltPlayFrost` and `AltPlayPlayers` come from AltPlay's own scene. The gun wears a shell of our own
in place of the crystal (`Assets/TestField/Editor/Experiments/FrostGun.cs`): its graphs, ice and sleds are AltPlay's. It has no chest
timer around it, falls under gravity and goes back to its stand after 120 s. Every sled's seat has a small trigger that ties it to the sled and a graph of our
own that ends the ride at walls (`Assets/TestField/Editor/Experiments/SledStops.cs`). Ice pieces and hands are as they were.
