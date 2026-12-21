<script lang="ts">
  import media from "$lib/media.json";
  import Platforms from "$lib/Platforms.svelte";
  import Header from "$lib/Header.svelte";
  import Preview from "$lib/Preview.svelte";
  import { watchVisibility } from "$lib/visibility";
  import { onMount } from "svelte";
  let hero: HTMLVideoElement;
  let current = $state<string | null>(null);
  let tick = $state(15);
  let results = $derived(
    [45, 15].map((threshold) =>
      tick >= threshold ? "Rescued" : tick < 15 ? "Waiting" : "Missed",
    ),
  );
  let visible = $state(false);
  onMount(() =>
    watchVisibility(hero, (shown, reduced) => (visible = shown && !reduced)),
  );
  $effect(() => {
    if (media.hero && visible && !current)
      void hero.play().catch(() => {
        /* Keep the poster if autoplay is blocked. */
      });
    else hero.pause();
    return () => hero.pause();
  });
</script>

<svelte:head><title>Mantis — Open source C# game engine</title></svelte:head>
<svelte:window
  onkeydown={(event) => {
    if (event.key === "Escape") current = null;
  }}
/>
<main>
  <section class="hero" id="home">
    <video
      bind:this={hero}
      muted
      loop
      playsinline
      preload="none"
      poster="images/first-light.jpg"
      aria-hidden="true"
      disablepictureinpicture
    >
      {#if media.portrait}
        <source
          media="(max-aspect-ratio: 8/9)"
          src="public/portrait.mp4"
          type="video/mp4"
        />
      {/if}
      {#if media.hero}<source
          src="public/first-light.mp4"
          type="video/mp4"
        />{/if}
    </video>
    <Header />
    <div class="intro wrap">
      <h1>An open-source game engine<br />for the agentic era.</h1>
      <div class="actions">
        <a
          class="cta"
          href="https://github.com/TorstenDittmann/mantis/blob/main/docs/beta-start.md"
        >
          Get started <svg><use href="#arrow" /></svg>
        </a>
        <a class="ghost" href="showcase.html">
          <svg><use href="#play" /></svg>View showcase
        </a>
      </div>
    </div>
    <div class="bar wrap">
      <a class="scroll" href="#features">
        <svg class="down"><use href="#arrow" /></svg> Scroll to explore
      </a>
    </div>
  </section>
  <section class="wrap section" id="features">
    <small>Engine features</small>
    <h2>From code to playable worlds.</h2>
    <div class="grid">
      <Preview class="wide art light" clip="Clerestory" bind:current>
        {#snippet children(video)}
          <img class="poster" src="images/Clerestory.webp" alt="" />
          {@render video()}
          <h3>HDR lighting</h3>
          <p>Tone mapping, exposure control and real-time shadows.</p>
        {/snippet}
      </Preview>
      <Preview class="wide art motion" clip="Ornithopter" bind:current>
        {#snippet children(video)}
          <img class="poster" src="images/Ornithopter.webp" alt="" />
          {@render video()}
          <h3>PBR materials</h3>
          <p>Metallic and roughness maps with image-based lighting.</p>
        {/snippet}
      </Preview>
      <Preview class="art reef" clip="Pelagic" bind:current>
        {#snippet children(video)}
          <img class="poster" src="images/Pelagic.webp" alt="" />
          {@render video()}
          <h3>Skeletal animation</h3>
          <p>Blend animation clips on skinned meshes.</p>
        {/snippet}
      </Preview>
      <Preview class="art model" clip="Astrolabe" bind:current>
        {#snippet children(video)}
          <img class="poster" src="images/Astrolabe.webp" alt="" />
          {@render video()}
          <h3>Procedural modeling</h3>
          <p>Generate GLB meshes from Sculta source.</p>
        {/snippet}
      </Preview>
      <Preview class="art lamps" clip="Lamplighter" bind:current>
        {#snippet children(video)}
          <img class="poster" src="images/Lamplighter.webp" alt="" />
          {@render video()}
          <h3>Local light shadows</h3>
          <p>Cast dynamic shadows from point lights and spotlights.</p>
        {/snippet}
      </Preview>
      <Preview class="view-card" clip="Tide" bind:current>
        {#snippet children(video)}
          <div class="camera-pair">
            <div>
              <img
                src="images/tidepool-2d.jpg"
                loading="lazy"
                alt="Tidepool viewed from above"
              /><b>2D</b>
            </div>
            <div>
              <img
                src="images/tidepool-3d.jpg"
                loading="lazy"
                alt="The same Tidepool board in perspective"
              /><b>3D</b>
            </div>
            {@render video()}
          </div>
          <h3>2D and 3D cameras</h3>
          <p>One simulation, two projections. Tidepool at tick 30.</p>
        {/snippet}
      </Preview>
      <Platforms />
      <Preview class="art cloth" clip="Cloth" bind:current>
        {#snippet children(video)}
          <img class="poster" src="images/cloth.jpg" alt="" />
          {@render video()}
          <h3>Cloth simulation</h3>
          <p>Resolve cape collisions against moving armor.</p>
        {/snippet}
      </Preview>
      <Preview class="art glass" clip="Glasshouse" bind:current>
        {#snippet children(video)}
          <img class="poster" src="images/Glasshouse.webp" alt="" />
          {@render video()}
          <h3>Color grading</h3>
          <p>Shift the scene from warm to cool in post-processing.</p>
        {/snippet}
      </Preview>
      <Preview class="art patina" clip="Reload" bind:current>
        {#snippet children(video)}
          <img class="poster" src="images/Reload.jpg" alt="" />
          <img class="poster aged" src="images/Patina.jpg" alt="" />
          {@render video()}
          <h3>Asset hot reload</h3>
          <p>Swap materials without restarting the scene.</p>
        {/snippet}
      </Preview>
      <article class="audio-card">
        <div class="wave" aria-hidden="true">
          <svg viewBox="0 0 368 130">
            <path d="M4 62.0v6.0" />
            <path d="M9 52.9v24.2" />
            <path d="M14 50.1v29.7" />
            <path d="M19 55.8v18.3" />
            <path d="M24 59.0v12.0" />
            <path d="M29 55.0v19.9" />
            <path d="M34 59.1v11.8" />
            <path d="M39 61.2v7.6" />
            <path d="M44 55.8v18.5" />
            <path d="M49 41.9v46.3" />
            <path d="M54 40.1v49.8" />
            <path d="M59 60.6v8.7" />
            <path d="M64 26.2v77.6" />
            <path d="M69 12.5v104.9" />
            <path d="M74 36.2v57.6" />
            <path d="M79 46.1v37.8" />
            <path d="M84 22.9v84.2" />
            <path d="M89 33.3v63.5" />
            <path d="M94 57.3v15.4" />
            <path d="M99 57.3v15.4" />
            <path d="M104 57.6v14.8" />
            <path d="M109 51.1v27.8" />
            <path d="M114 60.3v9.4" />
            <path d="M119 38.4v53.2" />
            <path d="M124 30.9v68.2" />
            <path d="M129 47.2v35.6" />
            <path d="M134 51.7v26.6" />
            <path d="M139 39.1v51.8" />
            <path d="M144 45.3v39.4" />
            <path d="M149 59.3v11.4" />
            <path d="M154 56.1v17.7" />
            <path d="M159 56.5v17.0" />
            <path d="M164 60.5v8.9" />
            <path d="M169 61.9v6.2" />
            <path d="M174 58.9v12.1" />
            <path d="M179 55.3v19.5" />
            <path d="M184 57.2v15.5" />
            <path d="M189 56.0v17.9" />
            <path d="M194 43.1v43.8" />
            <path d="M199 41.4v47.2" />
            <path d="M204 57.7v14.7" />
            <path d="M209 43.0v44.0" />
            <path d="M214 33.3v63.4" />
            <path d="M219 45.4v39.1" />
            <path d="M224 59.4v11.2" />
            <path d="M229 54.3v21.5" />
            <path d="M234 59.9v10.3" />
            <path d="M239 56.0v18.0" />
            <path d="M244 50.5v29.0" />
            <path d="M249 25.4v79.2" />
            <path d="M254 23.4v83.1" />
            <path d="M259 55.7v18.5" />
            <path d="M264 26.6v76.8" />
            <path d="M269 11.9v106.1" />
            <path d="M274 34.0v61.9" />
            <path d="M279 55.7v18.6" />
            <path d="M284 39.4v51.3" />
            <path d="M289 46.5v37.0" />
            <path d="M294 59.3v11.3" />
            <path d="M299 61.7v6.6" />
            <path d="M304 55.7v18.7" />
            <path d="M309 53.6v22.8" />
            <path d="M314 60.9v8.2" />
            <path d="M319 52.9v24.3" />
            <path d="M324 49.1v31.8" />
            <path d="M329 54.5v21.0" />
            <path d="M334 59.5v11.0" />
            <path d="M339 52.0v26.1" />
            <path d="M344 51.8v26.4" />
            <path d="M349 58.6v12.8" />
            <path d="M354 58.1v13.9" />
            <path d="M359 57.2v15.5" />
            <path d="M364 62.0v6.0" />
          </svg>
          <div><span>L</span><span>R</span></div>
        </div>
        <h3>Spatial audio</h3>
        <p>Equal-power stereo panning and distance attenuation.</p>
      </article>
      <article>
        <div class="code">
          <b>Game.cs</b>
          <pre><em>protected override void</em>
OnTick(GameInput input)
&#123;
  <em>if</em> (input == GameInput.Use)
    Interact();
&#125;</pre>
        </div>
        <h3>C# development</h3>
        <p>Build and run C# games with the .NET 11 CLI.</p>
      </article>
      <article>
        <div class="compare">
          <div class="pair">
            <b>Tidepool</b><output for="scrub">Tick {tick}</output>
          </div>
          {#each results as result, i (i)}
            <div class={["lane", { saved: result === "Rescued" }]}>
              <span>Range {i + 1}</span><b>{result}</b>
            </div>
          {/each}
          <input
            type="range"
            id="scrub"
            min="0"
            max="45"
            bind:value={tick}
            aria-label="Tidepool replay tick"
            aria-valuetext={`Tick ${tick}. Range 1: ${results[0]}. Range 2: ${results[1]}`}
          />
          <div class="pair">
            <span>0</span><span>15</span><span>30</span><span>45</span>
          </div>
        </div>
        <h3>Deterministic replay</h3>
        <p>Compare seeded runs at the first divergent tick.</p>
      </article>
      <article>
        <div class="terminal example">
          <b>Terminal</b><code>
            <em>$</em> mantis run --project Tidepool --seed 17 --verify
          </code><em>✓ Replay verified</em>
        </div>
        <h3>Headless simulation</h3>
        <p>Run fixed-step simulations on the CPU in CI.</p>
      </article>
      <article>
        <div class="agent example">
          <span>Which duck did I rescue first?</span><code>
            <em>↳ inspect</em> &nbsp; duck-1
          </code><span>Duck 1 at tick 45.</span>
        </div>
        <h3>MCP integration</h3>
        <p>Build, replay and inspect game state from a coding agent.</p>
      </article>
    </div>
  </section>
</main>
