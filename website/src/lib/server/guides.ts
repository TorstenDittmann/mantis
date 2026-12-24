// The guides are the Markdown files in docs/. This turns them into pages when the site is built.
import { existsSync, readFileSync } from "node:fs";
import { Marked, Renderer } from "marked";
import { highlight } from "$lib/site/highlight";
import { REPO } from "$lib/site";

const docs = "../docs/";
const read = (slug: string) => readFileSync(`${docs}${slug}.md`, "utf8");
const anchor = (text: string) =>
  text
    .toLowerCase()
    .replace(/<[^>]+>|&[a-z]+;/g, "")
    .replace(/[^\w\s-]/g, "")
    .trim()
    .replace(/\s/g, "-");

export interface Section {
  name: string;
  items: { slug: string; title: string }[];
}
// The guides by subject, each with a short name for the side index.
// A guide that docs/README.md links and this list leaves out goes under "More".
const plan: [string, [string, string][]][] = [
  [
    "Start here",
    [
      ["beta-start", "Install the beta"],
      ["projects", "Build your own game"],
      ["agents", "Coding agents"],
      ["commands", "Commands"],
      ["supported-systems", "Supported systems"],
    ],
  ],
  [
    "Worlds",
    [
      ["terrain", "Terrain"],
      ["water", "Water"],
      ["voxels", "Voxels"],
      ["levels", "Levels from a seed"],
      ["day-night", "Day and night"],
      ["weather", "Weather"],
      ["atmosphere", "Fog and clouds"],
      ["wind", "Wind"],
      ["seasons", "Seasons"],
    ],
  ],
  [
    "Gameplay",
    [
      ["game-loop", "Game loop"],
      ["physics", "Physics"],
      ["structures", "Breakable structures"],
      ["cutting", "Cutting solids"],
      ["ai", "Game AI"],
      ["navigation", "Navigation"],
      ["traffic", "Traffic"],
      ["game-feel", "Game feel"],
      ["saves", "Saves"],
    ],
  ],
  [
    "Multiplayer",
    [
      ["network", "Multiplayer"],
      ["online", "Online play"],
      ["transport", "TCP transport"],
    ],
  ],
  [
    "Characters",
    [
      ["animation", "Animation"],
      ["motion-matching", "Motion matching"],
      ["faces", "Faces"],
      ["cloth", "Cloth"],
      ["hair-fur-skin", "Hair, fur and skin"],
    ],
  ],
  [
    "Rendering",
    [
      ["render-graph", "Renderer"],
      ["2d", "2D games"],
      ["cameras", "Camera rigs"],
      ["camera-views", "Multiple cameras"],
      ["split-screen", "Split screen"],
      ["timeline", "Cutscenes"],
      ["post-effects", "Post effects"],
      ["hdr", "HDR"],
      ["temporal-antialiasing", "Anti-aliasing"],
      ["dynamic-resolution", "Dynamic resolution"],
    ],
  ],
  [
    "Lighting",
    [
      ["sun-shadows", "Sun shadows"],
      ["local-lights", "Point and spot lights"],
      ["environment-lighting", "Image-based lighting"],
      ["reflections", "Reflections"],
      ["live-light", "Live indirect light"],
      ["baked-light", "Baked light"],
    ],
  ],
  [
    "Effects",
    [
      ["fire-and-smoke", "Fire and smoke"],
      ["particles", "Particles"],
      ["impacts", "Impacts"],
      ["decals", "Decals"],
      ["accumulation", "Accumulation layers"],
    ],
  ],
  [
    "Assets and materials",
    [
      ["assets", "Asset import"],
      ["prefabs", "Prefabs"],
      ["scans", "Photo scans"],
      ["clusters", "Clusters"],
      ["reimport", "Blender reimport"],
      ["sculta", "Sculta models"],
      ["shapes", "Shapes"],
      ["materials", "Materials"],
      ["surface-shaders", "Surface shaders"],
      ["surface-maps", "Surface maps"],
      ["screen-shaders", "Screen effects"],
      ["finishes", "Finishes"],
      ["preparation", "Texture compression"],
      ["mesh-details", "Mesh details"],
      ["hot-reload", "Hot reload"],
    ],
  ],
  [
    "Performance",
    [
      ["visibility", "Detail levels and culling"],
      ["impostors", "Impostors"],
      ["detail-streaming", "Detail streaming"],
      ["mesh-memory", "Mesh memory"],
      ["pipeline-cache", "Pipeline cache"],
    ],
  ],
  [
    "Interface and sound",
    [
      ["bindings", "Controls"],
      ["ui", "HUDs and menus"],
      ["fonts", "Fonts"],
      ["dialogue", "Dialogue"],
      ["audio", "Audio"],
    ],
  ],
  [
    "Replay and debugging",
    [
      ["replay", "Replay"],
      ["rewind", "Rewind"],
      ["checkpoints", "Checkpoints"],
      ["testing", "Headless tests"],
      ["live", "Live page"],
      ["picking", "Picking"],
      ["render-debug", "Render passes"],
      ["debug-drawing", "Debug drawing"],
      ["frame-traces", "Frame traces"],
      ["geometry-audit", "Geometry audit"],
      ["render-profiling", "Profiling"],
      ["crash-reports", "Crash reports"],
    ],
  ],
  [
    "Shipping",
    [
      ["shipping", "Desktop builds"],
      ["beta-compatibility", "Beta compatibility"],
      ["beta-feedback", "Known problems"],
      ["releases", "Releases"],
      ["maintainers", "Maintainers"],
    ],
  ],
];
const seen = new Set<string>();
export const sections: Section[] = plan
  .map(([name, entries]) => ({
    name,
    items: entries
      .filter(([slug]) => existsSync(`${docs}${slug}.md`))
      .map(([slug, title]) => (seen.add(slug), { slug, title })),
  }))
  .filter((section) => section.items.length);
