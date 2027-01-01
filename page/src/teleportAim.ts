// the app aims a teleport while B (VR), a gamepad's left primary or Tab is held, and a weapon's aim line reads as its arc
export function watchTeleportAim(scene: BS.Scene, aiming: (teleporting: boolean) => void): void {
  const held = new Set<string>();
  const change = (input: string, down: boolean): void => {
    const before = held.size > 0;
    if (down) held.add(input);
    else held.delete(input);
    if (held.size > 0 !== before) aiming(held.size > 0);
  };
  const button = ({ button, side }: { button: number; side: number }): string | null =>
    (button === BS.ButtonType.SECONDARY && side === BS.HandSide.RIGHT) ||
    (button === BS.ButtonType.PRIMARY && side === BS.HandSide.LEFT)
      ? `button:${button}:${side}`
      : null;
  for (const [event, down] of [
    ["button-pressed", true],
    ["button-released", false],
  ] as const)
    scene.On(event, (pressed) => {
      const input = button(pressed.detail);
      if (input) change(input, down);
    });
  for (const [event, down] of [
    ["key-press", true],
    ["key-release", false],
  ] as const)
    scene.On(event, (pressed) => {
      if (pressed.detail.key === BS.KeyCode.Tab) change("key:tab", down);
    });
}
