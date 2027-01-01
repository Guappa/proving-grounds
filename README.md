# Proving Grounds

An Altspace world for trying things: physics, grabbing, vehicles, water and swimming, doorways you can shoot onto walls, moving floors, syncing
between players, triggers, sound and light. Walk through it, take it apart, change it and upload your own version to test in the app.

It is a whole Unity project with its page script, built with [AltspaceVR-Kit](https://github.com/Guappa/AltspaceVR-Kit) and the Altspace Creator SDK.
`docs/layout.md` describes every room and how it works.

## Open it

You need:

- [Git](https://git-scm.com) and [Node.js](https://nodejs.org) 22.18 or newer.
- Unity **6000.3.21f1**, installed through Unity Hub with Android Build Support, and Windows Build Support if you aren't on Windows.

Then:

1. Clone this repository into a short path, such as `C:\worlds\proving-grounds`.
2. In `page/`, run `npm ci`, then `npx --no altspacevr-kit-skills`.
3. In Unity Hub choose Add > Add project from disk and pick the folder. The first opening downloads the SDK and imports everything, which takes a while.
4. Open `Assets/Scenes/TestField.unity` and press Play.

The world shows its baked light as it is. You don't need Bakery.

## Put it in a world of your own

The scene isn't tied to any world, so nothing you do here reaches the live Proving Grounds.

1. Make a world on [altvr.app](https://altvr.app). A new world starts private.
2. In Unity, open the SDK's Builder and sign in. **It picks a world for you as soon as you are signed in: the first in your list.** Check that
   the World dropdown shows the new world you just made before you press anything, or the upload replaces another world of yours.
3. Build and upload. The SDK's
   [Builder guide](https://github.com/SideQuestVR/BanterSDK/blob/main/Docs/building-in-unity/builder.md) shows each step.
4. Join your world in the app.

After changing the script in `page/src`, run `npm run build` in `page/` before you upload. `npm run check` runs its checks.

## Work on it with an AI agent

Start the agent in this folder. `AGENTS.md` holds the world's rules, and the kit's skills, which step 2 above puts in place, teach the agent the rest.

## Sounds

Most sounds are silent stand-ins of the right length. They were made with ElevenLabs, whose terms don't allow passing the files on. The
vehicles' motors and the frost gun's and water's sounds are real.

To make your own with an ElevenLabs account: install Python 3.11 or newer, ffmpeg and the packages in
`page/node_modules/altspacevr-kit/tools/requirements.txt`, set your key in the environment variable `ELEVENLABS_API_KEY` and run
`python tools/sounds/generate.py`. It fills in every silent sound that has a prompt in `tools/sounds/sounds.json`. Or put your own `.wav` files in
their place under the same names. The stun gun's two sounds in `Assets/TestField/Audio` and the carts' held horn have no prompt.

## What differs from the live world

- The sounds, as above.
- The signs wear a plain mark of two chevrons in place of Altspace's logo.
- The stun gun has a model of its own.
- Bakery, a paid pack, is left out, with its components in the scene. Unity's own baker can bake the world again.
- The wall light behind the mark on the north wall is missing until the world is baked again.

## What you may do with it

- **Code**: the MIT licence, in `LICENSE`.
- **Models, textures, signs and the scene**: free to use and change in your own projects, also ones that earn money, and to share as part of a version
  of this project. Not to be sold or put in packs: `LICENSE-ASSETS.md`.
- **Water and ice**: these belong to [AltPlay](https://github.com/Ladypoly/AltPlay) and are here with its developer's yes, also where our own ice and water shaders build on
  its code. Ask there before using them elsewhere.
- `CREDITS.md` lists everything made by others.

Found a fault? Open an issue. This project isn't made or endorsed by Altspace or SideQuest.
