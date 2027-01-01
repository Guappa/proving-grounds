import assert from "node:assert/strict";
import { test } from "node:test";
import { createIntentMapper, type InputNames } from "altspacevr-kit/features";
import { mountLabel, RIDE_SCHEME, rideNames, TAKEN_CONTROLS } from "../src/mounts.ts";

const KEYS = ["W", "A", "S", "D", "C", "V", "LeftShift", "RightShift", "LeftControl", "RightControl", "Space", "Backspace"];
const APP_NAMES: InputNames = {
  key: (name) => (KEYS.includes(name) ? KEYS.indexOf(name) : undefined),
  button: () => 0,
  hand: () => 0,
};

function rider() {
  const mapper = createIntentMapper(RIDE_SCHEME, rideNames(APP_NAMES), true);
  const turn = (name: string, down: boolean) => mapper.input({ kind: "key", key: KEYS.indexOf(name), down });
  return { mapper, press: (name: string) => turn(name, true), release: (name: string) => turn(name, false) };
}

const FREE = { mine: false, asking: false, riderName: null };

test("a free mount says how to get on, and the wait shows after a press", () => {
  assert.equal(mountLabel(FREE), "Press the seat to ride");
  assert.equal(mountLabel({ ...FREE, asking: true }), "Getting on...");
});

test("the rider reads how to get off, everyone else who rides", () => {
  assert.equal(mountLabel({ mine: true, asking: false, riderName: "Ada" }), "Space or jump to get off");
  assert.equal(mountLabel({ ...FREE, riderName: "Ada" }), "Ada is riding");
});

test("a long name is cut to fit the seat's back", () => {
  assert.equal(mountLabel({ ...FREE, riderName: "A".repeat(40) }), `${"A".repeat(20)}... is riding`);
});

test("every key a ride uses is one the app knows", () => {
  assert.deepEqual(rider().mapper.unknown, []);
});

test("W, A, S and D drive and turn, and letting go leaves nothing behind", () => {
  const { mapper, press, release } = rider();
  press("W");
  press("D");
  assert.deepEqual([mapper.current().moveY, mapper.current().turn], [1, 1]);
  release("W");
  release("D");
  press("S");
  press("A");
  assert.deepEqual([mapper.current().moveY, mapper.current().turn], [-1, -1]);
  release("S");
  release("A");
  assert.deepEqual(mapper.current(), { moveX: 0, moveY: 0, turn: 0, jump: false, action: false, exit: false });
});

test("either Shift speeds up", () => {
  for (const key of ["LeftShift", "RightShift"]) {
    const { mapper, press, release } = rider();
    press(key);
    assert.equal(mapper.current().action, true, key);
    release(key);
    assert.equal(mapper.current().action, false, key);
  }
});

test("either Ctrl brakes, also while speeding up, and C and V do nothing", () => {
  for (const key of ["LeftControl", "RightControl"]) {
    const { mapper, press } = rider();
    press("LeftShift");
    press(key);
    assert.deepEqual([mapper.current().jump, mapper.current().action], [true, true], key);
  }
  for (const key of ["C", "V"]) assert.equal(rider().press(key), null, key);
});

test("Backspace gets off without braking", () => {
  const { mapper, press, release } = rider();
  press("Backspace");
  assert.deepEqual([mapper.current().exit, mapper.current().jump], [true, false]);
  release("Backspace");
  assert.equal(mapper.current().exit, false);
});

test("the app keeps its own jump and teleport while someone rides", () => {
  assert.equal(rider().press("Space"), null);
  assert.deepEqual([TAKEN_CONTROLS.buttons.jump, TAKEN_CONTROLS.buttons.exit], [[], []]);
});
