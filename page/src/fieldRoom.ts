import { type HostedRoom, wireBuilds, wireRoom, wireSnapshots } from "altspacevr-kit/net";
import { localPlayer, type Store } from "altspacevr-kit/sdk";
import { buildStamp } from "./buildStamp.ts";

const HEARTBEAT_MS = 1000;
// Players read these names on the vehicles, so one who has just left is never shown by their id.
const UNNAMED = "Someone";

export interface FieldRoom {
  room: HostedRoom;
  // Joins once what `resetGame` resets is wired.
  join(resetGame: () => Promise<void>): Promise<void>;
}

export function nameAmong(users: readonly { uid: string; name?: string | null }[], uid: string): string {
  return users.find((user) => user.uid === uid)?.name || UNNAMED;
}

export function fieldRoom(scene: BS.Scene, store: Store): FieldRoom {
  const present = () => Object.values(scene.users).flatMap((user) => (user?.uid ? [user] : []));
  const room: HostedRoom = {
    host: null,
    watchOnly: !store.shared,
    me: () => localPlayer(scene)?.uid,
    isHost: () => !room.watchOnly && room.host !== null && room.host === room.me(),
    room: () => new Set(present().map((user) => user.uid)),
    nameOf: (uid) => nameAmong(present(), uid),
  };

  async function join(resetGame: () => Promise<void>): Promise<void> {
    const builds = await wireBuilds(store, room, { buildsPath: "field.builds", build: buildStamp() });
    const heartbeat = wireSnapshots(scene, room, { tag: "field-host", read: () => null });
    await wireRoom(scene, store, room, heartbeat, {
      hostPath: "field.host",
      alivePath: "field.alive",
      builds,
      resetGame,
    });
    await builds.announce();
    setInterval(() => {
      if (room.isHost()) heartbeat.beat({ id: "field", elapsedSeconds: 0 });
    }, HEARTBEAT_MS);
  }

  return { room, join };
}
