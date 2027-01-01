// Swimming.cs hears these by the same names, and uses them only in the water.
const AXES = [
  { message: "Swim:x", more: "D", less: "A" },
  { message: "Swim:z", more: "W", less: "S" },
  { message: "Swim:up", more: "Space", less: undefined },
] as const;

// No graph hears the keyboard, so the page passes on where the held keys point, once each time that changes.
export function wireSwimKeys(
  scene: Pick<BS.Scene, "On" | "SendToVisualScripting">,
  keyCodes: Readonly<Record<string, number>>,
): void {
  const down = new Set<number>();
  const told = new Map<string, number>();
  const pull = (key: string | undefined): number => {
    const code = key === undefined ? undefined : keyCodes[key];
    return code !== undefined && down.has(code) ? 1 : 0;
  };
  const tell = (): void => {
    for (const { message, more, less } of AXES) {
      const value = pull(more) - pull(less);
      if (value === (told.get(message) ?? 0)) continue;
      told.set(message, value);
      void scene.SendToVisualScripting(message, String(value));
    }
  };
  scene.On("key-press", ({ detail }) => {
    down.add(detail.key);
    tell();
  });
  scene.On("key-release", ({ detail }) => {
    down.delete(detail.key);
    tell();
  });
}
