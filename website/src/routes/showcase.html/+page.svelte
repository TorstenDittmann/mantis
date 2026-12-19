<script lang="ts">
  import Header from "$lib/Header.svelte";
  import { scenes } from "$lib/scenes";
</script>

<svelte:head><title>Scene showcase · Mantis</title></svelte:head>
<Header />
<main class="wrap collection">
  <small>WebGPU</small>
  <h2>Scene showcase</h2>
  <div class="gallery">
    {#each scenes as scene (scene.slug)}
      <a href={scene.slug + ".html"}>
        <img src={scene.poster} alt="" />
        <div>
          <h3>{scene.name} ↗</h3>
          <p>{scene.feature}</p>
        </div>
      </a>
    {/each}
  </div>
</main>
