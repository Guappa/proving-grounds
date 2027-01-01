import {
  CONTROL_SCHEMES,
  type InputNames,
  inputNamesOf,
  type MountView,
  rebindControls,
  watchControls,
  wireMounts,
} from "altspacevr-kit/features";
import { findObjects, type Store, sharedStateAvailable } from "altspacevr-kit/sdk";
import { resetGames } from "./games.ts";
import { fieldRoom } from "./fieldRoom.ts";
import { wireRideKeys } from "./rideKeys.ts";
import { waitForObjects } from "./sceneArrival.ts";
import { CARTS, MOUNTS } from "./vehicles.ts";

// Each body's name with "Ride" after it is the seat players press.
const SEATS = MOUNTS.map((mount) => `${mount}Ride`);
// The same five minutes as anything else left lying in this world.
const HOME_AFTER_SECONDS = 300;
const LABEL_MS = 300;
const LONGEST_NAME = 20;

// The kit keeps rides off the app's own keys. A rider sits with walking blocked, so running is free to drive with. C stays the app's, as it crouches. Jumping stays the app's: it gets the rider off.
const RIDE_KEYS: Readonly<Record<string, string>> = {
  RideFaster: "LeftShift",
  RideFasterRight: "RightShift",
  RideBrake: "LeftControl",
  RideBrakeRight: "RightControl",
};

export const RIDE_SCHEME = rebindControls(CONTROL_SCHEMES.steer, {
  keyButtons: {
    action: ["RideFaster", "RideFasterRight"],
    jump: ["RideBrake", "RideBrakeRight"],
  },
});

// What the vehicles' graphs read on the controllers, either stick, so the app acts on neither. The keys come through RIDE_SCHEME.
// No button is bound to jump or exit, so the kit leaves the app's own jump and teleport free to get the rider off.
export const TAKEN_CONTROLS = rebindControls(CONTROL_SCHEMES.steer, {
  sticks: { moveX: { hand: "RIGHT", along: "x" } },
  buttons: { jump: [], exit: [] },
  keyAxes: { moveY: { less: [], more: [] }, turn: { less: [], more: [] } },
  keyButtons: { jump: [], action: [], exit: [] },
});

export function rideNames(app: InputNames): InputNames {
  return { ...app, key: (name) => app.key(RIDE_KEYS[name] ?? name) };
}

export function mountLabel({ mine, asking, riderName }: Pick<MountView, "mine" | "asking" | "riderName">): string {
  if (mine) return "Space or jump to get off";
  if (asking) return "Getting on...";
  if (riderName === null) return "Press the seat to ride";
  const name = riderName.length > LONGEST_NAME ? `${riderName.slice(0, LONGEST_NAME)}...` : riderName;
  return `${name} is riding`;
}

export async function wireFieldMounts(scene: BS.Scene, store: Store): Promise<void> {
  store.shared = await sharedStateAvailable(scene, "field.probe", "riding");
  const { room, join } = fieldRoom(scene, store);
  await waitForObjects(scene, [...MOUNTS, ...SEATS], "the carts and the boat");
  const bodies = await findObjects(scene, [...MOUNTS], "what players ride");
  const seats = await findObjects(scene, SEATS, "the seats players press to ride");
  const mounts = await wireMounts(scene, store, room, {
    path: "field.mounts",
    tag: "field-mounts",
    graphs: MOUNTS,
    bodies,
    scheme: TAKEN_CONTROLS,
    timing: { homeAfterSeconds: HOME_AFTER_SECONDS },
  });
  watchControls(scene, {
    scheme: RIDE_SCHEME,
    names: rideNames(inputNamesOf(BS)),
    devices: "keyboard",
    leftStickBlocked: true,
    onChange: mounts.steer,
  });
  wireRideKeys(scene, BS.KeyCode, () => mounts.riding() !== null);
  // The right stick's press is a cart's horn; on the boat it still recentres its seated rider.
  mounts.onRidingChange((mount) => {
    void scene.SetBlockRightThumbstickClick(mount !== null && CARTS.includes(MOUNTS[mount] ?? ""));
  });
  seats.forEach((seat, mount) => {
    seat?.On("click", () => mounts.ride(mount));
  });

  const shown: string[] = [];
  setInterval(() => {
    MOUNTS.forEach((name, mount) => {
      const label = mountLabel(mounts.view(mount));
      if (shown[mount] === label) return;
      shown[mount] = label;
      void scene.SendToVisualScripting(`${name}:label`, label);
    });
  }, LABEL_MS);
  await join(async () => {
    await Promise.all([mounts.newVisit(), resetGames(store)]);
  });
}
