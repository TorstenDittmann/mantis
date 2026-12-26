<script lang="ts">
  import { tick } from "svelte";
  import { games, type Work } from "#lib/site.ts";
  import Acts from "#lib/site/Acts.svelte";
  import Clip from "#lib/site/Clip.svelte";
  import Cta from "#lib/site/Cta.svelte";
  import Head from "#lib/site/Head.svelte";
  import Media from "#lib/site/Media.svelte";
  import Preview from "#lib/site/Preview.svelte";
  import { picture } from "#lib/site/media.ts";

  const [first, ...rest] = games;
  const kinds: ("All" | Work["kind"])[] = [
    "All",
    "Game",
    "Film",
    "Scene",
    "Sample",
  ];
  const count = (kind: (typeof kinds)[number]) =>
    kind === "All"
      ? games.length
      : games.filter((work) => work.kind === kind).length;
  let kind = $state<(typeof kinds)[number]>("All");
  let preview = $state<{ work: Work; shot?: number }>();
  let grid: HTMLDivElement;

  async function filter(option: typeof kind) {
    if (option === kind) return;
    kind = option;
    await tick();
    // A sticky filter can be used from the last row. Show the first match.
    const start = kind === first.kind ? document.getElementById(first.id) : grid;
    start?.scrollIntoView({ block: "start", behavior: "instant" });
  }
</script>

<Head
  name="showcase"
  title="Made with Mantis"
  lead="Games, films, scenes and samples. Each one comes with its source."
/>
<main>
  <div class="w">
    <article
      class="feat2"
      id={first.id}
      hidden={kind !== "All" && kind !== first.kind}
    >
      <button
        class="fv"
        aria-label={"Preview " + first.name}
        onclick={() => (preview = { work: first })}
      >
        <Clip name="castle" poster="ob-castle" />
      </button>
      <div class="fi2">
        <p class="kind">{first.kind}</p>
        <h2>{first.name}</h2>
        <p>{first.text}</p>
        <Acts work={first} />
        <div class="th">
          {#each (first.shots ?? []).slice(0, 3) as shot, index (shot)}
            <button
              aria-label={first.name + " view " + (index + 2)}
              onclick={() => (preview = { work: first, shot: index + 1 })}
            >
              <img src={picture(shot, true)} alt="" loading="lazy" />
            </button>
          {/each}
        </div>
      </div>
    </article>
    <div class="flt" role="group" aria-label="Kind">
      {#each kinds as option (option)}
        <button
          type="button"
          aria-pressed={kind === option}
          onclick={() => filter(option)}
        >
          {option === "All" ? "All" : option + "s"}<span>{count(option)}</span>
        </button>
      {/each}
    </div>
    <div class="sg" bind:this={grid}>
      {#each rest as work (work.id)}
        <article id={work.id} hidden={kind !== "All" && kind !== work.kind}>
          <button
            class="sm2"
            aria-label={"Preview " + work.name}
            onclick={() => (preview = { work })}
          >
            <Media item={work} small />
          </button>
          <div class="sx">
            <h2>{work.name}</h2>
            <p class="kind">{work.kind}</p>
          </div>
          <p>{work.text}</p>
          <Acts {work} />
        </article>
      {/each}
    </div>
  </div>
</main>
{#if preview}
  <Preview {...preview} close={() => (preview = undefined)} />
{/if}
<Cta />
