<script lang="ts">
  import media from "$lib/media.json";
  import type { Report } from "./film";

  let { report, replay }: { report?: Report; replay: () => void } = $props();
  const source = "https://github.com/TorstenDittmann/mantis/blob/main/docs/";
  const frame = (shot: string) => "images/bridge/" + shot + ".webp";
  const stamp = (tick: number) =>
    [Math.floor(tick / 3600), Math.floor(tick / 60) % 60, tick % 60]
      .map((v) => String(v).padStart(2, "0"))
      .join(":");

  const cuts = [
    {
      topic: "Materials",
      title: "Start with the tire.",
      tick: 95,
      shot: "wheel",
      pass: "roughness",
      label: "Roughness",
      doc: "materials",
      alt: "Rain streaks past the spinning rear tire and the hot twin exhausts.",
      copy: "The first close-up puts rubber, wet asphalt and hot metal in the same pool of light. Drag across the wheel. The dark patches in the roughness map give the rim its sharp glints. The pale rubber spreads the same light over a much wider area.",
    },
    {
      topic: "City & weather",
      title: "A street in the sky.",
      tick: 1120,
      shot: "crossing",
      pass: "reflections",
      label: "Reflections",
      doc: "reflections",
      alt: "The bike threads through traffic under the elevated railway.",
      copy: "The bridge runs 108 metres above the street. Trains cross overhead and four lanes of traffic run below. We tied the headlamp to the fork so its reflection sweeps across the wet road every time the rider leans.",
    },
    {
      topic: "Creature animation",
      title: "Give it weight.",
      tick: 2136,
      shot: "fold",
      pass: "direct",
      label: "Direct light",
      doc: "local-lights",
      alt: "A mechanical mantis folds forward over the torn bridge, smoke pouring from exposed joints.",
      copy: "The mantis climbs one foothold at a time. When a hook takes its weight, the hips roll first. Eight segments of the abdomen follow in sequence. Each rocket knocks a different plate loose, leaving the drives underneath moving and spitting sparks.",
    },
    {
      topic: "Mechanical rig",
      title: "A kick from the tail.",
      tick: 3501,
      shot: "release",
      pass: "engine-light",
      label: "Direct light",
      doc: "particles",
      alt: "The ram fires a blue charge out of the open red housing behind the seat.",
      copy: "We held the camera beside the saddle so you can follow the charge from the bike to open air. Two clamps peel apart. A piston pushes the charge back 192 millimetres, stops hard and vents a streak of sparks. The charge keeps going.",
    },
    {
      topic: "Time & distortion",
      title: "Bait the claws.",
      tick: 3712,
      shot: "jump",
      pass: "normals",
      label: "Surface normals",
      doc: "screen-shaders",
      alt: "The mantis pitches headfirst into a blue ring above the bridge.",
      copy: "The blades snap shut just behind the rider. We give the charge 0.8 seconds to wake up. As the camera swings 45 metres out over the city, we keep the ring small enough to see the mantis fighting the pull. The colours on the left show which way each surface faces.",
    },
    {
      topic: "Singularity",
      title: "Leave an empty span.",
      tick: 3855,
      shot: "empty",
      pass: "grip",
      label: "Before the pull",
      doc: "replay",
      alt: "The rider clears the gap. Only the bridge supports remain behind the bike.",
      copy: "Watch the red eyes. The head goes in first. One by one, the feet lose their grip on the bridge. A bend travels through eight segments of the abdomen, pulling the tip in last. Drag across the frame to see what’s left on the span.",
    },
  ];
  let splits = $state([33, 35, 32, 19, 18, 47]);
  const samples = $derived(report?.samples ?? []);
  const intervals = $derived(samples.filter((v) => v[1] > 0));
  const fps = $derived(
    (intervals.length * 1000) /
      (intervals.reduce((sum, v) => sum + v[1], 0) || 1),
  );
  const worst = $derived(Math.max(0, ...intervals.map((v) => v[1])));
  const low = $derived(Math.min(1, ...samples.map((v) => v[2])));
  const points = $derived(
    samples
      .map(([t, ms]) => t / 4.5 + "," + (98 - Math.min(90, ms * 1.8)))
      .join(" "),
  );
  const scale = $derived(
    samples
      .map(([t, , value]) => t / 4.5 + "," + (8 + (1 - value) * 360))
      .join(" "),
  );
