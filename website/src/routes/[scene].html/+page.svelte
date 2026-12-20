<script lang="ts">
  import Premiere from "$lib/Premiere.svelte";
  import Header from "$lib/Header.svelte";
  import Player from "$lib/Player.svelte";
  import type { PageProps } from "./$types";
  let { data }: PageProps = $props();
</script>

<svelte:head><title>{data.scene.name} · Mantis</title></svelte:head>
{#if data.scene.slug === "bridge-wakes"}
  <Premiere />
{:else}
  <Header />
  <main class="wrap collection">
    <div class="scene-links">
      <a href="showcase.html">← Showcase</a>
      <a href={data.next.slug + ".html"}>{data.next.name} →</a>
    </div>
    {#key data.scene.slug}
      <Player scene={data.scene} />
    {/key}
  </main>
{/if}
