import assert from "node:assert/strict";
import { test } from "node:test";
import { gamesAtRest, resetGames } from "../src/games.ts";

const BUILT_AT = 1234;

test("a fresh room finds every game at rest with no best time", async () => {
  const written = new Map<string, unknown>();
  const writtenBetweenPauses: number[] = [];
  let sinceLastPause = 0;
  const pause = async () => {
    writtenBetweenPauses.push(sinceLastPause);
    sinceLastPause = 0;
  };
  await resetGames(
    {
      write: async (path, value) => {
        written.set(path, value);
        sinceLastPause++;
      },
    },
    pause,
    BUILT_AT,
  );
  assert.ok(writtenBetweenPauses.length > 0 && writtenBetweenPauses.every((count) => count <= 8));
  assert.deepEqual([...written], gamesAtRest(BUILT_AT));
  assert.equal(written.get("game.maze.state"), "S1000");
  assert.equal(written.get("game.maze.best"), "0");
  assert.equal(written.get("game.walls.built"), "1234");
});

test("every round is at rest before anything else is written", () => {
  const isRound = gamesAtRest(BUILT_AT).map(([path]) => path.endsWith(".state"));
  assert.ok(isRound.includes(true) && isRound.lastIndexOf(true) < isRound.indexOf(false));
});