</script>

<svelte:head>
  <title>How we made The Bridge Wakes · Mantis</title>
</svelte:head>

{#snippet still(shot: string, tick: number, caption: string)}
  <figure class="still">
    <img
      loading="lazy"
      src={frame(shot)}
      alt={caption}
      width="1920"
      height="1080"
    />
    <figcaption><span class="mono">{stamp(tick)}</span>{caption}</figcaption>
  </figure>
{/snippet}

<div class="story" id="start">
  <div class="rail">
    <div class="identity">
      <img src="mark.svg" width="31" height="28" alt="Mantis" />
      <span>The Bridge Wakes</span>
    </div>
    {#if report}
      <button class="pill" onclick={replay}>
        <svg aria-hidden="true"><use href="#play" /></svg>Replay
      </button>
    {:else}
      <a class="pill" href="?" data-sveltekit-reload>
        <svg aria-hidden="true"><use href="#play" /></svg>Watch film
      </a>
    {/if}
    <div class="reading"></div>
  </div>
  <div class="cover">
    <img
      class="creature"
      src={frame("roar")}
      alt="A ring of pressure bursts from the mantis as it screams."
      fetchpriority="high"
      decoding="sync"
    />
    <div class="lead">
      <div class="kicker mono"><i></i>Behind the scenes</div>
      <h1>How we<br />made it<span>.</span></h1>
      <p>
        One bike, six legs and a 26-metre gap. Inside the 75-second chase we
        built in Mantis.
      </p>
    </div>
    <div class="slate mono">
      <a href="#wheel"><span aria-hidden="true">↓</span>Scroll to explore</a>
      <div><b>00:36:38</b> &nbsp; / &nbsp; The scream</div>
    </div>
  </div>

  {#each cuts as cut, index (cut.shot)}
    <section data-study={cut.shot} id={cut.shot}>
      <div class="chapter">
        <div>
          <div class="kicker mono">0{index + 1} <i></i> {cut.topic}</div>
          <h2>{cut.title}</h2>
        </div>
        <p>{cut.copy}</p>
      </div>
      <figure class="comparison">
        <div class="stage" style:--split={splits[index] + "%"}>
          <img
            loading="lazy"
            src={frame(cut.shot)}
            alt={cut.alt}
            width="1920"
            height="1080"
          />
          <img
            loading="lazy"
            class="pass"
            src={frame(cut.pass)}
            alt={cut.shot === "empty"
              ? "The mantis rears back above the charge."
              : cut.label + " pass"}
            width="1920"
            height="1080"
          />
          <div class="key mono" aria-hidden="true">
            <span>{cut.label}</span><span>
              {cut.shot === "empty" ? "After the pull" : "Final frame"}
            </span>
          </div>
          <div class="seam">
            <div class="handle">
              <svg viewBox="0 0 28 16" aria-hidden="true">
                <path d="M9 2L3 8l6 6M19 2l6 6-6 6" />
              </svg>
            </div>
          </div>
          <input
            type="range"
            min="0"
            max="100"
            bind:value={splits[index]}
            aria-label={cut.topic + " comparison"}
            aria-valuetext={splits[index] + "% " + cut.label}
          />
        </div>
        <figcaption class="mono">
          <span>
            {#if cut.shot === "empty"}
              {stamp(3684)} → {stamp(cut.tick)}
            {:else}
              {stamp(cut.tick)}
              <em>/ Tick {cut.tick.toLocaleString("en-US")}</em>
            {/if}
          </span>
          <span class="drag">↔ &nbsp; Drag to compare</span>
          <a href={source + cut.doc + ".md"}>Engine guide ↗</a>
        </figcaption>
      </figure>

      {#if index === 0}
        <div class="insert">
          {@render still("visor", 310, "The visor catches a passing light.")}
          <div>
            <div class="kicker mono">Rider rig</div>
            <h3>Lean into the turn.</h3>
            <p>
              We kept the hands on the grips and the boots on the pegs. The
              spine and elbows take up the motion so the rider can tuck behind
              the screen without sliding off the bike.
            </p>
          </div>
        </div>
      {:else if index === 1}
        <div class="panorama">
          <img
            src={frame("poster")}
            alt="The rider passes a yellow taxi in the rain."
            loading="lazy"
          />
          <div>
            <h3>5,600</h3>
            <p>
              streaks of rain. We set their length from the shutter time and the
              motion past the camera.
            </p>
          </div>
        </div>
      {:else if index === 2}
        <div class="strip pair">
          {@render still("trestle", 1749, "The legs brace against the piers.")}
          {@render still("awaken", 1817, "The forelegs clear the rail.")}
        </div>
        <div class="aside">
          <div>
            <div class="mono kicker">
              00:30:18 <i></i> Eight rockets, one shot
            </div>
            <a class="pill" href="?salvo=1" data-sveltekit-reload>
              <svg aria-hidden="true"><use href="#play" /></svg>Watch the volley
            </a>
          </div>
          <p>
            We start at the rider’s elbow. As the pods open, the camera swings
            behind the bike and climbs past the cables. It follows the lead
            rocket across the city, then circles the mantis as the volley hits
            both flanks. The whole move takes 5.4 seconds.
          </p>
        </div>
        <div class="strip">
          {@render still("launcher", 1840, "The first rocket fires.")}
          {@render still("flight", 1944, "The volley clears the cables.")}
          {@render still("salvo", 2059, "A rocket tears through the armor.")}
        </div>
      {:else if index === 3}
        <div class="strip">
          {@render still("armed", 3442, "The charge sits inside the tail.")}
          {@render still("release", 3501, "The charge leaves the ram.")}
          {@render still("clear", 3534, "The charge clears the back wheel.")}
        </div>
      {:else if index === 4}
        <div class="strip">
          {@render still(
            "catch",
            3606,
            "The claws meet behind the rear wheel.",
          )}
          {@render still("infall", 3736, "The head goes in before the tail.")}
          {@render still(
            "eclipse",
            3786,
            "The dark center grows beyond the frame.",
          )}
        </div>
      {:else}
        <div class="insert reverse">
          {@render still(
            "pulse",
            3828,
            "A pressure wave crosses the empty span.",
          )}
          <div>
            <div class="kicker mono">Sound &amp; light</div>
            <h3>One last pulse.</h3>
            <p>
              As the ring closes, the engine drops back in the mix. A single
              blue pulse sweeps past the rider. We hold the shot all the way
              down to the front fork compressing on landing.
            </p>
          </div>
        </div>
      {/if}
    </section>
  {/each}

  {#if report && intervals.length}
    <section class="stats">
      <div class="kicker mono">
        Your playback <i></i>
        {report.software ? "Software renderer" : "WebGPU"}
      </div>
      <h2>
        {fps.toFixed(1)} FPS <span>· {report.width} × {report.height}</span>
      </h2>
      <p>
        {report.adapter} · {report.browser.match(
          /(?:Edg|Firefox|Chrome|Version)\/[\d.]+/,
        )?.[0] ?? "WebGPU"}
        {#if media.bridgeRevision}
          · Build {media.bridgeRevision}{/if}
      </p>
      <figure class="graph">
        <svg
          viewBox="0 0 1000 106"
          preserveAspectRatio="none"
          role="img"
          aria-label="Time between submitted frames in orange and render scale in green"
        >
          <path
            d="M0 68H1000M200 0V106M400 0V106M733 0V106"
            stroke="#ffffff5c"
            stroke-dasharray="4 6"
          />
          <polyline {points} stroke="#ff965a" />
          <polyline points={scale} stroke="#bcfa79" />
        </svg>
        <figcaption class="mono">
          <span>00:00</span><span>00:15</span><span>00:30</span><span>
            00:55
          </span><span>01:15</span>
        </figcaption>
      </figure>
      <p>
        <strong>Frame time</strong> peaked at {worst.toFixed(1)} ms. The lowest
        <b>render scale</b>
        was {Math.round(low * 100)}%. The graph caps frame intervals at 50 ms
        and marks the 16.67 ms target. These measurements exclude loading and
        pauses.
      </p>
    </section>
  {/if}
  <div class="end">
    <img
      src={frame("landing")}
      alt="The rider touches down on the far side of the bridge."
      loading="lazy"
    />
    <div>
      <div class="kicker mono"><i></i> 01:05:32</div>
      <h2>Stick the landing.</h2>
      <a class="pill" href="?jump=1" data-sveltekit-reload>
        <svg aria-hidden="true"><use href="#play" /></svg>Watch the escape
      </a>
    </div>
  </div>
  <div class="links">
    <a href="public/bridge-credits.txt">Credits ↗</a>
    <a href={source + "render-debug.md"}>Render passes ↗</a>
    <a href="#start">Back to top ↑</a>
  </div>
</div>

<style>
  .story {
    --ink: #060a0d;
    --rule: #b2d4ed38;
    --gutter: clamp(21px, 6.25vw, 134px);
    --height: 72px;
    --measure: min(calc(100% - 2 * var(--gutter)), 1470px);
    position: relative;
    background: var(--ink);
    color: #f6f7f3;
    isolation: isolate;
  }
  .mono {
    font:
      500 clamp(11px, 0.84vw, 14px)/1.5 "SFMono-Regular",
      Consolas,
      "Liberation Mono",
      monospace;
    text-transform: uppercase;
    font-variant-numeric: tabular-nums;
    letter-spacing: 0.088em;
  }
  .rail,
  .slate,
  .links,
  .chapter,
  .aside,
  .still figcaption,
  .key,
  .comparison figcaption,
  .graph figcaption {
    display: flex;
    align-items: center;
    justify-content: space-between;
    flex-direction: row;
  }
  .rail {
    position: sticky;
    top: 0;
    height: var(--height);
    padding-inline: var(--gutter);
    background: #05090ce3;
    border-bottom: 1px solid var(--rule);
    backdrop-filter: blur(20px);
    z-index: 4;
  }
  .reading {
    position: absolute;
    bottom: -1px;
    left: 0;
    height: 2px;
    width: 100%;
    background: var(--lime);
    transform: scaleX(0);
    transform-origin: left;
  }
  .identity,
  .kicker {
    display: flex;
    align-items: center;
    gap: 15px;
  }
  .identity {
    font:
      600 18px "Space Grotesk",
      sans-serif;
    letter-spacing: -0.04em;
  }
  .pill {
    padding: 10px 21px;
    min-height: 42px;
    background: var(--lime);
    color: #071306;
    font:
      650 14px "DM Sans",
      sans-serif;
    border-radius: 50px;
  }
  .pill svg {
    width: 15px;
    height: 15px;
  }
  .pill:hover {
    background: #deffbc;
    color: #071306;
  }
  .cover,
  .end,
  .panorama {
    position: relative;
    isolation: isolate;
    overflow: hidden;
    display: flex;
    align-items: center;
  }
  .cover {
    min-height: max(540px, calc(98svh - var(--height)));
    background: #050a10;
    padding: 82px var(--gutter) 122px;
  }
  .cover img,
  .panorama img,
  .end img {
    position: absolute;
    top: 0;
    left: 0;
    width: 100%;
    height: 100%;
    object-fit: cover;
    z-index: -2;
  }
  .cover .creature {
    left: 22%;
    width: 94%;
    object-position: 50% 45%;
    mask-image: linear-gradient(90deg, transparent, #000 23%);
  }
  .cover::before,
  .end::before,
  .panorama::before {
    content: "";
    position: absolute;
    inset: 0;
    z-index: -1;
    background:
      linear-gradient(90deg, #03080df2 3%, #040a11df 27%, transparent 61%),
      linear-gradient(
        0deg,
        var(--ink),
        transparent 30%,
        transparent 87%,
        #070b1140
      );
  }
  .kicker {
    color: var(--lime);
    letter-spacing: 0.16em;
  }
  .kicker i {
    width: 45px;
    height: 1px;
    background: currentColor;
  }
  h1,
  h2,
  h3 {
    font-family: "Space Grotesk", Arial, sans-serif;
    letter-spacing: -0.052em;
    line-height: 0.98;
    text-wrap: balance;
  }
  h1 {
    font-size: clamp(88px, min(11.2vw, 20.2vh), 202px);
    font-weight: 700;
    line-height: 0.87;
    letter-spacing: -0.065em;
    margin: 0.24em 0 0.27em -0.053em;
  }
  h1 span,
  .slate a span,
  .stats b {
    color: var(--lime);
  }
  p {
    color: #bac6cd;
    font:
      400 clamp(17px, 1.27vw, 22px)/1.58 "DM Sans",
      sans-serif;
    letter-spacing: -0.017em;
    max-width: 49ch;
  }
  .lead p {
    max-width: 33ch;
    font-size: clamp(18px, 1.52vw, 27px);
    color: #d4dde4;
    line-height: 1.42;
  }
  .slate {
    position: absolute;
    bottom: 0;
    left: var(--gutter);
    right: var(--gutter);
    padding: 20px 0;
    border-bottom: 1px solid var(--rule);
  }
  .slate a span {
    font:
      400 28px/1 "DM Sans",
      sans-serif;
  }
  .slate div {
    color: #adbac4;
  }
  .slate b {
    color: white;
    font-weight: 500;
  }
  section {
    padding-top: clamp(86px, 9vw, 174px);
    scroll-margin-top: 32px;
  }
  .chapter,
  .comparison,
  .strip,
  .insert,
  .aside,
  .stats,
  .links {
    width: var(--measure);
    margin-inline: auto;
  }
  .chapter,
  .aside {
    gap: 6%;
    align-items: start;
  }
  .chapter > div,
  .aside > div {
    width: 49%;
  }
  .chapter p,
  .aside p {
    width: 45%;
  }
  .chapter p {
    margin-top: 2px;
  }
  h2 {
    font-weight: 600;
    font-size: clamp(48px, 5.9vw, 106px);
    margin: 22px 0 0 -0.045em;
  }
  h3 {
    font-weight: 550;
    font-size: clamp(35px, 4.2vw, 75px);
    margin: 18px 0 0.46em -0.035em;
  }
  .still,
  .comparison {
    margin-bottom: 0;
  }
  .comparison {
    margin-top: clamp(34px, 4.2vw, 78px);
  }
  .stage {
    position: relative;
    width: 100%;
    aspect-ratio: 16/9;
    overflow: hidden;
    background: #0c131a;
  }
  .stage img,
  .still img {
    display: block;
    width: 100%;
    height: auto;
    aspect-ratio: 16/9;
    object-fit: cover;
  }
  .stage img {
    position: absolute;
    inset: 0;
  }
  .pass {
    clip-path: inset(0 calc(100% - var(--split)) 0 0);
  }
  .key {
    position: absolute;
    z-index: 1;
    pointer-events: none;
    top: 0;
    width: 100%;
    padding: 2%;
  }
  .key span {
    background: #04070beb;
    color: white;
    padding: 6px 11px;
    letter-spacing: 0.1em;
    border-left: 2px solid var(--lime);
    line-height: 1.25;
  }
  .key span + span {
    border-left: 0;
    border-right: 2px solid white;
  }
  .seam {
    position: absolute;
    left: var(--split);
    top: 0;
    bottom: 0;
    width: 2px;
    transform: translateX(-1px);
    background: var(--lime);
    box-shadow: 0 0 8px #0008;
  }
  .handle {
    position: absolute;
    left: 1px;
    top: 50%;
    transform: translate(-50%, -50%);
    display: grid;
    place-items: center;
    background: var(--lime);
    color: #07140b;
    width: 52px;
    aspect-ratio: 1;
    border-radius: 50%;
    box-shadow: 0 2px 25px #07110780;
    transition: box-shadow 0.2s;
  }
  .handle svg {
    width: 28px;
    height: 17px;
    stroke-width: 2.1;
  }
  .stage input {
    position: absolute;
    appearance: none;
    inset: 0;
    opacity: 0;
    margin: 0;
    width: 100%;
    height: 100%;
    cursor: ew-resize;
    touch-action: pan-y;
  }
  .stage input::-webkit-slider-thumb {
    appearance: none;
    width: 1px;
    height: 100%;
  }
  .stage input::-moz-range-thumb {
    border: 0;
    width: 1px;
    height: 100%;
  }
  .stage:focus-within {
    outline: 2px solid var(--lime);
    outline-offset: 5px;
  }
  .stage:hover .handle {
    box-shadow: 0 0 0 7px #bcfa7940;
  }
  .comparison figcaption,
  .graph figcaption {
    color: #a8b5bf;
    margin: 0;
    padding: 16px 0;
    gap: 8px;
  }
  .comparison figcaption {
    border-bottom: 1px solid var(--rule);
  }
  .comparison em {
    font-style: normal;
    color: #8798a3;
  }
  .comparison a,
  .drag {
    font: inherit;
  }
  .comparison a {
    color: var(--lime);
  }
  .comparison a:hover {
    color: white;
  }
  .drag {
    color: #e8edee;
    position: absolute;
    left: 50%;
    transform: translateX(-50%);
  }
  .insert,
  .strip {
    display: grid;
    align-items: center;
    margin-top: clamp(32px, 5vw, 80px);
  }
  .insert {
    grid-template-columns: 1.35fr 1fr;
    gap: 7%;
  }
  .reverse {
    grid-template-columns: 1fr 1.35fr;
  }
  .reverse figure {
    order: 2;
  }
  .strip {
    grid-template-columns: repeat(3, 1fr);
    gap: clamp(12px, 1.2vw, 24px);
    align-items: start;
  }
  .pair {
    grid-template-columns: repeat(2, 1fr);
  }
  .still figcaption {
    align-items: baseline;
    justify-content: start;
    margin: 13px 0 0;
    gap: 12px;
    color: #b7c0c8;
    font-size: clamp(14px, 1.01vw, 17px);
  }
  .still span {
    color: var(--lime);
    font-size: 11px;
    flex-shrink: 0;
  }
  .panorama,
  .end {
    padding-inline: var(--gutter);
    min-height: clamp(410px, 42vw, 810px);
    margin-top: clamp(74px, 8vw, 156px);
  }
  .panorama::before {
    background:
      linear-gradient(90deg, #040a10fa, transparent 71%),
      linear-gradient(
        0deg,
        var(--ink),
        transparent 20%,
        transparent 85%,
        var(--ink)
      );
  }
  .panorama h3 {
    font-weight: 700;
    color: var(--lime);
    font-size: clamp(98px, 13vw, 246px);
    margin: 0 0 0.08em -0.04em;
    letter-spacing: -0.08em;
  }
  .panorama p {
    max-width: 27ch;
    font-size: clamp(18px, 1.63vw, 28px);
    color: #f2f5ff;
  }
  .aside {
    margin-top: clamp(50px, 6vw, 110px);
    border-block: 1px solid var(--rule);
    padding: 40px 0;
  }
  .aside .kicker {
    margin: 6px 0 22px;
    flex-wrap: wrap;
  }
  .end h2 {
    width: 7ch;
    line-height: 0.9;
    font-size: clamp(68px, 8.8vw, 174px);
    margin-bottom: 0.36em;
  }
  .end .pill {
    font-size: 16px;
    padding: 15px 24px;
  }
  .links {
    padding: 30px 0;
    gap: 26px;
    font-size: 15px;
    color: #c9d6dc;
  }
  .links a:last-child {
    margin-left: auto;
  }
  .stats h2 {
    margin: 24px 0;
  }
  .stats h2 span {
    color: #90a0ae;
    font-size: 0.71em;
  }
  .stats p {
    max-width: 76ch;
    font-size: 17px;
  }
  .stats strong {
    font: inherit;
    font-weight: 700;
    letter-spacing: inherit;
    color: #ff965a;
  }
  .graph {
    margin: 42px 0 22px;
  }
  .graph svg {
    width: 100%;
    height: clamp(110px, 12vw, 210px);
    background: #121a21;
  }
  .graph figcaption {
    display: grid;
    grid-template-columns: 20% 20% 33.33% 1fr auto;
    gap: 0;
  }
  .graph polyline {
    vector-effect: non-scaling-stroke;
  }
  @media (prefers-reduced-motion: reduce) {
    :global(html:has(.story)) {
      scroll-behavior: auto;
    }
  }
  @keyframes grow {
    to {
      transform: scaleX(1);
    }
  }
  @keyframes rise {
    from {
      opacity: 0.55;
      transform: translateY(26px);
    }
    to {
      opacity: 1;
      transform: translateY(0);
    }
  }
  @keyframes push {
    to {
      transform: translateY(10%) scale(1.1);
    }
  }
  @supports (animation-timeline: view()) {
    @media (prefers-reduced-motion: no-preference) {
      .reading {
        animation: grow linear both;
        animation-timeline: scroll(root);
      }
      .chapter,
      .still,
      .aside {
        animation: rise linear both;
        animation-timeline: view();
        animation-range: entry 0% entry 68%;
      }
      .creature {
        animation: push linear both;
        animation-timeline: view();
        animation-range: exit 0% exit 100%;
      }
    }
  }
  @media (max-width: 920px) {
    .chapter,
    .aside {
      flex-direction: column;
      gap: 20px;
    }
    .chapter p,
    .chapter > div,
    .aside p,
    .aside > div {
      width: 100%;
      max-width: 68ch;
    }
    .insert {
      gap: 5%;
    }
    .still figcaption {
      flex-wrap: wrap;
      gap: 4px 11px;
    }
    .comparison em {
      display: none;
    }
    .strip:not(.pair) .still figcaption {
      flex-direction: column;
    }
  }
  @media (max-width: 700px) {
    .story {
      --height: 60px;
    }
    .rail .pill {
      padding: 9px 15px;
      font-size: 13px;
      min-height: 38px;
    }
    .identity {
      font-size: 15px;
      gap: 9px;
    }
    .identity img {
      width: 24px;
    }
    .cover {
      min-height: max(650px, calc(98svh - var(--height)));
      align-items: end;
      padding: clamp(258px, 37svh, 440px) var(--gutter) 95px;
    }
    .cover .creature {
      width: 100%;
      left: 0;
      height: 62%;
      object-position: 50% 50%;
      mask-image: linear-gradient(#000 59%, transparent);
    }
    .cover::before {
      background: linear-gradient(
        0deg,
        var(--ink) 19%,
        #060b1121 55%,
        transparent 80%
      );
    }
    h1 {
      font-size: clamp(72px, 18.85vw, 118px);
      margin: 0.23em 0 0.29em -0.04em;
    }
    .lead p {
      font-size: 17px;
    }
    .slate {
      padding: 14px 0;
    }
    .slate div {
      font-size: 0;
    }
    .slate b {
      font-size: 11px;
      color: #b7c8d9;
    }
    .mono,
    .comparison a {
      font-size: 10px;
    }
    .stage {
      width: 100%;
      margin: 0;
    }
    .key {
      padding: 3%;
    }
    .key span {
      font-size: 9px;
      padding: 5px 7px;
    }
    .handle {
      width: 36px;
    }
    .handle svg {
      width: 21px;
    }
    .drag {
      font-size: 0;
    }
    .drag::after {
      content: "↔ Drag";
      font-size: 10px;
    }
    section {
      padding-top: 68px;
    }
    h2 {
      font-size: clamp(43px, 11vw, 64px);
    }
    .comparison {
      width: 100%;
    }
    .comparison figcaption {
      width: var(--measure);
      margin-inline: auto;
    }
    .pair,
    .strip,
    .insert {
      grid-template-columns: 1fr;
      gap: 30px;
    }
    .strip:not(.pair) .still figcaption {
      flex-direction: row;
    }
    .strip .still figcaption {
      margin-top: 9px;
    }
    .reverse figure {
      order: 0;
    }
    .insert h3 {
      margin-top: 12px;
    }
    .aside {
      padding: 26px 0;
    }
    .panorama,
    .end {
      align-items: end;
      padding-bottom: 42px;
      min-height: 510px;
      margin-top: 42px;
    }
    .panorama img,
    .end img {
      height: 77%;
      object-position: 66% center;
    }
    .panorama::before,
    .end::before {
      background: linear-gradient(
        0deg,
        var(--ink) 24%,
        transparent 67%,
        var(--ink)
      );
    }
    .end h2 {
      margin-top: 14px;
    }
    .links {
      font-size: 13px;
      flex-wrap: wrap;
      gap: 14px;
    }
    .stats h2 span {
      display: block;
      margin-top: 12px;
    }
  }
</style>
