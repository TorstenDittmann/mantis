<script lang="ts">
  import type { Section } from "$lib/server/guides";
  interface Link {
    slug: string;
    title: string;
  }
  let {
    data,
  }: {
    data: {
      slug: string;
      title: string;
      html: string;
      toc: { id: string; text: string }[];
      sections: Section[];
      previous?: Link;
      next?: Link;
    };
  } = $props();
  let query = $state("");
  const hits = $derived(
    query.trim()
      ? data.sections
          .flatMap((section) => section.items)
          .filter((item) =>
            item.title.toLowerCase().includes(query.trim().toLowerCase()),
          )
          .slice(0, 8)
      : [],
  );
</script>

<svelte:head>
  <title>{data.title} · Mantis guides</title>
  <meta
    name="description"
    content="{data.title}. One of the guides to Mantis, an open-source game engine in C#."
  />
</svelte:head>
<main class="reading">
  <div class="w docs">
    <aside>
      <div class="find">
        <input
          type="search"
          placeholder="Find a guide"
          aria-label="Find a guide"
          autocomplete="off"
          bind:value={query}
        />
        {#if query.trim()}
          <div class="results">
            {#each hits as hit (hit.slug)}
              <a href="guide-{hit.slug}.html"><b>{hit.title}</b></a>
            {:else}
              <p>No guide has that in its title.</p>
            {/each}
          </div>
        {/if}
      </div>
      <a class="all" href="guides.html">All guides</a>
      <nav aria-label="Guides">
        {#each data.sections as section (section.name)}
          <details
            open={section.items.some((item) => item.slug === data.slug)}
          >
            <summary>{section.name}</summary>
            {#each section.items as item (item.slug)}
              <a
                href="guide-{item.slug}.html"
                aria-current={item.slug === data.slug ? "page" : undefined}
                >{item.title}</a
              >
            {/each}
          </details>
        {/each}
      </nav>
    </aside>
    <article>
      <h1 class="dt">{data.title}</h1>
      <!-- eslint-disable-next-line svelte/no-at-html-tags -->
      <div class="prose" data-doc>{@html data.html}</div>
      <div class="nx">
        {#if data.previous}
          <a href="guide-{data.previous.slug}.html"
            ><small>Previous</small>{data.previous.title}</a
          >
        {:else}<span></span>{/if}
        {#if data.next}
          <a href="guide-{data.next.slug}.html"
            ><small>Next</small>{data.next.title}</a
          >
        {/if}
      </div>
    </article>
    {#if data.toc.length}
      <aside class="toc">
        <h2>On this page</h2>
        <nav aria-label="On this page">
          {#each data.toc as entry (entry.id)}
            <a href="#{entry.id}">{entry.text}</a>
          {/each}
        </nav>
      </aside>
    {/if}
  </div>
</main>
