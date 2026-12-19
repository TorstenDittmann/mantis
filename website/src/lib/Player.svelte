<script lang="ts">
  import media from "$lib/media.json";
  import { watchVisibility } from "./visibility";
  import type { Scene } from "./scenes";
  let { scene }: { scene: Scene } = $props();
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
<figure class={{ armor: manual }} data-scene={scene.name}>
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
        <button disabled={!shown} class="launch" onclick={toggle}>
          Launch scene <svg><use href="#play" /></svg>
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
  <figcaption>
    <div>
      <h3>{scene.name}</h3>
      <p>{scene.description}</p>
      {#if !available || failed}<small>
          Still image · Live preview unavailable
        </small>{/if}
    </div>
    <a
      href={"https://github.com/TorstenDittmann/mantis/tree/main/samples/" +
        scene.name.replace(" ", "")}
    >
      View source ↗
    </a>
  </figcaption>
</figure>
