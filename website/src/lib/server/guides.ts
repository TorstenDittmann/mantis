// The guides are the Markdown files in docs/. This turns them into pages when the site is built.
import { existsSync, readFileSync } from "node:fs";
import { Marked, Renderer } from "marked";
import { highlight } from "$lib/site/highlight";
import { REPO } from "$lib/site";

const docs = "../docs/";
const read = (slug: string) => readFileSync(`${docs}${slug}.md`, "utf8");
const names: Record<string, string> = {
  projects: "Build your own game",
  "beta-start": "Install the beta",
  agents: "Set up a coding agent",
};
const titleOf = (slug: string) =>
  names[slug] ??
  read(slug)
    .match(/^# (.+)$/m)![1]
    .replace(/`/g, "");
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
// The sections follow docs/README.md, after three guides for a first visit.
const seen = new Set(["beta-start", "projects", "agents"]);
export const sections: Section[] = [
  {
    name: "Start here",
    items: [...seen].map((slug) => ({ slug, title: titleOf(slug) })),
  },
];
for (const part of read("README").split(/^## /m).slice(1)) {
  const items = [];
  for (const [, slug] of part.matchAll(/\]\(([a-z0-9-]+)\.md/g))
    if (!seen.has(slug) && existsSync(`${docs}${slug}.md`)) {
      seen.add(slug);
      items.push({ slug, title: titleOf(slug) });
    }
  if (items.length) sections.push({ name: part.split("\n")[0].trim(), items });
}
export const order = sections.flatMap((section) => section.items);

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
    title: order[index].title,
    html,
    toc,
    sections,
    previous: order[index - 1],
    next: order[index + 1],
  };
}
