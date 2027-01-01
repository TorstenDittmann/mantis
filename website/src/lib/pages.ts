// What search engines and link previews say about each page.
import { REPO, VERSION } from "#lib/site.ts";

/** The preferred address of the site. */
export const SITE = "https://mantis.torsten.work";
export const address = (path: string) => `${SITE}/${path}`;

export interface PageMeta {
  title: string;
  description: string;
  /** The headline on the preview picture. */
  headline: string;
}
export const pages = {
  home: {
    title: "Mantis, an open-source C# game engine",
    headline: "A game engine for the agentic era",
    description:
      "Mantis is a free, open-source C# game engine for developers and coding agents. Make 2D and 3D games for Windows, macOS, Linux and the browser.",
  },
  features: {
    title: "Features · Mantis",
    headline: "Features",
    description:
      "What the Mantis game engine can do, from terrain, water and weather to physics, multiplayer, animation, lighting and fire. Each feature links to its guide.",
  },
  showcase: {
    title: "Games and scenes made with Mantis",
    headline: "Made with Mantis",
    description:
      "Games, films and scenes made with the open-source Mantis game engine. Play some of them in your browser and read the C# source of every one.",
  },
  guides: {
    title: "Guides · Mantis",
    headline: "Guides",
    description:
      "Every guide to the Mantis game engine, from first steps to shipping. Read about coding agents, worlds, physics, characters, rendering and multiplayer.",
  },
  start: {
    title: "Get started · Mantis",
    headline: "Get started",
    description:
      "Install Mantis for free with the .NET 11 SDK, create a small playable C# game from the terminal and connect your coding agent to it.",
  },
  open: {
    title: "Open source · Mantis",
    headline: "Open source, MIT licensed",
    description:
      "The Mantis game engine, its samples and its roadmap are public on GitHub under the MIT license. See the releases, the plans and the modules.",
  },
  oathbreaker: {
    title: "Oathbreaker, a sword fighting game in the browser · Mantis",
    headline: "Oathbreaker",
    description:
      "Fight your way into a vampire's castle and face its lord in the great hall. A free sword fighting game for the browser, made with Mantis.",
  },
  spanbreaker: {
    title: "Spanbreaker, a motorcycle race in the browser · Mantis",
    headline: "Spanbreaker",
    description:
      "Race five riders over a bridge while the machine under it tears the road apart. A free motorcycle racing game for the browser, made with Mantis.",
  },
  hush: {
    title: "Hush, a stealth horror game in the browser · Mantis",
    headline: "Hush",
    description:
      "Men with lanterns break into a dark house, and you are the creature on its ceilings. A free stealth horror game for the browser, made with Mantis.",
  },
  kerfuffle: {
    title: "Kerfuffle, a kart race for four in the browser · Mantis",
    headline: "Kerfuffle",
    description:
      "A kart race through a vegetable garden for one to four players at one screen. A free racing game for the browser, made with Mantis.",
  },
  switchback: {
    title: "Switchback, a stunt race in the browser · Mantis",
    headline: "Switchback",
    description:
      "Race a stunt car over jumps, a spiral and a loop, and turn back time after a mistake. A free racing game for the browser, made with Mantis.",
  },
  holdfast: {
    title: "Holdfast, a climbing game in the browser · Mantis",
    headline: "Holdfast",
    description:
      "Climb to the bell of a clock tower while it falls apart under you. A free climbing game for the browser, made with Mantis.",
  },
  deepglow: {
    title: "Deepglow, a mining game in the browser · Mantis",
    headline: "Deepglow",
    description:
      "Dig through a glowing cave, find the three hearts of the mountain and ride back up into the light. A free mining game for the browser, made with Mantis.",
  },
  slipface: {
    title: "Slipface, a truck driving game in the browser · Mantis",
    headline: "Slipface",
    description:
      "Drive an old truck over dunes, a drying lake and a snowy pass, where the ground gives way under the wheels. A free game for the browser, made with Mantis.",
  },
  emberdeep: {
    title: "Emberdeep, a 2D platformer in the browser · Mantis",
    headline: "Emberdeep",
    description:
      "Carry a torch through a mine that has gone dark and light six braziers before it burns out. A free 2D platformer for the browser, made with Mantis.",
  },
  halves: {
    title: "Halves, a cutting game in the browser · Mantis",
    headline: "Halves",
    description:
      "Cut fruit, statues and a stone gate exactly in half with one sword. A free game for the browser that takes a minute to play, made with Mantis.",
  },
  gloop: {
    title: "Gloop, a jelly platformer in the browser · Mantis",
    headline: "Gloop",
    description:
      "Squeeze a raspberry jelly through old copper pipes and onto a plate. A free soft body platformer for the browser, made with Mantis.",
  },
  "bridge-wakes": {
    title: "The Bridge Wakes, a real-time film · Mantis",
    headline: "The Bridge Wakes",
    description:
      "A lone rider crosses a suspension bridge as a storm rolls in. A 75-second film that the Mantis game engine draws live in your browser.",
  },
  armor: {
    title: "First Light, a real-time scene · Mantis",
    headline: "First Light",
    description:
      "Walk with a knight through a misty forest and watch the sun rise over a gorge. A scene that the Mantis game engine draws live in your browser.",
  },
  pelagic: {
    title: "Pelagic, a real-time scene · Mantis",
    headline: "Pelagic",
    description:
      "Follow a reef manta through a coral garden for 24 seconds. An animated scene that the Mantis game engine draws live in your browser.",
  },
  ornithopter: {
    title: "Ornithopter, a real-time scene · Mantis",
    headline: "Ornithopter",
    description:
      "A clockwork dragonfly of brass and enamel in a studio whose lights turn around it, drawn live in your browser by the Mantis game engine.",
  },
  clerestory: {
    title: "Clerestory, a real-time scene · Mantis",
    headline: "Clerestory",
    description:
      "Move down a library aisle until the colors of the rose window appear. A scene that the Mantis game engine draws live in your browser.",
  },
} satisfies Record<string, PageMeta>;
export type PageName = keyof typeof pages;

