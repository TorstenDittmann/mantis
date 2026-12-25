<script lang="ts">
  import { onMount } from "svelte";
  import media from "#lib/media.json";
  import type Breakdown from "./Breakdown.svelte";
  import type { Report } from "./film";

  type Film = {
    tick: number;
    report(): Report;
    play(): void;
    pause(): void;
    audio(context: AudioContext | null): void;
  };
  const paths: string[] = media.players;
  const installed = paths.includes("films/BridgeWakes");
  let phase = $state<
    "poster" | "loading" | "playing" | "paused" | "end" | "making" | "error"
  >("poster");
  let frame: HTMLIFrameElement | undefined;
  function attach(element: HTMLIFrameElement) {
    frame = element;
    return () => {
      frame = undefined;
    };
  }
  let player: Film | undefined;
  let audio: AudioContext | undefined;
  let interactive = $state(false);
  let muted = $state(true);
  let blocked = $state(false);
  let seconds = $state(0);
  let loadingText = $state("Loading the scene…");
  let controls = $state(true);
  let Details = $state<typeof Breakdown>();
  let report = $state.raw<Report>();
  let timer: ReturnType<typeof setTimeout>;
  let timeout: ReturnType<typeof setTimeout>;
  let url = $state("");
  let error = $state("");
  let live = $derived(phase === "playing" || phase === "paused");
  let loaded = $derived(
    phase === "loading" ||
      live ||
      phase === "end" ||
      (phase === "making" && report !== undefined),
  );

  function reveal() {
    controls = true;
    clearTimeout(timer);
    timer = setTimeout(() => (controls = false), 2450);
  }

  // A click owns audio activation. A slow network must never consume the gesture.
  function sound(enabled: boolean) {
    if (!enabled) {
      muted = true;
      blocked = false;
      player?.audio(null);
      return;
    }
    function failed() {
      muted = true;
      blocked = true;
      player?.audio(null);
    }
    try {
      audio ??= new AudioContext();
      const context = audio;
      muted = false;
      blocked = false;
      player?.audio(context);
      void context.resume().catch(failed);
      setTimeout(() => {
        if (
          !muted &&
          phase === "playing" &&
          !document.hidden &&
          context.state !== "running"
        )
          failed();
      }, 1500);
    } catch {
      failed();
    }
  }

  function fail(message: string) {
    clearTimeout(timeout);
    player?.pause();
    player?.audio(null);
    player = undefined;
    error = message;
    phase = "error";
  }

  function start(withSound: boolean) {
    if (!("gpu" in navigator) || !navigator.gpu) {
      fail(
        "WebGPU is unavailable. Open this page in a WebGPU browser with hardware acceleration enabled.",
      );
      return;
    }
    sound(withSound);
    loadingText = "Loading the scene…";
    phase = "loading";
    const params = new URLSearchParams(location.search);
    const native = params.get("scale") === "1";
    const query = new URLSearchParams({
      premiere: "1",
      quality: "standard",
      budget: native ? "off" : "16.67",
      scale: native ? "1" : "0.75-1",
    });
    if (params.get("jump") === "1") query.set("jump", "1");
    else if (params.get("salvo") === "1") query.set("salvo", "1");
    const fast = media.bridgeStreaming && params.get("quality") !== "full";
    if (fast || params.get("taa") === "off") query.set("taa", "off");
    if (fast || params.get("fx") === "fast") query.set("fx", "fast");
    if (params.get("profile") === "1") query.set("profile", "1");
    url = "public/films/BridgeWakes/index.html?" + query;
    timeout = setTimeout(
      () =>
        fail(
          "The film took too long to load. Check the connection and try again.",
        ),
      240000,
    );
  }

  function receive(event: MessageEvent) {
    const owner = frame?.contentWindow;
    if (!owner || event.source !== owner || event.origin !== location.origin)
      return;
    if (
      event.data?.type === "film-progress" &&
      phase === "loading" &&
      typeof event.data.message === "string"
    ) {
      loadingText = event.data.message;
    } else if (event.data === "film-error") {
      fail("The scene could not start. Check WebGPU and reload the film.");
    } else if (event.data === "film-ready" && phase === "loading") {
      clearTimeout(timeout);
      player = (owner as Window & { mantisFilm: Film }).mantisFilm;
      if (!player) return fail("The player failed to load.");
      if (!muted && audio?.state !== "running" && !document.hidden) {
        muted = true;
        blocked = true;
      }
      player.audio(muted ? null : (audio ?? null));
      play();
    } else if (event.data === "film-ended") {
      seconds = 75;
      phase = "end";
    }
  }

  function play() {
    const params = new URLSearchParams(location.search);
    seconds =
      params.get("jump") === "1"
        ? 54.9
        : params.get("salvo") === "1"
          ? 29.5
          : 0;
    window.scrollTo({ top: 0, behavior: "instant" });
    phase = "playing";
    if (!muted && !document.hidden)
      void audio?.resume().catch(() => sound(false));
    player?.play();
    reveal();
  }
  function toggle() {
    if (phase === "playing") {
      player?.pause();
      void audio?.suspend();
      phase = "paused";
    } else if (phase === "paused") {
      if (!muted) sound(true);
      player?.play();
      phase = "playing";
      reveal();
    }
  }
  function visibility() {
    if (document.hidden) void audio?.suspend();
    else if (phase === "playing" && !muted) sound(true);
  }
  function keys(e: KeyboardEvent) {
    if (!live || e.altKey || e.ctrlKey || e.metaKey || e.repeat) return;
    if (e.code === "Space" && !(e.target instanceof HTMLButtonElement)) {
      e.preventDefault();
      toggle();
    }
    if (e.code === "KeyM") sound(muted);
    reveal();
  }
  async function making() {
    try {
      report = player?.report();
      Details = (await import("./Breakdown.svelte")).default;
      phase = "making";
      window.scrollTo({ top: 0, behavior: "instant" });
    } catch {
      error =
        "The breakdown could not load. Check your connection and try again.";
    }
  }
  onMount(() => {
    interactive = true;
    if (new URLSearchParams(location.search).get("making") === "1")
      void making();
    const clock = setInterval(() => {
      if (phase === "playing" && player) seconds = Math.floor(player.tick / 60);
    }, 250);
    return () => {
      clearTimeout(timer);
      clearTimeout(timeout);
      clearInterval(clock);
      player?.pause();
      void audio?.close();
    };
  });
