import type { Store } from "altspacevr-kit/sdk";
import { pause } from "./sceneArrival.ts";
import { CARTS } from "./vehicles.ts";

// Assets/TestField/Editor/Experiments/TimedGame.cs writes these: how the round stands, and the best time in milliseconds.
const GAMES = [
  "maze",
  "laser",
  "vault",
  "fake",
  "wreck",
  "moon",
  "cart",
  "ice",
  "dive",
  "golf",
  "potato",
  "hum",
  "torch",
  "walls",
] as const;
const AT_REST: Readonly<Record<string, string>> = { state: "S1000", best: "0" };

// SharedMarks.cs: which of a game's three things are done.
const MARKS_AT_REST = ["dive", "golf"].flatMap((game) =>
  [0, 1, 2].map((mark): [path: string, value: string] => [`game.${game}.mark${mark}`, "0"]),
);

// HotPotato.cs: how many hands it has been through and when, and who has it.
const POTATO_AT_REST: [path: string, value: string][] = [
  ["game.potato.pass", "1000"],
  ["game.potato.by", "-"],
  ["game.potato.name", "-"],
];

// Homecoming.cs: when RESET was last pressed, in the games whose carried things go home by it.
const RESETS_AT_REST = ["wreck", "potato", "torch"].map((game): [path: string, value: string] => [`game.${game}.reset`, "0"]);

// WreckingBall.cs: when the ball was last pushed by a button and last grabbed.
const WRECK_AT_REST: [path: string, value: string][] = [
  ["game.wreck.push", "0"],
  ["game.wreck.grab", "0"],
];

// HumBall.cs: whose turn it is to hum.
const HUM_AT_REST: [path: string, value: string][] = [["game.hum.by", "-"]];

// SecretTorch.cs: what the lock's three wheels show, 0 for nothing yet.
const TORCH_AT_REST = [0, 1, 2].map((wheel): [path: string, value: string] => [`game.torch.wheel${wheel}`, "0"]);

// MovingFloorsGraphs.cs: when the trams left, and each lane's best time with whose it is.
const FLOORS_AT_REST: [path: string, value: string][] = [
  ["game.floors.state", AT_REST.state!],
  ["game.floors.bestA", "1000000-"],
  ["game.floors.bestB", "1000000-"],
];

// HandOver.cs: who last picked up one of room 12's rods. SharedAndYours.cs: room 13's shared lamp. TriggerPads.cs: who
// stands on room 14's plate. LatchkeyGraphs.cs: where the two doorways stand and whose turn is next.
// ResizerGraphs.cs: whether the gun makes players bigger (1) or smaller (2). CartLamps.cs: whose
// headlights are lit. PuzzleRoomGraphs.cs: when somebody was last on room 16's plate or in its
// doorway, and when RESET was last pressed there. MegaphoneSwitch.cs: whether the lecture hall's
// podium and question spots have their automatic megaphones on.
const TRIALS_AT_REST: [path: string, value: string][] = [
  ["try.handover.holder", "-"],
  ["try.shared.lamp", "OFF"],
  ["try.pad.player", "-"],
  ["try.latchkey.one", "-"],
  ["try.latchkey.two", "-"],
  ["try.latchkey.next", "1"],
  ["try.puzzle.plate", "0"],
  ["try.puzzle.way", "0"],
  ["try.puzzle.reset", "0"],
  ["try.resizer.mode", "1"],
  ["try.lecture.podium", "ON"],
  ["try.lecture.questions", "ON"],
  ...["lamps", "horn"].flatMap((part) => CARTS.map((cart): [path: string, value: string] => [`try.${part}.${cart}`, "0"])),
];

// ThingSize.cs: how big each thing the Resizer changes is, in hundredths of its own size.
const RESIZABLE_THINGS = 32;
const SIZES_AT_REST = Array.from({ length: RESIZABLE_THINGS }, (_, thing): [path: string, value: string] => [
  `try.resizer.thing${thing}`,
  "100",
]);

// CarryPeople.cs: how small the player is that can be picked up at each place, 0 for nobody.
const CARRIED_AT_ONCE = 6;
const CARRIED_AT_REST = Array.from({ length: CARRIED_AT_ONCE }, (_, slot): [path: string, value: string] => [
  `try.carry.slot${slot}`,
  "0",
]);

const isRound = ([path]: [path: string, value: string]): boolean => path.endsWith(".state");

// BreakTheWalls.cs: which building of room 08's walls stands. A panel broken in an earlier one no longer counts.
const wallsAtRest = (builtAt: number): [path: string, value: string][] => [["game.walls.built", String(builtAt)]];

export function gamesAtRest(builtAt: number): [path: string, value: string][] {
  const games = GAMES.flatMap((game) =>
    Object.entries(AT_REST).map(([key, value]): [string, string] => [`game.${game}.${key}`, value]),
  );
  const values = [
    ...games,
    ...MARKS_AT_REST,
    ...POTATO_AT_REST,
    ...RESETS_AT_REST,
    ...WRECK_AT_REST,
    ...HUM_AT_REST,
    ...TORCH_AT_REST,
    ...FLOORS_AT_REST,
    ...wallsAtRest(builtAt),
    ...TRIALS_AT_REST,
    ...SIZES_AT_REST,
    ...CARRIED_AT_REST,
  ];
  // Rounds go first: one written late would end a round its player has just started.
  return [...values.filter(isRound), ...values.filter((value) => !isRound(value))];
}

// Every graph in the world hears every write, and the first player is still loading, so they go out a few at a time.
const WRITES_AT_ONCE = 8;
const PAUSE_MS = 100;
// The graphs count milliseconds of the hour, so a longer number would lose its last digits there.
const HOUR_MS = 3_600_000;

// Space state outlives an empty room, so the first player to arrive finds no round running and no best time.
export async function resetGames(store: Pick<Store, "write">, wait = pause, builtAt = Date.now() % HOUR_MS): Promise<void> {
  const values = gamesAtRest(builtAt);
  for (let from = 0; from < values.length; from += WRITES_AT_ONCE) {
    if (from > 0) await wait(PAUSE_MS);
    await Promise.all(values.slice(from, from + WRITES_AT_ONCE).map(([path, value]) => store.write(path, value, "games")));
  }
}
