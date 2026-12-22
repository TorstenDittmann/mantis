<script lang="ts">
  import { onMount } from "svelte";
  import { watchVisibility } from "./visibility";

  // The values come from samples/Courtyard/Mood.cs.
  const moods = [
    {
      name: "Daylight",
      file: "daylight",
      alt: "A walled square in bright daylight, with a pink house, a striped awning and a fountain",
      sun: "new(-.58f, .66f, .42f)",
      stops: ".55f",
      temperature: ".1f",
      fog: ".0025f",
      lamps: "0",
      weather: "",
    },
    {
      name: "Sunset",
      file: "sunset",
      alt: "The same square at sunset, with long shadows and orange walls",
      sun: "new(-.88f, .3f, .3f)",
      stops: ".75f",
      temperature: ".62f",
      fog: ".006f",
      lamps: ".8f",
      weather: "",
    },
    {
      name: "Rain",
      file: "rain",
      alt: "The same square in rain, with lit lamps reflected in the wet paving",
      sun: "new(-.3f, .9f, .3f)",
      stops: "-4",
      temperature: "-.1f",
      fog: ".006f",
      lamps: "2.5f",
      weather: "Rain = .75f, Gusts = .35f",
    },
  ];
  let current = $state(0);
  let previous = $state(0);
  let touched = $state(false);
  let shown = $state(false);
  let stage: HTMLElement;
  let mood = $derived(moods[current]);
  let lines = $derived([
    ["Name", `"${mood.file}"`],
    ["Sun", mood.sun],
    ["SunStops", mood.stops],
    ["Temperature", mood.temperature],
    ["FogDensity", mood.fog],
    ["Lamps", mood.lamps],
    ["Weather", mood.weather || "null"],
  ]);

  function show(index: number) {
    if (index === current) return;
    previous = current;
    current = index;
  }
  onMount(() =>
    watchVisibility(stage, (visible, reduced) => (shown = visible && !reduced)),
  );
  $effect(() => {
    if (!shown || touched) return;
    const timer = setInterval(() => show((current + 1) % moods.length), 4500);
    return () => clearInterval(timer);
  });
</script>

<figure bind:this={stage}>
  <div class="view">
    {#each moods as item, i (item.file)}
      <img
        src={`images/square-${item.file}.webp`}
        srcset={`images/square-${item.file}-small.webp 1280w, images/square-${item.file}.webp 2560w`}
        sizes="max(100vw, 160svh)"
        width="2560"
        height="1440"
        alt={i === current ? item.alt : ""}
        aria-hidden={i !== current}
        fetchpriority={i === 0 ? "high" : "low"}
        class={{ current: i === current, previous: i === previous }}
      />
    {/each}
  </div>
  <figcaption>
    <div class="choices" role="group" aria-label="Light and weather">
      {#each moods as item, i (item.file)}
        <button
          aria-pressed={i === current}
          onclick={() => {
            touched = true;
            show(i);
          }}
        >
          {item.name}
        </button>
      {/each}
    </div>
    <div class="code">
      <a
        href="https://github.com/TorstenDittmann/mantis/blob/main/samples/Courtyard/Mood.cs"
      >
        Mood.cs
      </a>
      <dl>
        {#each lines as [key, value] (key)}
          <div>
            <dt>{key}</dt>
            {#key value}<dd>{value}</dd>{/key}
          </div>
        {/each}
      </dl>
    </div>
  </figcaption>
</figure>

<style>
  figure {
    position: relative;
    isolation: isolate;
    background: var(--ink);
  }
  .view {
    position: relative;
    height: clamp(480px, 88svh, 1100px);
    overflow: hidden;
  }
  img {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    object-fit: cover;
    object-position: 50% 60%;
    visibility: hidden;
  }
  .previous {
    visibility: visible;
    z-index: 1;
  }
  .current {
    visibility: visible;
    z-index: 2;
    animation: wipe 0.9s cubic-bezier(0.7, 0, 0.2, 1);
  }
  @keyframes wipe {
    from {
      clip-path: polygon(0 0, 0 0, -30% 100%, 0 100%);
    }
    to {
      clip-path: polygon(0 0, 130% 0, 100% 100%, 0 100%);
    }
  }
  figcaption {
    position: absolute;
    z-index: 3;
    right: var(--gutter);
    bottom: clamp(18px, 4vw, 64px);
    width: min(430px, calc(100% - 2 * var(--gutter)));
  }
  .choices {
    display: grid;
    grid-template-columns: repeat(3, 1fr);
    background: var(--paper);
    color: var(--ink);
  }
  button {
    min-height: 52px;
    font-weight: 650;
  }
  button:hover {
    background: var(--green);
  }
  button[aria-pressed="true"] {
    background: var(--ink);
    color: var(--green);
  }
  button:focus-visible {
    outline-offset: -6px;
  }
  .code {
    padding: 18px 20px 20px;
    background: var(--ink);
    color: var(--paper);
    font: 13px/1.75 var(--code);
    font-stretch: 75%;
  }
  .code a {
    color: #a9b39c;
  }
  dl {
    margin: 8px 0 0;
  }
  dl div {
    display: flex;
  }
  dt {
    width: 12.5ch;
    flex: none;
    color: #c5cebb;
  }
  dd {
    margin: 0;
    color: var(--green);
    white-space: nowrap;
    animation: change 0.9s;
  }
  @keyframes change {
    from {
      background: var(--green);
      color: var(--ink);
    }
  }
  @media (max-width: 700px) {
    .view {
      height: min(118vw, 62svh);
    }
    img {
      object-position: 58% 50%;
    }
    figcaption {
      position: static;
      width: auto;
    }
    .code {
      padding-inline: var(--gutter);
    }
  }
</style>
