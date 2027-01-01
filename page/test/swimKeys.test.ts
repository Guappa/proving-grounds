import assert from "node:assert/strict";
import { test } from "node:test";
import { wireSwimKeys } from "../src/swimKeys.ts";

const KEYS = { A: 97, D: 100, S: 115, W: 119, Space: 32, F: 102 };

function swimmer(): { press: (key: number) => void; release: (key: number) => void; sent: string[] } {
  const sent: string[] = [];
  const handlers = new Map<string, (event: { detail: { key: number } }) => void>();
  const scene = {
    On: (event: string, handler: (event: { detail: { key: number } }) => void) => handlers.set(event, handler),
    SendToVisualScripting: async (id: string, data: string) => {
      sent.push(`${id}=${data}`);
    },
  } as unknown as Parameters<typeof wireSwimKeys>[0];
  wireSwimKeys(scene, KEYS);
  const fire = (event: string) => (key: number) => handlers.get(event)?.({ detail: { key } });
  return { press: fire("key-press"), release: fire("key-release"), sent };
}

test("the held keys point the way, told only when it changes", () => {
  const { press, release, sent } = swimmer();
  press(KEYS.W);
  press(KEYS.W);
  press(KEYS.D);
  press(KEYS.F);
  release(KEYS.W);
  release(KEYS.D);
  assert.deepEqual(sent, ["Swim:z=1", "Swim:x=1", "Swim:z=0", "Swim:x=0"]);
});

test("opposite keys cancel out and letting one go gives the other back", () => {
  const { press, release, sent } = swimmer();
  press(KEYS.A);
  press(KEYS.D);
  release(KEYS.A);
  assert.deepEqual(sent, ["Swim:x=-1", "Swim:x=0", "Swim:x=1"]);
});

test("Space rises for as long as it is held", () => {
  const { press, release, sent } = swimmer();
  press(KEYS.Space);
  release(KEYS.Space);
  assert.deepEqual(sent, ["Swim:up=1", "Swim:up=0"]);
});
