import assert from "node:assert/strict";
import { test } from "node:test";
import { gamesAtRest } from "../src/games.ts";
import { CARTS, MOUNTS } from "../src/vehicles.ts";

test("every cart can be ridden, and no mount is listed twice", () => {
  assert.deepEqual(CARTS.filter((cart) => !MOUNTS.includes(cart)), []);
  assert.equal(new Set(MOUNTS).size, MOUNTS.length);
});

test("an empty world puts out every cart's lights and horn", () => {
  const atRest = new Map(gamesAtRest(0));
  for (const part of ["lamps", "horn"])
    for (const cart of CARTS) assert.equal(atRest.get(`try.${part}.${cart}`), "0", `${part} ${cart}`);
});
