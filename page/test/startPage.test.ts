import assert from "node:assert/strict";
import { it } from "node:test";
import { startPage } from "../src/startPage.ts";

it("listens to the room's state as the page starts, before unity-loaded", () => {
  const heard: string[] = [];
  startPage({ On: (name: string) => heard.push(name) } as unknown as BS.Scene);
  assert.ok(heard.includes("space-state"));
});
