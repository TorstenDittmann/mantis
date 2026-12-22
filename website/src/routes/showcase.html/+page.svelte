<script lang="ts">
  import Header from "$lib/Header.svelte";
  import { scenes } from "$lib/scenes";
</script>

<svelte:head><title>Showcase · Mantis</title></svelte:head>
<Header />
<main>
  <div class="intro">
    <h1>Showcase</h1>
    <p class="lead">
      Five demo scenes. Each one is drawn live in your browser and needs WebGPU.
    </p>
  </div>
  <ul>
    {#each scenes as scene (scene.slug)}
      <li>
        <a href={scene.slug + ".html"}>
          <img src={scene.poster} alt="" />
          <span class="text">
            <b>{scene.name}</b>
            <span>{scene.feature}</span>
          </span>
        </a>
      </li>
    {/each}
  </ul>
</main>

<style>
  .intro {
    padding: clamp(20px, 3.4vw, 60px) var(--gutter) clamp(28px, 3.2vw, 56px);
  }
  .lead {
    margin-top: 18px;
  }
  ul {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    background: var(--ink);
  }
  li:first-child {
    grid-column: span 2;
  }
  a {
    position: relative;
    display: block;
    overflow: hidden;
    height: 100%;
    color: var(--paper);
    text-decoration: none;
  }
  img {
    width: 100%;
    aspect-ratio: 16/10;
    object-fit: cover;
  }
  li:first-child img {
    aspect-ratio: 21/10;
  }
  .text {
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    justify-content: space-between;
    gap: 2px 20px;
    padding: 18px var(--gutter) 34px;
  }
  b {
    font: 800 clamp(24px, 2.7vw, 46px)/1.05 var(--display);
    font-stretch: 78%;
    letter-spacing: -0.02em;
    transition: font-stretch 0.35s cubic-bezier(0.3, 0, 0.1, 1);
  }
  a:hover b,
  a:focus-visible b {
    font-stretch: 116%;
    color: var(--green);
  }
  a:focus-visible {
    outline: 4px solid var(--green);
    outline-offset: -4px;
  }
  @media (max-width: 640px) {
    ul {
      display: block;
    }
    li:first-child img {
      aspect-ratio: 16/10;
    }
  }
</style>
