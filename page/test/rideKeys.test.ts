import assert from "node:assert/strict";
import { test } from "node:test";
import { wireRideKeys } from "../src/rideKeys.ts";

const KEYS = { Mouse0: 323, Alpha2: 50, F: 102 };

function keysOf(isRiding: () => boolean) {
  const sent: string[] = [];
  const heard = new Map<string, (event: { detail: { key: number } }) => void>();
  const scene = {
    On: (event: string, handler: (event: { detail: { key: number } }) => void) => {
      heard.set(event, handler);
    },
    SendToVisualScripting: async (id: string) => {
      sent.push(id);
    },
  } as unknown as Parameters<typeof wireRideKeys>[0];
  wireRideKeys(scene, KEYS, isRiding);
  const tell = (event: string, key: number): void => {
    const handler = heard.get(event);
    assert.ok(handler, `the page never listened for ${event}`);
    handler({ detail: { key } });
  };
  return { sent, press: (key: number) => tell("key-press", key), release: (key: number) => tell("key-release", key) };
}

test("a rider's click sounds the horn until it is let go, 2 turns the lights, no other key does", () => {
  const { sent, press, release } = keysOf(() => true);
  press(KEYS.Mouse0);
  release(KEYS.Mouse0);
  press(KEYS.Alpha2);
  release(KEYS.Alpha2);
  press(KEYS.F);
  release(KEYS.F);
  assert.deepEqual(sent, ["Ride:horn", "Ride:hornOff", "Ride:lights"]);
});

test("nothing is sent for a player on foot", () => {
  const { sent, press, release } = keysOf(() => false);
  press(KEYS.Mouse0);
  release(KEYS.Mouse0);
  press(KEYS.Alpha2);
  assert.deepEqual(sent, []);
});

test("a rider who gets off with the button down still lets go of the horn", () => {
  let riding = true;
  const { sent, press, release } = keysOf(() => riding);
  press(KEYS.Mouse0);
  riding = false;
  release(KEYS.Mouse0);
  assert.deepEqual(sent, ["Ride:horn", "Ride:hornOff"]);
});
