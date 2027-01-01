import assert from "node:assert/strict";
import { it, type TestContext } from "node:test";
import { watchTeleportAim } from "../src/teleportAim.ts";

function controls(test: TestContext) {
  const previous = Reflect.get(globalThis, "BS");
  Reflect.set(globalThis, "BS", {
    ButtonType: { PRIMARY: 2, SECONDARY: 3 },
    HandSide: { LEFT: 0, RIGHT: 1 },
    KeyCode: { Tab: 9 },
  });
  test.after(() => Reflect.set(globalThis, "BS", previous));
  const handlers = new Map<string, (event: { detail: unknown }) => void>();
  const scene = {
    On: (name: string, handler: (event: { detail: unknown }) => void) => handlers.set(name, handler),
  } as unknown as BS.Scene;
  const states: boolean[] = [];
  watchTeleportAim(scene, (teleporting) => states.push(teleporting));
  const send = (name: string, detail: unknown): void => handlers.get(name)!({ detail });
  return { send, states };
}

it("hides the aim line while B, a gamepad's left primary or Tab aims a teleport, until all are let go", (test) => {
  const { send, states } = controls(test);
  send("button-pressed", { button: 3, side: 1 });
  send("key-press", { key: 9 });
  send("button-released", { button: 3, side: 1 });
  assert.deepEqual(states, [true], "Tab still held");
  send("key-release", { key: 9 });
  assert.deepEqual(states, [true, false]);
  send("button-pressed", { button: 2, side: 0 });
  send("button-released", { button: 2, side: 0 });
  assert.deepEqual(states, [true, false, true, false]);
});

it("leaves the aim line alone for other buttons and keys", (test) => {
  const { send, states } = controls(test);
  send("button-pressed", { button: 3, side: 0 });
  send("button-pressed", { button: 2, side: 1 });
  send("key-press", { key: 32 });
  assert.deepEqual(states, []);
});
