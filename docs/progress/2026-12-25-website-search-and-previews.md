**Descriptions, link previews and SvelteKit 3 on the website**

No roadmap ID. Every page of the [website](../../website/README.md#search-and-link-previews) now has one title, one description, a preferred address on `mantis.torsten.work`, Open Graph and Twitter tags and structured data. The home page had two descriptions, and one came from `app.html`. The home page describes the site, the engine and its source to search engines, the guides are technical articles, and the two games are video games.

The build draws a preview picture for every page, 116 in all, from pictures of the samples. It uses `satori` for the text and `sharp` for the picture. Nothing drawn is kept in Git.

The site moved from SvelteKit 2 to 3 and to the newest Svelte 5. `svelte.config.js` is gone, its settings are in `vite.config.ts`, and imports start with `#lib` in place of `$lib`.

There is no sitemap, by choice.

Verification, from `website/`:

```sh
bun install --frozen-lockfile
bun run check
bun run build
```

`check` reports no errors or warnings and the build passes. A script read all 116 built pages. Each has exactly one title, description, preferred address, preview picture and block of structured data, no two pages share a title or description, and every picture is there at 1200 × 630. The visible text of every page is the same as before the upgrade. In Chromium, moving between pages updates all of it, with no errors in the console.

Not checked: the previews in the apps that show them and Google's rich results test, which both need the published site, and the exported players, which were not built for this change.
