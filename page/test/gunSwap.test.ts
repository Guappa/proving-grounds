import assert from "node:assert/strict";
import { test } from "node:test";
import { wireGunSwap } from "../src/gunSwap.ts";

test("4 alone asks the guns to swap what they shoot next", () => {
  const sent: string[] = [];
  let press = (_key: number): void => assert.fail("the page never listened for keys");
  const scene = {
    On: (event: string, handler: (event: { detail: { key: number } }) => void) => {
      if (event === "key-press") press = (key) => handler({ detail: { key } });
    },
    SendToVisualScripting: async (id: string) => {
      sent.push(id);
    },
  } as unknown as Parameters<typeof wireGunSwap>[0];
  wireGunSwap(scene, { Alpha4: 52, F: 102 });
  press(102);
  assert.deepEqual(sent, []);
  press(52);
  assert.deepEqual(sent, ["Latchkey:swap", "Resizer:swap"]);
});
