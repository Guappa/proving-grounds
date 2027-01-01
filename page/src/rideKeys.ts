// CartHorn.cs and CartLamps.cs hear these by the same names, and only the ridden cart answers.
const PRESSES: Readonly<Record<string, string>> = { Mouse0: "Ride:horn", Alpha2: "Ride:lights" };
const RELEASES: Readonly<Record<string, string>> = { Mouse0: "Ride:hornOff" };

// No graph hears the keyboard or an empty hand's click, so the page passes them on while its player rides. Letting go always
// counts: a rider who got off with the button down must not leave the horn on.
export function wireRideKeys(
  scene: Pick<BS.Scene, "On" | "SendToVisualScripting">,
  keyCodes: Readonly<Record<string, number>>,
  isRiding: () => boolean,
): void {
  const byCode = (messages: Readonly<Record<string, string>>): Map<number | undefined, string> =>
    new Map(Object.entries(messages).map(([key, message]) => [keyCodes[key], message]));
  const presses = byCode(PRESSES);
  const releases = byCode(RELEASES);
  const down = new Set<number>();
  const send = (message: string | undefined): void => {
    if (message !== undefined) void scene.SendToVisualScripting(message, "1");
  };
  scene.On("key-press", ({ detail }) => {
    if (!presses.has(detail.key) || !isRiding()) return;
    down.add(detail.key);
    send(presses.get(detail.key));
  });
  scene.On("key-release", ({ detail }) => {
    if (down.delete(detail.key)) send(releases.get(detail.key));
  });
}
