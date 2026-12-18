# Mantis landing page

A SvelteKit site with 20 variants of the Mantis landing page. The index at `/` links to each variant at `/01/` to `/20/`. Each scene tile shows a screenshot and loads the live WebGL build in the page when you select it.

## Develop

```sh
npm install
npm run dev
```

## Build

```sh
npm run build
```

The static site is written to `build/`. Paths are relative, so the folder can be served from any subpath.

## Content

- `src/lib/variants.ts`: headline, copy, theme and layout of each variant.
- `src/lib/data.ts`: scenes, their screenshots and the URLs of their live builds.
- `static/images/`: screenshots rendered by Mantis.
- `src/lib/fonts/`: Geist, under the SIL Open Font License (`OFL.txt`).
