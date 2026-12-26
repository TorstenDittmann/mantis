<script lang="ts">
  import media from "#lib/media.json";
  import Recording from "./Recording.svelte";
  import { watchVisibility } from "./visibility";
  import type { Scene } from "./scenes";
  let {
    scene,
  }: {
    scene: Exclude<Scene, { controls: unknown } | { slug: "bridge-wakes" }>;
  } = $props();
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
  let supported = $state(true);
  let failed = $state(false);
  let orbit = $state(false);
  const live = $derived(available && supported && !failed);
  const active = $derived(live && shown && (enabled ?? (!manual && !reduced)));

  function observe(container: HTMLElement) {
    supported = !!navigator.gpu;
    return watchVisibility(
      container,
      (visible, reduce) => {
        shown = visible;
        if (reduced !== reduce) enabled = undefined;
        reduced = reduce;
        if (active) loaded = true;
      },
      0.15,
    );
  }
  function toggle() {
    enabled = !active;
    if (enabled) loaded = true;
  }
  function fail() {
    failed = true;
    ready = loaded = orbit = false;
  }
  function receive(event: MessageEvent) {
    if (
      !frame ||
      event.source !== frame.contentWindow ||
      event.origin !== location.origin
    )
      return;
    if (event.data === "film-error") fail();
    if (event.data === "film-ready") ready = true;
  }
  $effect(() => {
    if (!frame || ready || failed) return;
    const timer = setTimeout(fail, 120000);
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
  <div class={["player", { ready, orbit }]} {@attach observe}>
    {#if !live && "clip" in scene}
      <Recording name={scene.name} clip={scene.clip} poster={scene.poster} />
    {:else}
      <img src={scene.poster} alt={scene.alt} />
    {/if}
    {#if live}
      {#if loaded}
        <iframe
          title={scene.name + " WebGPU scene"}
          tabindex="-1"
          bind:this={frame}
          src={"public/" + path + "/index.html"}
        ></iframe>
      {/if}
      <div class="controls">
        {#if !loaded}
          <button disabled={!shown} class="button" onclick={toggle}>
            <svg aria-hidden="true"><use href="#play" /></svg>Launch scene
          </button>
        {:else if !ready}
          <span role="status">Loading {scene.name}…</span>
          <button
            onclick={() => {
              enabled = false;
              loaded = false;
            }}
          >
            Cancel
          </button>
        {:else}
          {#if manual}
            <button aria-pressed={orbit} onclick={() => (orbit = !orbit)}>
              Orbit camera
            </button>
          {/if}
          <button
            disabled={!shown}
            onclick={toggle}
            aria-label={(active ? "Pause " : "Play ") + scene.name}
          >
            <svg aria-hidden="true">
              <use href={active ? "#pause" : "#play"} />
            </svg>
          </button>
        {/if}
      </div>
    {/if}
  </div>
  <figcaption class="page">
    <div>
      <p class="feature">{scene.feature}</p>
      <h1>{scene.name}</h1>
    </div>
    <div>
      <p class="lead">{scene.description}</p>
      {#if orbit}
        <p class="note">
          Drag to orbit, pinch or scroll to zoom, and double-click to reset.
        </p>
      {/if}
      {#if !live}
        <p class="note" role="status">
          {#if !available}
            The live scene is unavailable in this build.
          {:else if !supported}
            Live playback requires a browser with WebGPU.
          {:else}
            The scene could not load.
            <button
              class="retry"
              onclick={() => {
                failed = false;
                enabled = loaded = true;
              }}
            >
              Try again
            </button>
          {/if}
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
  .orbit iframe {
    pointer-events: auto;
  }
  .controls {
    position: absolute;
    right: clamp(16px, 4vw, 56px);
    bottom: clamp(12px, 3vw, 36px);
    left: 16px;
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: flex-end;
    gap: 8px;
  }
  .controls button,
  .controls span {
    display: flex;
    align-items: center;
    justify-content: center;
    min-width: 48px;
    min-height: 48px;
    border-radius: 24px;
    font-size: 16px;
    padding: 0 15px;
  }
  .controls button:not(.button),
  .controls span {
    background: #0f181ee8;
    color: white;
    box-shadow: inset 0 0 0 1px #ffffff42;
  }
  .controls button:not(.button):hover,
  .controls button[aria-pressed="true"] {
    background: white;
    color: var(--ground);
  }
  .retry {
    text-decoration: underline;
    text-underline-offset: 4px;
  }
  figcaption {
    display: grid;
    grid-template-columns: minmax(0, 1.4fr) minmax(0, 1fr);
    gap: 18px clamp(28px, 5vw, 96px);
    align-items: start;
    padding-block: clamp(28px, 3.6vw, 56px);
  }
  .feature {
    color: var(--muted);
    margin-bottom: 6px;
  }
  .note {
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
