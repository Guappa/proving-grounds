import type { BuildStamp } from "altspacevr-kit/net";

// Raised only when a stored record changes shape, so a page never hands the room to one that can't read it.
export const COMPATIBILITY = 1;

declare const BUILD_STAMP: BuildStamp;

export const buildStamp = (): BuildStamp => BUILD_STAMP;
