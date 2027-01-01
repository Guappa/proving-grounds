// The app has uses of its own for the letters near W, A, S and D.
const SWAP_KEY = "Alpha4";
// LatchkeyGraphs.cs and ResizerGraphs.cs hear these by the same names, and only the player holding that gun swaps.
const SWAP_MESSAGES = ["Latchkey:swap", "Resizer:swap"] as const;

// No graph hears the keyboard, so the page passes the key on.
export function wireGunSwap(
  scene: Pick<BS.Scene, "On" | "SendToVisualScripting">,
  keyCodes: Readonly<Record<string, number>>,
): void {
  scene.On("key-press", ({ detail }) => {
    if (detail.key !== keyCodes[SWAP_KEY]) return;
    for (const message of SWAP_MESSAGES) void scene.SendToVisualScripting(message, "1");
  });
}
