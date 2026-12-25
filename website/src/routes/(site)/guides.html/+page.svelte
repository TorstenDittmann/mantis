<script lang="ts">
  import Head from "#lib/site/Head.svelte";
  import type { PageProps } from "./$types";
  let { data }: PageProps = $props();
  const [start, ...rest] = $derived(data.sections);
</script>

<Head name="guides" title="Guides" lead="Every guide to the engine, by subject." />
<main>
  <div class="w">
    <div class="gstart">
      {#each start.items.slice(0, 3) as item, i (item.slug)}
        <a href="guide-{item.slug}.html">
          <small>{i + 1}</small>
          <b>{item.title}</b>
        </a>
      {/each}
    </div>
    <div class="gidx">
      {#each rest as section (section.name)}
        <section>
          <h2>{section.name}</h2>
          <ul>
            {#each section.items as item (item.slug)}
              <li><a href="guide-{item.slug}.html">{item.title}</a></li>
            {/each}
          </ul>
        </section>
      {/each}
    </div>
  </div>
</main>
