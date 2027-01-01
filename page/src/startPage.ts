import { createStore } from "altspacevr-kit/sdk";
import { wireGunSwap } from "./gunSwap.ts";
import { wireFieldMounts } from "./mounts.ts";
import { wireSwimKeys } from "./swimKeys.ts";
import { watchTeleportAim } from "./teleportAim.ts";

// GunAim.cs hears this by the same name.
const TELEPORT_MESSAGE = "GunAim:teleport";

export function startPage(scene: BS.Scene): void {
  // The room sends its whole state once on joining, before unity-loaded; a store made later never hears it.
  const store = createStore(scene);
  scene.On("unity-loaded", () => {
    console.log("[test-field] page ready");
    wireGunSwap(scene, BS.KeyCode);
    wireSwimKeys(scene, BS.KeyCode);
    watchTeleportAim(scene, (aiming) => void scene.SendToVisualScripting(TELEPORT_MESSAGE, aiming ? "1" : "0"));
    void wireFieldMounts(scene, store);
  });
}
