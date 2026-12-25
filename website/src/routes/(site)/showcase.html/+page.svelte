<script lang="ts">
  import { games, playUrl, type Work } from "#lib/site.ts";
  import Acts from "#lib/site/Acts.svelte";
  import Clip from "#lib/site/Clip.svelte";
  import Cta from "#lib/site/Cta.svelte";
  import Head from "#lib/site/Head.svelte";
  import Media from "#lib/site/Media.svelte";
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
</script>

<Head
  name="showcase"
  title="Made with Mantis"
  lead="Games, films, scenes and samples. Each one comes with its source."
/>
<main>
  <div class="w">
    <article class="feat2" id={first.id}>
      <div class="fv"><Clip name="castle" poster="ob-castle" /></div>
      <div class="fi2">
        <p class="kind">{first.kind}</p>
        <h2>{first.name}</h2>
        <p>{first.text}</p>
        <Acts work={first} />
        <div class="th">
          {#each (first.shots ?? []).slice(0, 3) as shot (shot)}
            <img src={picture(shot, true)} alt="" />
          {/each}
        </div>
      </div>
    </article>
    <div class="flt" role="group" aria-label="Kind">
      {#each kinds as option (option)}
        <button
          type="button"
          aria-pressed={kind === option}
          onclick={() => (kind = option)}
        >
          {option === "All" ? "All" : option + "s"}<span>{count(option)}</span>
        </button>
      {/each}
    </div>
    <div class="sg">
      {#each rest as work (work.id)}
        <article id={work.id} hidden={kind !== "All" && kind !== work.kind}>
          <a class="sm2" href={playUrl(work)} aria-label={work.name}>
            <Media item={work} small />
          </a>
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
<Cta />
