<script lang="ts">
  import { onMount } from "svelte";
  import media from "$lib/media.json";
  let ready = $state(false);
  let supported = $state(true);
  let started = $state(false);
  let frame = $state<HTMLIFrameElement>();
  onMount(() => {
    supported = "gpu" in navigator;
    ready = true;
  });
</script>

<div class="game">
  <img
    src="images/starter.webp"
    width="1920"
    height="1080"
    loading="lazy"
    alt="A rescue boat on a small board of sea tiles with three ducks, palm islands and a lighthouse"
  />
  {#if started}
    <iframe
      title="The Mantis starter game"
      src="public/starter/index.html"
      allow="autoplay; fullscreen; gamepad"
      bind:this={frame}
      onload={() => frame?.focus()}
    ></iframe>
  {:else if media.starter && ready && supported}
    <button class="button" onclick={() => (started = true)}>
      <svg aria-hidden="true"><use href="#play" /></svg>Play
    </button>
  {:else if media.starter && ready}
    <p>This browser has no WebGPU, so the game cannot run here.</p>
  {/if}
</div>

<style>
  .game {
    position: relative;
    aspect-ratio: 16/9;
    overflow: hidden;
    border-radius: 6px;
    background: #10408f;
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
    .game {
      aspect-ratio: 4/5;
    }
  }
</style>
