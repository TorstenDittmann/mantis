// Draws the pictures that show when someone shares a link to the site, 1200 × 630 pixels.
// The build makes one for every page, so a new guide has its own without extra work.
import { readFileSync } from "node:fs";
import satori from "satori";
import sharp from "sharp";
import { pages, type PageName } from "#lib/pages.ts";
import { guide, order, sections } from "#lib/server/guides.ts";

const W = 1200;
const H = 630;
const images = "static/images/";
const docs = "../docs/";

/** A picture, the point of it to keep in the middle, from 0 to 1 across and down, and how far to zoom in. */
type Shot = [file: string, x?: number, y?: number, zoom?: number];

const shots: Record<PageName, Shot> = {
  home: [images + "knight.webp", 0.47],
  features: [images + "square-sunset.webp", 0.5, 0.4],
  showcase: [images + "bridge/roar.webp", 0.34, 0.45, 1.25],
  guides: [images + "Ornithopter.webp"],
  start: [images + "views.webp", 0.5, 0.6],
  open: [images + "site/lamplighter.webp", 0.5, 0.6],
  oathbreaker: [images + "oathbreaker.webp", 0.35, 0.65, 1.3],
  spanbreaker: [images + "spanbreaker.webp", 0.37, 0.7, 1.7],
  hush: [docs + "hush.jpg", 0.4],
  kerfuffle: [docs + "kerfuffle.jpg", 0.25],
  switchback: [docs + "switchback.jpg", 0.5],
  holdfast: [docs + "holdfast.jpg", 0.45],
  deepglow: [docs + "deepglow.jpg", 0.45],
  slipface: [images + "site/truck.webp", 0.5],
  emberdeep: [docs + "emberdeep.png", 0.55],
  halves: [docs + "halves.jpg", 0.45],
  gloop: [docs + "gloop.jpg", 0.5],
  "bridge-wakes": [images + "bridge/poster.webp", 0.5, 0.6],
  armor: [docs + "first-light.jpg", 0.1],
  pelagic: [images + "Pelagic.webp"],
  ornithopter: [images + "Ornithopter.webp"],
  clerestory: [images + "Clerestory.webp", 0.5, 0.3],
};
// Guides show a picture of their subject, or else one for their section.
const subjects: Record<string, Shot> = {
  "2d": [docs + "emberdeep.png", 0.55],
  animation: [images + "Pelagic.webp"],
  atmosphere: [docs + "first-light.jpg", 0.5],
  caves: [docs + "deepglow.jpg", 0.45],
  cloth: [images + "cloth.webp", 0.3],
  clusters: [docs + "kopje.jpg"],
  cutting: [docs + "halves.jpg", 0.45],
  "debug-drawing": [images + "site/debug-small.webp"],
  dialogue: [images + "site/nightcap-japanese.webp", 0.5],
  "game-feel": [docs + "haymaker.jpg", 0.6],
  levels: [docs + "castellan.jpg", 0.6],
  "day-night": [images + "square-sunset.webp", 0.55],
  "fire-and-smoke": [images + "fire.webp", 0.75],
  hdr: [images + "Clerestory.webp"],
  "loose-ground": [images + "site/slipface-ruts.webp", 0.5],
  materials: [docs + "foundry.jpg"],
  "post-effects": [images + "bridge/jump.webp", 0.35],
  reflections: [images + "square-rain.webp", 0.6],
  rewind: [docs + "switchback.jpg", 0.5],
  scans: [docs + "kopje.jpg"],
  seasons: [images + "site/year-autumn.webp", 0.4],
  shapes: [docs + "shapes.jpg", 0.5],
  "soft-bodies": [docs + "soft-bodies.jpg", 0.6, 0.5, 1.05],
  splats: [docs + "kopje.jpg"],
  structures: [images + "destruction.webp", 0.65],
  "split-screen": [docs + "kerfuffle.jpg", 0.25],
  timeline: [images + "bridge/poster.webp", 0.6],
  traffic: [docs + "crosstown.jpg", 0.4],
  voxels: [docs + "outpost.jpg", 0.75],
  water: [images + "water.webp", 0.35],
  weather: [images + "square-rain.webp", 0.4],
  wind: [docs + "touchdown.jpg"],
};
const subjectOf: Record<string, Shot> = {
  "Start here": [images + "knight.webp", 0.6],
  Worlds: [images + "site/wild-ridge.webp", 0.45],
  Gameplay: [docs + "holdfast.jpg", 0.45],
  Multiplayer: [docs + "kerfuffle.jpg", 0.25],
  Characters: [images + "site/onsen.webp", 0.6],
  Rendering: [images + "Ornithopter.webp"],
  Lighting: [images + "site/lamplighter.webp", 0.7],
  Effects: [images + "bridge/roar.webp"],
  "Assets and materials": [docs + "threshold.jpg", 0.5],
  Performance: [images + "Clerestory.webp"],
  "Interface and sound": [images + "spanbreaker.webp", 0.5],
  "Replay and debugging": [images + "views.webp", 0.85],
  Shipping: [images + "bridge/poster.webp", 0.6],
};
const other: Shot = [images + "Pelagic.webp"];

