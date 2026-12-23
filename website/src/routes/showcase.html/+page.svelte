<script lang="ts">
  import Header from "$lib/Header.svelte";
  import { scenes } from "$lib/scenes";
</script>

<svelte:head><title>Showcase · Mantis</title></svelte:head>
<Header />
<main class="page">
  <div class="intro">
    <h1>Showcase</h1>
    <p class="lead">
      Two games and five scenes made with Mantis. They run live in your browser
      and need WebGPU.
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
    padding-block: clamp(28px, 4vw, 56px) clamp(28px, 3.4vw, 44px);
  }
  .lead {
    margin-top: 12px;
  }
  ul {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: clamp(32px, 4vw, 52px) clamp(20px, 2.6vw, 36px);
    padding-bottom: var(--gap);
  }
  li:first-child {
    grid-column: span 2;
  }
  a {
    display: block;
    text-decoration: none;
  }
  img {
    width: 100%;
    aspect-ratio: 16/10;
    object-fit: cover;
    border-radius: 6px;
  }
  li:first-child img {
    aspect-ratio: 2;
  }
  .text {
    display: block;
    padding-top: 14px;
  }
  .text span {
    display: block;
    color: var(--muted);
  }
  b {
    font-size: 20px;
    font-weight: 600;
  }
  a:hover b {
    text-decoration: underline;
    text-decoration-thickness: 1px;
    text-underline-offset: 4px;
  }
  @media (max-width: 640px) {
    ul {
      display: grid;
      grid-template-columns: minmax(0, 1fr);
    }
    li:first-child {
      grid-column: auto;
    }
    li:first-child img {
      aspect-ratio: 16/10;
    }
  }
</style>
