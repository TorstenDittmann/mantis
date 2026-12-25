<script lang="ts">
  import Meta from "#lib/Meta.svelte";
  import { pages, trail, work } from "#lib/pages.ts";
  import GamePage from "#lib/GamePage.svelte";
  import Header from "#lib/Header.svelte";
  import Player from "#lib/Player.svelte";
  import Premiere from "#lib/Premiere.svelte";
  import type { PageProps } from "./$types";
  let { data }: PageProps = $props();
  const slug = $derived(data.scene.slug);
  const kind = $derived(
    "controls" in data.scene
      ? "game"
      : slug === "bridge-wakes"
        ? "film"
        : "scene",
  );
</script>

<Meta
  {...pages[slug]}
  path="{slug}.html"
  card={slug}
  data={[
    work(slug, kind),
    trail(["Showcase", "showcase.html"], [data.scene.name, slug + ".html"]),
  ]}
/>
{#if data.scene.slug === "bridge-wakes"}
  <Premiere />
{:else}
  <Header />
  <main>
    {#key data.scene.slug}
      {#if "controls" in data.scene}
        <GamePage scene={data.scene} />
      {:else}
        <Player scene={data.scene} />
      {/if}
    {/key}
    <nav class="page" aria-label="Scenes">
      <a href="showcase.html">All scenes</a>
      <a href={data.next.slug + ".html"}>Next: {data.next.name}</a>
    </nav>
  </main>
{/if}

<style>
  nav {
    display: flex;
    flex-wrap: wrap;
    justify-content: space-between;
    gap: 4px 24px;
    padding-block: 20px 40px;
  }
  a {
    display: flex;
    align-items: center;
    min-height: 44px;
  }
</style>
