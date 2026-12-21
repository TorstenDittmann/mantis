// Everything the site serves lives in website/. Only link the optional
// captures and players present in this build.
import { spawnSync } from "node:child_process";
import { createHash } from "node:crypto";
import {
  existsSync,
  mkdirSync,
  mkdtempSync,
  readdirSync,
  readFileSync,
  renameSync,
  rmSync,
  writeFileSync,
} from "node:fs";
const assets = "static/public/";

// `bun run build` fetches the five prebuilt WebGPU players from the
// website-players release when this checkout has none. A local export from
// export.cs takes precedence. Set MANTIS_PLAYERS=skip to build with posters
// only, or MANTIS_PLAYERS_URL to use another
// archive with a .sha256 file beside it.
const release =
  "https://github.com/TorstenDittmann/mantis/releases/download/website-players/website-players.tar.gz";
if (
  process.argv.includes("--players") &&
  process.env.MANTIS_PLAYERS !== "skip" &&
  !existsSync(assets + "armor/index.html") &&
  !existsSync(assets + "films")
)
  await fetchPlayers(process.env.MANTIS_PLAYERS_URL ?? release);

async function fetchPlayers(url) {
  console.log(`Downloading the scene players from ${url}`);
  const archive = await download(url);
  const expected = (await download(url + ".sha256")).toString().split(/\s/)[0];
  const actual = createHash("sha256").update(archive).digest("hex");
  if (expected !== actual)
    throw new Error(`Player archive checksum ${actual} does not match ${expected}`);
  mkdirSync(assets, { recursive: true });
  // Unpack beside the destination and move the players in once complete.
  const work = mkdtempSync(assets + ".players-");
  try {
    writeFileSync(work + "/players.tar.gz", archive);
    const tar = spawnSync("tar", ["-xzf", "players.tar.gz"], { cwd: work, stdio: "inherit" });
    if (tar.status !== 0) throw new Error("Could not unpack the player archive");
    for (const name of ["armor", "films", "players.json"])
      if (existsSync(`${work}/${name}`)) renameSync(`${work}/${name}`, assets + name);
  } finally {
    rmSync(work, { recursive: true, force: true });
  }
}
async function download(url) {
  const response = await fetch(url);
  if (!response.ok)
    throw new Error(
      `${url} returned ${response.status}. Set MANTIS_PLAYERS=skip to build without the scene players.`,
    );
  return Buffer.from(await response.arrayBuffer());
}

const players = ["armor"];
if (existsSync(assets + "films")) {
  for (const name of readdirSync(assets + "films"))
    players.push("films/" + name);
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
  hero: existsSync(assets + "first-light.mp4"),
  portrait: existsSync(assets + "portrait.mp4"),
  players: players.filter((path) => existsSync(assets + path + "/index.html")),
};
writeFileSync("src/lib/media.json", JSON.stringify(media));
