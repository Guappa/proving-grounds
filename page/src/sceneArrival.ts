// A headset on a slow connection still gets its objects within this.
const LONGEST_WAIT_MS = 60_000;
const FIRST_PAUSE_MS = 100;
const LONGEST_PAUSE_MS = 1000;
const PAUSE_GROWTH = 1.3;

export const pause = (milliseconds: number): Promise<void> => new Promise((resolve) => setTimeout(resolve, milliseconds));

function notYetHere(scene: BS.Scene, names: readonly string[]): string[] {
  const here = new Set(Object.values(scene.objects ?? {}).map((object) => object?.name));
  return names.filter((name) => !here.has(name));
}

// Unity can report the scene loaded before the page has its objects, and the SDK sends no event when they come.
export async function waitForObjects(
  scene: BS.Scene,
  names: readonly string[],
  purpose: string,
  wait: (milliseconds: number) => Promise<void> = pause,
): Promise<void> {
  let missing = notYetHere(scene, names);
  let waited = 0;
  let next = FIRST_PAUSE_MS;
  while (missing.length > 0 && waited < LONGEST_WAIT_MS) {
    await wait(next);
    waited += next;
    next = Math.min(LONGEST_PAUSE_MS, next * PAUSE_GROWTH);
    missing = notYetHere(scene, names);
  }
  if (missing.length > 0)
    console.error(
      `[test-field] ${missing.length} of ${names.length} objects for ${purpose} did not arrive within ${LONGEST_WAIT_MS / 1000} seconds (${missing.join(", ")}), so they won't work. The connection may be slow, or the scene and the page come from different uploads. Leave the world and enter it again.`,
    );
  else if (waited > 0) console.log(`[test-field] The objects for ${purpose} are here after ${(waited / 1000).toFixed(1)} s`);
}
