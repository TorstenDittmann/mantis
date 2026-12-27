<script lang="ts">
  import { features, G, games, groups, install, REPO } from "#lib/site.ts";
  import Meta from "#lib/Meta.svelte";
  import { pages, project } from "#lib/pages.ts";
  import Code from "#lib/site/Code.svelte";
  import Cta from "#lib/site/Cta.svelte";
  import { footage, picture } from "#lib/site/media.ts";
  import { watchVisibility } from "#lib/visibility.ts";

  // Footage under the headline. Each entry is a clip, its poster and the sample it shows.
  const reel = [
    ["tornado", "tornado", "touchdown"],
    ["castle", "ob-castle", "oathbreaker"],
    ["race", "spanbreaker", "spanbreaker"],
    ["Pelagic", "pelagic", "pelagic"],
    ["year", "year-autumn", "ridgeway"],
    ["Ornithopter", "ornithopter", "ornithopter"],
  ].map(([clip, poster, id]) => ({ clip, poster, work: G[id] }));
  const commands = [
    ["new", "Write a small playable game"],
    ["play", "Open it and reload assets as they change"],
    ["run", "Play recorded inputs without a window"],
    ["inspect", "Read any object at any tick"],
    ["playtest", "Play the whole game and list its faults"],
    ["compare", "Find the first tick where two runs differ"],
    ["capture", "Save a frame, or one layer of it"],
    ["export", "Build for desktop and the browser"],
  ];
  const picks = [
    "oathbreaker",
    "night-parade",
    "madness",
    "hush",
    "spanbreaker",
    "expedition",
  ].map((id) => G[id]);

  let shown = $state(0);
  let chosen = $state(false);
  const now = $derived(reel[shown]);
  let video = $state<HTMLVideoElement>();
  let visible = $state(false);
  let enabled = $state(false);
  let reduced = $state<boolean>();
  function observe(node: HTMLElement) {
    return watchVisibility(node, (inView, calm) => {
      visible = inView;
      if (reduced !== calm) enabled = !calm;
      reduced = calm;
    }, 0.15);
  }
  // Advance on footage actually seen. Loading, pausing and scrolling away cost no time.
  function next() {
    if (!chosen && visible && enabled) shown = (shown + 1) % reel.length;
  }
  $effect(() => {
    const current = video;
    if (!current || !visible || !enabled) return;
    if (!current.src) current.src = footage(now.clip, current);
    current.play().catch(() => {
      if (video === current && visible) enabled = false;
    });
    return () => current.pause();
  });
</script>

<Meta {...pages.home} path="" card="home" data={project} />

<main>
  <section class="hero w">
    <h1>A game engine for the agentic era</h1>
    <p class="lead">
      Mantis is open source and written in C#. It makes 2D and 3D games for
      desktop and the browser, and every action is a command that you or your
      coding agent can run.
    </p>
    <div class="acts">
      <a class="btn" href="start.html">Get started</a>
      <a class="btn ghost" href={REPO}>View on GitHub</a>
    </div>
    <div class="reel">
      <div class="scr" {@attach observe}>
        {#key now.clip}
          <video
            bind:this={video}
            poster={picture(now.poster)}
            muted
            loop={chosen}
            playsinline
            preload="none"
            aria-label={now.work.name}
            onended={next}
            ontimeupdate={(event) => {
              if (now.clip !== "tornado" && now.clip !== "castle" && event.currentTarget.currentTime >= 9) next();
            }}
          ></video>
        {/key}
        <a class="cap" href="showcase.html#{now.work.id}">{now.work.name}</a>
        <button
          type="button"
          class="reel-toggle"
          aria-label={enabled ? "Pause reel" : "Play reel"}
          onclick={() => (enabled = !enabled)}
        >
          <svg aria-hidden="true"><use href={enabled ? "#pause" : "#play"} /></svg>
        </button>
      </div>
      <div class="tabs" role="group" aria-label="Footage">
        {#each reel as entry, i (entry.clip)}
          <button
            type="button"
            aria-pressed={i === shown}
            onclick={() => {
              shown = i;
              chosen = true;
            }}
          >
            <img src={picture(entry.poster, true)} alt="" />
            <span>{entry.work.name}</span>
          </button>
        {/each}
      </div>
    </div>
  </section>

  <section class="eng w" id="features">
    <header class="sh">
      <h2>What is in the engine</h2>
      <a class="lk" href="features.html">All {features.length} features</a>
    </header>
    {#each groups as group (group.id)}
      <div class="gb">
        <header>
          <h3><a href="features.html#{group.id}">{group.name}</a></h3>
          <p>{group.text}</p>
        </header>
        <ul>
          {#each group.items as feature (feature.id)}
            <li>
              <a href="features.html#{feature.id}">
                <div>
                  <img
                    src={picture(feature.img, true)}
                    alt=""
                    loading="lazy"
                  />
                </div>
                <b>{feature.name}</b>
                <span>{feature.text}</span>
              </a>
            </li>
          {/each}
        </ul>
      </div>
    {/each}
  </section>

  <section class="agent">
    <div class="w">
      <div class="at">
        <h2>No editor. Every action is a command.</h2>
        <p>
          A coding agent gets the same commands through MCP. It can run the
          game, read any object at any tick, look at a frame and compare two
          runs.
        </p>
        <div class="acts">
          <a class="btn" href="guide-agents.html">Set up a coding agent</a>
          <a class="lk" href="features.html#tools">Tools</a>
        </div>
      </div>
      <dl class="cmd">
        {#each commands as [name, text] (name)}
          <div>
            <dt>mantis {name}</dt>
            <dd>{text}</dd>
          </div>
        {/each}
      </dl>
    </div>
  </section>

  <section class="made w">
    <header class="sh">
      <h2>Made with Mantis</h2>
      <a class="lk" href="showcase.html">All {games.length}</a>
    </header>
    <div class="mg">
      {#each picks as work (work.id)}
        <a class="mc" href="showcase.html#{work.id}">
          <div class="mm">
            <img src={picture(work.img, true)} alt="" loading="lazy" />
          </div>
          <h3>{work.name}</h3>
          <p>{work.kind}</p>
        </a>
      {/each}
    </div>
  </section>

  <section class="inst w">
    <div class="it">
      <h2>Install the beta</h2>
      <p>You need a terminal and the .NET 11 SDK.</p>
      <a class="lk" href="start.html">All four steps</a>
    </div>
    <div class="ic">
      <Code text={install[1].code ?? ""} />
      <Code text={install[2].code ?? ""} />
    </div>
  </section>
  <Cta />
</main>
