import { createHash } from "node:crypto";
import { readdir, readFile } from "node:fs/promises";
import path from "node:path";
import { buildPage } from "altspacevr-kit/build";
import { readBuildBanner } from "altspacevr-kit/net";
import { COMPATIBILITY } from "./src/buildStamp.ts";

const here = import.meta.dirname;
const { version } = JSON.parse(await readFile(path.join(here, "package.json"), "utf8"));
const shipped = path.join(here, "../Assets/WebRoot/script.js");
const sources = (await readdir(path.join(here, "src"), { recursive: true, withFileTypes: true }))
  .filter((entry) => entry.isFile())
  .map((entry) => path.join(entry.parentPath, entry.name))
  .sort();
const hash = createHash("sha256");
for (const file of [...sources, path.join(here, "package-lock.json")])
  hash.update(path.relative(here, file).replaceAll("\\", "/")).update((await readFile(file, "utf8")).replaceAll("\r\n", "\n"));
const id = `test-field-${hash.digest("hex").slice(0, 12)}`;
const previous = readBuildBanner(await readFile(shipped, "utf8").catch(() => ""));
// The same source keeps its stamp, so building unchanged code changes nothing and never looks like a newer upload.
const stamp =
  previous?.id === id && previous.compatibility === COMPATIBILITY
    ? previous
    : { id, builtAt: Date.now(), compatibility: COMPATIBILITY, version };
await buildPage({ root: here, stamp, esbuild: { define: { BUILD_STAMP: JSON.stringify(stamp) } } });
