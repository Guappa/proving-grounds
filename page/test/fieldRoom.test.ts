import assert from "node:assert/strict";
import { test } from "node:test";
import { nameAmong } from "../src/fieldRoom.ts";
import { mountLabel } from "../src/mounts.ts";

const RIDER = "0f3c9a5e7b1d4c62";
const labelFor = (riderName: string) => mountLabel({ mine: false, asking: false, riderName });

test("a rider in the room is shown by name", () => {
  assert.equal(labelFor(nameAmong([{ uid: RIDER, name: "Ada" }], RIDER)), "Ada is riding");
});

test("a rider who has left, or has no name yet, is never shown by their id", () => {
  for (const users of [[], [{ uid: RIDER }], [{ uid: RIDER, name: "" }]]) {
    assert.equal(labelFor(nameAmong(users, RIDER)), "Someone is riding");
  }
});
