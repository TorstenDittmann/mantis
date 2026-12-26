<script lang="ts">
  import { onMount } from "svelte";
  import { type Work } from "#lib/site.ts";
  import media from "#lib/media.json";
  import Acts from "./Acts.svelte";
  import { footage, picture, suspendPreviews } from "./media";

  let {
    work,
    shot = 0,
    close,
  }: { work: Work; shot?: number; close: () => void } = $props();
  const shots = $derived([work.img, ...(work.shots ?? [])]);
  let dialog: HTMLDialogElement;
  let open = $state(false);
  let failed = $state(false);
  const stills: Record<string, string> = media.stills;

  onMount(() => {
    suspendPreviews(true);
    dialog.showModal();
    open = true;
    return () => suspendPreviews(false);
  });

  function play(video: HTMLVideoElement) {
    video.src = footage(work.clip!, video);
    video.play().catch(() => {}); // Native controls are still available.
    return () => video.pause();
  }

  function move(event: KeyboardEvent) {
    if (event.target instanceof HTMLVideoElement || shots.length <= 1) return;
    if (event.key !== "ArrowRight" && event.key !== "ArrowLeft") return;
    event.preventDefault();
    shot =
      (shot + (event.key === "ArrowRight" ? 1 : -1) + shots.length) %
      shots.length;
  }
</script>

<svelte:window onkeydown={move} />
<dialog bind:this={dialog} aria-labelledby="preview-name" onclose={close}>
  <header>
    <h2 id="preview-name">{work.name}</h2>
    <button aria-label="Close preview" onclick={() => dialog.close()}>
      <svg aria-hidden="true" viewBox="0 0 24 24">
        <path d="m5 5 14 14M5 19 19 5" />
      </svg>
    </button>
  </header>
  <div class="stage">
    {#if !open}
      <!-- Wait for the dialog to have a width before choosing the recording. -->
    {:else if work.clip && shot === 0 && !failed}
      <video
        {@attach play}
        poster={picture(work.img, true)}
        aria-label={work.name + " recorded preview"}
        muted
        loop
        playsinline
        controls
        onerror={() => (failed = true)}
      ></video>
    {:else}
      <img
        src={stills[shots[shot]] ?? picture(shots[shot], true)}
        alt={work.name + ", view " + (shot + 1)}
      />
    {/if}
  </div>
  {#if shots.length > 1}
    <div class="strip" role="group" aria-label="Views">
      {#each shots as image, i (image)}
        <button
          aria-label={i === 0 && work.clip
            ? "Watch preview"
            : "View " + (i + 1)}
          aria-pressed={i === shot}
          onclick={() => (shot = i)}
        >
          <img src={picture(image, true)} alt="" />
          {#if i === 0 && work.clip}
            <svg aria-hidden="true"><use href="#play" /></svg>
          {/if}
        </button>
      {/each}
    </div>
  {/if}
  <div class="info">
    <p>{work.text}</p>
    <Acts {work} />
  </div>
</dialog>

<style>
  :global(html:has(dialog[open])) {
    overflow: hidden;
  }
  dialog {
    width: min(92vw, 960px);
    max-height: 92svh;
    border: 1px solid var(--line);
    border-radius: var(--r);
    color: var(--fg);
    background: var(--bg);
    padding: 0;
    overscroll-behavior: contain;
  }
  dialog::backdrop {
    background: #070604d9;
  }
  header,
  .strip {
    display: flex;
    align-items: center;
    gap: 8px;
    padding: 8px 20px;
  }
  header {
    justify-content: space-between;
  }
  h2 {
    font-size: 23px;
  }
  header button {
    display: grid;
    place-items: center;
    width: 44px;
    height: 44px;
    border-radius: 50%;
    background: var(--card);
  }
  .stage {
    background: black;
    aspect-ratio: 16/9;
    max-height: 58svh;
    width: 100%;
  }
  .stage > * {
    width: 100%;
    height: 100%;
    object-fit: contain;
  }
  .strip {
    overflow-x: auto;
    padding-block: 16px 4px;
  }
  .strip button {
    position: relative;
    flex: 0 0 clamp(68px, 11vw, 110px);
    border-radius: 8px;
    overflow: hidden;
  }
  .strip img {
    aspect-ratio: 16/10;
    object-fit: cover;
    width: 100%;
  }
  .strip svg {
    position: absolute;
    inset: 0;
    margin: auto;
    color: white;
    filter: drop-shadow(0 1px 3px #000);
  }
  .strip button[aria-pressed="true"] {
    outline: 2px solid var(--fg);
    outline-offset: 2px;
  }
  .info {
    padding: 16px 20px 20px;
    color: var(--body);
  }
  .info p {
    max-width: 66ch;
    margin-bottom: 8px;
  }
</style>
