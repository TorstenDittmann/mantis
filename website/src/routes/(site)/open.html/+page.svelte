<script lang="ts">
  import { modules, releases, roadmap, ROADMAP } from "#lib/site.ts";
  import Cta from "#lib/site/Cta.svelte";
  import Head from "#lib/site/Head.svelte";
  import { picture } from "#lib/site/media.ts";

  // One picture for each release, of something it added.
  const pictures: Record<string, [string, string]> = {
    "0.4.0-beta.14": ["night-parade", "Night Parade"],
    "0.4.0-beta.13": ["madness", "At the Mountains of Madness"],
    "0.4.0-beta.12": ["radu", "Oathbreaker"],
    "0.4.0-beta.11": ["spanbreaker", "Spanbreaker"],
    "0.4.0-beta.10": ["tinderbox", "Fire and smoke"],
    "0.4.0-beta.9": ["ruin", "Breakable structures"],
    "0.4.0-beta.7": ["c-daylight-460", "Climbing"],
    "0.4.0-beta.6": ["b-poster", "The Bridge Wakes"],
    "0.4.0-beta.5": ["c-rain-1860", "Rain"],
    "0.4.0-beta.4": ["sunrise", "First Light"],
  };
</script>

<Head
  name="open"
  title="Open source"
  lead="The engine, its samples and its roadmap are public on GitHub under the MIT license."
/>
<main>
  <section class="rl rp">
    <div class="w">
      <h2>Releases</h2>
      <ol>
        {#each releases as release (release.v)}
          {@const shot = pictures[release.v]}
          <li>
            <figure>
              {#if shot}
                <img src={picture(shot[0], true)} alt={shot[1]} loading="lazy" />
              {/if}
            </figure>
            <div class="rv">
              <a href={release.url}>{release.v.replace("0.4.0-", "")}</a>
              <time>{release.date}</time>
            </div>
            <ul>
              {#each release.items as item (item)}<li>{item}</li>{/each}
            </ul>
          </li>
        {/each}
      </ol>
    </div>
  </section>
  <section class="rd">
    <div class="w">
      <h2>Planned</h2>
      <div class="rg">
        {#each roadmap as area (area.area)}
          <div>
            <h3>{area.area}</h3>
            <ul>
              {#each area.items as item (item.n)}
                <li><a href={item.url}>{item.t}</a></li>
              {/each}
            </ul>
          </div>
        {/each}
      </div>
      <a class="lk" href={ROADMAP}>The whole roadmap</a>
    </div>
  </section>
  <section class="md">
    <div class="w">
      <h2>Modules</h2>
      <dl>
        {#each modules as module (module.name)}
          <div>
            <dt><a href={module.url}>Mantis.{module.name}</a></dt>
            <dd>{module.text}</dd>
          </div>
        {/each}
      </dl>
    </div>
  </section>
</main>
<Cta />
