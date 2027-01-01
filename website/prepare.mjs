import { copyFile, mkdir, readFile, writeFile } from "node:fs/promises";
await mkdir("static/public", { recursive: true });
await copyFile("../LICENSE", "static/public/LICENSE.txt");
await copyFile(
  "../samples/FirstLight/CREDITS.md",
  "static/public/first-light-credits.txt",
);
await copyFile(
  "../samples/BridgeWakes/CREDITS.md",
  "static/public/bridge-credits.txt",
);
// The home page shows stills and clips of these samples.
const credits = await Promise.all(
  [
    "../samples/FirstLight/CREDITS.md",
    "../samples/Courtyard/ASSETS.md",
    "../samples/AfterTheRain/ASSETS.md",
    "../samples/BridgeWakes/CREDITS.md",
    "../samples/Spanbreaker/CREDITS.md",
    "../samples/Boules/ASSETS.md",
    "../samples/Deepglow/ASSETS.md",
    "../samples/Expedition/ASSETS.md",
    "../samples/Hush/ASSETS.md",
    "../samples/Kerbside/ASSETS.md",
    "../samples/Madness/ASSETS.md",
    "../samples/Metropolis/ASSETS.md",
    "../samples/NightParade/ASSETS.md",
    "../samples/Slipface/ASSETS.md",
    "../samples/Storm/ASSETS.md",
  ].map((path) => readFile(path, "utf8")),
);
await writeFile("static/public/credits.txt", credits.join("\n\n"));
// A fresh checkout can render the showcase before any player is exported.
import { constants } from "node:fs";
try {
  await copyFile(
    "../docs/first-light.jpg",
    "static/public/first-light.jpg",
    constants.COPYFILE_EXCL,
  );
} catch (error) {
  if (error.code !== "EEXIST") throw error;
}

// Only link captures and players present in this build. A checkout without
// exported players still serves the stills and the feature clips.
import { existsSync, readdirSync, readFileSync, writeFileSync } from "node:fs";
const assets = "static/public/";
// The gallery cards have 640px thumbnails. Keep the originals for the expanded view.
const stills = {};
await mkdir(assets + "stills", { recursive: true });
for (const file of [
  "breakwater.png",
  "castellan.jpg",
  "crosstown.jpg",
  "deepglow.jpg",
  "emberdeep.png",
  "glasshouse.jpg",
  "gloop.jpg",
  "halves.jpg",
  "haymaker.jpg",
  "holdfast.jpg",
  "hush.jpg",
  "kerbside.jpg",
  "kerfuffle.jpg",
  "kopje.jpg",
  "madness.jpg",
  "marble-run.jpg",
  "metropolis.jpg",
  "outpost.jpg",
  "starfall.png",
  "storm.jpg",
  "switchback.jpg",
  "courtyard/sunset-2003.webp",
  "courtyard/rain-1860.webp",
  "courtyard/dry-2240.webp",
  "courtyard/daylight-460.webp",
]) {
  const name = file.replace("courtyard/", "c-");
  await copyFile("../docs/" + file, assets + "stills/" + name);
  stills[name.split(".")[0]] = "public/stills/" + name;
}
for (const file of readdirSync("static/images/site")) {
  if (file.endsWith(".webp") && !file.endsWith("-small.webp"))
    stills[file.slice(0, -5)] = "images/site/" + file;
}
for (const file of readdirSync("static/images/bridge")) {
  if (file.endsWith(".webp"))
    stills["b-" + file.slice(0, -5)] = "images/bridge/" + file;
}
stills.clerestory = "images/Clerestory.webp";
const players = ["armor"];
if (existsSync(assets + "films")) {
  for (const name of readdirSync(assets + "films"))
    players.push("films/" + name);
}
if (existsSync(assets + "games")) {
  for (const name of readdirSync(assets + "games"))
    players.push("games/" + name);
}
const framework = assets + "films/BridgeWakes/_framework";
const gameFile = existsSync(framework)
  ? readdirSync(framework).find((entry) => /^Game\..+\.wasm$/.test(entry))
  : undefined;
const bridgeLayout = assets + "films/BridgeWakes/bridge-layout.js";
const revision = existsSync(bridgeLayout)
  ? readFileSync(bridgeLayout, "utf8").match(/"Game\.([a-z0-9]+)\.wasm"/)?.[1]
  : gameFile?.split(".")[1];
const media = {
  stills,
  bridgeRevision: revision ?? "",
  bridgeStreaming: existsSync(bridgeLayout),
  bridgeRecording:
    !existsSync(bridgeLayout) && existsSync(assets + "bridge-wakes.mp4"),
  players: players.filter((path) => existsSync(assets + path + "/index.html")),
};
writeFileSync("src/lib/media.json", JSON.stringify(media));
