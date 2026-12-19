**[Mantis website](../../website/README.md) · SvelteKit static migration**

SvelteKit and TypeScript now prerender all six routes at their original URLs. A clean build uses posters. The full build uses the existing montage and four WebGPU exports. First Light shares the pause hook but still waits for explicit launch.

From website/, `npm ci`, `npm run check` and `npm run build` passed on a clean copy. With the full build served on port 4173, `npm test` passed in Chromium, including nine feature previews, client-side scene changes and both fallback cases. The Release suite passed 822 tests with one skipped under the US English locale. Check mobile GPU performance on physical hardware before making performance claims.
