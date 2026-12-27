<script lang="ts">
  import { onMount, tick } from "svelte";
  import { footage } from "./site/media";
  import { watchVisibility } from "./visibility";

  let {
    name,
    clip,
    poster,
    requested = false,
  }: {
    name: string;
    clip: string;
    poster: string;
    requested?: boolean;
  } = $props();
  let video: HTMLVideoElement;
  let started = $state(false);
  let failed = $state(false);

  onMount(() => {
    if (requested) void play();
  });

  async function play() {
    if (!video.src) video.src = footage(clip, video);
    started = true;
    video.play().catch(() => (started = false));
    await tick();
    video?.focus({ preventScroll: true });
  }

  function observe(node: HTMLVideoElement) {
    return watchVisibility(node, (shown) => {
      if (!shown) node.pause();
    });
  }
</script>

<video
  {@attach observe}
  bind:this={video}
  aria-label={name + " recorded preview"}
  {poster}
  controls={started}
  muted
  playsinline
  preload="none"
  onerror={() => (failed = true)}
></video>
{#if failed}
  <span role="status">Preview unavailable</span>
{:else if !started}
  <button class="button" onclick={play}>
    <svg aria-hidden="true"><use href="#play" /></svg>Watch preview
  </button>
{/if}

<style>
  video {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    background: black;
  }
  button,
  span {
    position: absolute;
    bottom: 18px;
    right: 18px;
  }
  span {
    padding: 8px 16px;
    border-radius: 24px;
    background: #0f181ee8;
    color: white;
  }
</style>
