import { copyFile, mkdir } from "node:fs/promises";
await mkdir("static/public", { recursive: true });
await copyFile("../LICENSE", "static/public/LICENSE.txt");
await copyFile(
  "../samples/FirstLight/CREDITS.md",
  "static/public/first-light-credits.txt",
);
// A fresh checkout can render the landing page before the optional native capture.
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
// native renders can still serve the posters and the nine feature clips.
import { existsSync, readdirSync, writeFileSync } from "node:fs";
const assets = "static/public/";
const players = ["armor"];
if (existsSync(assets + "films")) {
  for (const name of readdirSync(assets + "films"))
    players.push("films/" + name);
}
const media = {
  hero: existsSync(assets + "first-light.mp4"),
  portrait: existsSync(assets + "portrait.mp4"),
  players: players.filter((path) => existsSync(assets + path + "/index.html")),
};
writeFileSync("src/lib/media.json", JSON.stringify(media));