// Structured data, in the vocabulary of schema.org.
const author = {
  "@type": "Person",
  "@id": `${SITE}/#author`,
  name: "Torsten Dittmann",
  url: "https://github.com/TorstenDittmann",
};
const license = "https://opensource.org/license/mit";
const site = { "@id": `${SITE}/#website` };
const engine = { "@id": `${SITE}/#engine` };

/** The site, the engine and its source. Only the home page describes them in full. */
export const project = [
  {
    "@type": "WebSite",
    ...site,
    name: "Mantis",
    alternateName: "Mantis Game Engine",
    url: address(""),
    description: pages.home.description,
    inLanguage: "en",
    publisher: author,
  },
  {
    "@type": "SoftwareApplication",
    ...engine,
    name: "Mantis",
    alternateName: "Mantis Game Engine",
    url: address(""),
    description: pages.home.description,
    image: address("og/home.jpg"),
    applicationCategory: "DeveloperApplication",
    applicationSubCategory: "Game engine",
    operatingSystem: "Windows, macOS, Linux",
    softwareVersion: VERSION,
    softwareRequirements: ".NET 11 SDK",
    downloadUrl: address("start.html"),
    softwareHelp: address("guides.html"),
    sameAs: REPO,
    license,
    isAccessibleForFree: true,
    offers: { "@type": "Offer", price: 0, priceCurrency: "USD" },
    author: { "@id": author["@id"] },
  },
  {
    "@type": "SoftwareSourceCode",
    "@id": `${SITE}/#source`,
    name: "Mantis",
    codeRepository: REPO,
    programmingLanguage: "C#",
    runtimePlatform: ".NET 11",
    license,
    targetProduct: engine,
    author: { "@id": author["@id"] },
  },
];

/** The way from the home page to a page, which search results show in place of its address. */
export const trail = (...steps: [name: string, path: string][]) => ({
  "@type": "BreadcrumbList",
  itemListElement: [["Mantis", ""], ...steps].map(([name, path], i) => ({
    "@type": "ListItem",
    position: i + 1,
    name,
    item: address(path),
  })),
});

/** A game, film or scene that runs in the browser. */
export const work = (name: PageName, kind: "game" | "film" | "scene") => ({
  "@type": kind === "game" ? ["VideoGame", "WebApplication"] : "CreativeWork",
  name: pages[name].headline,
  description: pages[name].description,
  url: address(`${name}.html`),
  image: address(`og/${name}.jpg`),
  inLanguage: "en",
  isAccessibleForFree: true,
  author,
  ...(kind === "game" && {
    applicationCategory: "GameApplication",
    operatingSystem: "Any",
    browserRequirements: "Requires WebGPU",
    gamePlatform: "Web browser",
    playMode: "https://schema.org/SinglePlayer",
    offers: { "@type": "Offer", price: 0, priceCurrency: "USD" },
  }),
});

export const article = (guide: {
  slug: string;
  title: string;
  description: string;
}) => ({
  "@type": "TechArticle",
  headline: guide.title,
  description: guide.description,
  url: address(`guide-${guide.slug}.html`),
  image: address(`og/guide-${guide.slug}.jpg`),
  inLanguage: "en",
  isPartOf: site,
  about: { "@type": "SoftwareApplication", ...engine, name: "Mantis" },
  author,
});
