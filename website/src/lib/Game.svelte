<script lang="ts">
  import { onMount } from "svelte";
  import media from "$lib/media.json";
  let {
    name,
    path,
    image,
    alt,
    computer = false,
    wide = false,
  }: {
    name: string;
    path: string;
    image: string;
    alt: string;
    /** The game has no touch controls. */
    computer?: boolean;
    /** Fill the width of the page. */
    wide?: boolean;
  } = $props();
  const players: string[] = media.players;
  const available = $derived(players.includes(path));
  let ready = $state(false);
  let supported = $state(true);
  let pointer = $state(true);
  let started = $state(false);
  let frame = $state<HTMLIFrameElement>();
  onMount(() => {
    supported = "gpu" in navigator;
    pointer = matchMedia("(any-pointer: fine)").matches;
    ready = true;
  });
</script>

<div class={["game", { wide, small: !computer }]}>
  <img src={image} width="1920" height="1080" loading="lazy" {alt} />
  {#if started}
    <iframe
      title={name}
      src={"public/" + path + "/index.html"}
      allow="autoplay; fullscreen; gamepad"
      bind:this={frame}
      onload={() => frame?.focus()}
    ></iframe>
  {:else if !available && wide}
    <p>This is a still image. The game is not available here.</p>
  {:else if available && ready && computer && !pointer}
    <p>{name} needs a computer with a keyboard and mouse or a gamepad.</p>
  {:else if available && ready && supported}
    <button class="button" onclick={() => (started = true)}>
      <svg aria-hidden="true"><use href="#play" /></svg>Play
    </button>
  {:else if available && ready}
    <p>This browser has no WebGPU, so the game cannot run here.</p>
  {/if}
</div>

<style>
  .game {
    position: relative;
    aspect-ratio: 16/9;
    overflow: hidden;
    border-radius: 6px;
    background: var(--panel);
  }
  .wide {
    aspect-ratio: auto;
    height: min(56.25vw, 86svh);
    min-height: 320px;
    border-radius: 0;
  }
  img,
  iframe {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    border: 0;
    object-fit: cover;
  }
  button,
  p {
    position: absolute;
    left: 50%;
    top: 50%;
    transform: translate(-50%, -50%);
  }
  .button {
    min-height: 56px;
    padding: 0 28px 0 24px;
    font-size: 19px;
  }
  p {
    padding: 12px 18px;
    border-radius: 6px;
    width: max-content;
    max-width: calc(100% - 32px);
    background: var(--ground);
  }
  @media (max-width: 640px) {
    .small {
      aspect-ratio: 4/5;
      height: auto;
    }
  }
</style>