const more = [];
for (const [, text, slug] of read("README").matchAll(
  /\[([^\]]+)\]\(([a-z0-9-]+)\.md/g,
))
  if (!seen.has(slug) && existsSync(`${docs}${slug}.md`)) {
    seen.add(slug);
    more.push({ slug, title: text });
  }
if (more.length) sections.push({ name: "More", items: more });
export const order = sections.flatMap((section) => section.items);
/** The heading of a guide's page: its own first heading, in full. */
const heading = (slug: string) =>
  read(slug)
    .match(/^# (.+)$/m)?.[1]
    .replace(/`/g, "");

export function guide(slug: string) {
  const index = order.findIndex((item) => item.slug === slug);
  if (index < 0) return undefined;
  const markdown = read(slug)
    .replace(/^# .+\n/m, "")
    .replace(/^!?\[!?\[.*$/gm, "")
    .replace(/^!\[.*$/gm, "")
    .replace(/<!--[\s\S]*?-->/g, "")
    // A first line of links to other guides repeats the side index.
    .replace(/^\n*(\[[^\]]+\]\([^)]+\)( · )?)+\n/, "\n");
  const toc: { id: string; text: string }[] = [];
  const used = new Map<string, number>();
  const renderer = new Renderer();
  renderer.heading = function ({ tokens, depth, text }) {
    const html = this.parser.parseInline(tokens);
    let id = anchor(
      text.replace(/[`*]/g, "").replace(/\[([^\]]+)\]\([^)]*\)/g, "$1"),
    );
    const count = used.get(id);
    used.set(id, (count ?? -1) + 1);
    if (count !== undefined) id += "-" + (count + 1);
    if (depth === 2) toc.push({ id, text: html.replace(/<[^>]+>/g, "") });
    return `<h${depth} id="${id}">${html}</h${depth}>`;
  };
  renderer.code = ({ text, lang }) =>
    `<div class="code"><pre tabindex="0"><code>${highlight(text, lang ?? "")}</code></pre></div>`;
  renderer.link = function ({ href, tokens }) {
    const text = this.parser.parseInline(tokens);
    const other = href.match(/^([a-z0-9-]+)\.md(#.*)?$/);
    if (other && seen.has(other[1]))
      return `<a href="guide-${other[1]}.html${other[2] ?? ""}">${text}</a>`;
    if (href.startsWith("#") || /^https?:/.test(href))
      return `<a href="${href}">${text}</a>`;
    const path = href.startsWith("../") ? href.slice(3) : "docs/" + href;
    return `<a href="${REPO}/blob/main/${path}">${text}</a>`;
  };
  renderer.image = () => "";
  const html = (new Marked({ renderer }).parse(markdown) as string)
    .replace(/<table>/g, '<div class="tw"><table>')
    .replace(/<\/table>/g, "</table></div>");
  return {
    slug,
    title: heading(slug) ?? order[index].title,
    html,
    toc,
    sections,
    previous: order[index - 1],
    next: order[index + 1],
  };
}
