<script lang="ts">
  import Header from "$lib/Header.svelte";
  import Player from "$lib/Player.svelte";
  import Premiere from "$lib/Premiere.svelte";
  import type { PageProps } from "./$types";
  let { data }: PageProps = $props();
</script>

<svelte:head><title>{data.scene.name} · Mantis</title></svelte:head>
{#if data.scene.slug === "bridge-wakes"}
  <Premiere />
{:else}
  <Header />
  <main>
    {#key data.scene.slug}
      <Player scene={data.scene} />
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
