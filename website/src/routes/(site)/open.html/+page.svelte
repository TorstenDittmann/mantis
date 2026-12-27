<script lang="ts">
  import { modules, releases, roadmap, ROADMAP } from "#lib/site.ts";
  import Cta from "#lib/site/Cta.svelte";
  import Head from "#lib/site/Head.svelte";
  import { picture } from "#lib/site/media.ts";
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
        {#each releases as release (release.version)}
          <li>
            <figure>
              {#if release.picture}
                <img
                  src={picture(release.picture.name, true)}
                  alt={release.picture.alt}
                  loading="lazy"
                />
              {/if}
            </figure>
            <div class="rv">
              <a href={release.url}>{release.version}</a>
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