</script>

<svelte:window
  onmessage={receive}
  onkeydown={keys}
  onpointermove={reveal}
  onpointerdown={reveal}
/>
<svelte:document onvisibilitychange={visibility} />
<main class={["premiere", { watching: live, reading: phase === "making" }]}>
  {#if loaded}
    <iframe
      title="The Bridge Wakes, rendered live by Mantis"
      src={url}
      {@attach attach}
      tabindex="-1"
      allow="autoplay; fullscreen"
      class={{ visible: live || phase === "end" }}
    ></iframe>
  {/if}
  {#if phase === "making" && Details}
    <Details {report} replay={play} />
  {:else if live}
    <div
      class={[
        "transport",
        { hide: !controls && phase === "playing" && !blocked },
      ]}
    >
      <button
        onclick={toggle}
        aria-label={phase === "paused" ? "Resume" : "Pause"}
      >
        <svg aria-hidden="true">
          <use href={phase === "paused" ? "#play" : "#pause"} />
        </svg>
        {phase === "paused" ? "Resume" : "Pause"}
      </button>
      <span>
        0{Math.floor(seconds / 60)}:{String(seconds % 60).padStart(2, "0")}
      </span>
      <progress max="75" value={seconds} aria-label="Film progress"></progress>
      <span>01:15</span>
      <button onclick={() => sound(muted)}>
        {blocked ? "Retry sound" : muted ? "Unmute" : "Mute"}
      </button>
    </div>
  {:else}
    <div class={["veil", { final: phase === "end" }]}></div>
    <nav>
      <a class="brand" href="./"><img src="mark.svg" alt="" /> Mantis</a>
      <a href="showcase.html">
        <span aria-hidden="true">←</span> Scene showcase
      </a>
    </nav>
    <section>
      <div class="eyebrow">
        <i></i>
        {phase === "end" ? "Rendered in real time with Mantis" : "WebGPU film"}
        <b></b> 01:15
      </div>
      <h1>The Bridge<br />Wakes</h1>
      {#if error}<p role="alert">{error}</p>{/if}
      {#if !installed}
        <p>
          The WebGPU film is unavailable in this build. The poster is a frame
          from Mantis.
        </p>
      {:else if !interactive}
        <a class="standalone" href="public/films/BridgeWakes/index.html">
          Open WebGPU film <span aria-hidden="true">↗</span>
        </a>
      {:else if phase === "loading"}
        <p role="status" class="loading">{loadingText}</p>
      {:else if phase === "end"}
        <div class="actions">
          <button class="primary" onclick={play}>
            <svg aria-hidden="true"><use href="#play" /></svg>Replay
          </button>
          <button onclick={making}>
            How we made it <span aria-hidden="true">↗</span>
          </button>
        </div>
      {:else if phase === "error"}
        <button
          class="primary"
          onclick={() => {
            phase = "poster";
            error = "";
          }}
        >
          Back to poster
        </button>
      {:else}
        <div class="actions">
          <button class="primary" onclick={() => start(true)}>
            <svg aria-hidden="true"><use href="#play" /></svg>Play with sound
          </button>
          <button onclick={() => start(false)}>Play muted</button>
        </div>
      {/if}
      {#if media.bridgeStreaming && phase === "poster"}
        <p class="download">
          WebGPU required · 20 MB to start · Textures stream as you ride
        </p>
      {:else if media.bridgeRecording && phase !== "end"}
        <a
          class="recording"
          href="public/bridge-wakes.mp4"
          data-sveltekit-reload
        >
          Watch recording <span>1080p · 60 fps</span>
        </a>
      {/if}
    </section>
    <div class="notes">
      {#if phase === "poster" || phase === "error"}
        <a class="making-link" href="?making=1" data-sveltekit-reload>
          How we made it <span aria-hidden="true">↗</span>
        </a>
      {/if}
      <span>Real-time 3D · Contains lightning flashes</span>
      <a href="public/bridge-credits.txt">Credits</a>
    </div>
  {/if}
</main>

<style>
  :global(body:has(.premiere) footer) {
    display: none;
  }
  .premiere {
    position: relative;
    width: 100%;
    min-height: 100svh;
    display: flex;
    flex-direction: column;
    isolation: isolate;
    background: #060b0f url("/images/bridge/poster.webp") 62% center / cover
      no-repeat;
    color: #f7f7f4;
    --pad: clamp(22px, 6vw, 110px);
  }
  .premiere.reading {
    background: #060a0d;
  }
  .premiere.watching {
    background: black;
    justify-content: center;
    height: 100dvh;
    overflow: hidden;
  }
  iframe {
    position: absolute;
    inset: 0;
    margin: auto;
    height: min(100dvh, 56.25vw);
    width: min(100vw, 177.77778dvh);
    border: 0;
    opacity: 0;
    pointer-events: none;
    background: black;
  }
  iframe.visible {
    opacity: 1;
  }
  .veil {
    position: absolute;
    inset: 0;
    background:
      linear-gradient(90deg, #02080ce8, #06141c80 42%, transparent 80%),
      linear-gradient(
        0deg,
        #040a10ed,
        transparent 43%,
        #040e1859 88%,
        #020609a8
      );
  }
  .veil.final {
    background:
      linear-gradient(90deg, #02080cf5, #02080c99 53%, #040a1059),
      linear-gradient(0deg, #02080cbb, transparent);
  }
  nav,
  .notes {
    position: relative;
    display: flex;
    justify-content: space-between;
    align-items: center;
    padding: clamp(19px, 4.1vh, 52px) var(--pad);
    font-weight: 550;
  }
  nav {
    background: none;
    border: none;
    inset: auto;
    transform: none;
    gap: 12px;
  }
  .notes {
    font-size: 13px;
    color: #d6dfe4;
    font-weight: 450;
    gap: 24px;
  }
  .making-link {
    min-height: 44px;
    font-size: 15px;
    color: white;
    white-space: nowrap;
  }
  .making-link span {
    color: var(--lime);
  }
  @media (max-width: 600px) {
    .notes {
      flex-wrap: wrap;
      gap: 4px 14px;
    }
    .notes > span {
      order: 3;
      width: 100%;
    }
  }
  .brand {
    font-size: 24px;
  }
  section {
    position: relative;
    margin: auto 0;
    padding: 36px var(--pad);
  }
  .eyebrow {
    display: flex;
    align-items: center;
    gap: 13px;
    font:
      600 clamp(10px, 1vw, 13px)/1.4 "DM Sans",
      sans-serif;
    letter-spacing: 0.2em;
    text-transform: uppercase;
  }
  .eyebrow i {
    width: 9px;
    height: 9px;
    border-radius: 50%;
    background: var(--lime);
    box-shadow: 0 0 16px #ccff9380;
  }
  .eyebrow b {
    height: 1px;
    width: 40px;
    background: #b7c1c7;
  }
  h1 {
    margin: 0.25em 0 0.42em -0.042em;
    font:
      700 clamp(62px, min(9.5vw, 15vh), 162px)/0.88 "Space Grotesk",
      Arial,
      sans-serif;
    letter-spacing: -0.065em;
  }
  .actions {
    display: flex;
    flex-wrap: wrap;
    gap: 12px;
  }
  section button,
  .loading {
    min-height: 54px;
    padding: 0 25px;
    border: 1px solid #edffff66;
    border-radius: 44px;
    font:
      600 16px "DM Sans",
      sans-serif;
    background: #08142296;
  }
  .download {
    font-size: 13px;
    margin: 14px 0 0;
    color: #cbd5d8;
  }
  .recording {
    display: flex;
    align-items: center;
    gap: 12px;
    width: fit-content;
    min-height: 44px;
    margin-top: 10px;
    font-weight: 600;
    font-size: 15px;
    text-decoration: underline;
    text-underline-offset: 4px;
    text-decoration-color: #ffffff60;
  }
  .recording span {
    font-size: 12px;
    font-weight: 450;
    color: #c8d3da;
  }
  .standalone {
    display: inline-flex;
    align-items: center;
    min-height: 54px;
    padding: 0 25px;
    border-radius: 44px;
    gap: 10px;
    font-weight: 600;
  }
  .primary,
  .standalone {
    background: var(--lime);
    border-color: transparent;
    color: #12210a;
  }
  .primary:hover {
    background: #d7ffaf;
    color: #070d06;
  }
  p {
    max-width: 32em;
    margin: 18px 0;
    color: #e7edf1;
  }
  .loading {
    display: inline-flex;
    align-items: center;
    margin: 0;
  }
  .transport {
    display: flex;
    gap: 18px;
    align-items: center;
    background: linear-gradient(transparent, #000e);
    padding: 46px 4vw 25px;
    position: absolute;
    bottom: 0;
    left: 0;
    right: 0;
    font-variant-numeric: tabular-nums;
    transition: opacity 0.4s;
  }
  .transport.hide:not(:focus-within):not(:hover) {
    opacity: 0;
  }
  .transport button {
    min-height: 44px;
    font-weight: 600;
  }
  progress {
    accent-color: var(--lime);
    height: 4px;
    flex: 1;
    width: 20px;
  }
  @media (max-width: 650px) {
    .premiere {
      background-size: auto 74svh;
      background-position: 48% top;
    }
    section {
      margin: auto 0 0;
    }
    .veil {
      background: linear-gradient(
        #02080c91,
        transparent 20%,
        #02080c14 45%,
        #060b0f 73%
      );
    }
    section button,
    .loading {
      font-size: 14px;
      padding: 0 16px;
      min-height: 49px;
    }
    .transport {
      font-size: 13px;
      gap: 9px;
    }
    h1 {
      font-size: clamp(53px, 16.7vw, 94px);
    }
    .eyebrow {
      letter-spacing: 0.12em;
    }
    .notes {
      font-size: 11px;
    }
  }
  @media (max-height: 480px) {
    nav,
    .notes {
      padding-block: 12px;
    }
    section {
      padding-block: 5px;
    }
    h1 {
      font-size: clamp(39px, 13vh, 62px);
    }
    section button {
      min-height: 40px;
    }
  }
</style>
