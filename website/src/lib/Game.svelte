<script lang="ts">
  import { onMount } from "svelte";
  import media from "#lib/media.json";
  import Recording from "./Recording.svelte";
  let {
    name,
    path,
    image,
    clip,
    alt,
    computer = false,
  }: {
    name: string;
    path: string;
    image: string;
    /** A recording to watch before the download. */
    clip?: string;
    alt: string;
    /** The game has no touch controls. */
    computer?: boolean;
  } = $props();
  const players: string[] = media.players;
  const available = $derived(players.includes(path));
  let ready = $state(false);
  let supported = $state(true);
  let pointer = $state(true);
  let mode = $state<"poster" | "game" | "preview">("poster");
  let frame = $state<HTMLIFrameElement>();
  const reason = $derived(
    !available
      ? "The playable game is unavailable in this build."
      : ready && computer && !pointer
        ? name + " needs a computer with a keyboard and mouse or a gamepad."
        : ready && !supported
          ? "This browser does not support WebGPU."
          : "",
  );
  onMount(() => {
    supported = !!navigator.gpu;
    pointer = matchMedia("(any-pointer: fine)").matches;
    ready = true;
  });
</script>

<div class={["game", { touch: !computer && !reason && mode !== "preview" }]}>
  {#if clip && (reason || mode === "preview")}
    <Recording {name} {clip} poster={image} requested={mode === "preview"} />
  {:else if mode === "game"}
    <iframe
      title={name}
      src={"public/" + path + "/index.html"}
      allow="autoplay; fullscreen; gamepad"
      bind:this={frame}
      onload={() => frame?.focus()}
    ></iframe>
  {:else}
    <img src={image} width="1920" height="1080" {alt} />
    {#if ready && !reason}
      <div class="choices">
        <button class="button" onclick={() => (mode = "game")}>
          <svg aria-hidden="true"><use href="#play" /></svg>Play
        </button>
        {#if clip}
          <button class="button light" onclick={() => (mode = "preview")}>
            Watch preview
          </button>
        {/if}
      </div>
    {/if}
  {/if}
</div>
{#if reason}
  <p class="page">{reason}</p>
{:else if mode !== "poster"}
  <div class="page">
    <button class="close" onclick={() => (mode = "poster")}>
      {mode === "game" ? "Close game" : "Close preview"}
    </button>
  </div>
{/if}

<style>
  .game {
    position: relative;
    height: min(56.25vw, 86svh);
    min-height: min(56.25vw, 320px);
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
  }
  .choices {
    position: absolute;
    inset: 0;
    display: flex;
    flex-wrap: wrap;
    align-content: center;
    align-items: center;
    justify-content: center;
    gap: 10px;
    background: #08111738;
  }
  .close {
    min-height: 44px;
    text-decoration: underline;
    text-underline-offset: 4px;
  }
  .button {
    min-height: 56px;
    padding: 0 28px 0 24px;
    font-size: 19px;
  }
  p {
    padding-top: 14px;
    color: var(--muted);
  }
  @media (max-width: 640px) {
    .button {
      min-height: 48px;
      padding: 0 16px;
      font-size: 16px;
    }
    .touch {
      aspect-ratio: 4/5;
      height: auto;
    }
  }
</style>
