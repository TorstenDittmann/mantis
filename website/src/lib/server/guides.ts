// The guides are the Markdown files in docs/. This turns them into pages when the site is built.
import { existsSync, readFileSync } from "node:fs";
import { Marked, Renderer } from "marked";
import { highlight } from "#lib/site/highlight.ts";
import { REPO } from "#lib/site.ts";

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
      ["install", "Install Mantis"],
      ["projects", "Build your own game"],
      ["making-games", "Make a good game"],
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
      ["caves", "Caves"],
      ["loose-ground", "Sand, snow and mud"],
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
      ["soft-bodies", "Soft bodies"],
      ["ai", "Game AI"],
      ["navigation", "Navigation"],
      ["traffic", "Traffic"],
      ["game-feel", "Game feel"],
      ["saves", "Saves"],
      ["high-scores", "High scores"],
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
      ["edge-smoothing", "Edge smoothing"],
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
      ["splats", "Captured scenes"],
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
      ["playtest", "Playtests"],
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
      ["phones", "Phones and tablets"],
      ["player-page", "Page for players"],
      ["changes", "Changes"],
      ["upgrades", "Upgrade a game"],
      ["feedback", "Known problems"],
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

// Guides whose opening sentences do not say what they are about.
const summaries: Record<string, string> = {
  agents:
    "Connect a coding agent to the Mantis game engine through MCP, so that it can build, run, inspect and compare your C# game.",
  install:
    "Install Mantis and build a first C# game with a coding agent. It needs the .NET 11 SDK and no graphics card.",
  feedback:
    "Known problems in the Mantis engine, and what to put in a bug report so that someone else can reproduce the failure.",
  "baked-light":
    "Bake indirect light into a scene that does not change, so that rooms get soft bounced light at a low cost while the game runs.",
  clusters:
    "Draw photo scans with millions of triangles as small clusters that each pick their own level of detail. This feature is experimental.",
  commands:
    "Give a Mantis game continuous input such as walking, looking and jumping, and record long routes that replay on the same ticks.",
  "environment-lighting":
    "Light a scene with an HDR picture of its surroundings, so that polished metal and enamel show what is around them.",
  hdr: "Render bright windows and dim rooms in one frame with HDR, tone mapping, exposure and bloom in the Mantis game engine.",
  "local-lights":
    "Add point lights and spotlights with shadows to a Mantis scene, such as a swinging lantern in a dark courtyard.",
  materials:
    "Set up PBR materials with color, roughness, metal and normal maps in the Mantis game engine, shown on nine spheres under a moving sun.",
  "mesh-details":
    "Prepare lighter versions of a detailed model for several distances, and a simple collision shape that gameplay can query without rendering.",
  physics:
    "Move characters and rigid bodies through a Mantis world: moving platforms, stairs, ramps, climbing and collisions at a fixed 60 ticks per second.",
  projects:
    "Create your own C# game with Mantis in its own repository, then run it without a window, play it on the desktop and export it to the browser.",
  "sun-shadows":
    "Cast sun shadows over large outdoor scenes in the Mantis game engine, sharp near the camera and stable as it moves.",
  "surface-maps":
    "Use separate color, normal, roughness and metal textures on the materials of a Mantis game.",
  testing:
    "The checks behind the Mantis game engine: headless simulation, the installed SDK, pictures without a graphics card, and performance.",
  visibility:
    "Keep large scenes fast with levels of detail and culling, which leave out what is far away, off screen or behind something else.",
  voxels:
    "Build worlds from voxels that players can dig into and build on. Chunks stream in around the player, and edits are saved.",
};
/** The opening sentences of a guide, as far as a search result shows them. */
function summary(slug: string) {
  if (summaries[slug]) return summaries[slug];
  const opening = read(slug)
    .replace(/<!--[\s\S]*?-->/g, "")
    .replace(/\r/g, "")
    .split(/\n{2,}/)
    .map((block) => block.trim())
    // Skip the heading, pictures, tables, lists, code and lines of links.
    .find(
      (block) =>
        /^[A-Z`"[*]/.test(block) &&
        !/^(\[[^\]]+\]\([^)]+\)( · )?)+$|^\*\s|^\[!/.test(block),
    );
  const text = (opening ?? "")
    .replace(/!?\[([^\]]*)\]\([^)]*\)/g, "$1")
    .replace(/[`*]/g, "")
    .replace(/\s+/g, " ")
    .replace(/:$/, ".");
  let short = "";
  for (const sentence of text.split(/(?<=[.!?])\s+(?=[A-Z])/)) {
    if (short && short.length + sentence.length > 155) break;
    short += (short && " ") + sentence;
  }
  if (short.length > 160)
    short = short.slice(0, 158).replace(/[\s,;:(]+\S*$/, "") + "…";
  return short.length < 80
    ? `${short} A guide to Mantis, the open-source C# game engine.`.trim()
    : short;
}

export function guide(slug: string) {
  const index = order.findIndex((item) => item.slug === slug);
  if (index < 0) return undefined;
  const title = heading(slug) ?? order[index].title;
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
    title,
    description: summary(slug),
    html,
    toc,
    sections,
    previous: order[index - 1],
    next: order[index + 1],
  };
}
