<script lang="ts">
  import media from "#lib/media.json";
  import { watchVisibility } from "./visibility";
  import type { Scene } from "./scenes";
  let { scene }: { scene: Exclude<Scene, { controls: unknown }> } = $props();
  const manual = $derived(scene.slug === "armor");
  const path = $derived(manual ? "armor" : "films/" + scene.name);
  const players: string[] = media.players;
  const available = $derived(players.includes(path));
  let frame = $state<HTMLIFrameElement>();
  let enabled = $state<boolean>();
  let shown = $state(false);
  let reduced = $state(true);
  let loaded = $state(false);
  let ready = $state(false);
  let failed = $state(false);
  let active = $derived(!failed && shown && (enabled ?? (!manual && !reduced)));

  function observe(container: HTMLElement) {
    return watchVisibility(container, (visible, reduce) => {
      shown = visible;
      if (reduced !== reduce) enabled = undefined;
      reduced = reduce;
      if (visible && (enabled ?? (!manual && !reduce))) loaded = true;
    });
  }
  function toggle() {
    enabled = !active;
    if (enabled) loaded = true;
  }
  function receive(event: MessageEvent) {
    if (
      !frame ||
      event.source !== frame.contentWindow ||
      event.origin !== location.origin
    )
      return;
    if (event.data === "film-error") failed = true;
    if (event.data === "film-ready") ready = true;
  }
  $effect(() => {
    if (!frame || ready || failed) return;
    const timer = setTimeout(() => (failed = true), 45000);
    return () => clearTimeout(timer);
  });
  $effect(() => {
    if (!ready || !frame) return;
    const player = frame.contentWindow as
      (Window & { playFilm?: (play: boolean) => void }) | null;
    player?.playFilm?.(active);
    return () => player?.playFilm?.(false);
  });
</script>

<svelte:window onmessage={receive} />
<figure data-scene={scene.name}>
  <div class={["player", { ready }]} {@attach observe}>
    <img src={scene.poster} alt={scene.feature} />
    {#if available && !failed}
      {#if loaded}
        <iframe
          title={scene.name + " WebGPU scene"}
          tabindex="-1"
          bind:this={frame}
          src={"public/" + path + "/index.html"}
        ></iframe>
      {/if}
      {#if manual && !loaded}
        <button disabled={!shown} class="button launch" onclick={toggle}>
          <svg aria-hidden="true"><use href="#play" /></svg>Launch scene
        </button>
      {:else}
        <button
          disabled={!shown}
          onclick={toggle}
          aria-label={(active ? "Pause " : "Play ") + scene.name}
        >
          <svg><use href={active ? "#pause" : "#play"} /></svg>
        </button>
      {/if}
    {/if}
  </div>
  <figcaption class="page">
    <h1>{scene.name}</h1>
    <div>
      <p class="lead">{scene.description}</p>
      {#if !available || failed}
        <p class="missing">
          This is a still image. The live scene is not available here.
        </p>
      {/if}
      <a
        href={"https://github.com/TorstenDittmann/mantis/tree/main/samples/" +
          scene.name.replace(" ", "")}
      >
        View source
      </a>
    </div>
  </figcaption>
</figure>

<style>
  .player {
    position: relative;
    height: min(56.25vw, 82svh);
    min-height: 320px;
    overflow: hidden;
    background: var(--panel);
  }
  img,
  iframe {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    border: 0;
    object-fit: cover;
    pointer-events: none;
  }
  iframe {
    opacity: 0;
    transition: opacity 0.4s;
  }
  .ready iframe {
    opacity: 1;
  }
  button {
    position: absolute;
    right: clamp(20px, 5vw, 64px);
    bottom: clamp(16px, 3vw, 40px);
    display: flex;
    align-items: center;
    justify-content: center;
    gap: 10px;
    min-width: 56px;
    min-height: 56px;
    border-radius: 6px;
    background: white;
    color: var(--ground);
  }
  button:hover {
    background: #d9e2e7;
  }
  .launch {
    padding: 0 24px;
    background: var(--red);
    color: white;
  }
  .launch:hover {
    background: #c8444a;
  }
  figcaption {
    display: grid;
    grid-template-columns: minmax(0, 1.4fr) minmax(0, 1fr);
    gap: 18px clamp(28px, 5vw, 96px);
    align-items: start;
    padding-block: clamp(28px, 3.6vw, 56px);
  }
  .missing {
    margin-top: 10px;
  }
  a {
    display: inline-flex;
    align-items: center;
    min-height: 44px;
    margin-top: 10px;
  }
  @media (max-width: 800px) {
    figcaption {
      grid-template-columns: minmax(0, 1fr);
    }
  }
</style>
