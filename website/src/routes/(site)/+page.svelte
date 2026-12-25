<script lang="ts">
  import { features, G, games, groups, install, REPO } from "$lib/site";
  import Code from "$lib/site/Code.svelte";
  import Cta from "$lib/site/Cta.svelte";
  import { footage, inView, picture } from "$lib/site/media";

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
    ["compare", "Find the first tick where two runs differ"],
    ["capture", "Save a frame, or one layer of it"],
    ["export", "Build for desktop and the browser"],
  ];
  const picks = [
    "oathbreaker",
    "spanbreaker",
    "first-light",
    "rain",
    "pelagic",
    "wilderness",
  ].map((id) => G[id]);

  // The two films play in full, the others for nine seconds.
  const lengths: Record<string, number> = { tornado: 28300, castle: 15000 };

  let shown = $state(0);
  let chosen = $state(false);
  const now = $derived(reel[shown]);
  // The reel moves on by itself until the visitor picks a clip.
  $effect(() => {
    if (chosen || matchMedia("(prefers-reduced-motion: reduce)").matches)
      return;
    const timer = setTimeout(
      () => (shown = (shown + 1) % reel.length),
      lengths[now.clip] ?? 9000,
    );
    return () => clearTimeout(timer);
  });
</script>

<svelte:head>
  <title>Mantis, an open-source game engine</title>
  <meta
    name="description"
    content="Mantis is an open-source game engine for the agentic era. Write 2D and 3D games in C# for Windows, macOS, Linux and the browser."
  />
</svelte:head>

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
      <div class="scr">
        <video
          {@attach inView(footage(now.clip))}
          poster={picture(now.poster)}
          muted
          loop
          playsinline
          aria-label="Footage from games made with Mantis"
        ></video>
        <a class="cap" href="showcase.html#{now.work.id}">{now.work.name}</a>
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
