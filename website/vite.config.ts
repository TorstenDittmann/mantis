import { createHash } from "node:crypto";
import { existsSync, readdirSync, readFileSync } from "node:fs";
import adapter from "@sveltejs/adapter-static";
import { sveltekit } from "@sveltejs/kit/vite";
import { defineConfig } from "vite";

// Browsers and the CDN keep a clip for hours. Its address carries a hash of the file, so a new recording shows at once.
const clips = Object.fromEntries(
  readdirSync("static/previews")
    .filter((file) => file.endsWith(".mp4"))
    .map((file) => {
      const name = file.slice(0, -4);
      const hash = createHash("sha256")
        .update(readFileSync(`static/previews/${file}`))
        .digest("hex")
        .slice(0, 8);
      const small = `public/previews/${name}.${hash}.mp4`;
      return [
        name,
        {
          full: `previews/${file}?v=${hash}`,
          small: existsSync(`static/${small}`) ? small : null,
        },
      ];
    }),
);

// docs/changes.md is the one list of releases. Its first entry is the version that the site names.
const releases = readFileSync("../docs/changes.md", "utf8")
  .replace(/\r/g, "")
  .split(/^## /m)
  .slice(1)
  .map((entry) => {
    const [version, date] = entry.split("\n\n");
    const news = entry.split("\n### ")[0];
    const picture = news.match(/<!-- picture: ([\w-]+), (.+?) -->/);
    return {
      version,
      date,
      items: [...news.matchAll(/^- (.+)$/gm)].map(([, item]) => item),
      ...(picture && { picture: { name: picture[1], alt: picture[2] } }),
    };
  });

export default defineConfig({
  plugins: [
    sveltekit({
      adapter: adapter(),
      prerender: { concurrency: 4 },
      paths: { origin: "https://mantis.torsten.work" },
    }),
  ],
  define: {
    __CLIPS__: JSON.stringify(clips),
    __RELEASES__: JSON.stringify(releases),
  },
});
