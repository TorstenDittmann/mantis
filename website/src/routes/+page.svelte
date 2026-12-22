<script lang="ts">
  import Agents from "$lib/Agents.svelte";
  import Features from "$lib/Features.svelte";
  import Header from "$lib/Header.svelte";
  import Install from "$lib/Install.svelte";
  import Lights from "$lib/Lights.svelte";
  import Passes from "$lib/Passes.svelte";
  import Starter from "$lib/Starter.svelte";
</script>

<svelte:head><title>Mantis · Open-source C# game engine</title></svelte:head>
<Header />
<main>
  <section class="intro">
    <h1>Open-source game engine for the agentic era</h1>
    <div>
      <p class="lead">
        Build 2D and 3D games in C#, by hand or with a coding agent. There is no
        editor to install. Games run on Windows, macOS, Linux and in the
        browser.
      </p>
      <div class="actions">
        <a class="button" href="#install">Get started</a>
        <a class="button line" href="#features">See the features</a>
      </div>
    </div>
  </section>
  <Lights />

  <section class="band paper" id="features">
    <h2>Features</h2>
    <Features />
    <p class="lead also">
      Also in the engine: spatial audio with room acoustics, multiplayer with
      client prediction, menus and HUDs, gamepad and touch input, save files and
      hot reload. <a
        href="https://github.com/TorstenDittmann/mantis/blob/main/docs/README.md"
        >All guides</a
      >
    </p>
  </section>

  <section class="dark renderer">
    <div class="head">
      <h2>Renderer</h2>
      <p class="lead">
        One WebGPU renderer, written in C#, draws the game on the desktop and in
        the browser. You can capture each part of a frame to see how it was
        made.
      </p>
    </div>
    <Passes />
  </section>

  <section class="band agents">
    <div class="head">
      <h2>Coding agents</h2>
      <p class="lead">
        Mantis has an MCP server. An agent can build the game, run it without a
        window, look up any object and find the first difference between two
        runs. <a
          href="https://github.com/TorstenDittmann/mantis/blob/main/docs/agents.md"
          >Set it up</a
        >
      </p>
    </div>
    <div class="session"><Agents /></div>
  </section>

  <section class="starter">
    <div class="head">
      <h2>Starter game</h2>
      <p class="lead">
        <code>mantis new</code> creates this small rescue game. Sail next to a
        duck with WASD and press Space to save it. V switches between 2D and 3D.
      </p>
    </div>
    <Starter />
  </section>

  <section class="band install" id="install">
    <div>
      <h2>Get started</h2>
      <p class="lead">
        Mantis is in beta and free under the MIT license. The
        <a
          href="https://github.com/TorstenDittmann/mantis/blob/main/docs/beta-start.md"
          >beta guide</a
        > covers checksums and agent setup.
      </p>
    </div>
    <div><Install /></div>
  </section>
</main>

<style>
  .intro {
    display: grid;
    grid-template-columns: minmax(0, 1.75fr) minmax(300px, 1fr);
    gap: 28px clamp(28px, 5vw, 96px);
    align-items: end;
    padding: clamp(20px, 3.4vw, 60px) var(--gutter) clamp(28px, 3.2vw, 56px);
  }
  .actions {
    display: flex;
    flex-wrap: wrap;
    gap: 12px;
    margin-top: 26px;
  }
  .head {
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
    gap: 18px clamp(28px, 5vw, 96px);
    align-items: end;
  }
  .also {
    margin-top: clamp(36px, 4vw, 72px);
  }
  .lead a {
    font-weight: 650;
    text-underline-offset: 4px;
  }
  .renderer {
    padding-bottom: clamp(64px, 7vw, 120px);
  }
  .renderer .head,
  .starter .head {
    padding: clamp(64px, 8.5vw, 148px) var(--gutter) clamp(32px, 3.6vw, 64px);
  }
  .session {
    display: grid;
    gap: clamp(22px, 2.6vw, 48px);
    margin-top: clamp(32px, 3.6vw, 64px);
  }
  .starter {
    background: var(--ink);
    color: var(--paper);
  }
  .install {
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(0, 1.25fr);
    gap: 32px clamp(28px, 5vw, 96px);
  }
  .install .lead {
    margin-top: 22px;
  }
  @media (max-width: 900px) {
    .intro,
    .head,
    .install {
      grid-template-columns: minmax(0, 1fr);
    }
  }
</style>
