<script lang="ts">
  import { features, groups } from "$lib/site";
  import Cta from "$lib/site/Cta.svelte";
  import Head from "$lib/site/Head.svelte";
  import Media from "$lib/site/Media.svelte";

  // The side index marks the group that is on screen.
  let current = $state<string>(groups[0].id);
  function watch(section: HTMLElement) {
    const observer = new IntersectionObserver(
      ([entry]) => {
        if (entry.isIntersecting) current = section.id;
      },
      { rootMargin: "-30% 0px -60% 0px" },
    );
    observer.observe(section);
    return () => observer.disconnect();
  }
</script>

<Head
  title="Features"
  lead="{features.length} features in six groups. Each one links to its guide."
/>
<main>
  <div class="w fx">
    <nav class="fs" aria-label="Feature groups">
      {#each groups as group (group.id)}
        <a href="#{group.id}" class={{ on: current === group.id }}>
          {group.name}<span>{group.items.length}</span>
        </a>
      {/each}
    </nav>
    <div class="fb2">
      {#each groups as group (group.id)}
        <section id={group.id} {@attach watch}>
          <header>
            <h2>{group.name}</h2>
            <p>{group.text}</p>
          </header>
          <div class="fc2">
            {#each group.items as feature, i (feature.id)}
              <a
                id={feature.id}
                href="guide-{feature.doc}.html{feature.anchor
                  ? '#' + feature.anchor
                  : ''}"
                class={{ ld: i === 0 }}
              >
                <div class="fm2"><Media item={feature} small={i > 0} /></div>
                <h3>{feature.name}</h3>
                <p>{feature.text}</p>
                <span>Read the guide</span>
              </a>
            {/each}
          </div>
        </section>
      {/each}
    </div>
  </div>
</main>
<Cta />
