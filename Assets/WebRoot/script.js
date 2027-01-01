// build {"id":"test-field-2295d9a6b225","builtAt":1798846874044,"compatibility":1,"version":"0.7.5"}
/*! Built with AltspaceVR-Kit v0.78.0 - github.com/Guappa/AltspaceVR-Kit */
/*! Built against com.sidequest.creator-sdk 4.0.50 */
"use strict";
(() => {
  var __defProp = Object.defineProperty;
  var __name = (target, value) => __defProp(target, "name", { value, configurable: true });

  // <define:BUILD_STAMP>
  var define_BUILD_STAMP_default = { id: "test-field-2295d9a6b225", builtAt: 1798846874044, compatibility: 1, version: "0.7.5" };

  // node_modules/altspacevr-kit/dist/src/text.js
  var TEXT = {
    music: {
      unavailable: "Music: this app has no audio stream bridge. Update the app and rejoin to enable the world's music controls.",
      missing: /* @__PURE__ */ __name((name) => `Music: "${name}" has no Audio Stream component. Add the stream and its envelope graph in Unity, keep the holder active at load, and upload the scene.`, "missing"),
      disposed: "Music: this deck has been disposed and cannot play again. Bind a new deck when rebuilding the player's controls.",
      noEnvelope: /* @__PURE__ */ __name((graph) => `Music: "${graph}" did not confirm its fade. Check its Return ID, completion message and active graph holder, then rejoin.`, "noEnvelope"),
      badSetup: "Music: supply a non-empty playlist with unique ids, HTTP(S) URLs and positive durations where known; use non-negative fade seconds and a positive load timeout. Check the world's music configuration.",
      loadingTimedOut: "the stream did not start before the load timeout",
      exhausted: "Music stopped because every attempted track failed. Check the uploaded audio URLs and supported formats, then press Play to retry.",
      failed: /* @__PURE__ */ __name((track, reason) => `Music could not play "${track}" (${reason}). Check the connection, uploaded URL and audio format; press Play to retry.`, "failed")
    },
    pageControls: {
      badRange: "Page slider: the minimum must be below the maximum and the step must be positive, all finite numbers. Check the world's slider range."
    },
    soundGroups: {
      feature: "Sound groups",
      badGroups: "Sound groups: provide at least one group, each with a unique non-empty name. Use the same names in the world's controls and sound bindings."
    },
    audioCues: {
      badSetup: "Sound cues: ids must be unique, durations positive, and gaps and cooldowns non-negative finite seconds. Check the world's cue table before scheduling sounds."
    },
    ambience: {
      badChannels: "Ambience: channels need unique names, graph names and gains from 0 to 1. Check the world's channel table and graph Return IDs.",
      badChannel: /* @__PURE__ */ __name((name) => `Ambience: "${name}" is unknown or its gain is outside 0 to 1. Use a configured channel and a finite gain in that range.`, "badChannel")
    },
    localSession: {
      cancelled: /* @__PURE__ */ __name((purpose) => `${purpose} stopped while multiplayer was joining. Rejoin the room to start it again.`, "cancelled"),
      timeout: /* @__PURE__ */ __name((purpose) => `${purpose} could not find a joined multiplayer identity before the wait ended. Check the connection and rejoin the room.`, "timeout")
    },
    pageScreens: {
      noTransform: "the screen has no Transform bridge handle",
      unavailable: /* @__PURE__ */ __name((name, reason) => `Screen ${name} cannot map clicks (${reason}). Check its BS Object Id and update the app, then rejoin.`, "unavailable")
    },
    scene: {
      missingObject: /* @__PURE__ */ __name((name, purpose) => `Scene: no "${name}" object in the scene (${purpose}).`, "missingObject"),
      missingObjects: /* @__PURE__ */ __name((missing, total, first, purpose) => `Scene: ${missing} of ${total} objects missing, the first is "${first}" (${purpose}).`, "missingObjects"),
      otherBuild: /* @__PURE__ */ __name((stampName) => `Scene: this page was built for the scene that carries "${stampName}", and the loaded one doesn't (the app keeps a built scene cached for a few minutes after an upload, or the scene generator didn't run before the build). Rejoin in a few minutes; if it stays, stamp the scene with the world's generator, rebuild the page and upload both.`, "otherBuild")
    },
    sceneExport: {
      otherFormat: /* @__PURE__ */ __name((found, expected) => `Scene export: the page's sceneExport module is format ${found} and this kit reads format ${expected}, so its objects can't be trusted. Rerun the export from the kit's Unity tools at the same tag the page pins (Tools > AltspaceVR-Kit > Export scene objects to the page) and rebuild the page.`, "otherFormat"),
      unknownKind: /* @__PURE__ */ __name((name, kind) => `Scene export: "${name}" has kind "${kind}", which the page can't bind. Fix the marker's kind in Unity and rerun the export rather than editing the generated file.`, "unknownKind"),
      badPose: /* @__PURE__ */ __name((name) => `Scene export: "${name}" carries a position or rotation that isn't a finite number, so the file was edited by hand or written by another tool. Rerun the export from Unity.`, "badPose"),
      unsorted: "Scene export: the objects aren't sorted by name, so the file wasn't written by the kit's export and its diffs won't read cleanly. Rerun the export from Unity rather than editing the file.",
      sharedName: /* @__PURE__ */ __name((name) => `Scene export: two objects are named "${name}", so one(name) can't tell them apart. Give one marker its own name in Unity and rerun the export.`, "sharedName"),
      sharedPath: /* @__PURE__ */ __name((path) => `Scene export: two entries point at "${path}", so the page would bind both names to one object. Rerun the export from Unity, which refuses that.`, "sharedPath"),
      notExported: /* @__PURE__ */ __name((name) => `Scene export: the page asks for "${name}", which the export doesn't hold (renamed or unmarked in Unity since). Mark the object again or change the page's name, then rerun the export.`, "notExported"),
      missingObject: /* @__PURE__ */ __name((name, path) => `Scene export: "${name}" is exported at "${path}", and the loaded scene has no object there carrying a BS Object Id. The scene changed after the export, or the object is switched off at load: rerun the export from Unity, rebuild the page and upload both.`, "missingObject"),
      waitingForObjects: /* @__PURE__ */ __name((seconds) => `Scene export: the app reports the scene loaded before every exported object reached the page, so the page looks again until they all arrive, for up to ${seconds} s, and names any still missing after that.`, "waitingForObjects"),
      missingAtRuntime: /* @__PURE__ */ __name((missing, total, firstPath, sceneFile) => `Scene export: ${missing} of ${total} exported objects aren't in the loaded scene, the first at "${firstPath}" (exported from ${sceneFile}). The page waited for them to arrive and they never did: the scene changed since the export, or the app still has the previous upload cached. Rerun the export, rebuild and upload both, and rejoin in a few minutes.`, "missingAtRuntime"),
      ambiguousObject: /* @__PURE__ */ __name((name, path) => `Scene export: "${name}" is exported at "${path}", and more than one object in the loaded scene sits at that path carrying a BS Object Id, so the page won't guess which is meant. The scene changed after the export, which refuses a shared path: rename one in Unity, rerun the export, rebuild the page and upload both.`, "ambiguousObject"),
      ambiguousAtRuntime: /* @__PURE__ */ __name((ambiguous, total, firstPath, sceneFile) => `Scene export: ${ambiguous} of ${total} exported objects share their path with another object in the loaded scene, the first at "${firstPath}" (exported from ${sceneFile}), so the page binds none of them. The scene changed since the export, or the app still has the previous upload cached: rerun the export, which names the clash, rebuild and upload both, and rejoin in a few minutes.`, "ambiguousAtRuntime")
    },
    placement: {
      moveFailed: /* @__PURE__ */ __name((name, reason) => `Object ${name}: the app wouldn't move it (${reason}), so it stays where it was until the next move. Check it carries a BS Object Id and isn't removed from the scene, then rejoin.`, "moveFailed")
    },
    shows: {
      badStart: /* @__PURE__ */ __name((startedAt) => `Show: its start (${startedAt}) isn't a time in milliseconds, so there is no moment to play from. Pass timelineStartedAt's result, built from a record whose stampedAt is Date.now() and whose leadSeconds is a number.`, "badStart")
    },
    checks: {
      bundleMissing: /* @__PURE__ */ __name((bundlePath) => `Build stamp (optional report): no page bundle at ${bundlePath}, so its build stamp wasn't checked. Build the page (npm run build in page/) or pass the path of the script.js the Builder uploads.`, "bundleMissing"),
      bundleUnstamped: /* @__PURE__ */ __name((name, firstLine) => `Build stamp (optional report): ${name} starts with "${firstLine.slice(0, 60)}" rather than the kit's build banner, so a copy of this page a player still runs from cache can't tell it is stale: it keeps hosting beside the new upload and takes requests meant for it, and watchForUpdates never asks its players to rejoin. Have the world's build script write buildBanner(stamp) as the bundle's first line, with a new id and builtAt each build (docs/page-package.md, Each build knows itself), then build again.`, "bundleUnstamped"),
      bundleStampUnreadable: /* @__PURE__ */ __name((name, firstLine) => `Build stamp (optional report): ${name} starts with a build banner whose stamp doesn't read ("${firstLine.slice(0, 80)}"), so pages treat it as unstamped and a stale cached copy can keep hosting. A stamp needs an id of 1 to 64 characters, builtAt as a number and compatibility as a whole number: write it with buildBanner(stamp) and build again.`, "bundleStampUnreadable"),
      kitFeatureReimplemented: /* @__PURE__ */ __name((lines) => `Kit features (optional suggestion): ${lines.length} line(s) do by hand what a kit feature already does (an owner check beside SetActive, a one-shot request loop that writes shared state). The feature also handles what a hand-written version usually misses: a room not yet known, a private instance's creator, a host that changes, lost or repeated presses. Tell the creator the kit has one, what it adds over the app's own and how it is wired (the skill named on the line says), and let them choose. A line that stays as it is takes a "kit-feature-exception: <why>" comment.
${lines.map((line) => `  ${line}`).join("\n")}`, "kitFeatureReimplemented"),
      deviceClockTiming: /* @__PURE__ */ __name((lines) => `Shared clock (optional report): ${lines.length} line(s) share or schedule a time read off this device's clock (Date.now, performance.now, new Date), which can be seconds or minutes off another player's, so players fall out of step or skip the event. Pages have no shared clock: time a one-off event with the kit's shared-event record (newSharedEvent, onMyClock, runSharedEvent; write-the-page-script, Shared time), and run a loop every player sees in the scene on Sync Loop or Spline Clock Rider. A line that is right as it is takes a "shared-clock-exception: <why>" comment.
${lines.map((line) => `  ${line}`).join("\n")}`, "deviceClockTiming")
    },
    store: {
      retrying: /* @__PURE__ */ __name((feature, path) => `${feature}: the server is limiting writes to "${path}" (rate_limited); the latest value waits and retries while this page may still write it. Give the connection a moment to catch up.`, "retrying"),
      readFailed: /* @__PURE__ */ __name((feature, path, reason) => `${feature}: could not read "${path}" (${reason}); it starts empty.`, "readFailed"),
      writeFailed: /* @__PURE__ */ __name((feature, path, reason) => `${feature}: the app refused to share "${path}" (${reason}), so the change is dropped for everyone; the SDK's space-state Errors list what the code means.`, "writeFailed"),
      writeLocal: /* @__PURE__ */ __name((feature, path) => `${feature}: no shared state here (Play mode without local multiplayer), so "${path}" changes on this client only.`, "writeLocal"),
      unavailable: /* @__PURE__ */ __name((reason, keptLocally) => `Shared state unavailable (${reason}), so ${keptLocally} stay on this client.`, "unavailable"),
      keyRefused: /* @__PURE__ */ __name((feature, path, problem) => `${feature}: "${path}" is not a key the app accepts (${problem}), so this write is dropped here and on every page, and further writes to it are dropped without another line. Build the part from keyPart(text), which turns text too long for a part into the same short hash on every page, and keep the original in the value.`, "keyRefused")
    },
    stateKeys: {
      emptyPart: "a dotted part is empty, from a doubled or trailing dot or an empty name",
      prototypePart: /* @__PURE__ */ __name((part) => `the part "${part}" names a JavaScript object's prototype, which every page would read back as part of every object; pass a player-chosen name through keyPart`, "prototypePart"),
      partTooLong: /* @__PURE__ */ __name((part, limit) => `the part "${part}" has ${part.length} characters, over the ${limit} a part may hold`, "partTooLong"),
      encodedPartTooLong: /* @__PURE__ */ __name((part, bytes, limit) => `the part "${part}" holds characters the app encodes and takes ${bytes} UTF-8 bytes, over the ${limit} such a part may hold`, "encodedPartTooLong"),
      tooManyParts: /* @__PURE__ */ __name((count, limit) => `the key has ${count} dotted parts, over the ${limit} a key may hold`, "tooManyParts"),
      unpairedSurrogate: /* @__PURE__ */ __name((part) => `the part "${part}" holds half of a UTF-16 surrogate pair, which the app cannot encode apart from any other half`, "unpairedSurrogate"),
      keyTooLong: /* @__PURE__ */ __name((length, limit) => `the key takes ${length} characters as the app sends it (a part with characters outside A-Z a-z 0-9 _ - @ goes as ':' and the base64url of its UTF-8, a third longer), over the ${limit} a whole key may hold`, "keyTooLong")
    },
    savedChoices: {
      resetNotCount: /* @__PURE__ */ __name((key, field, value) => `savedChoices "${key}": resetAt.${field} is ${String(value)}, not a whole count. resetAt names the settings version at which saved choices of a field reset, so give it a whole number, one above the highest version used so far (2 for the first reset).`, "resetNotCount")
    },
    requests: {
      choosingHost: "Requests: the room is still choosing who runs the game; this press goes to them once they're chosen.",
      ownershipSlow: /* @__PURE__ */ __name((seconds) => `Requests: the app hasn't said within ${seconds} s whether this page owns the world (its room info and role token are slow or failing), so this page's own owner-only presses, while it hosts, are served as a non-owner's and refused. Rejoin the world if the owner's controls should work here.`, "ownershipSlow"),
      hostUnreachable: /* @__PURE__ */ __name((reason) => `Requests: could not reach the host (${reason}); press again in a moment.`, "hostUnreachable"),
      resent: /* @__PURE__ */ __name((seconds) => `Requests: what a press asked for hasn't appeared within ${seconds} s (a lost message or a slow host), so it goes to the host again.`, "resent"),
      tooMany: /* @__PURE__ */ __name((name, uid, perSecond) => `Requests: ${name} (${uid}) is sending more than ${perSecond} presses a second, faster than the world's own pages pace them; the host drops the extra ones and logs this once until they go quiet.`, "tooMany"),
      watchOnly: "Requests: this page only watches, as the world was updated to a build it can't play along with; rejoin the world to play."
    },
    pools: {
      effectFailed: /* @__PURE__ */ __name((name, reason) => `Effect ${name}: the app wouldn't switch it on or off (${reason}), so this burst may not show, or may stay on until the pool comes round to it again. Check it carries a BS Object Id and is switched on in the scene at load.`, "effectFailed"),
      soundFailed: /* @__PURE__ */ __name((name, reason) => `Sound ${name}: the app wouldn't move the pooled source (${reason}), so this sound wasn't played. Check the source carries a BS Object Id, and the page's capabilities line for missing placement or sound members.`, "soundFailed")
    },
    comfort: {
      label: "Comfort settings",
      watcherFailed: /* @__PURE__ */ __name((reason) => `Comfort settings: one part of the world threw while taking a player's new choices (${reason}), so that part may still follow the old ones; the rest were told. Look for the watch callback that throws in the page's own code.`, "watcherFailed")
    },
    presence: {
      callbackTaken: /* @__PURE__ */ __name((callback) => `Zone reports: the callback "${callback}" is already reserved by another script. Choose a different callback name in the page and its graph.`, "callbackTaken"),
      recheckFailed: /* @__PURE__ */ __name((name, reason) => `Zone ${name}: the app wouldn't switch it off and on to find a player already standing in it (${reason}), so one standing there counts only once they step out and back in. Check the zone's BS Object Id, then rejoin.`, "recheckFailed")
    },
    roles: {
      noToken: /* @__PURE__ */ __name((reason) => `Role: the app gave this page no role token (${reason}; a guest, SDK Play mode or a space still loading gets none), so this player isn't taken as the world's owner here. The owner's controls show in the published world, signed in to SideQuest.`, "noToken")
    },
    scores: {
      // the app's own words when SDK Play mode refuses a role token, which the page reads to tell Play mode apart
      appPlayModeWords: "not available in this build",
      playMode: "Scores: SDK Play mode gives the page no role token, so runs and saves aren't sent to the world's server here; the game plays on. Publish the world to try them.",
      noToken: /* @__PURE__ */ __name((reason) => `Scores: the app gave this page no role token (${reason}; a guest or a space still loading gets none), so the world's server can't tell who this player is and keeps nothing for them. Sign in to SideQuest, or try again once the space has loaded.`, "noToken"),
      unreachable: /* @__PURE__ */ __name((url, reason) => `Scores: could not reach the world's server at ${url} (${reason}; no connection, the server asleep or down, or its allowed address not this world's). Try again in a moment; if it stays, check the server is running and its WORLD_ORIGIN.`, "unreachable"),
      noAnswerWithin: /* @__PURE__ */ __name((seconds) => `no answer within ${seconds} s`, "noAnswerWithin"),
      refused: /* @__PURE__ */ __name((code, detail, reason) => `Scores: the world's server turned the request down (${code}): ${detail}${reason ? ` Reason: ${reason}.` : ""}`, "refused"),
      serverError: /* @__PURE__ */ __name((status) => `Scores: the world's server answered HTTP ${status} without saying why (a crash or a proxy in front of it). Try again in a moment; if it stays, read the server's log.`, "serverError"),
      unreadableAnswer: /* @__PURE__ */ __name((path) => `Scores: the world's server answered ${path} in a shape this page can't read (a server and page from different kit versions). Deploy the server from the kit tag the page pins.`, "unreadableAnswer"),
      unreadableSave: /* @__PURE__ */ __name((slot) => `Scores: the save in "${slot}" is no longer valid JSON, so it loads as empty; the next save replaces it.`, "unreadableSave"),
      unsavable: /* @__PURE__ */ __name((slot) => `Scores: the data for save slot "${slot}" has no JSON form (undefined, a function or a symbol), so nothing is sent; save an object, array, string, number or boolean.`, "unsavable"),
      savingCrashed: /* @__PURE__ */ __name((reason) => `Scores: a save failed on an error in the page (${reason}); later saves still go up. The error follows this line.`, "savingCrashed"),
      saveFailed: "Your progress wasn't saved just now. It goes up again with the next save, so keep playing.",
      saveBeforeLoad: "Your saved progress hasn't loaded yet, so nothing is saved over it. If this stays, rejoin the world to try loading it again.",
      saveOffInPlayMode: "Saving is off in Play mode; publish the world to keep progress.",
      saveRefused: "The world didn't accept that progress, so your last save stands. Rejoin to carry on from it."
    },
    room: {
      hostRuns: /* @__PURE__ */ __name((who, uid) => `Host: ${who} (${uid}) runs the game`, "hostRuns"),
      thisPlayer: "this player",
      hostSilent: /* @__PURE__ */ __name((name, seconds) => `Host: nothing heard from ${name} for ${seconds} s (a stalled page or a headset taken off); this player takes over running the game.`, "hostSilent"),
      leftBehind: /* @__PURE__ */ __name((name, uid) => `Room: nobody here is running the game ${name} (${uid}) last ran, and it has gone quiet (a crash or a closed app leaves it behind), so this player starts a fresh game.`, "leftBehind"),
      neverRun: "Room: nobody else is here and no host has stamped this room yet, so this player starts a fresh game.",
      resetLeftToNewer: "Room: this page can't follow the room's build, so it leaves the game as it stands for a page that can rather than starting a fresh one.",
      claimLost: /* @__PURE__ */ __name((name, uid) => `Host: ${name} (${uid}) ran the game too (a split connection healing, or a stall long enough to be taken over from) and holds the last claim, so this player hands over and follows their game.`, "claimLost"),
      splitEnded: /* @__PURE__ */ __name((name, uid) => `Host: this player and ${name} (${uid}) have both been running the game (a connection that hung long enough to be taken over from), so this player stops and follows theirs. What this page's game did meanwhile may be lost.`, "splitEnded"),
      noHost: "no host",
      objectUnowned: /* @__PURE__ */ __name((name, seconds) => `Host: nothing heard from ${name} for ${seconds} s (a stalled page or a headset taken off), so this player asks for the host object.`, "objectUnowned"),
      claimRefused: /* @__PURE__ */ __name((name, uid) => `Host: a claim naming ${name} (${uid}) was refused while this player runs the game; a cheat or a broken page is the likely cause. This player writes its own uid back; rejoin if the page keeps claiming.`, "claimRefused"),
      handoverMissed: /* @__PURE__ */ __name((reason) => `Host: could not send the handover (${reason}; a lost connection or a closing page). The current host keeps running; rejoin if the room stops responding.`, "handoverMissed"),
      newerBuildHosts: /* @__PURE__ */ __name((name, uid) => `Host: ${name} (${uid}) is on a newer build of this world and has caught up with the game, so they run it and this player follows.`, "newerBuildHosts")
    },
    updates: {
      kitCredit: /* @__PURE__ */ __name((version, link) => `/*! Built with AltspaceVR-Kit v${version} - ${link} */`, "kitCredit"),
      sdkLine: /* @__PURE__ */ __name((sdkPackage, version) => `/*! Built against ${sdkPackage} ${version} */`, "sdkLine"),
      compatible: /* @__PURE__ */ __name((buildId) => `Update: this world was updated (build ${buildId}) and the room can carry on with it, so this page plays on. A page never reloads itself, as the app would reload the whole space; rejoin the world to pick the update up.`, "compatible"),
      incompatible: /* @__PURE__ */ __name((buildId) => `Update: this world was updated (build ${buildId}) in a way this page's build can't follow (shared state or rules changed), so it only watches. Rejoin the world to keep playing.`, "incompatible"),
      noBanner: /* @__PURE__ */ __name((url) => `Update check: the first line of ${url} carries no build stamp, so this page can't tell when the world is updated. Build the world with a build script that writes the kit's build banner.`, "noBanner"),
      unstreamed: "Update check: this app hands the page the live script without a readable body, so the page can't read its build stamp and never learns of an update, as a newer player's announcement alone proves nothing. Rejoin the world to pick an update up.",
      storedNewer: /* @__PURE__ */ __name((stored, mine) => `Update: this world's stored game was written by a newer build (compatibility ${stored}, this page has ${mine}), so this page only watches. Rejoin the world to keep playing.`, "storedNewer"),
      checkFailed: /* @__PURE__ */ __name((url, reason) => `Update check: could not read ${url} (${reason}); this page carries on and tries again at the next check.`, "checkFailed")
    },
    versions: {
      notLines: /* @__PURE__ */ __name((version) => `Version board: the notes for ${version} aren't a list of one-line texts (a patch's line written as a list, or a line break inside a note). Write each note as one line, and a patch's as a single text, then build again.`, "notLines"),
      noNotes: /* @__PURE__ */ __name((version) => `Version board: there are no notes for ${version}, so its board would show the version alone. Add an entry for its minor to the world's notes file (what players see or can do since the last one, in their words), then build again.`, "noNotes"),
      tooManyNotes: /* @__PURE__ */ __name((version, lines, fit) => `Version board: ${version} has ${lines} notes and its board holds ${fit}. Keep the ones players notice most, then build again.`, "tooManyNotes"),
      noteTooLong: /* @__PURE__ */ __name((line, fit) => `Version board: the note "${line}" runs past the ${fit} characters a board line holds. Say it shorter, then build again.`, "noteTooLong")
    },
    owned: {
      watchOnly: /* @__PURE__ */ __name((feature, path) => `${feature}: this page only watches, as it can't follow the room's build, so it leaves "${path}" to the room's host. Rejoin the world to play.`, "watchOnly"),
      restored: /* @__PURE__ */ __name((feature, path) => `${feature}: "${path}" was changed by someone other than the host (a broken or modified page, or a second host as a split connection heals), so the host writes its own value back. During a host dispute it writes each key back at most once a second; rejoin if the game stays out of sync.`, "restored")
    },
    ui: {
      radialFull: /* @__PURE__ */ __name((label, taken, slots) => `Radial menu: no slot left for "${label}"; the app gives a world ${slots} and ${taken.map((name) => `"${name}"`).join(" and ")} hold them. Move one of these jobs onto a panel's button, as players can hide radial buttons anyway.`, "radialFull"),
      radialFailed: /* @__PURE__ */ __name((label, reason) => `Radial menu: the app turned down the "${label}" button (${reason}), so the radial menu may not show it as the page asks. Check the page's capabilities line for a missing world-option or object API, and Player.log for the app's own error.`, "radialFailed"),
      fitStepTooSmall: /* @__PURE__ */ __name((step) => `Theme: fit.step is ${step}, so a board that doesn't fit would never shrink its text to the readable size. Set fit.step to a share of full size of at least 0.01, such as the default 0.1.`, "fitStepTooSmall"),
      notRemembered: /* @__PURE__ */ __name((label, reason) => `${label}: this device won't keep the setting (${reason}), so it starts from its default on each visit.`, "notRemembered"),
      titleTooWide: /* @__PURE__ */ __name((title, width) => `Offer card: the title "${title}" runs past the ${width} px a card's title row holds and would be cut short. Say it in fewer or shorter words.`, "titleTooWide"),
      wordTooWide: /* @__PURE__ */ __name((word, words, width) => `Offer card: "${word}" in "${words}" is wider than the card's ${width} px and can't wrap. Use a shorter word.`, "wordTooWide"),
      wordsTooTall: /* @__PURE__ */ __name((title, rows, limit) => `Offer card: "${title}"'s line and notes wrap to ${rows} rows, past the ${limit} its menu's panel holds, so the last would hang below the panel. Shorten them, or raise the theme's sizes.offerWordRows together with the menu panel's height.`, "wordsTooTall")
    },
    capabilities: {
      line: /* @__PURE__ */ __name((present, missing) => `[capabilities] present: ${present.join(", ") || "none"}; missing: ${missing.join(", ") || "none"}`, "line"),
      missing: /* @__PURE__ */ __name((capability, members, without) => `[capabilities] ${capability}: this app's page API has no ${members.join(", ")}, so ${without} An app or SDK update changed it; check the world's SDK watch report.`, "missing"),
      // what a player loses, or what the page does instead, when the app lacks a capability
      without: {
        vectors: "nothing the page places, turns or colours can be built, and the page stops.",
        roomEvents: "the page hears nothing from the room: no joins, no shared state, no messages.",
        sceneObjects: "the page finds none of the world's objects, so nothing in the scene moves or changes.",
        objectPaths: "the page can't find an object by its place in the hierarchy, so objects sharing a name can't be told apart.",
        spaceState: "shared state stays on each player's own screen and nothing is kept for a joiner.",
        spaceStateListing: "a page can't read all shared keys at once or clear one, so claims and queues built on them stay off; update the app.",
        userState: "the page can't publish or read players' own values, so no dealer can seal a hand to anyone.",
        oneShots: "players' presses never reach the host, so only the host's own presses act.",
        roleToken: "nobody is taken as the world's owner, so owner controls stay hidden.",
        roomInfo: "the page can't tell which room this is or who runs it, so objects shown only to some players or rooms stay hidden.",
        teleport: "the page can't move a player, so a player stays where they stand.",
        spawnPoint: "the page can't move the spawn point, so arrivals land where the world's altvr.app settings put them.",
        graphMessages: "the page can't hand work to the scene's graphs, so it does that work itself, call by call.",
        toasts: "the page's notices (a player arriving) go through the scene's toast graph, or don't show where the world has none.",
        xpGrants: "the world's XP rewards are never sent, so players earn no XP here.",
        xpStatus: "the page can't read what a player can still earn, so no reward reads as earnable, while grants still go out.",
        inputNames: "the page can't read the app's numbers for those keys, buttons or hands, so control bindings that name them do nothing and a rider steers with the rest.",
        inputBlocking: "the page blocks only the controls it can, so a rider's stick, buttons, stick clicks or trigger may also do the app's own moving, turning, running, jumping, teleporting, recentring or grappling.",
        objectPlacement: "the page can't move, turn, show or hide anything in the scene.",
        grabRelease: "the page can't make a player let go of a held object, so someone who grabs a mount's steering wheel without riding it keeps hold of their own copy; it still steers nothing.",
        clickTargets: "the page can't move an object onto the UI layer or give it a collider, so an object it makes clickable takes no click.",
        syncedOwnership: "the page can't tell whether this player owns a synced object, so work it leaves to the object's owner never runs.",
        objectComponents: "the page can't reach sounds and bodies or add its own parts, so they stay silent or missing.",
        lights: "scene lights keep their built colour and brightness, so a player's light settings don't change them.",
        objectEvents: "zones, clicks and world options never reach the page.",
        componentLookup: "colour tints and animation controls are skipped, and particle effects switch off at once instead of dying down.",
        screenTransforms: "page-drawn screens cannot map world clicks to their controls.",
        rendererColours: "colour tints are skipped.",
        particleStops: "particle effects switch off at once instead of dying down.",
        animatorBools: "animations keep their default controller state; update the app to enable page-controlled transitions.",
        animatorFades: "animations can't be crossfaded to a shared moment, so page-driven characters stay in their default state; update the app.",
        sounds: "no sound the page plays is heard.",
        audioStreams: "streamed music controls are unavailable; update the app and rejoin.",
        playerPhysics: "areas that change how a player moves (ice, mud) feel like ordinary ground.",
        bodies: "a moving body set going by the page doesn't keep its place.",
        headAttachments: "notices pinned to a player's view don't show.",
        headWear: "things a player puts on their head (headphones, hats) stay in the hand.",
        sceneSettings: "the world can't change what a player hears or may do, such as how far voices carry.",
        billboards: "a menu that orbits its spot doesn't turn to face a viewer.",
        worldOptions: "the radial menu's options don't show.",
        panels: "boards and menus don't show.",
        panelWidgets: "panel words, buttons, toggles, sliders, bars or cards don't show."
      }
    },
    snapshots: {
      updateMissed: /* @__PURE__ */ __name((reason) => `Snapshot: the other players missed one update (${reason}); the next one carries it all.`, "updateMissed"),
      tooLarge: /* @__PURE__ */ __name((bytes, limit) => `Snapshot: an update of ${bytes} bytes is over the app's ${limit}-byte limit for one message, so it was kept back and the other players' copies stop following the host. Split the world's snapshot into parts that each fit, or send less in it.`, "tooLarge"),
      unreadable: /* @__PURE__ */ __name((field) => `Snapshot: the host packed a "${field}" its readers reject, so every other player's copy stops at the last good snapshot. Find what puts a value of the wrong kind in "${field}" (a NaN, a negative count, text outside its list) and fix it at its source.`, "unreadable"),
      beatMissed: /* @__PURE__ */ __name((reason) => `Snapshot: the other players missed one heartbeat from the host (${reason}); the next one follows shortly.`, "beatMissed")
    },
    sessions: {
      tooLarge: /* @__PURE__ */ __name((kind, bytes, limit) => `Session: a ${kind} message of ${bytes} bytes is over the app's ${limit}-byte limit for one message, so it was kept back and the watching pages will ask again. Keep the game's inputs small (a number or a short list).`, "tooLarge"),
      sendMissed: /* @__PURE__ */ __name((reason) => `Session: a message to the watching pages didn't go out (${reason}); they notice the gap and ask for what they missed.`, "sendMissed"),
      tooLate: /* @__PURE__ */ __name((session) => `Session ${session}: an input arrived for a tick older than any state this page kept, so it asks the player's page for a snapshot.`, "tooLate"),
      diverged: /* @__PURE__ */ __name((session, tick) => `Session ${session}: this page's copy differs from the player's at tick ${tick} (a game step that isn't deterministic, or a lost input), so it asks for a snapshot. If this repeats, run the game's determinism test.`, "diverged"),
      farBehind: /* @__PURE__ */ __name((session, ticks) => `Session ${session}: this page is ${ticks} ticks behind the player (a stalled page or a slow device), so it asks for a snapshot rather than replaying them all.`, "farBehind"),
      snapshotUnreadable: /* @__PURE__ */ __name((session) => `Session ${session}: the player's snapshot didn't load (a page on another build of the game), so this page keeps its own copy and asks again.`, "snapshotUnreadable"),
      snapshotTooLarge: /* @__PURE__ */ __name((session, parts, most) => `Session ${session}: the game's saved state needs ${parts} one-shot parts, over the ${most} a snapshot may take, so pages joining late can't load it. Keep the game's save small (whole numbers in a flat list).`, "snapshotTooLarge")
    },
    stations: {
      turnedDown: /* @__PURE__ */ __name((want, station, name) => `Station ${station}: the host turned down ${name}'s ${want} (the machine is busy, the player holds another one, or the request names a run that has moved on).`, "turnedDown"),
      freed: /* @__PURE__ */ __name((station, name) => `Station ${station}: the host frees the machine ${name === "" ? "" : `${name} held `}(game over long enough, the player gone, silent or idle).`, "freed"),
      submitted: /* @__PURE__ */ __name((station, run) => `Station ${station}: run ${run} is over and goes to the world's score server, which replays it to count the score.`, "submitted"),
      capped: /* @__PURE__ */ __name((station, run, ticks) => `Station ${station}: run ${run} reached the game's cap of ${ticks} ticks, so it ends where it stands and scores what it has, as the score server's replay does.`, "capped"),
      holdsAnother: /* @__PURE__ */ __name((station, held) => `Station ${station}: this player already holds machine ${held}, and the host serves one machine a player, so the claim wasn't sent. Leave that machine first.`, "holdsAnother"),
      inUse: /* @__PURE__ */ __name((station) => `Station ${station}: the machine is in use, so the claim wasn't sent. Claim it once it is free; its own player starts over with again().`, "inUse"),
      unannounced: /* @__PURE__ */ __name((station, code) => `Station ${station}: the host's word on the machine's run didn't go out (${code}), so pages that missed it wait for the next, a few seconds on.`, "unannounced"),
      unscored: /* @__PURE__ */ __name((reason) => `Station: the world's score server didn't start a run (${reason}), so this one plays from a seed of the page's own and isn't sent for the board.`, "unscored")
    },
    tables: {
      atTable: /* @__PURE__ */ __name((name, table) => `${name} at table ${table + 1}`, "atTable"),
      turnedDown: /* @__PURE__ */ __name((want, table, name) => `Table ${table + 1}: the host turned down ${name}'s ${want} (the seat is taken, the player already sits here, it isn't their turn, or the action names a move that has passed).`, "turnedDown"),
      timeUp: /* @__PURE__ */ __name((table, name, seconds) => `Table ${table + 1}: ${name}'s turn ran past ${seconds} s, so the table acts for them and passes the turn on.`, "timeUp"),
      stoodUp: /* @__PURE__ */ __name((table, name, turns) => `Table ${table + 1}: ${name} let ${turns} turns in a row run out (a stalled page, a headset taken off or a player who walked away), so the host stands them up and the table plays on. They can sit again.`, "stoodUp"),
      left: /* @__PURE__ */ __name((table, name) => `Table ${table + 1}: ${name} left the world, so the host frees their seat and the table plays on.`, "left")
    },
    sealed: {
      storedKeysUnreadable: /* @__PURE__ */ __name((reason) => `Sealed seats: this device's saved sealing keys don't load (${reason}), so the page makes new ones; anything sealed to the old ones can't be opened here, and the dealer has to deal this seat again.`, "storedKeysUnreadable"),
      notPublished: /* @__PURE__ */ __name((reason) => `Sealed seats: the app didn't publish this page's sealing key (${reason}; SDK Play mode without local multiplayer has no user state), so no dealer can seal a hand to this player. Rejoin, or test with local multiplayer.`, "notPublished")
    },
    words: {
      missingRow: /* @__PURE__ */ __name((key, language) => `Words: no row "${key}" in ${language} or the fallback language, so the key shows as it is. Add the row to every language's file; the world's test runs catalogProblems to catch it.`, "missingRow"),
      missingValue: /* @__PURE__ */ __name((key, name) => `Words: the row "${key}" has a {${name}} the page didn't fill, so it shows as it is. Pass ${name} with the row.`, "missingValue"),
      noFallback: /* @__PURE__ */ __name((fallback) => `Words: the catalog has no file for the fallback language "${fallback}", which every other language is checked against. Add it, or name a language the catalog has.`, "noFallback"),
      notALanguage: /* @__PURE__ */ __name((language) => `Words: "${language}" isn't a language tag (such as en, sv or pt-BR), so no player's language can match it. Rename its file to the tag.`, "notALanguage"),
      keyMissing: /* @__PURE__ */ __name((language, key) => `Words: ${language} has no row "${key}", so its players read the fallback language there. Translate it.`, "keyMissing"),
      keyExtra: /* @__PURE__ */ __name((language, key, fallback) => `Words: ${language} has a row "${key}" that ${fallback} lacks (a renamed or removed key), so nothing says it. Rename or remove it.`, "keyExtra"),
      placeholdersDiffer: /* @__PURE__ */ __name((language, key, expected, found) => `Words: ${language}'s "${key}" fills {${found.join("}, {")}} where the fallback fills {${expected.join("}, {")}}, so a value would go missing or show as braces. Use the same names.`, "placeholdersDiffer"),
      formsMissing: /* @__PURE__ */ __name((language, key, forms) => `Words: ${language}'s "${key}" counts things but lacks the ${forms.join(", ")} form${forms.length === 1 ? "" : "s"} the language needs, so those counts read the other form. Add them.`, "formsMissing")
    },
    controls: {
      unknownName: /* @__PURE__ */ __name((kind, name) => `Controls: the app has no ${kind} named "${name}", so that binding does nothing. Check the spelling against BS.KeyCode, BS.ButtonType and BS.HandSide on the SDK's enums page.`, "unknownName"),
      appDesktopKeys: {
        M: "mute",
        W: "walk",
        A: "walk",
        S: "walk",
        D: "walk",
        LeftShift: "run",
        RightShift: "run",
        Space: "jump",
        C: "crouch",
        X: "stand back up",
        Tab: "teleport",
        E: "pick up and put down",
        G: "grab with the left hand",
        H: "grab with the right hand",
        R: "raise the left hand",
        T: "raise the right hand",
        Q: "a held object's left primary button",
        Z: "a held object's left secondary button",
        Alpha1: "the left trigger",
        Alpha3: "the right trigger"
      },
      appKeys: /* @__PURE__ */ __name((found) => `Controls: ${found.map(({ key, binding, appUse }) => `"${key}" (bound to ${binding}) is the app's own desktop key for ${appUse}`).join("; ")}, so pressing it would also do that in the app, and nothing was wired. W, A, S and D drive a ride on desktop once the page blocks the app's left stick (wireMounts does while riding, or pass leftStickBlocked); for anything else pick I, J, K, L, F, Return or Backspace. The app's desktop keys: https://github.com/SideQuestVR/BanterSDK/blob/main/Docs/getting-started/testing-in-play-mode.md`, "appKeys")
    },
    mounts: {
      turnedDown: /* @__PURE__ */ __name((want, mount, name) => `Mount ${mount}: the host turned down ${name}'s ${want} (someone else rides it, the player rides another one, or the request names a ride that has moved on).`, "turnedDown"),
      taken: /* @__PURE__ */ __name((mount, name) => `Mount ${mount}: ${name} is riding it, so this page didn't ask for it. Try again once they get off.`, "taken"),
      ridesAnother: /* @__PURE__ */ __name((mount, riding) => `Mount ${mount}: this player already rides mount ${riding}, and a player rides one mount at a time. Get off that one first.`, "ridesAnother"),
      released: /* @__PURE__ */ __name((mount, name) => `Mount ${mount}: the host frees it from ${name} (they left the world, or their page sent nothing for a while), so anyone can ride it.`, "released"),
      notAsked: /* @__PURE__ */ __name((mount) => `Mount ${mount}: the room shows this player riding it from before this page loaded (a reload mid-ride), so the page stands them up and lets it go; ride it again to get back on.`, "notAsked"),
      movedOff: /* @__PURE__ */ __name((mount) => `Mount ${mount}: the player was teleported (a portal, a respawn or the seat's own exit), so they are off it and it is free again.`, "movedOff"),
      leftSeat: /* @__PURE__ */ __name((mount) => `Mount ${mount}: its graph says the rider left the seat (they jumped off, or the seat stood them up), so they are off it, the app's controls are theirs again and it is free.`, "leftSeat"),
      oneScheme: /* @__PURE__ */ __name((count) => `Mounts: scheme is a list of ${count}, and one wireMounts takes one control scheme, as the controls it blocks and the keys it reads are that scheme's. Give mounts steered another way their own wireMounts (its own path, tag, graphs and bodies) with that scheme.`, "oneScheme"),
      bodiesPerGraph: /* @__PURE__ */ __name((bodies, graphs) => `Mounts: bodies holds ${bodies} objects for ${graphs} graphs, and each mount needs its body (the root carrying its drive graph, whose Send Page Message tells the page the rider left) in the order of graphs. Find each with scene.Find or lookUp before wiring.`, "bodiesPerGraph"),
      badSendsPerSecond: /* @__PURE__ */ __name((value) => `Mounts: sendsPerSecond is ${value}, and it must be a positive finite number of intent sends a second. Leave it out for the default of 10, or pass something like 10.`, "badSendsPerSecond"),
      notYours: /* @__PURE__ */ __name((mount) => `Mount ${mount}: the world lets only certain players ride it (its mayRide option, such as whoever spawned it), and this player isn't one, so the page didn't ask. Ride a mount of your own.`, "notYours"),
      neverLetOn: /* @__PURE__ */ __name((mount) => `Mount ${mount}: the host never let this player on (the world's mayRide may not let them ride it, or the host had not yet heard who spawned it), so the page stopped asking. Ride it again to retry.`, "neverLetOn"),
      resetting: /* @__PURE__ */ __name((mount) => `Mount ${mount}: the world is resetting its visit, so no ride starts until every mount is free and home; ride it once the reset ends.`, "resetting"),
      notTheirs: /* @__PURE__ */ __name((mount, name) => `Mount ${mount}: the host turned down ${name}'s ride, as the world's mayRide option doesn't let them ride it (it may be someone else's).`, "notTheirs"),
      sentHome: /* @__PURE__ */ __name((mount, seconds) => `Mount ${mount}: nobody has ridden it for ${seconds} s, so its graph takes it back to its home marker.`, "sentHome"),
      newVisit: /* @__PURE__ */ __name((count) => `Mounts: a new visit began (the room was empty), so all ${count} go back to their home markers and nobody rides them.`, "newVisit"),
      resetUnwritten: /* @__PURE__ */ __name((unwritten) => `Mounts: the app turned down the free record of mount ${unwritten.join(", ")} twice during the new visit's reset, so shared state may still name the last rider and the mount may stay held until the next host's resend.`, "resetUnwritten"),
      resetHostless: /* @__PURE__ */ __name((seconds) => `Mounts: no host settled in the room within ${seconds} s of the new visit's reset (the election is still running, or no page may host), so no free record was written and shared state may still name the last rider until a host frees it.`, "resetHostless")
    },
    wheels: {
      badShape: /* @__PURE__ */ __name((problems) => `Steering wheels: the shape can't map a wheel's angle to steering, so nothing was wired. ${problems.join(" ")}`, "badShape"),
      badRange: /* @__PURE__ */ __name((value) => `rangeDegrees is ${value}; it must be above 0 and under 180, the hinge's limit each way (135 for a wheel that turns three eighths of a turn each way).`, "badRange"),
      badDeadZone: /* @__PURE__ */ __name((value) => `deadZoneDegrees is ${value}; it must be 0 or more and less than rangeDegrees (5 keeps a resting hand from steering).`, "badDeadZone"),
      badSteps: /* @__PURE__ */ __name((value) => `stepsPerUnit is ${value}; it must be a whole number above 0 (10, as the control schemes use, sends steering in tenths).`, "badSteps"),
      notRider: /* @__PURE__ */ __name((mount) => `Mount ${mount}: this player grabbed its steering wheel without riding it, so the page let go of it. Ride the mount first, then take the wheel.`, "notRider")
    },
    environments: {
      badLabel: /* @__PURE__ */ __name((preset, field) => `${preset}: ${field} must be a non-empty name. Give it a name chosen by the world, or omit it for no ${field}.`, "badLabel"),
      listenerFailed: /* @__PURE__ */ __name((reason) => `Environment: a subscriber could not apply the current season or weather (${reason}). The look still changes; check the world's subscription callback and resubscribe to apply the current state again.`, "listenerFailed"),
      effectFailed: /* @__PURE__ */ __name((effect, reason) => `Environment: the world's onEffect threw on "${effect}" (${reason}). The effect still plays in the scene; check that callback.`, "effectFailed"),
      badLooks: /* @__PURE__ */ __name((problems) => `Environment: the options can't be shown by the graph, so nothing was wired. ${problems.join(" ")}`, "badLooks"),
      badNumber: /* @__PURE__ */ __name((where, field, value) => `${where}: ${field} is ${JSON.stringify(value)}, which isn't a finite number (a rotation is three of them).`, "badNumber"),
      badColour: /* @__PURE__ */ __name((where, field, value) => `${where}: ${field} is ${JSON.stringify(value)}, which isn't a colour; write it as "#rrggbb" or "#rrggbbaa".`, "badColour"),
      badShaderName: /* @__PURE__ */ __name((where, name) => `${where}: "${name}" isn't a shader property name (letters, digits and _, not starting with a digit), so no graph could set it.`, "badShaderName"),
      badSwitch: /* @__PURE__ */ __name((where, name, value) => `${where}: particles "${name}" is ${JSON.stringify(value)}; give true to play it or false to stop it.`, "badSwitch"),
      badFade: /* @__PURE__ */ __name((where, value) => `${where}: fadeSeconds is ${JSON.stringify(value)}; give 0 or more seconds.`, "badFade"),
      unknownName: /* @__PURE__ */ __name((where, what, name, known) => `${where}: no ${what} named "${name}" (the world has ${known.length > 0 ? known.join(", ") : "none"}). Add it to the options' list in the graph's order, or fix the name.`, "unknownName"),
      notInBase: /* @__PURE__ */ __name((preset, channel) => `${preset}: sets ${channel}, which the base look doesn't, so a page wouldn't know what to fade it back to. Give it a starting value in base.`, "notInBase"),
      noPresets: "Environment: there are no presets, so there is nothing to switch to. Add at least one under presets.",
      badHours: /* @__PURE__ */ __name((where, hours) => `${where}: hours ${JSON.stringify(hours)} must be two "HH:MM" times from 00:00 to 24:00.`, "badHours"),
      emptyHours: /* @__PURE__ */ __name((where, hours) => `${where}: hours ${JSON.stringify(hours)} start and end at the same minute, so the entry never holds. Leave hours out for the whole day.`, "emptyHours"),
      badDays: /* @__PURE__ */ __name((where, days) => `${where}: days ${JSON.stringify(days)} must be two "MM-DD" dates of the year.`, "badDays"),
      openEntry: /* @__PURE__ */ __name((where) => `${where}: has neither hours nor days, so it would hold at every moment and hide every entry after it. Use otherwise for that.`, "openEntry"),
      refusals: {
        unknownPreset: "the preset isn't one this build knows",
        unknownEffect: "the effect isn't one this build knows",
        showing: "the room already shows that preset",
        notAllowed: "the player isn't the world's owner, a named switcher or one the owner granted",
        ownerOnly: "only the world's owner may change who switches",
        noGrants: "the world doesn't let its owner grant switching in play (switchers.ownerGrants)",
        tooMany: "the owner has already granted the most players a record holds",
        stale: "the request names a change the room has moved past (another switch landed first)"
      },
      turnedDown: /* @__PURE__ */ __name((want, name, reason) => `Environment: the host turned down ${name}'s ${want}, as ${reason}.`, "turnedDown"),
      unknownPreset: /* @__PURE__ */ __name((preset, known) => `Environment: there is no preset "${preset}", so nothing was sent. The world has ${known.join(", ")}.`, "unknownPreset"),
      unknownEffect: /* @__PURE__ */ __name((effect, known) => `Environment: there is no effect "${effect}", so nothing was sent. The world has ${known.length > 0 ? known.join(", ") : "none"}.`, "unknownEffect"),
      showing: /* @__PURE__ */ __name((preset) => `Environment: the room already shows ${preset}, so there is nothing to switch.`, "showing"),
      notAllowed: "Environment: this player may not switch the look, so nothing was sent. The world's owner can switch it, and can let others in the world's switchers options or, where the world allows it, grant them in play.",
      ownerOnly: "Environment: only the world's owner may change who switches the look, and the app doesn't report this player as the owner (SDK Play mode never does). Ask the owner, in the published world.",
      noGrants: "Environment: this world doesn't let its owner grant switching in play. Set switchers.ownerGrants in the world's environment options, or name the players in switchers.uids.",
      scheduled: /* @__PURE__ */ __name((preset) => `Environment: the schedule has reached ${preset}, so the host switches the room to it until the next boundary.`, "scheduled"),
      newsMissed: /* @__PURE__ */ __name((reason) => `Environment: the other players missed an effect or a change to who may switch (${reason}). A missed effect is gone; a missed grant or revoke still holds while this host runs the room, but a page that missed it hosts next with no granted switchers, and the owner grants them again.`, "newsMissed")
    },
    areaTravel: {
      badOptions: /* @__PURE__ */ __name((problems) => `Area travel: the options have ${problems.length === 1 ? "a problem" : `${problems.length} problems`}, so nothing was wired: ${problems.join(" ")}`, "badOptions"),
      problems: {
        noPath: "path is empty; name the space-state key the room's current area is kept under.",
        noTag: "tag is empty; name the one-shot tag the host's decisions travel under.",
        noAreas: "areas is empty; name each area with its arrival point, yaw and presence zone.",
        unknownInitial: /* @__PURE__ */ __name((initial, areas) => `initial is "${initial}", which isn't one of the areas (${areas.join(", ")}); name the area whose arrival the world's spawn matches.`, "unknownInitial"),
        badArrival: /* @__PURE__ */ __name((area) => `${area}'s arrival point or yaw isn't a finite number; give its point in metres and its yaw in degrees.`, "badArrival"),
        noZone: /* @__PURE__ */ __name((area) => `${area} has no presence zone; find the trigger zone covering it in the scene and pass it as zone.`, "noZone"),
        badSettle: /* @__PURE__ */ __name((value) => `settleMs is ${String(value)}, and it must be a finite number of milliseconds, 0 or more; leave it out for the room's own settle time.`, "badSettle")
      },
      cannotMove: /* @__PURE__ */ __name((members) => `Area travel: this app's page API has no ${members.join(", ")}, so the page neither moves the spawn point nor carries this player between areas; players walk or respawn on their own. An app or SDK update changed it; check the world's SDK watch report.`, "cannotMove"),
      spawnFailed: /* @__PURE__ */ __name((area, reason) => `Area travel: the spawn point didn't move to ${area} (${reason}), so a respawn lands at the last arrival point that took. Rejoin; if it stays, read the app's log for the error.`, "spawnFailed"),
      moveFailed: /* @__PURE__ */ __name((area, reason) => `Area travel: carrying this player to ${area} failed (${reason}), so they stay where they stand. Press Respawn to land at ${area}'s arrival point, or rejoin the world; if it keeps failing, turn on "Scripts may move players" in the world's altvr.app settings.`, "moveFailed"),
      newsMissed: /* @__PURE__ */ __name((area, reason) => `Area travel: the other players didn't hear the move to ${area} (${reason}), so players standing elsewhere aren't carried there; their spawn point still follows the record. Decide again to resend it.`, "newsMissed")
    },
    visibility: {
      badOptions: /* @__PURE__ */ __name((problems) => `Visibility: the rules have ${problems.length === 1 ? "a problem" : `${problems.length} problems`}, so nothing was wired: ${problems.join(" ")}`, "badOptions"),
      problems: {
        noRules: "rules is empty; list each object with who sees it and where.",
        noName: "a rule has no name; give each rule a name, which current() and warnings use.",
        sameName: /* @__PURE__ */ __name((name) => `two rules are named "${name}"; give each rule its own name.`, "sameName"),
        badWho: /* @__PURE__ */ __name((name, who) => `${name}'s who is ${who}; use "owner", "roomAdmins", "granted", "everyone" or { access: "<list>" } naming a list in the server's src/world/access.ts.`, "badWho"),
        badWhere: /* @__PURE__ */ __name((name, where) => `${name}'s where holds "${where}"; use "any", or "public", "private" and "event", alone or as a list.`, "badWhere"),
        noPlaces: /* @__PURE__ */ __name((name) => `${name}'s where is an empty list, so it would never show; list the instances it shows in, or use "any".`, "noPlaces"),
        oneTarget: /* @__PURE__ */ __name((name) => `${name} needs exactly one of object (a scene object or its hierarchy path) and apply (a function given true or false).`, "oneTarget"),
        emptyPath: /* @__PURE__ */ __name((name) => `${name}'s object is an empty path; give the object's full path, such as "Admin/Panel".`, "emptyPath"),
        badPlayMode: /* @__PURE__ */ __name((value) => `playMode is "${value}"; use "hidden" or "shown", or leave it out for "hidden".`, "badPlayMode")
      },
      missingObject: /* @__PURE__ */ __name((name, path) => `Visibility: no object at "${path}" for ${name}, so nothing is switched for it. Check the path from the scene's top object down, and that each object on it carries a BS Object Id.`, "missingObject"),
      switchFailed: /* @__PURE__ */ __name((name, allowed, reason) => `Visibility: ${allowed ? "showing" : "hiding"} ${name} failed (${reason}), so it stays as it was until the room changes. Check the object still carries its BS Object Id; rejoin if it stays.`, "switchFailed"),
      noRoomInfo: "Visibility: this app's page API has no GetRoomInfo, so the page never learns which room this is or who runs it, and every rule stays hidden. Update the app; the room event alone still shows rules if the app raises it.",
      roomRefused: /* @__PURE__ */ __name((error) => `Visibility: the app didn't say which room this is (${error}), so every rule stays hidden until the app's room event says. Rejoin if it stays.`, "roomRefused"),
      playMode: /* @__PURE__ */ __name((playMode) => `Visibility: SDK Play mode has no room, so every rule is ${playMode === "shown" ? 'shown, as playMode "shown" asks; an app too old for room info answers the same, so drop it before publishing' : 'hidden; pass playMode "shown" while testing in the editor'}.`, "playMode")
    },
    xp: {
      noKeys: "XP: the world named no event keys, so no XP reward was wired. List every key the world grants, as its rules on altvr.app name them.",
      badKey: /* @__PURE__ */ __name((key) => `XP: "${key}" isn't an event key the app accepts (1 to 64 characters of lowercase letters, digits, _ . and -), so no XP reward was wired. Rename it here and in its rule on altvr.app.`, "badKey"),
      tooManyKeys: /* @__PURE__ */ __name((count, most) => `XP: the world names ${count} event keys and the app takes at most ${most}, so no XP reward was wired. Fold near-identical rewards into fewer keys.`, "tooManyKeys"),
      unnamedKey: /* @__PURE__ */ __name((key, named) => `XP: "${key}" isn't one of the world's keys (${named.join(", ")}), so it wasn't sent. Add it to the list the rewards were wired with, or fix the name.`, "unnamedKey"),
      holderPurpose: "the Grant XP component every XP reward goes through; add it in Unity with Tools > AltspaceVR-Kit > Add the XP rewards holder, so no XP reward is sent",
      noComponent: /* @__PURE__ */ __name((holder) => `XP: "${holder}" carries no Grant XP component the page can reach, so no XP reward is sent. Run Tools > AltspaceVR-Kit > Add the XP rewards holder in Unity, which adds it with a BS Object Id, and upload the scene.`, "noComponent"),
      statusRefused: /* @__PURE__ */ __name((error) => `XP: the app didn't say what this player can earn (${error}), so every reward reads as not earnable until it sends a status. SDK Play mode never loads one; in the app, rejoin if it stays.`, "statusRefused"),
      grantFailed: /* @__PURE__ */ __name((key, reason) => `XP: the grant of "${key}" didn't reach the scene's Grant XP component (${reason}), so it paid nothing. Check the holder still carries its BS Object Id, then rejoin.`, "grantFailed")
    }
  };

  // node_modules/altspacevr-kit/dist/src/sdk/capabilities.js
  var CAPABILITIES = {
    vectors: ["Vector2", "Vector3", "Vector4", "Quaternion"],
    roomEvents: ["Scene.GetInstance", "Scene#On"],
    sceneObjects: ["Scene#Find"],
    objectPaths: ["Scene#FindByPath"],
    spaceState: ["Scene#SpaceStateGet", "Scene#SpaceStateSet"],
    spaceStateListing: ["Scene#SpaceStateGetAll", "Scene#SpaceStateDelete", "Scene#Off"],
    userState: ["Scene#UserStateSet", "Scene#UserStateGet"],
    oneShots: ["Scene#OneShot"],
    roleToken: ["Scene#GetRoleToken"],
    roomInfo: ["Scene#GetRoomInfo"],
    teleport: ["Scene#TeleportTo"],
    spawnPoint: ["Scene#SetSpawnPoint"],
    graphMessages: ["Scene#SendToVisualScripting"],
    toasts: ["Scene#ShowToast"],
    xpGrants: ["Unity.GrantXP#GrantKey"],
    xpStatus: ["Scene#HostExtension"],
    inputNames: ["KeyCode.Space", "ButtonType.PRIMARY", "HandSide.LEFT"],
    inputBlocking: [
      "Scene#SetBlockLeftThumbstick",
      "Scene#SetBlockRightThumbstick",
      "Scene#SetBlockRightPrimary",
      "Scene#SetBlockRightSecondary",
      "Scene#SetBlockLeftTrigger",
      "Scene#SetBlockRightTrigger",
      "Scene#SetBlockLeftThumbstickClick",
      "Scene#SetBlockRightThumbstickClick"
    ],
    objectPlacement: [
      "GameObject#SetActive",
      "GameObject#SetPosition",
      "GameObject#SetRotation",
      "GameObject#SetLocalPosition",
      "GameObject#SetLocalRotation",
      "GameObject#SetLocalScale",
      "GameObject#SetParent",
      "GameObject#WatchTransform",
      "PN.position",
      "PN.rotation"
    ],
    grabRelease: ["GameObject#ReleaseGrab"],
    clickTargets: ["GameObject#SetLayer", "L.UI", "BoxCollider"],
    syncedOwnership: ["CT.SyncedObject", "SyncedObject#DoIOwn"],
    objectComponents: ["GameObject#AddComponent", "GameObject#GetComponent", "CT.AudioSource", "CT.Rigidbody"],
    lights: ["CT.Light"],
    objectEvents: ["GameObject#On"],
    componentLookup: ["GameObject#GetComponentAsync", "GameObject#GetComponentsInChildrenAsync"],
    screenTransforms: ["Unity.Transform#TransformPoint", "PN.localScale"],
    rendererColours: ["Unity.Renderer#SetMaterialColor", "Unity.Renderer#ClearMaterialProperties"],
    particleStops: ["Unity.ParticleSystem#Play", "Unity.ParticleSystem#Stop"],
    animatorBools: ["Unity.Animator#SetBool"],
    animatorFades: ["Unity.Animator#CrossFadeInFixedTime"],
    sounds: ["AudioSource#PlayOneShot", "AudioSource#Play"],
    audioStreams: [
      "Unity.AudioStream#SetUrl",
      "Unity.AudioStream#SetLoop",
      "Unity.AudioStream#SetPlayOnEnable",
      "Unity.AudioStream#Play",
      "Unity.AudioStream#Stop",
      "Unity.AudioStream#GetState",
      "Unity.AudioStream#GetFailureReason",
      "Unity.BSAudioStreamState.Playing",
      "Unity.BSAudioStreamState.Stopped",
      "Unity.BSAudioStreamState.Failed"
    ],
    playerPhysics: ["PlayerPhysics"],
    bodies: ["Rigidbody#MovePosition", "Rigidbody#MoveRotation"],
    headAttachments: ["AttachedObject#Attach", "AvatarBoneName.HEAD"],
    headWear: [
      "AttachedObject#Attach",
      "AttachedObject#Detach",
      "AvatarBoneName.HEAD",
      "ColliderEvents",
      "IsPlayerTag",
      "PlayerTag.HEAD"
    ],
    sceneSettings: ["SceneSettings", "Scene#SetSettings"],
    billboards: ["Billboard"],
    worldOptions: ["WorldOption"],
    // looked for on the element the kit builds: the app defines AddClass on each concrete element, not on their UIElement base
    panels: [
      "UIPanel",
      "UIPanel#SetBackgroundColor",
      "UIVisualElement",
      "UIVisualElement#AddClass",
      "UIVisualElement#SetStyles",
      "UIVisualElement#OnClick",
      "UIVisualElement#Destroy"
    ],
    panelWidgets: [
      "UIKitText",
      "UIKitButton#OnClick",
      "UIKitToggle#OnChange",
      "UIKitSlider#OnChange",
      "UIKitProgressBar",
      "UIKitCard#OnChange",
      "UIKitCard#OnClick"
    ]
  };

  // node_modules/altspacevr-kit/dist/src/sdk/errors.js
  function errorCode(error) {
    if (error !== null && typeof error === "object" && "code" in error)
      return String(error.code);
    return error instanceof Error ? error.message : String(error);
  }
  __name(errorCode, "errorCode");

  // node_modules/altspacevr-kit/dist/src/sdk/localPlayer.js
  var NOT_JOINED_ID = "local";
  var joined = /* @__PURE__ */ __name((user) => Boolean(user?.uid && user.id && user.id !== NOT_JOINED_ID), "joined");
  function localPlayer(scene) {
    const own = scene.localUser;
    if (own && joined(own))
      return own;
    const sessionId = own?.id && own.id !== NOT_JOINED_ID ? own.id : void 0;
    const entry = Object.values(scene.users).find((user) => user !== void 0 && joined(user) && (user.isLocal || own?.uid && user.uid === own.uid || user.id === sessionId));
    return entry ?? (own?.uid ? own : void 0);
  }
  __name(localPlayer, "localPlayer");

  // node_modules/altspacevr-kit/dist/src/sdk/objects.js
  var indexes = /* @__PURE__ */ new WeakMap();
  function buildIndex(scene) {
    const byName = /* @__PURE__ */ new Map();
    const objects = Object.values(scene.objects ?? {});
    for (const object of objects) {
      if (!object?.name)
        continue;
      byName.set(object.name, byName.has(object.name) ? null : object);
    }
    const index = { byName, size: objects.length };
    indexes.set(scene, index);
    return index;
  }
  __name(buildIndex, "buildIndex");
  async function lookUp(scene, name) {
    const cached = indexes.get(scene);
    let index = cached ?? buildIndex(scene);
    if (!index.byName.has(name) && cached && Object.keys(scene.objects ?? {}).length !== cached.size)
      index = buildIndex(scene);
    const known = index.byName.get(name);
    return known ?? scene.Find(name);
  }
  __name(lookUp, "lookUp");
  async function findObjects(scene, names, purpose) {
    const found = await Promise.all(names.map((name) => lookUp(scene, name)));
    const missing = names.filter((_name, at) => !found[at]);
    if (missing.length > 0)
      console.warn(TEXT.scene.missingObjects(missing.length, names.length, missing[0], purpose));
    return found;
  }
  __name(findObjects, "findObjects");

  // node_modules/altspacevr-kit/dist/src/sdk/oneShots.js
  function readTagged(data, tag) {
    let message;
    try {
      message = JSON.parse(data);
    } catch {
      return null;
    }
    if (message === null || typeof message !== "object")
      return null;
    const fields = message;
    return fields.tag === tag ? fields : null;
  }
  __name(readTagged, "readTagged");
  function senderOf(scene, fromId) {
    return Object.values(scene.users).find((user) => user?.id === fromId);
  }
  __name(senderOf, "senderOf");
  var ONE_SHOT_BYTES = 4089;
  function oneShotBytes(message) {
    let bytes = 0;
    for (const character of JSON.stringify(message)) {
      const code = character.codePointAt(0);
      bytes += code < 128 ? 1 : code < 2048 ? 2 : code < 65536 ? 3 : 4;
    }
    return bytes;
  }
  __name(oneShotBytes, "oneShotBytes");

  // node_modules/altspacevr-kit/dist/src/sdk/roles.js
  var ASK_AGAIN_MS = 2e3;
  var ASKS = 30;
  var pause = /* @__PURE__ */ __name((ms) => new Promise((resolve) => setTimeout(resolve, ms)), "pause");
  async function ownsWorld(scene, wait = pause) {
    let room = await scene.GetRoomInfo?.();
    for (let ask = 1; ; ask++) {
      if (room?.ok && room.roomKind !== "")
        return room.world?.isOwner === true;
      try {
        return (await scene.GetRoleToken()).role === "owner";
      } catch (error) {
        if (ask >= ASKS) {
          console.log(TEXT.roles.noToken(errorCode(error)));
          return false;
        }
        await wait(ASK_AGAIN_MS);
        if (room?.ok)
          room = await scene.GetRoomInfo?.();
      }
    }
  }
  __name(ownsWorld, "ownsWorld");

  // node_modules/altspacevr-kit/dist/src/math/readers.js
  var isCount = /* @__PURE__ */ __name((value) => Number.isSafeInteger(value) && value >= 0, "isCount");

  // node_modules/altspacevr-kit/dist/src/sdk/stateKeys.js
  var STATE_KEY_LIMITS = { partCharacters: 64, encodedPartBytes: 47, keyCharacters: 256, parts: 64 };
  var PLAIN_PART = /^[A-Za-z0-9_\-@]*$/;
  var UNPAIRED_SURROGATE = /\p{Surrogate}/u;
  var PROTOTYPE_PARTS = /* @__PURE__ */ new Set(["__proto__", "prototype", "constructor"]);
  var reachesPrototype = /* @__PURE__ */ __name((parts) => parts.some((part) => PROTOTYPE_PARTS.has(part)), "reachesPrototype");
  function isPlainObject(value) {
    return value !== null && typeof value === "object" && !Array.isArray(value);
  }
  __name(isPlainObject, "isPlainObject");
  var utf8Bytes = /* @__PURE__ */ __name((text) => new TextEncoder().encode(text).length, "utf8Bytes");
  var encodedPartLength = /* @__PURE__ */ __name((part) => PLAIN_PART.test(part) ? part.length : 1 + Math.ceil(utf8Bytes(part) * 4 / 3), "encodedPartLength");
  function partProblem(part) {
    if (part === "")
      return TEXT.stateKeys.emptyPart;
    if (PROTOTYPE_PARTS.has(part))
      return TEXT.stateKeys.prototypePart(part);
    if (PLAIN_PART.test(part)) {
      return part.length > STATE_KEY_LIMITS.partCharacters ? TEXT.stateKeys.partTooLong(part, STATE_KEY_LIMITS.partCharacters) : null;
    }
    if (UNPAIRED_SURROGATE.test(part))
      return TEXT.stateKeys.unpairedSurrogate(part);
    const bytes = utf8Bytes(part);
    return bytes > STATE_KEY_LIMITS.encodedPartBytes ? TEXT.stateKeys.encodedPartTooLong(part, bytes, STATE_KEY_LIMITS.encodedPartBytes) : null;
  }
  __name(partProblem, "partProblem");
  function partsProblem(parts) {
    if (parts.length > STATE_KEY_LIMITS.parts)
      return TEXT.stateKeys.tooManyParts(parts.length, STATE_KEY_LIMITS.parts);
    for (const part of parts) {
      const problem = partProblem(part);
      if (problem)
        return problem;
    }
    const encodedLength = parts.reduce((length, part) => length + encodedPartLength(part), parts.length - 1);
    return encodedLength > STATE_KEY_LIMITS.keyCharacters ? TEXT.stateKeys.keyTooLong(encodedLength, STATE_KEY_LIMITS.keyCharacters) : null;
  }
  __name(partsProblem, "partsProblem");
  function writeProblem(parts, value) {
    const problem = partsProblem(parts);
    if (problem || !isPlainObject(value))
      return problem;
    for (const [member, memberValue] of Object.entries(value)) {
      if (memberValue === void 0)
        continue;
      const memberProblem = writeProblem([...parts, member], memberValue);
      if (memberProblem)
        return memberProblem;
    }
    return null;
  }
  __name(writeProblem, "writeProblem");
  function stateWriteProblem(path, value) {
    return writeProblem(path.split("."), value);
  }
  __name(stateWriteProblem, "stateWriteProblem");

  // node_modules/altspacevr-kit/dist/src/sdk/stateWrites.js
  var WRITE_RETRY_MS = 500;
  var LONGEST_WRITE_RETRY_MS = 4e3;
  var RETRIED = /* @__PURE__ */ new Set(["rate_limited", "timeout", "not_connected", "session_not_found"]);
  var LOCAL_ONLY = "app_unavailable";
  var NO_VALUE = /* @__PURE__ */ Symbol("no value");
  function valueWorkedOut(value, path, feature) {
    try {
      return value();
    } catch (error) {
      console.warn(TEXT.store.writeFailed(feature, path, errorCode(error)));
      return NO_VALUE;
    }
  }
  __name(valueWorkedOut, "valueWorkedOut");
  function queueStateWrites(send, keepLocally, refuses) {
    const queues = /* @__PURE__ */ new Map();
    const drain = /* @__PURE__ */ __name(async (path, queue) => {
      for (; ; ) {
        const entry = queue.latest;
        if (!entry.allowed()) {
          entry.resolve(false);
          queues.delete(path);
          return;
        }
        const value = valueWorkedOut(entry.value, path, entry.feature);
        if (value === NO_VALUE || refuses(path, value, entry.feature))
          entry.resolve(false);
        else {
          queue.inFlight = entry;
          try {
            await send(path, value);
            delete queue.inFlight;
            entry.resolve(true);
          } catch (error) {
            delete queue.inFlight;
            const code = errorCode(error);
            if (RETRIED.has(code)) {
              if (queue.latest !== entry)
                entry.resolve(false);
              if (!queue.reported)
                console.warn(TEXT.store.retrying(entry.feature, path));
              queue.reported = true;
              await new Promise((resolve) => setTimeout(resolve, queue.delay));
              queue.delay = Math.min(LONGEST_WRITE_RETRY_MS, queue.delay * 2);
              continue;
            }
            if (queue.latest === entry && entry.allowed()) {
              if (code === LOCAL_ONLY) {
                console.warn(TEXT.store.writeLocal(entry.feature, path));
                keepLocally(path, value);
              } else
                console.warn(TEXT.store.writeFailed(entry.feature, path, code));
            }
            entry.resolve(false);
          }
        }
        if (queue.latest !== entry)
          continue;
        queues.delete(path);
        return;
      }
    }, "drain");
    return {
      pending: /* @__PURE__ */ __name(() => queues.size > 0, "pending"),
      share(path, value, feature, allowed) {
        return new Promise((resolve) => {
          const entry = { value, feature, allowed, resolve };
          const queue = queues.get(path);
          if (queue) {
            if (queue.latest !== queue.inFlight)
              queue.latest.resolve(false);
            queue.latest = entry;
            return;
          }
          const next = { latest: entry, delay: WRITE_RETRY_MS, reported: false };
          queues.set(path, next);
          void drain(path, next);
        });
      }
    };
  }
  __name(queueStateWrites, "queueStateWrites");

  // node_modules/altspacevr-kit/dist/src/sdk/store.js
  var SETTLE_MS = 80;
  function storedForm(value) {
    if (!isPlainObject(value))
      return value;
    const members = Object.entries(value).flatMap(([key, member]) => {
      const stored = storedForm(member);
      return stored === void 0 ? [] : [[key, stored]];
    });
    return members.length === 0 ? void 0 : Object.fromEntries(members);
  }
  __name(storedForm, "storedForm");
  function sameShape(left, right) {
    if (left === right)
      return true;
    if (left === null || right === null || typeof left !== "object" || typeof right !== "object")
      return false;
    if (Array.isArray(left) !== Array.isArray(right))
      return false;
    const leftMembers = Object.entries(left);
    const rightMembers = right;
    return leftMembers.length === Object.keys(right).length && leftMembers.every(([key, member]) => key in rightMembers && sameShape(member, rightMembers[key]));
  }
  __name(sameShape, "sameShape");
  function sameStoredValue(left, right) {
    return sameShape(storedForm(left), storedForm(right));
  }
  __name(sameStoredValue, "sameStoredValue");
  var under = /* @__PURE__ */ __name((path, parent) => path === parent || path.startsWith(`${parent}.`), "under");
  function createStore(scene) {
    const leaves = /* @__PURE__ */ new Map();
    const watchers = /* @__PURE__ */ new Map();
    const screens = /* @__PURE__ */ new Map();
    const pending = /* @__PURE__ */ new Map();
    const refusedPaths = /* @__PURE__ */ new Set();
    const setLeaves = /* @__PURE__ */ __name((path, value) => {
      if (!isPlainObject(value)) {
        if (!reachesPrototype(path.split(".")))
          leaves.set(path, value);
        return;
      }
      for (const [key, member] of Object.entries(value))
        setLeaves(`${path}.${key}`, member);
    }, "setLeaves");
    const valueAt = /* @__PURE__ */ __name((path) => {
      if (leaves.has(path))
        return leaves.get(path);
      let built;
      for (const [leaf, value] of leaves) {
        if (!leaf.startsWith(`${path}.`))
          continue;
        const keys = leaf.slice(path.length + 1).split(".");
        const last = keys.pop();
        built ?? (built = {});
        let node = built;
        for (const key of keys) {
          const next = Object.hasOwn(node, key) ? node[key] : void 0;
          if (!isPlainObject(next))
            node[key] = {};
          node = node[key];
        }
        node[last] = value;
      }
      return built;
    }, "valueAt");
    const settle = /* @__PURE__ */ __name((watched, live) => {
      const waiting = pending.get(watched);
      if (waiting)
        clearTimeout(waiting.timer);
      const anyLive = live || (waiting?.live ?? false);
      const timer = setTimeout(() => {
        pending.delete(watched);
        const value = valueAt(watched);
        if (!(screens.get(watched) ?? []).every((admits) => admits(value, anyLive)))
          return;
        for (const onChange of watchers.get(watched) ?? [])
          onChange(value, anyLive);
      }, SETTLE_MS);
      pending.set(watched, { live: anyLive, timer });
    }, "settle");
    const watchedPaths = /* @__PURE__ */ __name(() => /* @__PURE__ */ new Set([...watchers.keys(), ...screens.keys()]), "watchedPaths");
    const apply = /* @__PURE__ */ __name((changes, full) => {
      if (full)
        leaves.clear();
      for (const { path, value, deleted } of changes) {
        for (const leaf of [...leaves.keys()])
          if (under(leaf, path))
            leaves.delete(leaf);
        if (!deleted)
          setLeaves(path, value);
      }
      for (const watched of watchedPaths()) {
        if (full || changes.some(({ path }) => under(path, watched) || under(watched, path)))
          settle(watched, !full);
      }
    }, "apply");
    scene.On("space-state", (event) => apply(event.detail.changes, event.detail.full));
    const keepLocally = /* @__PURE__ */ __name((path, value) => apply([{ path, value, deleted: value === void 0 }], false), "keepLocally");
    const refuses = /* @__PURE__ */ __name((path, value, feature) => {
      const problem = stateWriteProblem(path, value);
      if (!problem)
        return false;
      if (!refusedPaths.has(path))
        console.warn(TEXT.store.keyRefused(feature, path, problem));
      refusedPaths.add(path);
      return true;
    }, "refuses");
    const writes = queueStateWrites((path, value) => scene.SpaceStateSet(path, value), keepLocally, refuses);
    const store = {
      shared: false,
      writing: writes.pending,
      watch(path, onChange) {
        watchers.set(path, [...watchers.get(path) ?? [], onChange]);
      },
      screen(path, admits) {
        screens.set(path, [...screens.get(path) ?? [], admits]);
      },
      catchUp() {
        for (const watched of watchedPaths())
          settle(watched, false);
      },
      async read(path, feature) {
        const known = valueAt(path);
        if (known !== void 0 || !store.shared)
          return known;
        try {
          const value = await scene.SpaceStateGet(path);
          return valueAt(path) ?? value;
        } catch (error) {
          console.warn(TEXT.store.readFailed(feature, path, errorCode(error)));
          return void 0;
        }
      },
      async write(path, value, feature, allowed) {
        await store.share(path, value, feature, allowed);
      },
      async share(path, value, feature, allowed = () => true) {
        if (!allowed())
          return false;
        if (typeof value !== "function" && refuses(path, value, feature))
          return false;
        const valueNow = /* @__PURE__ */ __name(() => typeof value === "function" ? value() : value, "valueNow");
        if (store.shared)
          return writes.share(path, valueNow, feature, () => store.shared && allowed());
        const local = valueWorkedOut(valueNow, path, feature);
        if (local !== NO_VALUE && !refuses(path, local, feature))
          keepLocally(path, local);
        return false;
      }
    };
    return store;
  }
  __name(createStore, "createStore");
  var PROBE_EVERY_MS = 1e3;
  var PROBE_LIMIT_MS = 2e4;
  async function sharedStateAvailable(scene, probePath, keptLocally) {
    const startedAt = Date.now();
    for (; ; ) {
      try {
        await scene.SpaceStateGet(probePath);
        return true;
      } catch (error) {
        const code = errorCode(error);
        if (!RETRIED.has(code) || Date.now() - startedAt >= PROBE_LIMIT_MS) {
          console.warn(TEXT.store.unavailable(code, keptLocally));
          return false;
        }
      }
      await new Promise((resolve) => setTimeout(resolve, PROBE_EVERY_MS));
    }
  }
  __name(sharedStateAvailable, "sharedStateAvailable");

  // src/gunSwap.ts
  var SWAP_KEY = "Alpha4";
  var SWAP_MESSAGES = ["Latchkey:swap", "Resizer:swap"];
  function wireGunSwap(scene, keyCodes) {
    scene.On("key-press", ({ detail }) => {
      if (detail.key !== keyCodes[SWAP_KEY]) return;
      for (const message of SWAP_MESSAGES) void scene.SendToVisualScripting(message, "1");
    });
  }
  __name(wireGunSwap, "wireGunSwap");

  // node_modules/altspacevr-kit/dist/src/net/owned.js
  var ECHO_MS = 3e3;
  var PREDECESSOR_WRITE_MS = 3e3;
  function hostTenure(room) {
    let since = null;
    const mark = /* @__PURE__ */ __name(() => {
      if (!room.isHost())
        since = null;
      else
        since ?? (since = Date.now());
    }, "mark");
    return {
      mark,
      justTookOver() {
        mark();
        return since !== null && Date.now() - since <= PREDECESSOR_WRITE_MS;
      }
    };
  }
  __name(hostTenure, "hostTenure");
  var RESTORE_EVERY_MS = 1e3;
  function guardOwned(store, game, owned) {
    const written = /* @__PURE__ */ new Map();
    const reported = /* @__PURE__ */ new Set();
    const recentWrites = /* @__PURE__ */ __name((path, now) => (written.get(path) ?? []).filter((entry) => now - entry.at < ECHO_MS), "recentWrites");
    const leftToHost = /* @__PURE__ */ new Set();
    const restoredAt = /* @__PURE__ */ new Map();
    const standing = /* @__PURE__ */ new Set();
    const waiting = /* @__PURE__ */ new Set();
    const conflictSeenAfter = /* @__PURE__ */ new Map();
    let issued = 0;
    let disposed = false;
    const mayWrite = /* @__PURE__ */ __name(() => !disposed && game.isHost() && !game.watchOnly, "mayWrite");
    const writeLanded = /* @__PURE__ */ __name((key, value) => {
      if (game.watchOnly) {
        if (!leftToHost.has(key.path))
          console.warn(TEXT.owned.watchOnly(key.feature, key.path));
        leftToHost.add(key.path);
        return Promise.resolve(false);
      }
      if (!mayWrite())
        return Promise.resolve(false);
      const now = Date.now();
      issued += 1;
      const entry = { value, at: now, order: issued };
      written.set(key.path, [...recentWrites(key.path, now), entry]);
      return store.share(key.path, value, key.feature, mayWrite).then((shared) => {
        if (!shared)
          written.set(key.path, (written.get(key.path) ?? []).filter((pending) => pending !== entry));
        return shared;
      });
    }, "writeLanded");
    const write = /* @__PURE__ */ __name(async (key, value) => {
      await writeLanded(key, value);
    }, "write");
    const restore = /* @__PURE__ */ __name((key) => {
      standing.delete(key.path);
      restoredAt.set(key.path, Date.now());
      void write(key, key.current());
    }, "restore");
    const restoreInTurn = /* @__PURE__ */ __name((key) => {
      const since = Date.now() - (restoredAt.get(key.path) ?? Number.NEGATIVE_INFINITY);
      if (since >= RESTORE_EVERY_MS) {
        restore(key);
        return;
      }
      if (waiting.has(key.path))
        return;
      waiting.add(key.path);
      setTimeout(() => {
        waiting.delete(key.path);
        if (mayWrite() && standing.has(key.path))
          restore(key);
      }, RESTORE_EVERY_MS - since);
    }, "restoreInTurn");
    for (const key of owned) {
      store.screen(key.path, (value, live) => {
        if (!live || !mayWrite())
          return true;
        const pending = recentWrites(key.path, Date.now());
        let echoed = pending.length - 1;
        while (echoed >= 0 && !sameStoredValue(pending[echoed].value, value))
          echoed -= 1;
        written.set(key.path, echoed < 0 ? pending : pending.slice(echoed + 1));
        if (echoed >= 0) {
          if (pending[echoed].order > (conflictSeenAfter.get(key.path) ?? 0))
            standing.delete(key.path);
          return true;
        }
        if (sameStoredValue(value, key.current()) || key.adopts?.(value)) {
          standing.delete(key.path);
          return true;
        }
        conflictSeenAfter.set(key.path, issued);
        standing.add(key.path);
        if (!reported.has(key.path)) {
          reported.add(key.path);
          console.warn(TEXT.owned.restored(key.feature, key.path));
        }
        restoreInTurn(key);
        return false;
      });
    }
    return {
      write,
      writeLanded,
      dispose() {
        disposed = true;
      }
    };
  }
  __name(guardOwned, "guardOwned");

  // node_modules/altspacevr-kit/dist/src/net/absence.js
  var RECENTLY_MS = 5e3;
  var STILL_ALONE_MS = 3e3;
  function watchAbsence(room, reachedRoomAt) {
    let hadCompany = false;
    let leftAloneAt = null;
    let answeredAt = null;
    let lastAloneAt = Number.NEGATIVE_INFINITY;
    return {
      notice() {
        const now = Date.now();
        if (room().size > 1) {
          hadCompany = true;
          leftAloneAt = null;
          answeredAt = null;
          return;
        }
        if (hadCompany)
          leftAloneAt = now;
        hadCompany = false;
        if (leftAloneAt === null)
          return;
        if (reachedRoomAt() > leftAloneAt)
          answeredAt ?? (answeredAt = now);
        if (answeredAt !== null && now - answeredAt >= STILL_ALONE_MS) {
          leftAloneAt = null;
          answeredAt = null;
          lastAloneAt = Number.NEGATIVE_INFINITY;
        } else
          lastAloneAt = now;
      },
      justBack: /* @__PURE__ */ __name(() => Date.now() - lastAloneAt < RECENTLY_MS, "justBack")
    };
  }
  __name(watchAbsence, "watchAbsence");

  // node_modules/altspacevr-kit/dist/src/net/alive.js
  var ALIVE_EVERY_SECONDS = 2;
  var RESUME_WITHIN_SECONDS = 120;
  var MISSED_BEATS = 2.5;
  function staleAfterSeconds(aliveEverySeconds) {
    return Math.max(RESUME_WITHIN_SECONDS, aliveEverySeconds * MISSED_BEATS);
  }
  __name(staleAfterSeconds, "staleAfterSeconds");
  var STALE_AFTER_SECONDS = staleAfterSeconds(ALIVE_EVERY_SECONDS);
  function readAliveStamp(value) {
    if (value === null || typeof value !== "object")
      return null;
    const { uid, at } = value;
    if (typeof uid !== "string" || typeof at !== "number" || !Number.isFinite(at))
      return null;
    return { uid, at };
  }
  __name(readAliveStamp, "readAliveStamp");
  function roomWasEmpty(stamp, me, othersPresent, now, staleAfterSeconds2 = STALE_AFTER_SECONDS, resumeWithinSeconds = RESUME_WITHIN_SECONDS) {
    if (othersPresent)
      return false;
    if (stamp === null)
      return true;
    const after = stamp.uid === me ? resumeWithinSeconds : staleAfterSeconds2;
    return now - stamp.at > after * 1e3;
  }
  __name(roomWasEmpty, "roomWasEmpty");
  var FEATURE = "Alive stamp";
  async function wireAliveStamp(store, game, alivePath, aliveEverySeconds = ALIVE_EVERY_SECONDS, answers) {
    let found = readAliveStamp(await store.read(alivePath, FEATURE));
    store.watch(alivePath, (value, live) => {
      const stamp = readAliveStamp(value);
      if (live)
        answers?.stampAnswered();
      if (live && stamp?.uid === game.me())
        return;
      found = stamp && live ? { uid: stamp.uid, at: Date.now() } : stamp;
    });
    setInterval(() => {
      const me = game.me();
      if (me && game.isHost()) {
        answers?.stampSent();
        void store.write(alivePath, { uid: me, at: Date.now() }, FEATURE, () => game.isHost() && !game.watchOnly);
      }
    }, aliveEverySeconds * 1e3);
    return () => found;
  }
  __name(wireAliveStamp, "wireAliveStamp");

  // node_modules/altspacevr-kit/dist/src/net/builds.js
  var TEXT_LENGTH_LIMIT = 64;
  function isRecord(value) {
    return value !== null && typeof value === "object" && !Array.isArray(value);
  }
  __name(isRecord, "isRecord");
  var shortText = /* @__PURE__ */ __name((value) => typeof value === "string" && value.length <= TEXT_LENGTH_LIMIT ? value : "", "shortText");
  function readBuildStamp(value) {
    if (!isRecord(value))
      return null;
    const { id, builtAt, compatibility, version } = value;
    if (typeof id !== "string" || id.length === 0 || id.length > TEXT_LENGTH_LIMIT)
      return null;
    if (typeof builtAt !== "number" || !Number.isFinite(builtAt))
      return null;
    if (typeof compatibility !== "number" || !Number.isInteger(compatibility) || compatibility < 0)
      return null;
    return { id, builtAt, compatibility, version: shortText(version) };
  }
  __name(readBuildStamp, "readBuildStamp");
  function newerBuild(stamp, than) {
    if (stamp.compatibility !== than.compatibility)
      return stamp.compatibility > than.compatibility;
    if (stamp.builtAt !== than.builtAt)
      return stamp.builtAt > than.builtAt;
    return stamp.id > than.id;
  }
  __name(newerBuild, "newerBuild");
  var sameBuild = /* @__PURE__ */ __name((left, right) => !newerBuild(left, right) && !newerBuild(right, left), "sameBuild");
  function readAnnouncement(value) {
    const stamp = readBuildStamp(value);
    return stamp && isRecord(value) ? { ...stamp, watchOnly: value.watchOnly === true } : null;
  }
  __name(readAnnouncement, "readAnnouncement");
  function roomBuilds(value) {
    const builds = /* @__PURE__ */ new Map();
    if (!isRecord(value))
      return builds;
    for (const [uid, entry] of Object.entries(value)) {
      const announced = readAnnouncement(entry);
      if (announced)
        builds.set(uid, announced);
    }
    return builds;
  }
  __name(roomBuilds, "roomBuilds");
  function newestOf(builds, room) {
    let newest = null;
    for (const [uid, stamp] of builds)
      if (room.has(uid) && (newest === null || newerBuild(stamp, newest)))
        newest = stamp;
    return newest;
  }
  __name(newestOf, "newestOf");
  function hostLine(builds, room, storedCompatibility = null, vouched = null) {
    const sorted = [...room].sort();
    const ceiling = Math.max(vouched?.compatibility ?? Number.POSITIVE_INFINITY, storedCompatibility ?? 0);
    const present = sorted.flatMap((uid) => {
      const announced = builds.get(uid);
      return announced && announced.compatibility <= ceiling ? [{ uid, announced }] : [];
    });
    if (present.length === 0 && storedCompatibility === null)
      return sorted;
    const highest = Math.max(storedCompatibility ?? 0, ...present.map(({ announced }) => announced.compatibility));
    const unvouched = /* @__PURE__ */ __name((stamp) => Number(vouched !== null && newerBuild(stamp, vouched)), "unvouched");
    const order = /* @__PURE__ */ __name((left, right) => {
      if (unvouched(left) || unvouched(right))
        return unvouched(left) - unvouched(right);
      return newerBuild(left, right) ? -1 : newerBuild(right, left) ? 1 : 0;
    }, "order");
    return present.filter(({ announced }) => announced.compatibility === highest && !announced.watchOnly).sort((left, right) => order(left.announced, right.announced)).map(({ uid }) => uid);
  }
  __name(hostLine, "hostLine");
  var FEATURE2 = "Builds";
  var ANNOUNCE_RETRY_MS = 5e3;
  async function wireBuilds(store, game, { buildsPath, build, storedCompatibility = /* @__PURE__ */ __name(() => null, "storedCompatibility") }) {
    let entries = {};
    let builds = /* @__PURE__ */ new Map();
    let live = null;
    let mine = null;
    const listeners = [];
    const goneSince = /* @__PURE__ */ new Map();
    const take = /* @__PURE__ */ __name((value) => {
      entries = isRecord(value) ? { ...value } : {};
      builds = roomBuilds(entries);
    }, "take");
    let retrying = false;
    const announceAs = /* @__PURE__ */ __name(async (entry) => {
      mine = entry;
      const me = game.me();
      const path = me ? `${buildsPath}.${me}` : null;
      if (path && await store.share(path, entry, FEATURE2) || retrying || !store.shared)
        return;
      if (path && stateWriteProblem(path, entry))
        return;
      retrying = true;
      setTimeout(() => {
        retrying = false;
        if (mine)
          void announceAs(mine);
      }, ANNOUNCE_RETRY_MS);
    }, "announceAs");
    take(await store.read(buildsPath, FEATURE2));
    store.watch(buildsPath, (value) => {
      take(value);
      const me = game.me();
      if (mine && me && !sameStoredValue(entries[me], mine))
        void announceAs(mine);
      for (const listener of listeners)
        listener();
    });
    return {
      mine: build,
      announce: /* @__PURE__ */ __name(() => announceAs({ ...build, watchOnly: mine?.watchOnly ?? false }), "announce"),
      announceWatchOnly() {
        const announced = announceAs({ ...build, watchOnly: true });
        for (const listener of listeners)
          listener();
        return announced;
      },
      hostLine: /* @__PURE__ */ __name(() => hostLine(builds, game.room(), storedCompatibility(), live ?? build), "hostLine"),
      confirmLive(stamp) {
        live = stamp;
      },
      liveBuild: /* @__PURE__ */ __name(() => live, "liveBuild"),
      storedCompatibility,
      buildOf: /* @__PURE__ */ __name((uid) => builds.get(uid), "buildOf"),
      newestInRoom: /* @__PURE__ */ __name(() => newestOf(builds, game.room()), "newestInRoom"),
      async prune(reachedRoomAt) {
        const room = game.room();
        const gone = Object.keys(entries).filter((uid) => !room.has(uid));
        for (const uid of goneSince.keys())
          if (!gone.includes(uid))
            goneSince.delete(uid);
        for (const uid of gone)
          if (!goneSince.has(uid))
            goneSince.set(uid, Date.now());
        const left = new Set(gone.filter((uid) => goneSince.get(uid) <= reachedRoomAt));
        if (left.size === 0)
          return;
        await store.write(buildsPath, Object.fromEntries(Object.entries(entries).filter(([uid]) => !left.has(uid))), FEATURE2);
      },
      onChange(listener) {
        listeners.push(listener);
      }
    };
  }
  __name(wireBuilds, "wireBuilds");

  // node_modules/altspacevr-kit/dist/src/net/hostSplit.js
  var SPLIT_SETTLE_MS = 6e3;
  var HAND_BACK_MS = 12e3;
  var CROSSED_HAND_BACK_MS = 18e3;
  var RIVAL_QUIET_MS = 3e3;
  var CUT_OFF_MS = 3e3;
  var CUT_OFF_RECENT_MS = 1e4;
  var RETURN_SETTLE_MS = 1e4;
  function watchHostSplit(isHost) {
    const rivals = /* @__PURE__ */ new Map();
    let unansweredSince = null;
    let cutOffAt = Number.NEGATIVE_INFINITY;
    let reachedRoomAt = Number.NEGATIVE_INFINITY;
    let returningUntil = Number.NEGATIVE_INFINITY;
    let givenBy = null;
    let handedOverAt = Number.NEGATIVE_INFINITY;
    let giveBackAfter = HAND_BACK_MS;
    const check = /* @__PURE__ */ __name(() => {
      if (!isHost()) {
        rivals.clear();
        unansweredSince = null;
        cutOffAt = Number.NEGATIVE_INFINITY;
        returningUntil = Number.NEGATIVE_INFINITY;
        givenBy = null;
      } else if (unansweredSince !== null && Date.now() - unansweredSince >= CUT_OFF_MS)
        cutOffAt = Date.now();
    }, "check");
    return {
      check,
      cameBack() {
        returningUntil = Number.POSITIVE_INFINITY;
      },
      returningTo: /* @__PURE__ */ __name((uid) => (rivals.get(uid)?.since ?? Number.POSITIVE_INFINITY) < returningUntil, "returningTo"),
      handedOver(giver, giverHasLowerId) {
        givenBy = giver;
        giveBackAfter = giverHasLowerId ? HAND_BACK_MS : CROSSED_HAND_BACK_MS;
        handedOverAt = Date.now();
        rivals.clear();
      },
      stampSent() {
        unansweredSince ?? (unansweredSince = Date.now());
      },
      stampAnswered() {
        check();
        reachedRoomAt = unansweredSince ?? reachedRoomAt;
        unansweredSince = null;
        if (returningUntil === Number.POSITIVE_INFINITY)
          returningUntil = Date.now() + RETURN_SETTLE_MS;
      },
      reachedRoomAt: /* @__PURE__ */ __name(() => reachedRoomAt, "reachedRoomAt"),
      heard(uid) {
        check();
        if (!isHost())
          return;
        const now = Date.now();
        for (const [rival, { heardAt }] of rivals)
          if (now - heardAt >= RIVAL_QUIET_MS)
            rivals.delete(rival);
        rivals.set(uid, { since: rivals.get(uid)?.since ?? now, heardAt: now });
      },
      giveWayTo(replaced, nextInLine) {
        const now = Date.now();
        const heardFor = /* @__PURE__ */ __name((uid) => now - (rivals.get(uid)?.since ?? now), "heardFor");
        const successors = [...rivals.keys()].filter((uid) => uid !== replaced);
        const [successor] = successors;
        if (successor !== void 0 && successors.length === 1) {
          const { since } = rivals.get(successor);
          const settled = heardFor(successor) >= SPLIT_SETTLE_MS;
          if (since < returningUntil && (successor === nextInLine || settled))
            return successor;
          if (settled && cutOffAt >= since - CUT_OFF_RECENT_MS)
            return successor;
        }
        if (replaced !== null && heardFor(replaced) >= HAND_BACK_MS)
          return replaced;
        const stillHosts = givenBy !== null && (rivals.get(givenBy)?.since ?? now) < handedOverAt + RETURN_SETTLE_MS;
        return stillHosts && heardFor(givenBy) >= giveBackAfter ? givenBy : null;
      }
    };
  }
  __name(watchHostSplit, "watchHostSplit");

  // node_modules/altspacevr-kit/dist/src/net/room.js
  function chooseHost(current, room, line) {
    if (current !== null && room.has(current) && line.includes(current))
      return current;
    return line.find((uid) => room.has(uid)) ?? null;
  }
  __name(chooseHost, "chooseHost");
  function hostMissing(current, room) {
    return current === null || !room.has(current);
  }
  __name(hostMissing, "hostMissing");
  var readHost = /* @__PURE__ */ __name((value) => typeof value === "string" ? value : null, "readHost");
  var ROOM_SETTLE_MS = 5e3;
  var CLAIM_MS = 3e3;
  var LONGEST_CLAIM_BACKOFF_MS = 6e4;
  var HOST_SILENT_MS = 5e3;
  var LONGEST_DISPUTE_MS = 3e4;
  var SILENCE_CHECK_MS = 1e3;
  var STALLED_MS = 3 * SILENCE_CHECK_MS;
  var LEAVE_SETTLE_MS = 2e3;
  var LEAVE_POLL_MS = 100;
  var CHOSEN_FIRST_MS = 500;
  function waitUntilGone(leaver, room, then, waited = 0) {
    if (leaver === null || !room().has(leaver) || waited >= LEAVE_SETTLE_MS) {
      then();
      return;
    }
    setTimeout(() => waitUntilGone(leaver, room, then, waited + LEAVE_POLL_MS), LEAVE_POLL_MS);
  }
  __name(waitUntilGone, "waitUntilGone");
  function claimAfter(host, me, line) {
    if (host === null || !me || me === host)
      return null;
    const place = line.filter((uid) => uid !== host).indexOf(me);
    return place < 0 ? null : HOST_SILENT_MS + place * CLAIM_MS;
  }
  __name(claimAfter, "claimAfter");
  function noteDispute(game) {
    game.claimEpisode ?? (game.claimEpisode = { startedAt: Date.now(), activityAt: Date.now() });
    game.claimEpisode.activityAt = Date.now();
  }
  __name(noteDispute, "noteDispute");
  function claimsOn(store, game, hostPath) {
    let claimedAt = Number.NEGATIVE_INFINITY;
    let waitFrom = Number.NEGATIVE_INFINITY;
    let pending = false;
    let lostClaims = 0;
    let backOffUntil = 0;
    let challenged = null;
    let wonAt = Number.NEGATIVE_INFINITY;
    let revision = 0;
    return {
      claim() {
        const me = game.me();
        const now = Date.now();
        if (!me || game.watchOnly)
          return Number.POSITIVE_INFINITY;
        const wait = Math.max(backOffUntil, waitFrom + CLAIM_MS) - now;
        if (wait > 0)
          return wait;
        claimedAt = now;
        waitFrom = now;
        pending = true;
        if (game.host !== me)
          challenged = game.host !== null && game.room().has(game.host) ? game.host : null;
        if (challenged)
          noteDispute(game);
        const attempt = ++revision;
        void store.write(hostPath, me, "Host", () => revision === attempt && !game.watchOnly);
        return 0;
      },
      abandon() {
        pending = false;
        challenged = null;
        revision += 1;
        waitFrom = Date.now();
        claimedAt = Number.NEGATIVE_INFINITY;
      },
      pending: /* @__PURE__ */ __name(() => pending, "pending"),
      // a challenged host that answers no sooner than a silence after the claim landed was silent indeed
      challenged: /* @__PURE__ */ __name(() => pending || Date.now() - wonAt < HOST_SILENT_MS ? challenged : null, "challenged"),
      // the silent host this page claimed from, for as long as the page keeps the role
      replaced: /* @__PURE__ */ __name(() => challenged, "replaced"),
      follow(host) {
        if (pending && host === game.me())
          wonAt = Date.now();
        pending = false;
        if (host !== game.me()) {
          challenged = null;
          revision += 1;
        }
        if (host === null || host === game.me())
          return;
        const now = Date.now();
        if (now - claimedAt >= CLAIM_MS) {
          lostClaims = 0;
          return;
        }
        lostClaims += 1;
        backOffUntil = now + Math.min(LONGEST_CLAIM_BACKOFF_MS, CLAIM_MS * 2 ** (lostClaims - 1));
      }
    };
  }
  __name(claimsOn, "claimsOn");
  function silenceOf(heardAt, awakeSince, now) {
    return now - Math.max(heardAt, awakeSince);
  }
  __name(silenceOf, "silenceOf");
  async function wireRoom(scene, store, game, link, { hostPath, handoverTag = `${hostPath}:handover`, alivePath, builds, resetGame, aliveEverySeconds, staleAfterSeconds: staleAfterSeconds2, resumeWithinSeconds }) {
    const loadedAt = Date.now();
    const settled = /* @__PURE__ */ __name(() => Date.now() - loadedAt >= ROOM_SETTLE_MS, "settled");
    const { claim, follow, abandon, pending, challenged, replaced } = claimsOn(store, game, hostPath);
    const split = watchHostSplit(() => game.isHost());
    const absence = watchAbsence(() => game.room(), split.reachedRoomAt);
    let awakeSince = loadedAt;
    let checkedAt = loadedAt;
    let resumingUntil = 0;
    const deferSilence = /* @__PURE__ */ __name(() => {
      awakeSince = Date.now();
    }, "deferSilence");
    const observePause = /* @__PURE__ */ __name((now) => {
      if (now - checkedAt > STALLED_MS || store.writing())
        awakeSince = now;
    }, "observePause");
    let hostedHere = false;
    const resetIfFollowing = /* @__PURE__ */ __name(() => {
      const me = game.me();
      if (!game.watchOnly && me && builds.hostLine().includes(me))
        return resetGame();
      console.log(TEXT.room.resetLeftToNewer);
      return Promise.resolve();
    }, "resetIfFollowing");
    let claiming = false;
    const claimIfStillMissing = /* @__PURE__ */ __name((after) => {
      if (claiming)
        return;
      claiming = true;
      setTimeout(() => {
        claiming = false;
        const me = game.me();
        if (me && hostMissing(game.host, game.room()) && builds.hostLine().includes(me))
          claim();
      }, after);
    }, "claimIfStillMissing");
    let handingOver = false;
    let handingTo;
    const passHost = /* @__PURE__ */ __name(async (host, contested = false) => {
      if (!game.isHost() || handingOver)
        return;
      handingOver = true;
      handingTo = host;
      try {
        await scene.OneShot({ tag: handoverTag, host });
        if (handingTo !== void 0)
          takeHost(host, true);
        if (contested)
          store.catchUp();
        await store.write(hostPath, host, "Host", () => game.host === host);
      } catch (error) {
        handingTo = void 0;
        console.warn(TEXT.room.handoverMissed(errorCode(error)));
      } finally {
        handingOver = false;
      }
    }, "passHost");
    const handOver = /* @__PURE__ */ __name(() => {
      const me = game.me();
      const others = new Set([...game.room()].filter((uid) => uid !== me));
      return passHost(chooseHost(null, others, builds.hostLine()));
    }, "handOver");
    let waiting = false;
    const elect = /* @__PURE__ */ __name(() => {
      const settling = ROOM_SETTLE_MS - (Date.now() - loadedAt);
      if (game.host !== null && settling > 0) {
        if (!waiting) {
          waiting = true;
          setTimeout(() => {
            waiting = false;
            elect();
          }, settling);
        }
        return;
      }
      if (game.isHost() && game.watchOnly) {
        void handOver();
        return;
      }
      const chosen = chooseHost(game.host, game.room(), builds.hostLine());
      if (chosen === game.host)
        return;
      if (chosen === null) {
        if (game.isHost())
          void passHost(null);
        return;
      }
      const me = game.me();
      if (chosen === me) {
        const wait = claim();
        if (wait > 0 && wait <= CLAIM_MS)
          claimIfStillMissing(wait);
      } else if (game.isHost() && me && !builds.hostLine().includes(me))
        void handOver();
      else if (!game.isHost())
        claimIfStillMissing(CLAIM_MS + CHOSEN_FIRST_MS);
    }, "elect");
    let handoverAskedAt = Number.NEGATIVE_INFINITY;
    const takeOverForNewerBuild = /* @__PURE__ */ __name(() => {
      const me = game.me();
      const host = game.host;
      if (!me || hostedHere || !settled() || host === null || host === me)
        return;
      const line = builds.hostLine();
      if (line[0] !== me || !line.includes(host) || !link.caughtUp())
        return;
      const mine = builds.buildOf(me);
      const theirs = builds.buildOf(host);
      if (!mine || !theirs || !newerBuild(mine, theirs) || Date.now() - handoverAskedAt < CLAIM_MS)
        return;
      handoverAskedAt = Date.now();
      void scene.OneShot({ tag: handoverTag, request: true, host }).catch((error) => console.warn(TEXT.room.handoverMissed(errorCode(error))));
    }, "takeOverForNewerBuild");
    const lostRole = /* @__PURE__ */ __name((host, handedOver) => {
      const hostBuild = builds.buildOf(host);
      const newer = hostBuild !== void 0 && newerBuild(hostBuild, builds.mine);
      if (newer)
        console.log(TEXT.room.newerBuildHosts(game.nameOf(host), host));
      else if (!handedOver)
        console.warn(TEXT.room.claimLost(game.nameOf(host), host));
    }, "lostRole");
    const refused = /* @__PURE__ */ new Set();
    const nextInLine = /* @__PURE__ */ __name(() => chooseHost(null, new Set([...game.room()].filter((uid) => uid !== game.host)), builds.hostLine()), "nextInLine");
    let namedBeforeKnown = false;
    const noticeReturn = /* @__PURE__ */ __name(() => {
      if (!namedBeforeKnown || !game.me())
        return;
      namedBeforeKnown = false;
      if (game.isHost())
        split.cameBack();
    }, "noticeReturn");
    const takeHost = /* @__PURE__ */ __name((host, handedOver = false, resuming = false) => {
      if (handedOver) {
        abandon();
        delete game.claimEpisode;
        handingTo = void 0;
      }
      if (host === game.host)
        return;
      const me = game.me();
      const namedOnArrival = game.host === null && host !== null && !handedOver && !pending();
      if (host === me && game.host !== null && !handedOver && !pending())
        return;
      const now = Date.now();
      observePause(now);
      const silent = silenceOf(link.heardAt(), awakeSince, now) >= HOST_SILENT_MS;
      const woke = now < resumingUntil || now - checkedAt > HOST_SILENT_MS;
      const missing = hostMissing(game.host, game.room());
      const expected = host === null || host === nextInLine() || !settled();
      const refusedClaim = host !== null && host === challenged() && game.room().has(host);
      const mayFollow = handedOver || refusedClaim || (game.isHost() ? missing || woke || resuming && silent : (missing || silent) && expected);
      if (!mayFollow) {
        if (game.isHost() && me) {
          if (!refused.has(host))
            console.warn(TEXT.room.claimRefused(host === null ? TEXT.room.noHost : game.nameOf(host), host));
          refused.add(host);
          noteDispute(game);
          void store.write(hostPath, me, "Host", () => game.isHost() && !game.watchOnly);
        }
        return;
      }
      follow(host);
      if (host !== me)
        delete game.claimEpisode;
      if (host === me && me)
        hostedHere = true;
      if (namedOnArrival && host === me)
        split.cameBack();
      namedBeforeKnown = namedOnArrival && !me;
      const contested = game.isHost() && !handedOver;
      if (game.isHost() && host !== null)
        lostRole(host, handedOver);
      if (host !== null)
        console.log(TEXT.room.hostRuns(host === me ? TEXT.room.thisPlayer : game.nameOf(host), host));
      game.host = host;
      if (contested)
        store.catchUp();
      if (refusedClaim)
        awakeSince = now;
      resumingUntil = 0;
    }, "takeHost");
    const mayPassTo = /* @__PURE__ */ __name((uid) => {
      const candidate = builds.buildOf(uid);
      const live = builds.liveBuild();
      if (!candidate || !live || builds.hostLine()[0] !== uid)
        return false;
      return sameBuild(candidate, live) && newerBuild(candidate, builds.mine);
    }, "mayPassTo");
    const mayPassToMe = /* @__PURE__ */ __name((uid) => {
      const theirs = uid === null ? void 0 : builds.buildOf(uid);
      const live = builds.liveBuild();
      if (live && !sameBuild(builds.mine, live))
        return false;
      return !!theirs && refused.has(uid) && builds.hostLine()[0] === game.me() && newerBuild(builds.mine, theirs);
    }, "mayPassToMe");
    const gaveWay = /* @__PURE__ */ __name((rival) => {
      noticeReturn();
      split.heard(rival);
      const next = nextInLine();
      const successor = game.isHost() ? split.giveWayTo(replaced(), mayPassToMe(next) ? null : next) : null;
      if (successor === null || !game.room().has(successor) || !builds.hostLine().includes(successor))
        return false;
      if (handingOver)
        return true;
      console.warn(TEXT.room.splitEnded(game.nameOf(successor), successor));
      const onlyCameBack = split.returningTo(successor);
      void passHost(successor, true).then(() => {
        if (onlyCameBack && !game.isHost())
          hostedHere = false;
      });
      return true;
    }, "gaveWay");
    link.onHeartbeat((uid) => {
      if (game.isHost() && refused.has(uid) && game.room().has(uid) && mayPassTo(uid)) {
        void passHost(uid, true);
        return;
      }
      if (gaveWay(uid))
        return;
      if (game.claimEpisode && refused.has(uid))
        noteDispute(game);
      if (uid !== challenged() || !game.room().has(uid))
        return;
      const restoring = game.isHost() || pending();
      if (game.host === uid) {
        follow(uid);
        delete game.claimEpisode;
        deferSilence();
      } else
        takeHost(uid);
      if (restoring)
        void store.write(hostPath, uid, "Host", () => game.host === uid);
    });
    scene.On("one-shot", (event) => {
      const message = readTagged(event.detail.data, handoverTag);
      const sender = senderOf(scene, event.detail.fromId);
      if (!message || !sender)
        return;
      if (message.request === true) {
        if (game.isHost() && message.host === game.host && mayPassTo(sender.uid))
          void passHost(sender.uid);
        return;
      }
      const confirms = sender.uid === replaced() && message.host === game.me();
      if (sender.uid !== game.host && sender.uid !== challenged() && !confirms)
        return;
      if (message.host !== null && typeof message.host !== "string")
        return;
      takeHost(message.host, true);
      if (!game.isHost() || message.host === null)
        return;
      void store.write(hostPath, message.host, "Host", () => game.isHost());
      split.handedOver(sender.uid, sender.uid < message.host);
    });
    takeHost(readHost(await store.read(hostPath, "Host")));
    scene.On("space-state", (event) => {
      if (!event.detail.full || game.host === null)
        return;
      abandon();
      const now = Date.now();
      if (game.isHost() && absence.justBack())
        split.cameBack();
      if (game.isHost() && silenceOf(link.heardAt(), awakeSince, now) >= HOST_SILENT_MS)
        resumingUntil = now + CLAIM_MS;
    });
    store.watch(hostPath, (value, live) => {
      const host = readHost(value);
      takeHost(host, handingTo !== void 0 && host === handingTo, !live);
      elect();
    });
    scene.On("user-joined", () => {
      absence.notice();
      elect();
    });
    const afterLeaving = /* @__PURE__ */ __name(() => {
      absence.notice();
      if (challenged() !== null && !game.room().has(challenged()))
        abandon();
      for (const host of refused)
        if (host === null || !game.room().has(host))
          refused.delete(host);
      if (refused.size === 0)
        delete game.claimEpisode;
      elect();
    }, "afterLeaving");
    scene.On("user-left", (event) => {
      const leaver = event.detail?.uid;
      waitUntilGone(typeof leaver === "string" ? leaver : null, () => game.room(), afterLeaving);
    });
    scene.On("user-leaving", (event) => {
      const { isLastUser, waitUntil } = event.detail;
      if (isLastUser) {
        waitUntil(resetIfFollowing());
        return;
      }
      if (game.isHost())
        waitUntil(handOver());
    });
    builds.onChange(elect);
    const foundAlive = await wireAliveStamp(store, game, alivePath, aliveEverySeconds, split);
    let silenceClaimedAt = 0;
    setInterval(() => {
      const now = Date.now();
      observePause(now);
      absence.notice();
      noticeReturn();
      split.check();
      if (now - checkedAt > STALLED_MS) {
        if (game.isHost() && now - checkedAt > HOST_SILENT_MS) {
          resumingUntil = now + CLAIM_MS;
          void store.read(hostPath, "Host").then((value) => takeHost(readHost(value), false, true));
        }
        awakeSince = now;
      }
      checkedAt = now;
      const episode = game.claimEpisode;
      const quiet = episode && challenged() === null && now - episode.activityAt >= CLAIM_MS;
      if (episode && (quiet || now - episode.startedAt >= LONGEST_DISPUTE_MS))
        delete game.claimEpisode;
      if (game.isHost() && settled())
        void builds.prune(split.reachedRoomAt());
      takeOverForNewerBuild();
      const me = game.me();
      const wait = claimAfter(game.host, me, builds.hostLine());
      const silent = silenceOf(link.heardAt(), awakeSince, now);
      if (!me || wait === null || silent < wait || now - silenceClaimedAt < CLAIM_MS)
        return;
      silenceClaimedAt = now;
      const silentHost = game.host;
      void store.read(hostPath, "Host").then((value) => {
        observePause(Date.now());
        if (game.host !== silentHost || silenceOf(link.heardAt(), awakeSince, Date.now()) < wait)
          return;
        takeHost(readHost(value));
        if (game.host !== silentHost)
          return;
        if (claim() === 0)
          console.warn(TEXT.room.hostSilent(game.nameOf(silentHost), Math.round(silent / 1e3)));
      });
    }, SILENCE_CHECK_MS);
    void builds.announce();
    elect();
    setTimeout(() => {
      const me = game.me();
      const othersPresent = [...game.room()].some((uid) => uid !== me);
      const found = foundAlive();
      if (!roomWasEmpty(found, me, othersPresent, Date.now(), staleAfterSeconds2, resumeWithinSeconds))
        return;
      console.log(found ? TEXT.room.leftBehind(game.nameOf(found.uid), found.uid) : TEXT.room.neverRun);
      void resetIfFollowing();
    }, ROOM_SETTLE_MS);
    return { handOver, deferSilence };
  }
  __name(wireRoom, "wireRoom");

  // node_modules/altspacevr-kit/dist/src/net/requests.js
  var CONFIRM_WITHIN_SECONDS = 2;
  var RESENDS_TO_SAME_HOST = 2;
  var REQUESTS_PER_SECOND = 8;
  var IN_FLIGHT_MS = 1e3;
  var HOST_CHECK_MS = 500;
  var PRESS_KEPT_MS = 3e4;
  var SECOND_MS = 1e3;
  function capPerSender(game, perSecond, rememberMs, freeRepeats) {
    const senders = /* @__PURE__ */ new Map();
    const warned = /* @__PURE__ */ new Set();
    return (uid, pressId, request, now) => {
      for (const [known, kept] of senders) {
        if (now - kept.lastAt < rememberMs)
          continue;
        senders.delete(known);
        warned.delete(known);
      }
      const sender = senders.get(uid) ?? { seen: /* @__PURE__ */ new Map(), counted: [], lastAt: now };
      sender.lastAt = now;
      senders.set(uid, sender);
      for (const [press2, first] of sender.seen)
        if (now - first.at >= rememberMs)
          sender.seen.delete(press2);
      const press = typeof pressId === "string" ? pressId : null;
      const firstSeen = press === null ? void 0 : sender.seen.get(press);
      const repeat = firstSeen !== void 0 && sameStoredValue(firstSeen.request, request);
      if (repeat && firstSeen.repeats < freeRepeats) {
        firstSeen.repeats += 1;
        return true;
      }
      sender.counted = sender.counted.filter((at) => now - at < SECOND_MS);
      if (sender.counted.length < perSecond) {
        sender.counted.push(now);
        if (press !== null && !repeat)
          sender.seen.set(press, { at: now, request, repeats: 0 });
        return true;
      }
      if (!warned.has(uid)) {
        warned.add(uid);
        console.warn(TEXT.requests.tooMany(game.nameOf(uid), uid, perSecond));
      }
      return false;
    };
  }
  __name(capPerSender, "capPerSender");
  function wireRequests(scene, game, channel, { confirmWithinSeconds = CONFIRM_WITHIN_SECONDS, resendsToSameHost = RESENDS_TO_SAME_HOST, requestsPerSecond = REQUESTS_PER_SECOND, heartbeat } = {}) {
    let disposed = false;
    let handler = null;
    let pressed = [];
    const loadId = Date.now().toString(36);
    let pressCount = 0;
    let firstSends = [];
    let askedHost = game.host;
    let lastHeard = Date.now();
    let ownsHere = null;
    const asksOwnership = channel.needsAdmin === true || channel.ownership !== void 0;
    const hostPressReady = /* @__PURE__ */ __name(() => !channel.needsAdmin || ownsHere !== null, "hostPressReady");
    const hostPressFromAdmin = /* @__PURE__ */ __name(() => asksOwnership ? ownsHere ?? false : null, "hostPressFromAdmin");
    const resendHorizonMs = (confirmWithinSeconds * (resendsToSameHost + 1) + 1) * 1e3;
    const settleOwnership = /* @__PURE__ */ __name((owns) => {
      if (disposed)
        return;
      ownsHere = owns;
      if (!game.isHost())
        return;
      catchUpHost(Date.now());
      serveQueuedHere();
    }, "settleOwnership");
    const ownershipDeadline = channel.needsAdmin ? setTimeout(() => {
      console.warn(TEXT.requests.ownershipSlow(PRESS_KEPT_MS / SECOND_MS));
      settleOwnership(false);
    }, PRESS_KEPT_MS - HOST_CHECK_MS) : null;
    if (asksOwnership)
      void (channel.ownership ?? ownsWorld(scene)).then((owns) => {
        if (ownershipDeadline !== null)
          clearTimeout(ownershipDeadline);
        settleOwnership(owns);
      });
    const withinCap = capPerSender(game, requestsPerSecond, resendHorizonMs, resendsToSameHost);
    const hear = /* @__PURE__ */ __name((event) => {
      if (!game.isHost() || !handler)
        return;
      const message = readTagged(event.detail.data, channel.tag);
      const request = message ? channel.read(message) : null;
      const sender = senderOf(scene, event.detail.fromId);
      if (request && sender && withinCap(sender.uid, message?.pressId, request, Date.now()))
        handler(request, sender.uid, event.detail.fromAdmin === true);
    }, "hear");
    scene.On("one-shot", hear);
    const deliver = /* @__PURE__ */ __name((entry, host) => {
      entry.sentTo = host;
      entry.sentAt = Date.now();
      scene.OneShot({ ...entry.request, tag: channel.tag, pressId: entry.pressId }).catch((error) => console.warn(TEXT.requests.hostUnreachable(errorCode(error))));
    }, "deliver");
    const deliverPaced = /* @__PURE__ */ __name((entry, host, now) => {
      firstSends = firstSends.filter((at) => now - at < SECOND_MS);
      if (firstSends.length >= requestsPerSecond)
        return;
      firstSends.push(now);
      entry.resends = 0;
      deliver(entry, host);
    }, "deliverPaced");
    const letGo = /* @__PURE__ */ __name((keep) => {
      const dropped = pressed.filter((entry) => !keep(entry));
      pressed = pressed.filter(keep);
      for (const entry of dropped)
        channel.dropped?.(entry.request);
    }, "letGo");
    const handleHere = /* @__PURE__ */ __name((request) => {
      const me = game.me();
      if (me && handler)
        handler(request, me, hostPressFromAdmin());
    }, "handleHere");
    const stillWanted = /* @__PURE__ */ __name((now) => (entry) => !game.watchOnly && now - entry.pressedAt < PRESS_KEPT_MS && !channel.answered(entry.request), "stillWanted");
    const serveQueuedHere = /* @__PURE__ */ __name(() => {
      letGo(stillWanted(Date.now()));
      for (const entry of pressed)
        handleHere(entry.request);
      letGo(() => false);
    }, "serveQueuedHere");
    const send = /* @__PURE__ */ __name((request) => {
      if (disposed)
        return;
      if (game.watchOnly) {
        console.warn(TEXT.requests.watchOnly);
        return;
      }
      if (game.isHost() && hostPressReady()) {
        handleHere(request);
        return;
      }
      const now = Date.now();
      pressCount += 1;
      const entry = {
        request,
        pressId: `${loadId}.${pressCount}`,
        pressedAt: now,
        sentTo: null,
        sentAt: 0,
        resends: 0
      };
      letGo((kept) => now - kept.pressedAt < PRESS_KEPT_MS);
      pressed = [...pressed, entry];
      if (game.isHost())
        return;
      if (game.host === null)
        console.warn(TEXT.requests.choosingHost);
      else
        deliverPaced(entry, game.host, now);
    }, "send");
    const followHostChange = /* @__PURE__ */ __name(() => {
      const before = lastHeard - IN_FLIGHT_MS;
      letGo((entry) => entry.sentTo === null || entry.pressedAt >= before);
      for (const entry of pressed)
        entry.sentTo = null;
    }, "followHostChange");
    const catchUpHost = /* @__PURE__ */ __name((now) => {
      letGo(stillWanted(now));
      const host = game.host;
      if (host !== askedHost) {
        askedHost = host;
        followHostChange();
      } else if (host !== null)
        lastHeard = heartbeat ? heartbeat.heardAt() : now;
    }, "catchUpHost");
    const recheck = setInterval(() => {
      const now = Date.now();
      catchUpHost(now);
      const host = game.host;
      if (host === null)
        return;
      if (game.isHost()) {
        if (hostPressReady())
          serveQueuedHere();
        return;
      }
      for (const entry of pressed) {
        if (entry.sentTo !== host)
          deliverPaced(entry, host, now);
        else if (now - entry.sentAt >= confirmWithinSeconds * 1e3 && entry.resends < resendsToSameHost) {
          entry.resends += 1;
          console.log(TEXT.requests.resent(confirmWithinSeconds));
          deliver(entry, host);
        }
      }
    }, HOST_CHECK_MS);
    return {
      send,
      serve(next) {
        if (disposed)
          return;
        handler = next;
      },
      dispose() {
        disposed = true;
        handler = null;
        pressed = [];
        clearInterval(recheck);
        if (ownershipDeadline !== null)
          clearTimeout(ownershipDeadline);
        scene.Off("one-shot", hear);
      }
    };
  }
  __name(wireRequests, "wireRequests");

  // node_modules/altspacevr-kit/dist/src/net/snapshotLink.js
  var PHASE_ID_LENGTH_LIMIT = 64;
  var BEAT_CURRENT_MS = 2500;
  function readPhase(message) {
    const { phase, elapsed } = message;
    if (typeof phase !== "string" || phase.length === 0 || phase.length > PHASE_ID_LENGTH_LIMIT)
      return null;
    if (typeof elapsed !== "number" || !Number.isFinite(elapsed) || elapsed < 0)
      return null;
    return { id: phase, elapsedSeconds: elapsed };
  }
  __name(readPhase, "readPhase");
  function wireSnapshots(scene, room, channel) {
    let handler = null;
    let phase = null;
    let heardFrom = null;
    let heardSnapshot = false;
    let heard = Date.now();
    let lastHost = room.host;
    let heartbeat = null;
    scene.On("one-shot", (event) => {
      const message = readTagged(event.detail.data, channel.tag);
      if (!message)
        return;
      const sender = senderOf(scene, event.detail.fromId);
      if (!sender)
        return;
      const clock = message.beat === 1 ? readPhase(message) : null;
      const snapshot = clock ? null : channel.read(message);
      if (!clock && !snapshot)
        return;
      heartbeat?.(sender.uid);
      if (sender.uid !== room.host)
        return;
      heard = Date.now();
      heardFrom = sender.uid;
      heardSnapshot = clock === null;
      if (clock) {
        phase = { ...clock, heardAt: heard };
        return;
      }
      if (snapshot && handler)
        handler(snapshot);
    });
    return {
      onHeartbeat(next) {
        heartbeat = next;
      },
      send(packed) {
        const message = { ...packed, tag: channel.tag };
        const bytes = oneShotBytes(message);
        if (bytes > ONE_SHOT_BYTES) {
          console.warn(TEXT.snapshots.tooLarge(bytes, ONE_SHOT_BYTES));
          return;
        }
        scene.OneShot(message).catch((error) => console.warn(TEXT.snapshots.updateMissed(errorCode(error))));
      },
      beat({ id, elapsedSeconds }) {
        scene.OneShot({ tag: channel.tag, beat: 1, phase: id, elapsed: Math.round(elapsedSeconds * 100) / 100 }).catch((error) => console.warn(TEXT.snapshots.beatMissed(errorCode(error))));
      },
      onSnapshot(next) {
        handler = next;
      },
      heardPhase: /* @__PURE__ */ __name(() => phase, "heardPhase"),
      caughtUp: /* @__PURE__ */ __name(() => heardFrom !== null && heardFrom === room.host && (heardSnapshot || Date.now() - heard < BEAT_CURRENT_MS), "caughtUp"),
      heardAt() {
        if (room.host !== lastHost) {
          lastHost = room.host;
          heard = Date.now();
        }
        return heard;
      }
    };
  }
  __name(wireSnapshots, "wireSnapshots");

  // node_modules/altspacevr-kit/dist/src/features/controls/schemes.js
  var CONTROL_AXES = ["moveX", "moveY", "turn"];
  var CONTROL_BUTTONS = ["jump", "action", "exit"];
  var NEUTRAL_INTENTS = { moveX: 0, moveY: 0, turn: 0, jump: false, action: false, exit: false };
  var SHARED_BUTTONS = {
    jump: [{ button: "PRIMARY", hand: "RIGHT" }],
    action: [{ button: "TRIGGER_ACTION" }],
    exit: [{ button: "SECONDARY" }]
  };
  var APP_DESKTOP_KEYS = TEXT.controls.appDesktopKeys;
  var WALK_KEYS = /* @__PURE__ */ new Set(["W", "A", "S", "D"]);
  var SHARED_KEY_BUTTONS = { jump: ["Return"], action: ["F"], exit: ["Backspace"] };
  var NO_TRIGGERS = { moveX: null, moveY: null, turn: null };
  var STEER_KEYS = {
    moveX: { less: [], more: [] },
    moveY: { less: ["S"], more: ["W"] },
    turn: { less: ["A"], more: ["D"] }
  };
  var STEER = {
    sticks: { moveX: null, moveY: { hand: "LEFT", along: "y" }, turn: { hand: "LEFT", along: "x" } },
    triggers: NO_TRIGGERS,
    buttons: SHARED_BUTTONS,
    keyAxes: STEER_KEYS,
    keyButtons: SHARED_KEY_BUTTONS,
    deadZone: 0.15,
    stepsPerUnit: 10
  };
  var CONTROL_SCHEMES = {
    steer: STEER,
    "twin-stick": {
      ...STEER,
      sticks: { moveX: { hand: "LEFT", along: "x" }, moveY: { hand: "LEFT", along: "y" }, turn: { hand: "RIGHT", along: "x" } },
      keyAxes: {
        moveX: { less: ["A"], more: ["D"] },
        moveY: { less: ["S"], more: ["W"] },
        turn: { less: ["J"], more: ["L"] }
      }
    },
    throttle: {
      ...STEER,
      triggers: { ...NO_TRIGGERS, moveY: "LEFT" },
      buttons: { ...SHARED_BUTTONS, action: [{ button: "TRIGGER_ACTION", hand: "RIGHT" }] }
    }
  };
  var DEFAULT_CONTROL_SCHEME = "steer";
  var resolveScheme = /* @__PURE__ */ __name((scheme) => typeof scheme === "string" ? CONTROL_SCHEMES[scheme] : scheme, "resolveScheme");
  var SIDES = { LEFT: "Left", RIGHT: "Right" };
  function takenControls(scheme) {
    const taken = /* @__PURE__ */ new Set();
    for (const axis of CONTROL_AXES) {
      const stick = scheme.sticks[axis];
      const trigger = scheme.triggers[axis];
      if (stick !== null)
        taken.add(`${SIDES[stick.hand]}Thumbstick`);
      if (trigger !== null)
        taken.add(`${SIDES[trigger]}Trigger`);
    }
    for (const intent of CONTROL_BUTTONS) {
      for (const { button, hand } of scheme.buttons[intent]) {
        if (button === "THUMBSTICKCLICK") {
          if (hand !== "RIGHT")
            taken.add("LeftThumbstickClick");
          if (hand !== "LEFT")
            taken.add("RightThumbstickClick");
        }
        if (hand === "LEFT")
          continue;
        if (button === "PRIMARY")
          taken.add("RightPrimary");
        if (button === "SECONDARY")
          taken.add("RightSecondary");
      }
    }
    return [...taken];
  }
  __name(takenControls, "takenControls");
  function appKeyBindings(scheme, leftStickBlocked = false) {
    const bindings = [
      ...CONTROL_AXES.flatMap((axis) => [...scheme.keyAxes[axis].less, ...scheme.keyAxes[axis].more].map((key) => ({ key, binding: axis }))),
      ...CONTROL_BUTTONS.flatMap((button) => scheme.keyButtons[button].map((key) => ({ key, binding: button })))
    ];
    return bindings.flatMap(({ key, binding }) => {
      if (leftStickBlocked && WALK_KEYS.has(key))
        return [];
      const appUse = Object.hasOwn(APP_DESKTOP_KEYS, key) ? APP_DESKTOP_KEYS[key] : void 0;
      return appUse === void 0 ? [] : [{ key, binding, appUse }];
    });
  }
  __name(appKeyBindings, "appKeyBindings");
  function rebindControls(scheme, changes) {
    return {
      sticks: { ...scheme.sticks, ...changes.sticks },
      triggers: { ...scheme.triggers, ...changes.triggers },
      buttons: { ...scheme.buttons, ...changes.buttons },
      keyAxes: { ...scheme.keyAxes, ...changes.keyAxes },
      keyButtons: { ...scheme.keyButtons, ...changes.keyButtons },
      deadZone: changes.deadZone ?? scheme.deadZone,
      stepsPerUnit: changes.stepsPerUnit ?? scheme.stepsPerUnit
    };
  }
  __name(rebindControls, "rebindControls");

  // node_modules/altspacevr-kit/dist/src/features/controls/mapper.js
  var clamp = /* @__PURE__ */ __name((value) => Math.max(-1, Math.min(1, value)), "clamp");
  var sameIntents = /* @__PURE__ */ __name((left, right) => CONTROL_AXES.every((axis) => left[axis] === right[axis]) && CONTROL_BUTTONS.every((button) => left[button] === right[button]), "sameIntents");
  function createIntentMapper(scheme, names, leftStickBlocked = false) {
    const onAppKeys = appKeyBindings(scheme, leftStickBlocked);
    if (onAppKeys.length > 0)
      throw new Error(TEXT.controls.appKeys(onAppKeys));
    const unknown = [];
    const known = /* @__PURE__ */ __name((kind, name, value) => {
      if (value !== void 0)
        return value;
      if (!unknown.some((entry) => entry.kind === kind && entry.name === name))
        unknown.push({ kind, name });
      return null;
    }, "known");
    const handOf = /* @__PURE__ */ __name((name) => known("hand", name, names.hand(name)), "handOf");
    const keysOf = /* @__PURE__ */ __name((keyNames) => keyNames.flatMap((name) => known("key", name, names.key(name)) ?? []), "keysOf");
    const keyAxes = Object.fromEntries(CONTROL_AXES.map((axis) => [axis, { less: keysOf(scheme.keyAxes[axis].less), more: keysOf(scheme.keyAxes[axis].more) }]));
    const keyButtons = Object.fromEntries(CONTROL_BUTTONS.map((button) => [button, keysOf(scheme.keyButtons[button])]));
    const buttons = Object.fromEntries(CONTROL_BUTTONS.map((intent) => [
      intent,
      scheme.buttons[intent].flatMap((binding) => {
        const button = known("button", binding.button, names.button(binding.button));
        const hand = binding.hand === void 0 ? null : handOf(binding.hand);
        return button === null || binding.hand !== void 0 && hand === null ? [] : [{ button, hand }];
      })
    ]));
    const sticks = Object.fromEntries(CONTROL_AXES.map((axis) => {
      const stick = scheme.sticks[axis];
      const hand = stick === null ? null : handOf(stick.hand);
      return [axis, stick === null || hand === null ? null : { hand, along: stick.along }];
    }));
    const triggers = Object.fromEntries(CONTROL_AXES.map((axis) => {
      const hand = scheme.triggers[axis];
      return [axis, hand === null ? null : handOf(hand)];
    }));
    const stickAt = /* @__PURE__ */ new Map();
    const triggerAt = /* @__PURE__ */ new Map();
    const keysDown = /* @__PURE__ */ new Set();
    const buttonsDown = /* @__PURE__ */ new Set();
    let intents = { ...NEUTRAL_INTENTS };
    const stickPart = /* @__PURE__ */ __name((axis) => {
      const stick = sticks[axis];
      const value = stick === null ? 0 : stickAt.get(stick.hand)?.[stick.along] ?? 0;
      return Math.abs(value) < scheme.deadZone ? 0 : value;
    }, "stickPart");
    const keyPart = /* @__PURE__ */ __name((axis) => (keyAxes[axis].more.some((key) => keysDown.has(key)) ? 1 : 0) - (keyAxes[axis].less.some((key) => keysDown.has(key)) ? 1 : 0), "keyPart");
    const triggerPart = /* @__PURE__ */ __name((axis) => {
      const hand = triggers[axis];
      return hand === null ? 0 : triggerAt.get(hand) ?? 0;
    }, "triggerPart");
    const axisValue = /* @__PURE__ */ __name((axis) => {
      const stepped = Math.round(clamp(stickPart(axis) + triggerPart(axis) + keyPart(axis)) * scheme.stepsPerUnit);
      return stepped === 0 ? 0 : stepped / scheme.stepsPerUnit;
    }, "axisValue");
    const buttonHeld = /* @__PURE__ */ __name((intent) => keyButtons[intent].some((key) => keysDown.has(key)) || buttons[intent].some(({ button, hand }) => [...buttonsDown].some((held) => held === `${button}:${hand}` || hand === null && held.startsWith(`${button}:`))), "buttonHeld");
    const record = /* @__PURE__ */ __name((event) => {
      switch (event.kind) {
        case "stick":
          stickAt.set(event.hand, { x: event.x, y: event.y });
          return;
        case "trigger":
          triggerAt.set(event.hand, event.value);
          return;
        case "button":
          if (event.down)
            buttonsDown.add(`${event.button}:${event.side}`);
          else
            buttonsDown.delete(`${event.button}:${event.side}`);
          return;
        case "key":
          if (event.down)
            keysDown.add(event.key);
          else
            keysDown.delete(event.key);
      }
    }, "record");
    return {
      unknown,
      current: /* @__PURE__ */ __name(() => intents, "current"),
      input(event) {
        record(event);
        const next = {
          moveX: axisValue("moveX"),
          moveY: axisValue("moveY"),
          turn: axisValue("turn"),
          jump: buttonHeld("jump"),
          action: buttonHeld("action"),
          exit: buttonHeld("exit")
        };
        if (sameIntents(next, intents))
          return null;
        intents = next;
        return next;
      }
    };
  }
  __name(createIntentMapper, "createIntentMapper");

  // node_modules/altspacevr-kit/dist/src/features/controls/controls.js
  function inputNamesOf(sdk) {
    return {
      key: /* @__PURE__ */ __name((name) => sdk.KeyCode?.[name], "key"),
      button: /* @__PURE__ */ __name((name) => sdk.ButtonType?.[name], "button"),
      hand: /* @__PURE__ */ __name((name) => sdk.HandSide?.[name], "hand")
    };
  }
  __name(inputNamesOf, "inputNamesOf");
  var missingInputNames = /* @__PURE__ */ __name((sdk) => CAPABILITIES.inputNames.filter((path) => {
    const [owner = "", member = ""] = path.split(".");
    return Reflect.get(Reflect.get(sdk, owner) ?? {}, member) === void 0;
  }), "missingInputNames");
  function appInputNames() {
    const missing = missingInputNames(BS);
    if (missing.length > 0)
      console.warn(TEXT.capabilities.missing("inputNames", missing, TEXT.capabilities.without.inputNames));
    return { names: inputNamesOf(BS), warned: missing.length > 0 };
  }
  __name(appInputNames, "appInputNames");
  function watchControls(scene, { scheme = DEFAULT_CONTROL_SCHEME, onChange, names, devices = "all", leftStickBlocked = false }) {
    const app = names ? { names, warned: false } : appInputNames();
    const mapper = createIntentMapper(resolveScheme(scheme), app.names, leftStickBlocked);
    if (!app.warned)
      for (const { kind, name } of mapper.unknown)
        console.warn(TEXT.controls.unknownName(kind, name));
    const feed = /* @__PURE__ */ __name((event) => {
      const changed = mapper.input(event);
      if (changed)
        onChange(changed);
    }, "feed");
    const handlers = {
      "key-press": /* @__PURE__ */ __name((event) => feed({ kind: "key", key: event.detail.key, down: true }), "key-press"),
      "key-release": /* @__PURE__ */ __name((event) => feed({ kind: "key", key: event.detail.key, down: false }), "key-release"),
      "button-pressed": /* @__PURE__ */ __name((event) => feed({ kind: "button", ...event.detail, down: true }), "button-pressed"),
      "button-released": /* @__PURE__ */ __name((event) => feed({ kind: "button", ...event.detail, down: false }), "button-released"),
      "controller-axis-update": /* @__PURE__ */ __name((event) => feed({ kind: "stick", ...event.detail }), "controller-axis-update"),
      "trigger-axis-update": /* @__PURE__ */ __name((event) => feed({ kind: "trigger", ...event.detail }), "trigger-axis-update")
    };
    scene.On("key-press", handlers["key-press"]);
    scene.On("key-release", handlers["key-release"]);
    if (devices === "all") {
      scene.On("button-pressed", handlers["button-pressed"]);
      scene.On("button-released", handlers["button-released"]);
      scene.On("controller-axis-update", handlers["controller-axis-update"]);
      scene.On("trigger-axis-update", handlers["trigger-axis-update"]);
    }
    return {
      current: mapper.current,
      dispose() {
        for (const [event, handler] of Object.entries(handlers))
          scene.Off(event, handler);
      }
    };
  }
  __name(watchControls, "watchControls");

  // node_modules/altspacevr-kit/dist/src/features/controls/wheel.js
  var withWheel = /* @__PURE__ */ __name((intents, wheelTurn) => wheelTurn === null ? intents : { ...intents, turn: wheelTurn }, "withWheel");

  // node_modules/altspacevr-kit/dist/src/features/mounts/record.js
  var WANTS = ["ride", "leave"];
  var RIDER_LENGTH_LIMIT = 128;
  var freeMount = /* @__PURE__ */ __name((ride = 0) => ({ ride, rider: null }), "freeMount");
  function readMountRecord(value) {
    if (value === null || typeof value !== "object")
      return null;
    const { ride, rider } = value;
    if (!isCount(ride))
      return null;
    if (rider === void 0 || rider === null)
      return freeMount(ride);
    return typeof rider === "string" && rider.length > 0 && rider.length <= RIDER_LENGTH_LIMIT ? { ride, rider } : null;
  }
  __name(readMountRecord, "readMountRecord");
  function readMountRequest(message, mounts) {
    const { mount, want, ride } = message;
    if (!isCount(mount) || mount >= mounts || !WANTS.includes(want) || !isCount(ride))
      return null;
    return { mount, want, ride };
  }
  __name(readMountRequest, "readMountRequest");
  function mountAnswered(request, record, { me, ridesAnother, riderPresent }) {
    if (request.want === "leave")
      return record.ride !== request.ride || record.rider !== me;
    return ridesAnother || record.ride >= request.ride || record.rider !== null && record.rider !== me && riderPresent;
  }
  __name(mountAnswered, "mountAnswered");

  // node_modules/altspacevr-kit/dist/src/features/mounts/host.js
  var MOUNT_TIMING = {
    beatSeconds: 5,
    silentReleaseAfterSeconds: 20,
    homeAfterSeconds: 90,
    resendSeconds: 10
  };
  var SECOND_MS2 = 1e3;
  function servedMount(record, request, by, ridesAnother) {
    if (request.want === "leave")
      return record.rider === by && request.ride === record.ride ? freeMount(record.ride) : null;
    if (record.rider !== null || ridesAnother || request.ride !== record.ride + 1)
      return null;
    return { ride: request.ride, rider: by };
  }
  __name(servedMount, "servedMount");
  function releaseDue(record, facts, timing) {
    if (record.rider === null)
      return false;
    return !facts.present || facts.silentMs >= timing.silentReleaseAfterSeconds * SECOND_MS2;
  }
  __name(releaseDue, "releaseDue");
  function homeDue(record, facts, timing) {
    if (record.rider !== null || record.ride === 0 || facts.sentHomeAfter === record.ride)
      return false;
    return facts.freeForMs >= timing.homeAfterSeconds * SECOND_MS2;
  }
  __name(homeDue, "homeDue");

  // node_modules/altspacevr-kit/dist/src/features/mounts/intentLink.js
  var DRIVE_INTENTS = ["moveX", "moveY", "turn", "jump", "action"];
  var INTENT_SENDS_PER_SECOND = 10;
  var sentValue = /* @__PURE__ */ __name((intents, intent) => {
    const value = intents[intent];
    return typeof value === "number" ? value : value ? 1 : 0;
  }, "sentValue");
  function linkIntents(send, sendsPerSecond = INTENT_SENDS_PER_SECOND) {
    const spacingMs = 1e3 / sendsPerSecond;
    const fields = new Map(DRIVE_INTENTS.map((intent) => [
      intent,
      { sent: 0, wanted: 0, sentAt: Number.NEGATIVE_INFINITY, timer: null }
    ]));
    const flush = /* @__PURE__ */ __name((intent) => {
      const field = fields.get(intent);
      field.timer = null;
      if (field.wanted === field.sent)
        return;
      const now = Date.now();
      const waitMs = field.sentAt + spacingMs - now;
      if (waitMs > 0) {
        field.timer = setTimeout(() => flush(intent), waitMs);
        return;
      }
      field.sent = field.wanted;
      field.sentAt = now;
      send(intent, field.wanted);
    }, "flush");
    const cancel = /* @__PURE__ */ __name(() => {
      for (const field of fields.values())
        if (field.timer !== null)
          clearTimeout(field.timer);
    }, "cancel");
    return {
      set(intents) {
        for (const intent of DRIVE_INTENTS) {
          const field = fields.get(intent);
          field.wanted = sentValue(intents, intent);
          if (field.timer === null)
            flush(intent);
        }
      },
      reset() {
        cancel();
        for (const [intent, field] of fields) {
          field.timer = null;
          field.sent = sentValue(NEUTRAL_INTENTS, intent);
          field.wanted = field.sent;
        }
      },
      dispose: cancel
    };
  }
  __name(linkIntents, "linkIntents");

  // node_modules/altspacevr-kit/dist/src/features/mounts/mounts.js
  var RIDER_LEFT = "left";
  var FEATURE3 = "Mount";
  var CHECK_MS = 1e3;
  var CLAIM_EVERY_MS = 1e3;
  var SIT_SETTLE_MS = 2e3;
  var SEAT_REACH_METRES = 1.5;
  var RESTORE_WAIT_MS = 2e3;
  var HOST_SETTLE_MS = ROOM_SETTLE_MS + 2 * CLAIM_MS;
  var distance = /* @__PURE__ */ __name((from, to) => Math.hypot(from.x - to.x, from.y - to.y, from.z - to.z), "distance");
  async function wireMounts(scene, store, room, options) {
    const timing = { ...MOUNT_TIMING, ...options.timing };
    const sendsPerSecond = options.sendsPerSecond ?? INTENT_SENDS_PER_SECOND;
    if (!(Number.isFinite(sendsPerSecond) && sendsPerSecond > 0))
      throw new Error(TEXT.mounts.badSendsPerSecond(sendsPerSecond));
    if (Array.isArray(options.scheme))
      throw new Error(TEXT.mounts.oneScheme(options.scheme.length));
    const bodies = options.bodies ?? options.graphs.map(() => null);
    if (bodies.length !== options.graphs.length)
      throw new Error(TEXT.mounts.bodiesPerGraph(bodies.length, options.graphs.length));
    const scheme = options.scheme ?? DEFAULT_CONTROL_SCHEME;
    const blocking = options.blockWhileRiding ?? true;
    const blockers = takenControls(resolveScheme(scheme)).filter((control) => !control.endsWith("Trigger")).map((control) => `SetBlock${control}`);
    const app = scene;
    const mounts = [...options.graphs.keys()];
    const records = mounts.map(() => freeMount());
    const bootedAt = Date.now();
    const heardAt = mounts.map(() => bootedAt);
    const freeSince = mounts.map(() => bootedAt);
    const sentHomeAfter = mounts.map(() => null);
    let riding = null;
    let unseated = Promise.resolve();
    const ridingListeners = /* @__PURE__ */ new Set();
    let asked = null;
    const cancelledAsks = /* @__PURE__ */ new Map();
    let exitHeld = false;
    let controls = NEUTRAL_INTENTS;
    let heldTurn = null;
    let doubtedAt = null;
    let dropped = null;
    const tenure = hostTenure(room);
    let blockWarned = false;
    let hostlessWarned = false;
    let disposed = false;
    const send = /* @__PURE__ */ __name(() => {
      if (riding)
        link.set(withWheel(controls, heldTurn));
    }, "send");
    const steer = /* @__PURE__ */ __name((intents) => {
      const exitPressed = intents.exit && !exitHeld;
      exitHeld = intents.exit;
      controls = intents;
      if (exitPressed && riding) {
        leave(getOff());
        return;
      }
      send();
    }, "steer");
    const leftStickBlocked = blocking && blockers.includes("SetBlockLeftThumbstick");
    const keyboard = watchControls(scene, { scheme, devices: "keyboard", onChange: steer, leftStickBlocked });
    const tell = /* @__PURE__ */ __name((mount, message, value) => app.SendToVisualScripting(`${options.graphs[mount]}:${message}`, value), "tell");
    const zeroIntents = /* @__PURE__ */ __name((mount) => {
      for (const intent of DRIVE_INTENTS)
        void tell(mount, intent, 0);
    }, "zeroIntents");
    const mayRide = /* @__PURE__ */ __name((mount, uid) => uid !== void 0 && (options.mayRide?.(mount, uid) ?? true), "mayRide");
    const link = linkIntents((intent, value) => {
      if (riding)
        void tell(riding.mount, intent, value);
    }, sendsPerSecond);
    const block = /* @__PURE__ */ __name((blocked) => {
      if (!blocking)
        return;
      const missing = blockers.filter((setter) => typeof app[setter] !== "function");
      if (missing.length > 0 && !blockWarned) {
        blockWarned = true;
        const members = missing.map((setter) => `Scene#${setter}`);
        console.warn(TEXT.capabilities.missing("inputBlocking", members, TEXT.capabilities.without.inputBlocking));
      }
      for (const setter of blockers)
        void app[setter]?.(blocked);
    }, "block");
    const fromPredecessor = /* @__PURE__ */ __name((mount, value) => {
      if (!tenure.justTookOver())
        return false;
      const record = readMountRecord(value);
      const own = records[mount];
      return record !== null && (record.ride > own.ride || record.rider === null && record.ride === own.ride);
    }, "fromPredecessor");
    const keys = mounts.map((mount) => ({
      path: `${options.path}.${mount}`,
      feature: FEATURE3,
      current: /* @__PURE__ */ __name(() => records[mount], "current"),
      adopts: /* @__PURE__ */ __name((value) => fromPredecessor(mount, value), "adopts")
    }));
    const owned = guardOwned(store, room, keys);
    const ridesAnother = /* @__PURE__ */ __name((uid, mount) => records.some((record, index) => index !== mount && record.rider !== null && record.rider === uid), "ridesAnother");
    const askerFacts = /* @__PURE__ */ __name((mount) => {
      const { rider } = records[mount];
      return {
        me: room.me(),
        // the room's record still seats a rider who has just got off, so this page's own ride decides
        ridesAnother: riding !== null && riding.mount !== mount,
        riderPresent: rider !== null && room.room().has(rider)
      };
    }, "askerFacts");
    const endAsk = /* @__PURE__ */ __name((request) => {
      if (request !== asked)
        return;
      asked = null;
      console.log(TEXT.mounts.neverLetOn(request.mount));
    }, "endAsk");
    const requests = wireRequests(scene, room, {
      tag: `${options.tag}:ask`,
      read: /* @__PURE__ */ __name((message) => readMountRequest(message, mounts.length), "read"),
      // a ride asked for again replaces the earlier press, which then needs sending no more
      answered: /* @__PURE__ */ __name((request) => request.want === "ride" && request !== asked || mountAnswered(request, records[request.mount], askerFacts(request.mount)), "answered"),
      // a ride the host turned down changes no record, so the ask ends when its press leaves the queue unanswered; the host's own ends as it serves it
      dropped: /* @__PURE__ */ __name((request) => {
        if (!room.isHost())
          endAsk(request);
      }, "dropped")
    });
    const beat = /* @__PURE__ */ __name(() => {
      if (!riding)
        return;
      heardAt[riding.mount] = Date.now();
      void app.OneShot({ tag: `${options.tag}:beat`, mount: riding.mount, ride: riding.ride });
    }, "beat");
    const ask = /* @__PURE__ */ __name((mount, ride) => {
      asked = { mount, want: "ride", ride };
      requests.send(asked);
    }, "ask");
    const getOn = /* @__PURE__ */ __name((mount, ride) => {
      riding = { mount, ride, since: Date.now(), seatedAt: null };
      asked = null;
      doubtedAt = null;
      dropped = null;
      link.reset();
      zeroIntents(mount);
      void tell(mount, "ride", 1);
      block(true);
      beat();
      for (const listener of ridingListeners)
        listener(mount);
    }, "getOn");
    const getOff = /* @__PURE__ */ __name(() => {
      const was = riding;
      if (!was)
        return null;
      riding = null;
      doubtedAt = null;
      link.reset();
      unseated = tell(was.mount, "ride", 0);
      zeroIntents(was.mount);
      block(false);
      for (const listener of ridingListeners)
        listener(null);
      return was;
    }, "getOff");
    const leave = /* @__PURE__ */ __name((was) => {
      if (was)
        requests.send({ mount: was.mount, want: "leave", ride: was.ride });
    }, "leave");
    const letGoFromBefore = /* @__PURE__ */ __name((mount, ride) => {
      console.log(TEXT.mounts.notAsked(mount));
      unseated = tell(mount, "ride", 0);
      zeroIntents(mount);
      requests.send({ mount, want: "leave", ride });
    }, "letGoFromBefore");
    const followOwnRide = /* @__PURE__ */ __name((record, ride, source, now) => {
      if (record.rider === room.me() && record.ride === ride.ride)
        doubtedAt = null;
      else if (source === "room")
        doubtedAt ?? (doubtedAt = now);
      else
        getOff();
    }, "followOwnRide");
    const followAsk = /* @__PURE__ */ __name((mount, record, previous, request) => {
      const me = room.me();
      if (record.rider === me && record.ride === request.ride)
        getOn(mount, record.ride);
      else if (record.ride >= request.ride || record.rider !== null && record.rider !== me && room.room().has(record.rider))
        asked = null;
      else if (record.rider === null && previous.rider !== null)
        ask(mount, request.ride);
    }, "followAsk");
    const followUnasked = /* @__PURE__ */ __name((mount, ride, source) => {
      if (cancelledAsks.get(mount) === ride) {
        cancelledAsks.delete(mount);
        requests.send({ mount, want: "leave", ride });
      } else if (dropped?.mount === mount && dropped.ride === ride)
        getOn(mount, ride);
      else if (source === "boot")
        letGoFromBefore(mount, ride);
    }, "followUnasked");
    const sync = /* @__PURE__ */ __name((mount, previous, source) => {
      if (disposed)
        return;
      const record = records[mount];
      const now = Date.now();
      if (record.rider !== previous.rider || record.ride !== previous.ride) {
        heardAt[mount] = now;
        if (record.rider === null)
          freeSince[mount] = now;
      }
      if (dropped?.mount === mount && record.ride !== dropped.ride)
        dropped = null;
      if (record.ride > (cancelledAsks.get(mount) ?? Number.POSITIVE_INFINITY))
        cancelledAsks.delete(mount);
      if (riding?.mount === mount)
        followOwnRide(record, riding, source, now);
      if (asked?.mount === mount)
        followAsk(mount, record, previous, asked);
      if (record.rider === room.me() && riding?.mount !== mount)
        followUnasked(mount, record.ride, source);
    }, "sync");
    const settleDoubt = /* @__PURE__ */ __name((now) => {
      if (!riding || doubtedAt === null || now - doubtedAt < RESTORE_WAIT_MS)
        return;
      dropped = { mount: riding.mount, ride: riding.ride };
      getOff();
    }, "settleDoubt");
    const apply = /* @__PURE__ */ __name((mount, next) => {
      const previous = records[mount];
      records[mount] = next;
      sync(mount, previous, "host");
      return owned.writeLanded(keys[mount], next);
    }, "apply");
    block(false);
    for (const mount of mounts) {
      const path = keys[mount].path;
      records[mount] = readMountRecord(await store.read(path, FEATURE3)) ?? freeMount();
      sync(mount, freeMount(), "boot");
      store.watch(path, (value) => {
        if (disposed)
          return;
        const adopted = room.isHost() && fromPredecessor(mount, value);
        if (room.isHost() && !adopted)
          return;
        const previous = records[mount];
        records[mount] = readMountRecord(value) ?? freeMount();
        sync(mount, previous, adopted ? "host" : "room");
      });
    }
    requests.serve((request, by) => {
      if (disposed)
        return;
      if (resetting && request.want === "ride") {
        console.log(TEXT.mounts.resetting(request.mount));
        if (by === room.me())
          endAsk(request);
        return;
      }
      if (request.want === "ride" && !mayRide(request.mount, by)) {
        console.log(TEXT.mounts.notTheirs(request.mount, room.nameOf(by)));
        if (by === room.me())
          endAsk(request);
        return;
      }
      const next = servedMount(records[request.mount], request, by, ridesAnother(by, request.mount));
      if (next === null) {
        console.log(TEXT.mounts.turnedDown(request.want, request.mount, room.nameOf(by)));
        return;
      }
      void apply(request.mount, next);
    });
    const hearBeat = /* @__PURE__ */ __name((event) => {
      const message = readTagged(event.detail.data, `${options.tag}:beat`);
      const sender = senderOf(scene, event.detail.fromId);
      if (!message || !sender)
        return;
      const record = records[message.mount];
      if (record && record.rider === sender.uid && record.ride === message.ride)
        heardAt[message.mount] = Date.now();
    }, "hearBeat");
    app.On("one-shot", hearBeat);
    const leftSeat = bodies.map((body, mount) => {
      const heard = /* @__PURE__ */ __name((event) => {
        if (event.detail !== `${options.graphs[mount]}:${RIDER_LEFT}` || riding?.mount !== mount)
          return;
        console.log(TEXT.mounts.leftSeat(mount));
        leave(getOff());
      }, "heard");
      body?.On("browser-message", heard);
      return { body, heard };
    });
    const movedOff = /* @__PURE__ */ __name((event) => {
      if (!riding)
        return;
      const landed = event.detail.position;
      if (Date.now() - riding.since < SIT_SETTLE_MS) {
        if (riding.seatedAt === null) {
          riding.seatedAt = landed;
          return;
        }
        if (distance(landed, riding.seatedAt) <= SEAT_REACH_METRES)
          return;
      }
      console.log(TEXT.mounts.movedOff(riding.mount));
      leave(getOff());
    }, "movedOff");
    app.On("player-teleported", movedOff);
    const tend = /* @__PURE__ */ __name((now) => {
      for (const mount of mounts) {
        const record = records[mount];
        const facts = { present: record.rider !== null && room.room().has(record.rider), silentMs: now - heardAt[mount] };
        if (releaseDue(record, facts, timing)) {
          console.log(TEXT.mounts.released(mount, room.nameOf(record.rider)));
          void apply(mount, freeMount(record.ride));
          continue;
        }
        if (!homeDue(record, { freeForMs: now - freeSince[mount], sentHomeAfter: sentHomeAfter[mount] }, timing))
          continue;
        sentHomeAfter[mount] = record.ride;
        console.log(TEXT.mounts.sentHome(mount, timing.homeAfterSeconds));
        void tell(mount, "home", 1);
      }
    }, "tend");
    let resentAt = bootedAt;
    let resetting = null;
    const resend = /* @__PURE__ */ __name((now) => {
      if (resetting || tenure.justTookOver() || now - resentAt < timing.resendSeconds * 1e3)
        return;
      resentAt = now;
      for (const mount of mounts)
        void owned.write(keys[mount], records[mount]);
    }, "resend");
    const checkTimer = setInterval(() => {
      const now = Date.now();
      tenure.mark();
      settleDoubt(now);
      if (!room.isHost())
        return;
      tend(now);
      resend(now);
    }, CHECK_MS);
    const beatTimer = setInterval(beat, timing.beatSeconds * 1e3);
    const claimTimer = setInterval(() => {
      if (riding)
        void tell(riding.mount, "claim", 1);
    }, CLAIM_EVERY_MS);
    const freed = /* @__PURE__ */ __name(async (mount) => await apply(mount, freeMount(records[mount].ride)) || owned.writeLanded(keys[mount], records[mount]), "freed");
    const hostSettles = /* @__PURE__ */ __name(async () => {
      const until = Date.now() + HOST_SETTLE_MS;
      while (room.host === null || !room.room().has(room.host)) {
        if (Date.now() >= until)
          return false;
        await new Promise((resolve) => setTimeout(resolve, CHECK_MS));
      }
      return true;
    }, "hostSettles");
    const release = /* @__PURE__ */ __name(async () => {
      if (!await hostSettles())
        return null;
      if (!room.isHost())
        return mounts.map(() => true);
      return Promise.all(mounts.map(freed));
    }, "release");
    const resetVisit = /* @__PURE__ */ __name(async () => {
      console.log(TEXT.mounts.newVisit(mounts.length));
      leave(getOff());
      if (asked)
        cancelledAsks.set(asked.mount, asked.ride);
      asked = null;
      dropped = null;
      const sentHome = mounts.map((mount) => unseated.then(() => tell(mount, "home", 1)));
      const [landed] = await Promise.all([release(), Promise.all(sentHome)]);
      if (landed === null) {
        if (!hostlessWarned)
          console.warn(TEXT.mounts.resetHostless(HOST_SETTLE_MS / 1e3));
        hostlessWarned = true;
        return false;
      }
      const unwritten = mounts.filter((mount) => landed[mount] === false);
      if (unwritten.length === 0)
        return true;
      console.warn(TEXT.mounts.resetUnwritten(unwritten));
      return false;
    }, "resetVisit");
    return {
      ride(mount) {
        if (resetting) {
          console.log(TEXT.mounts.resetting(mount));
          return;
        }
        const record = records[mount];
        if (riding) {
          console.log(TEXT.mounts.ridesAnother(mount, riding.mount));
          return;
        }
        if (record.rider !== null && room.room().has(record.rider)) {
          console.log(TEXT.mounts.taken(mount, room.nameOf(record.rider)));
          return;
        }
        if (!mayRide(mount, room.me())) {
          console.log(TEXT.mounts.notYours(mount));
          return;
        }
        if (asked && asked.mount !== mount)
          cancelledAsks.set(asked.mount, asked.ride);
        cancelledAsks.delete(mount);
        ask(mount, record.ride + 1);
      },
      dismount() {
        leave(getOff());
      },
      steer,
      holdTurn(turn) {
        if (turn === heldTurn)
          return;
        heldTurn = turn;
        send();
      },
      view(mount) {
        const record = records[mount];
        return {
          mount,
          ride: record.ride,
          rider: record.rider,
          riderName: record.rider === null ? null : room.nameOf(record.rider),
          mine: riding?.mount === mount,
          asking: asked?.mount === mount
        };
      },
      riding: /* @__PURE__ */ __name(() => riding?.mount ?? null, "riding"),
      onRidingChange(listener) {
        ridingListeners.add(listener);
        return () => ridingListeners.delete(listener);
      },
      newVisit() {
        if (disposed)
          return Promise.resolve(true);
        resetting ?? (resetting = resetVisit().finally(() => {
          resetting = null;
        }));
        return resetting;
      },
      dispose() {
        leave(getOff());
        asked = null;
        disposed = true;
        clearInterval(checkTimer);
        clearInterval(beatTimer);
        clearInterval(claimTimer);
        link.dispose();
        keyboard.dispose();
        owned.dispose();
        for (const { body, heard } of leftSeat)
          body?.Off("browser-message", heard);
        app.Off("one-shot", hearBeat);
        app.Off("player-teleported", movedOff);
      }
    };
  }
  __name(wireMounts, "wireMounts");

  // src/sceneArrival.ts
  var LONGEST_WAIT_MS = 6e4;
  var FIRST_PAUSE_MS = 100;
  var LONGEST_PAUSE_MS = 1e3;
  var PAUSE_GROWTH = 1.3;
  var pause2 = /* @__PURE__ */ __name((milliseconds) => new Promise((resolve) => setTimeout(resolve, milliseconds)), "pause");
  function notYetHere(scene, names) {
    const here = new Set(Object.values(scene.objects ?? {}).map((object) => object?.name));
    return names.filter((name) => !here.has(name));
  }
  __name(notYetHere, "notYetHere");
  async function waitForObjects(scene, names, purpose, wait = pause2) {
    let missing = notYetHere(scene, names);
    let waited = 0;
    let next = FIRST_PAUSE_MS;
    while (missing.length > 0 && waited < LONGEST_WAIT_MS) {
      await wait(next);
      waited += next;
      next = Math.min(LONGEST_PAUSE_MS, next * PAUSE_GROWTH);
      missing = notYetHere(scene, names);
    }
    if (missing.length > 0)
      console.error(
        `[test-field] ${missing.length} of ${names.length} objects for ${purpose} did not arrive within ${LONGEST_WAIT_MS / 1e3} seconds (${missing.join(", ")}), so they won't work. The connection may be slow, or the scene and the page come from different uploads. Leave the world and enter it again.`
      );
    else if (waited > 0) console.log(`[test-field] The objects for ${purpose} are here after ${(waited / 1e3).toFixed(1)} s`);
  }
  __name(waitForObjects, "waitForObjects");

  // src/vehicles.ts
  var CARTS = ["HillCart", "HillCart2", "HillCart3", "HillCart4"];
  var MOUNTS = ["HillCart", "Boat", "HillCart2", "HillCart3", "HillCart4"];

  // src/games.ts
  var GAMES = [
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
    "walls"
  ];
  var AT_REST = { state: "S1000", best: "0" };
  var MARKS_AT_REST = ["dive", "golf"].flatMap(
    (game) => [0, 1, 2].map((mark) => [`game.${game}.mark${mark}`, "0"])
  );
  var POTATO_AT_REST = [
    ["game.potato.pass", "1000"],
    ["game.potato.by", "-"],
    ["game.potato.name", "-"]
  ];
  var RESETS_AT_REST = ["wreck", "potato", "torch"].map((game) => [`game.${game}.reset`, "0"]);
  var WRECK_AT_REST = [
    ["game.wreck.push", "0"],
    ["game.wreck.grab", "0"]
  ];
  var HUM_AT_REST = [["game.hum.by", "-"]];
  var TORCH_AT_REST = [0, 1, 2].map((wheel) => [`game.torch.wheel${wheel}`, "0"]);
  var FLOORS_AT_REST = [
    ["game.floors.state", AT_REST.state],
    ["game.floors.bestA", "1000000-"],
    ["game.floors.bestB", "1000000-"]
  ];
  var TRIALS_AT_REST = [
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
    ...["lamps", "horn"].flatMap((part) => CARTS.map((cart) => [`try.${part}.${cart}`, "0"]))
  ];
  var RESIZABLE_THINGS = 32;
  var SIZES_AT_REST = Array.from({ length: RESIZABLE_THINGS }, (_, thing) => [
    `try.resizer.thing${thing}`,
    "100"
  ]);
  var CARRIED_AT_ONCE = 6;
  var CARRIED_AT_REST = Array.from({ length: CARRIED_AT_ONCE }, (_, slot) => [
    `try.carry.slot${slot}`,
    "0"
  ]);
  var isRound = /* @__PURE__ */ __name(([path]) => path.endsWith(".state"), "isRound");
  var wallsAtRest = /* @__PURE__ */ __name((builtAt) => [["game.walls.built", String(builtAt)]], "wallsAtRest");
  function gamesAtRest(builtAt) {
    const games = GAMES.flatMap(
      (game) => Object.entries(AT_REST).map(([key, value]) => [`game.${game}.${key}`, value])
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
      ...CARRIED_AT_REST
    ];
    return [...values.filter(isRound), ...values.filter((value) => !isRound(value))];
  }
  __name(gamesAtRest, "gamesAtRest");
  var WRITES_AT_ONCE = 8;
  var PAUSE_MS = 100;
  var HOUR_MS = 36e5;
  async function resetGames(store, wait = pause2, builtAt = Date.now() % HOUR_MS) {
    const values = gamesAtRest(builtAt);
    for (let from = 0; from < values.length; from += WRITES_AT_ONCE) {
      if (from > 0) await wait(PAUSE_MS);
      await Promise.all(values.slice(from, from + WRITES_AT_ONCE).map(([path, value]) => store.write(path, value, "games")));
    }
  }
  __name(resetGames, "resetGames");

  // src/buildStamp.ts
  var buildStamp = /* @__PURE__ */ __name(() => define_BUILD_STAMP_default, "buildStamp");

  // src/fieldRoom.ts
  var HEARTBEAT_MS = 1e3;
  var UNNAMED = "Someone";
  function nameAmong(users, uid) {
    return users.find((user) => user.uid === uid)?.name || UNNAMED;
  }
  __name(nameAmong, "nameAmong");
  function fieldRoom(scene, store) {
    const present = /* @__PURE__ */ __name(() => Object.values(scene.users).flatMap((user) => user?.uid ? [user] : []), "present");
    const room = {
      host: null,
      watchOnly: !store.shared,
      me: /* @__PURE__ */ __name(() => localPlayer(scene)?.uid, "me"),
      isHost: /* @__PURE__ */ __name(() => !room.watchOnly && room.host !== null && room.host === room.me(), "isHost"),
      room: /* @__PURE__ */ __name(() => new Set(present().map((user) => user.uid)), "room"),
      nameOf: /* @__PURE__ */ __name((uid) => nameAmong(present(), uid), "nameOf")
    };
    async function join(resetGame) {
      const builds = await wireBuilds(store, room, { buildsPath: "field.builds", build: buildStamp() });
      const heartbeat = wireSnapshots(scene, room, { tag: "field-host", read: /* @__PURE__ */ __name(() => null, "read") });
      await wireRoom(scene, store, room, heartbeat, {
        hostPath: "field.host",
        alivePath: "field.alive",
        builds,
        resetGame
      });
      await builds.announce();
      setInterval(() => {
        if (room.isHost()) heartbeat.beat({ id: "field", elapsedSeconds: 0 });
      }, HEARTBEAT_MS);
    }
    __name(join, "join");
    return { room, join };
  }
  __name(fieldRoom, "fieldRoom");

  // src/rideKeys.ts
  var PRESSES = { Mouse0: "Ride:horn", Alpha2: "Ride:lights" };
  var RELEASES = { Mouse0: "Ride:hornOff" };
  function wireRideKeys(scene, keyCodes, isRiding) {
    const byCode = /* @__PURE__ */ __name((messages) => new Map(Object.entries(messages).map(([key, message]) => [keyCodes[key], message])), "byCode");
    const presses = byCode(PRESSES);
    const releases = byCode(RELEASES);
    const down = /* @__PURE__ */ new Set();
    const send = /* @__PURE__ */ __name((message) => {
      if (message !== void 0) void scene.SendToVisualScripting(message, "1");
    }, "send");
    scene.On("key-press", ({ detail }) => {
      if (!presses.has(detail.key) || !isRiding()) return;
      down.add(detail.key);
      send(presses.get(detail.key));
    });
    scene.On("key-release", ({ detail }) => {
      if (down.delete(detail.key)) send(releases.get(detail.key));
    });
  }
  __name(wireRideKeys, "wireRideKeys");

  // src/mounts.ts
  var SEATS = MOUNTS.map((mount) => `${mount}Ride`);
  var HOME_AFTER_SECONDS = 300;
  var LABEL_MS = 300;
  var LONGEST_NAME = 20;
  var RIDE_KEYS = {
    RideFaster: "LeftShift",
    RideFasterRight: "RightShift",
    RideBrake: "LeftControl",
    RideBrakeRight: "RightControl"
  };
  var RIDE_SCHEME = rebindControls(CONTROL_SCHEMES.steer, {
    keyButtons: {
      action: ["RideFaster", "RideFasterRight"],
      jump: ["RideBrake", "RideBrakeRight"]
    }
  });
  var TAKEN_CONTROLS = rebindControls(CONTROL_SCHEMES.steer, {
    sticks: { moveX: { hand: "RIGHT", along: "x" } },
    buttons: { jump: [], exit: [] },
    keyAxes: { moveY: { less: [], more: [] }, turn: { less: [], more: [] } },
    keyButtons: { jump: [], action: [], exit: [] }
  });
  function rideNames(app) {
    return { ...app, key: /* @__PURE__ */ __name((name) => app.key(RIDE_KEYS[name] ?? name), "key") };
  }
  __name(rideNames, "rideNames");
  function mountLabel({ mine, asking, riderName }) {
    if (mine) return "Space or jump to get off";
    if (asking) return "Getting on...";
    if (riderName === null) return "Press the seat to ride";
    const name = riderName.length > LONGEST_NAME ? `${riderName.slice(0, LONGEST_NAME)}...` : riderName;
    return `${name} is riding`;
  }
  __name(mountLabel, "mountLabel");
  async function wireFieldMounts(scene, store) {
    store.shared = await sharedStateAvailable(scene, "field.probe", "riding");
    const { room, join } = fieldRoom(scene, store);
    await waitForObjects(scene, [...MOUNTS, ...SEATS], "the carts and the boat");
    const bodies = await findObjects(scene, [...MOUNTS], "what players ride");
    const seats = await findObjects(scene, SEATS, "the seats players press to ride");
    const mounts = await wireMounts(scene, store, room, {
      path: "field.mounts",
      tag: "field-mounts",
      graphs: MOUNTS,
      bodies,
      scheme: TAKEN_CONTROLS,
      timing: { homeAfterSeconds: HOME_AFTER_SECONDS }
    });
    watchControls(scene, {
      scheme: RIDE_SCHEME,
      names: rideNames(inputNamesOf(BS)),
      devices: "keyboard",
      leftStickBlocked: true,
      onChange: mounts.steer
    });
    wireRideKeys(scene, BS.KeyCode, () => mounts.riding() !== null);
    mounts.onRidingChange((mount) => {
      void scene.SetBlockRightThumbstickClick(mount !== null && CARTS.includes(MOUNTS[mount] ?? ""));
    });
    seats.forEach((seat, mount) => {
      seat?.On("click", () => mounts.ride(mount));
    });
    const shown = [];
    setInterval(() => {
      MOUNTS.forEach((name, mount) => {
        const label = mountLabel(mounts.view(mount));
        if (shown[mount] === label) return;
        shown[mount] = label;
        void scene.SendToVisualScripting(`${name}:label`, label);
      });
    }, LABEL_MS);
    await join(async () => {
      await Promise.all([mounts.newVisit(), resetGames(store)]);
    });
  }
  __name(wireFieldMounts, "wireFieldMounts");

  // src/swimKeys.ts
  var AXES = [
    { message: "Swim:x", more: "D", less: "A" },
    { message: "Swim:z", more: "W", less: "S" },
    { message: "Swim:up", more: "Space", less: void 0 }
  ];
  function wireSwimKeys(scene, keyCodes) {
    const down = /* @__PURE__ */ new Set();
    const told = /* @__PURE__ */ new Map();
    const pull = /* @__PURE__ */ __name((key) => {
      const code = key === void 0 ? void 0 : keyCodes[key];
      return code !== void 0 && down.has(code) ? 1 : 0;
    }, "pull");
    const tell = /* @__PURE__ */ __name(() => {
      for (const { message, more, less } of AXES) {
        const value = pull(more) - pull(less);
        if (value === (told.get(message) ?? 0)) continue;
        told.set(message, value);
        void scene.SendToVisualScripting(message, String(value));
      }
    }, "tell");
    scene.On("key-press", ({ detail }) => {
      down.add(detail.key);
      tell();
    });
    scene.On("key-release", ({ detail }) => {
      down.delete(detail.key);
      tell();
    });
  }
  __name(wireSwimKeys, "wireSwimKeys");

  // src/teleportAim.ts
  function watchTeleportAim(scene, aiming) {
    const held = /* @__PURE__ */ new Set();
    const change = /* @__PURE__ */ __name((input, down) => {
      const before = held.size > 0;
      if (down) held.add(input);
      else held.delete(input);
      if (held.size > 0 !== before) aiming(held.size > 0);
    }, "change");
    const button = /* @__PURE__ */ __name(({ button: button2, side }) => button2 === BS.ButtonType.SECONDARY && side === BS.HandSide.RIGHT || button2 === BS.ButtonType.PRIMARY && side === BS.HandSide.LEFT ? `button:${button2}:${side}` : null, "button");
    for (const [event, down] of [
      ["button-pressed", true],
      ["button-released", false]
    ])
      scene.On(event, (pressed) => {
        const input = button(pressed.detail);
        if (input) change(input, down);
      });
    for (const [event, down] of [
      ["key-press", true],
      ["key-release", false]
    ])
      scene.On(event, (pressed) => {
        if (pressed.detail.key === BS.KeyCode.Tab) change("key:tab", down);
      });
  }
  __name(watchTeleportAim, "watchTeleportAim");

  // src/startPage.ts
  var TELEPORT_MESSAGE = "GunAim:teleport";
  function startPage(scene) {
    const store = createStore(scene);
    scene.On("unity-loaded", () => {
      console.log("[test-field] page ready");
      wireGunSwap(scene, BS.KeyCode);
      wireSwimKeys(scene, BS.KeyCode);
      watchTeleportAim(scene, (aiming) => void scene.SendToVisualScripting(TELEPORT_MESSAGE, aiming ? "1" : "0"));
      void wireFieldMounts(scene, store);
    });
  }
  __name(startPage, "startPage");

  // src/main.ts
  window.addEventListener("bs-loaded", () => startPage(BS.Scene.GetInstance()));
})();
