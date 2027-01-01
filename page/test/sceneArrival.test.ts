import assert from "node:assert/strict";
import { mock, test } from "node:test";
import { waitForObjects } from "../src/sceneArrival.ts";

const NAMES = ["HillCart", "Boat", "HillCartRide", "BoatRide"];

// Each step of `deliveries` is how many of the objects the page has by then.
function lateScene(deliveries: readonly number[]) {
  const arrived = (count = 0) => Object.fromEntries(NAMES.slice(0, count).map((name) => [name, { name }]));
  let step = 0;
  let waited = 0;
  const scene = { objects: arrived(deliveries[0]) };
  const wait = (milliseconds: number): Promise<void> => {
    waited += milliseconds;
    step = Math.min(step + 1, deliveries.length - 1);
    scene.objects = arrived(deliveries[step]);
    return Promise.resolve();
  };
  return { scene: scene as unknown as BS.Scene, wait, waited: () => waited };
}

test("a scene that arrives late is waited for until its last object is here", async () => {
  const log = mock.method(console, "log", () => undefined);
  const late = lateScene([0, 0, 3, NAMES.length]);
  await waitForObjects(late.scene, NAMES, "the test", late.wait);
  assert.equal(Object.keys(late.scene.objects ?? {}).length, NAMES.length);
  assert.ok(late.waited() > 0 && late.waited() < 1000);
  log.mock.restore();
});

test("nothing is waited for when every object is already here", async () => {
  const ready = lateScene([NAMES.length]);
  await waitForObjects(ready.scene, NAMES, "the test", ready.wait);
  assert.equal(ready.waited(), 0);
});

test("objects that never come end the wait after a minute with what to do", async () => {
  const errors = mock.method(console, "error", () => undefined);
  const never = lateScene([3]);
  await waitForObjects(never.scene, NAMES, "the test", never.wait);
  assert.ok(never.waited() >= 60_000 && never.waited() < 62_000);
  assert.match(String(errors.mock.calls[0]?.arguments[0]), /1 of 4 .*BoatRide.* enter it again/);
  errors.mock.restore();
});
