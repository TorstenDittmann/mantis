<script lang="ts">
  // The title, description, preferred address, link preview and structured data of a page.
  import { address } from "#lib/pages.ts";
  let {
    title,
    description,
    path,
    card,
    headline = title,
    type = "website",
    data,
  }: {
    title: string;
    description: string;
    /** The address of the page below the site root. The home page has an empty one. */
    path: string;
    /** The name of the preview picture, drawn by src/lib/server/cards.ts. */
    card: string;
    headline?: string;
    type?: "website" | "article";
    data: object[];
  } = $props();
  const url = $derived(address(path));
  const image = $derived(address(`og/${card}.jpg`));
  // A "<" in the data could close the script element.
  const json = $derived(
    JSON.stringify({ "@context": "https://schema.org", "@graph": data }).replace(
      /</g,
      "\\u003c",
    ),
  );
</script>

<svelte:head>
  <title>{title}</title>
  <meta name="description" content={description} />
  <link rel="canonical" href={url} />
  <meta property="og:site_name" content="Mantis" />
  <meta property="og:type" content={type} />
  <meta property="og:title" content={title} />
  <meta property="og:description" content={description} />
  <meta property="og:url" content={url} />
  <meta property="og:image" content={image} />
  <meta property="og:image:type" content="image/jpeg" />
  <meta property="og:image:width" content="1200" />
  <meta property="og:image:height" content="630" />
  <meta property="og:image:alt" content="{headline}, with the Mantis logo" />
  <meta name="twitter:card" content="summary_large_image" />
  <!-- eslint-disable-next-line svelte/no-at-html-tags -->
  {@html `<script type="application/ld+json">${json}<\/script>`}
</svelte:head>
