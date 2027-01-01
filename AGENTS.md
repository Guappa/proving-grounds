# Proving Grounds

> An Altspace world built with AltspaceVR-Kit: a Unity project plus a page script, made by prompting a coding agent.

Every agent (Claude Code, Codex, Cursor, Gemini CLI, Copilot) reads this file. Read
`.agents/altspacevr-kit/RULES.md` next: the kit's rules for every world, synced from the pinned kit, with how to use its
skills. This file adds only what this world needs.
Follow its core rule: the app's own feature first, and the kit's where it adds something this world needs; say which you
use and how it works, and let the creator choose. Where neither is enough, build on it or around it, and offer a GitHub
issue describing the gap and generic use case without personal or world-specific details.

## First run

If the creator is new to Unity or world building, or this machine has never built a world, follow the
`onboard-a-new-creator` skill from the start: it installs the tools, starts the world and checks everything works. If
the skills aren't synced yet, read it from the kit: `skills/onboard-a-new-creator/SKILL.md` in the AltspaceVR-Kit repo.

Otherwise follow that skill's Start the world and Services steps only. Run `npx --no altspacevr-kit-skills` in `page/`
again after every kit pin bump; `--no` runs only the kit installed there, never a package fetched from the registry.

## This world

Players see it as Proving Grounds; folders and code keep the name Test Field. A facility where anyone can try physics, syncing, vehicles,
water and other features of Altspace in the real app before using them in a world of their own. The areas and their sizes are in
`docs/layout.md`. This repository is a copy of the live world with a few things left out: `README.md` says which, and what stands in
their place. `LICENSE`, `LICENSE-ASSETS.md` and `CREDITS.md` say what may be done with what: read them before copying anything from here.

Everything works everywhere:

- An area is where a thing is found, not where it stops working. Whatever a player can carry, shoot, ride or spawn works
  in every area and together with everything else, because trying things on each other is what the world is for.
- Nothing a player holds or rides is reset, switched off or sent home for leaving its area. It goes home when it leaves
  the world, when someone presses its button, or five minutes after it is left lying (`ExperimentParts.LeftBehindSeconds`);
  the Latchkey and the frost gun after 30 seconds (`SoughtAfterSeconds`).
- What a player can pick up meets hands and never a player's body: `docs/layout.md`. Run `Tools > Test Field > Keep Things Off Players` after adding anything.
- What can't work everywhere is listed with its reason in `docs/layout.md`, Works Everywhere. Add to that list in the same
  piece of work that adds the limit.

Driving on PC:

- Everything a player drives or steers takes W, A, S and D on PC, never the arrow keys, and its board says so. The kit's
  `wireMounts` carries them (`page/src/mounts.ts`); the VR controls are the drive graph's.
- The cart and the boat ride alike: in VR either stick drives, either trigger boosts and either grip brakes;
  on PC either Shift boosts and either Ctrl brakes. The brake beats everything. V is never used.
- A jump gets the rider off, as from any seat: Space on PC, A in VR. The app's teleport does too, and Backspace on PC. No
  vehicle takes the jump button unless jump does something in it; then its board names the teleport as the way out.
- The seat sets its rider down at its exit point, which the vehicle's graph keeps on ground with room to stand all through the
  ride (`Mounts.KeepExitSafe`).

Look:

- A clean, industrial test facility with marked, numbered test areas and physical objects with real weight that players
  grab, stack, throw and swing. Inspired by the game Boneworks, in our own version: none of its assets, names, logos or
  signage.
- Off-white walls over a slate base, grey floor panels, amber markings. Every prop prints its weight, so colour never
  carries it alone.
- The whole facility shares two painted atlases (FacilityAtlas for surfaces and props, SiteAtlas for signs, boards and
  outdoor ground), painted by `python tools/facility_atlas.py` from the JSON files beside them and the area names in
  `Assets/TestField/FacilityLayout.json`. `Tools > Test Field` builds each part of the facility.
- Every hall is held to `docs/look.md` and shares a repeating trim sheet and floor, painted by
  `python tools/hall_textures.py`. The arrival hall's floor is polished; the test halls' floors and walls are matte. Steel
  reflects softly everywhere, on URP Lit.
- The lecture theatre (room 15) alone has a look of its own, calmer and warmer: `docs/layout.md`, Lecture hall.
- Controls and boards share one style: `ControlMeshes.cs` (consoles, push buttons) and `BoardMeshes.cs` (standing boards),
  off-white housings round a dark face with thin amber lines, all on the halls' metal material.
- The boat, the cart and the toy train share one style, white shells over a dark blue frame with amber lines and teal lamps, modelled by
  `tools/craft` (`docs/layout.md`, Vehicles).
- The land round the building is open country with real oaks, made by `Build Land`. A far tree is always a simpler shape of an
  oak that stands there: `docs/layout.md`, Land.
