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
const players = ["armor", "game"];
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
  bridgeRevision: revision ?? "",
  bridgeStreaming: existsSync(bridgeLayout),
  bridgeRecording: !existsSync(bridgeLayout) && existsSync(assets + "bridge-wakes.mp4"),
  players: players.filter((path) => existsSync(assets + path + "/index.html")),
};
writeFileSync("src/lib/media.json", JSON.stringify(media));