export const names = [
  ...Object.keys(pages),
  ...order.map(({ slug }) => `guide-${slug}`),
];

const font = (weight: 500 | 600) => ({
  name: "Onest",
  data: readFileSync(`src/lib/server/fonts/onest-${weight}.ttf`),
  weight,
  style: "normal" as const,
});
const fonts = [font(500), font(600)];
const mark = `data:image/svg+xml;base64,${Buffer.from(
  readFileSync("static/mark.svg", "utf8").replace("#bcfa79", "#f3f0e8"),
).toString("base64")}`;

type Node = { type: string; props: Record<string, unknown> };
const box = (style: object, ...children: (Node | string)[]): Node => ({
  type: "div",
  props: { style: { display: "flex", ...style }, children },
});

/** The part of a picture that fills a box, with the given point as near its middle as it can be. */
async function crop(
  [file, x = 0.5, y = 0.5, zoom = 1]: Shot,
  w: number,
  h: number,
) {
  const { width, height } = await sharp(file).metadata();
  const scale = Math.max(w / width, h / height) * zoom;
  const [cw, ch] = [Math.floor(w / scale), Math.floor(h / scale)];
  const at = (point: number, size: number, part: number) =>
    Math.round(Math.min(Math.max(point * size - part / 2, 0), size - part));
  return sharp(file)
    .extract({
      left: at(x, width, cw),
      top: at(y, height, ch),
      width: cw,
      height: ch,
    })
    .resize(w, h, { kernel: "lanczos3" })
    .toBuffer();
}

export async function card(name: string) {
  const slug = name.startsWith("guide-") ? name.slice(6) : undefined;
  const page = slug ? undefined : pages[name as PageName];
  const doc = slug ? guide(slug) : undefined;
  if (!page && !doc) return undefined;

  let shot: Shot, headline: string, text: string, kind: string | undefined;
  if (page) {
    shot = shots[name as PageName];
    ({ headline, description: text } = page);
    // Two sentences are too much to read in a small preview.
    text = text.match(/^.+?[.](?= |$)/)?.[0] ?? text;
  } else {
    const section = sections.find(({ items }) =>
      items.some((item) => item.slug === slug),
    )!;
    kind = `Guide · ${section.name}`;
    headline = section.items.find((item) => item.slug === slug)!.title;
    text = doc!.description;
    shot = subjects[slug!] ?? subjectOf[section.name] ?? other;
  }
  // Guides keep the picture beside the text. The other pages fill the card with it.
  const left = page ? 0 : 640;
  const size = headline.length > 26 ? 76 : headline.length > 14 ? 84 : 104;
  const words = await satori(
    box(
      {
        width: W,
        height: H,
        boxSizing: "border-box",
        padding: "56px 64px 60px",
        flexDirection: "column",
        justifyContent: "space-between",
        color: "#f3f0e8",
        fontFamily: "Onest",
      },
      box(
        { alignItems: "center", fontSize: 38, fontWeight: 600 },
        {
          type: "img",
          props: {
            src: mark,
            width: 55,
            height: 48,
            style: { marginRight: 18 },
          },
        },
        "Mantis",
      ),
      box(
        { flexDirection: "column", width: page ? 680 : 530 },
        ...(kind
          ? [box({ fontSize: 26, color: "#a39d91", marginBottom: 14 }, kind)]
          : []),
        box(
          {
            fontSize: page
              ? size
              : Math.min(size, 80) - (headline.length > 14 ? 12 : 0),
            fontWeight: 600,
            letterSpacing: "-0.035em",
            lineHeight: 1.05,
          },
          headline,
        ),
        box(
          {
            display: "block",
            marginTop: 22,
            fontSize: page ? 30 : 27,
            lineHeight: 1.4,
            color: "#d0cbc0",
            lineClamp: page ? 3 : 4,
          },
          text,
        ),
      ),
    ) as never,
    { width: W, height: H, fonts },
  );
  const shade = `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}">
    <linearGradient id="a"><stop offset="0" stop-color="#141310" stop-opacity=".94"/><stop offset=".42" stop-color="#141310" stop-opacity=".74"/><stop offset=".78" stop-color="#141310" stop-opacity="0"/></linearGradient>
    <linearGradient id="b" x2="0" y2="1"><stop offset=".45" stop-color="#141310" stop-opacity="0"/><stop offset="1" stop-color="#141310" stop-opacity=".6"/></linearGradient>
    <path fill="url(#a)" d="M0 0h${W}v${H}H0z"/><path fill="url(#b)" d="M0 0h${W}v${H}H0z"/></svg>`;
  return sharp({
    create: { width: W, height: H, channels: 3, background: "#141310" },
  })
    .composite([
      { input: await crop(shot, W - left, H), left, top: 0 },
      ...(page ? [{ input: Buffer.from(shade) }] : []),
      { input: Buffer.from(words) },
    ])
    .jpeg({ quality: 82, chromaSubsampling: "4:4:4" })
    .toBuffer();
}