- The sky is our own painting on a dome (`tools/sky_texture.py`), and all light is baked: `docs/layout.md`, Light and Sky.
- Nothing stands on a floor without a shadow. What stands still is in the bake; what moves has a `ContactShadow` in its own shape (a vehicle an `OutlineShadow`), right
  in every pose a player can leave it in; a large
  piece that changes in place has `ShadowCards` in its own shape; standing boards' feet have `FootShadows`. `Tools > Test Field > Check Shadows` lists every piece that
  has none or one in the wrong shape, every shadow with nothing standing on it and every piece still waiting for the bake: run it after placing, moving or removing anything and before asking for a bake.
- What moves throws a live shadow on PC, small and flat props with their soft one too, and keeps the soft one alone on Quest, set by the one Platform Filter on `LiveShadows`.
  See-through things keep the soft one. Run `Tools > Test Field > Lay Live
  Shadows`, `Set Sight Limits` and `Check Live Shadows` after adding anything that moves. What slides into a wall or a floor throws none
  (`SlidesIntoWalls` in `LiveShadows.cs`). Quest changes only after a headset has measured it.

Games:

- Each area shows what the SDK can do through one small game or a few things to try, always there and never switched off.
  The area's shell and signs are its own; every game has its own scene root, graph and board.
- A game's board says in one or two lines what to do and in one which SDK part it shows, with START and RESET on its
  console. A game that costs frames or battery, such as Break the Walls' windows, does so only while a player is there to see it.
- Everything works seated, one-handed with either hand, in VR and on PC, and for players who come late.
- No game depends on one player's copy noticing another player's body.
- A graph with nothing to do rests, whatever room its player is in: a new or changed graph follows `docs/layout.md`, Resting Graphs, and is
  measured there with `Tools > Test Field > Measure Frame Cost`.
- No shape shows its inside, also once what covers it is lifted, swung or opened: run `Tools > Test Field > Check Open
  Shapes` after building or changing anything.
- No two surfaces share a plane where a player can see them, also inside one mesh, which the kit's flicker scan can miss: run
  `Tools > Test Field > Check Fighting Faces` after building or changing anything and look at every pair it names. `Check Moving Parts` does the
  same with every part a graph moves at the end of its travel and halfway: a new moving part goes into `MovingPartsCheck.cs`.
- Nothing hangs or stands in front of a sign, a board or a logo: run `Tools > Test Field > Check Signs Are Clear` after placing a sign, a
  lamp, a duct or anything tall. It names what is in front from where a player stands; the two game walls it names are meant to hide their goals.

Passing a test, in this order:

1. In the app. Play mode and local multiplayer find faults but never pass a test.
2. In the app with two players.
3. On Quest 3.
Releases:

- Before an upload run `npm run check` in `page/`, with everything committed. GitHub runs the same checks when you start its `checks` workflow.
- An upload is called ready only when `Tools > Test Field > Check Upload` says so: every lightmap's format fits each build
  target's Lightmap Encoding, the bake has a record that matches the scene, the spawn has a floor and the SDK checklist
  runs. When the light no longer matches, bake again. Accepting the scene as baked without a bake is
  the creator's call.
- The creator uploads, to a world of their own: the scene's world link is empty here.

Sources:

- AltPlay (https://github.com/Ladypoly/AltPlay): its water and the frost gun's ice, in `Assets/ThirdParty/AltPlay`, with its developer's
  yes. They are outside this repository's licences. `SOURCES.md` there lists every file. `FrostTrack.hlsl`, `FrostIce.shader`,
  `FrostWater.shader` and `InWater.shader` in `Assets/TestField/Shaders` are made from its code and fall under the same terms. Its water solver builds on Swash by Zicore (MIT);
  `LICENSE-Swash.txt` stays beside the files.
- Glass scratches (ambientCG Plastic006, CC0), in `Assets/TestField/Textures/GlassRelief.png`, used by `WindowGlass.shader`.
- Roboto Medium (Google, Apache License 2.0), in `Assets/ThirdParty/Roboto`: the typeface of the new signs, boards and
  buttons, through `FacilityFont.cs`.
- Bakery GPU Lightmapper is a paid Unity Asset Store pack and isn't here. The light in the scene was baked with it and shows without it. The
  project is set to Unity's own baker. With Bakery imported, switch under Tools > AltspaceVR-Kit > Lighting; its light components were taken out
  of the scene, and `BakeryLights.cs` gives them back to what is built again.
- List every other third-party asset here and in `CREDITS.md` (pack, where it came from, path) as it is added.

Versions: `Packages/manifest.json` pins the SDK and the kit's Unity tools, `page/package.json` pins the kit's page
package. The two kit pins and the tags in `.github/workflows/` always name the same release.

After cloning: `npm ci` and `npx --no altspacevr-kit-skills` in `page/`, then open the project in the Unity version
`ProjectSettings/ProjectVersion.txt` names. `npm run check` in `page/` runs the page's checks. The sounds are silent until they are made: `README.md`, Sounds.
