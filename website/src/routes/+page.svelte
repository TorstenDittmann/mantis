<script lang="ts">
  import Agents from "$lib/Agents.svelte";
  import Features from "$lib/Features.svelte";
  import Game from "$lib/Game.svelte";
  import Header from "$lib/Header.svelte";
  import Install from "$lib/Install.svelte";
  import Lights from "$lib/Lights.svelte";
</script>

<svelte:head>
  <title>Mantis, an open-source game engine</title>
  <meta
    name="description"
    content="Mantis is an open-source game engine for the agentic era. Write 2D and 3D games in C# for Windows, macOS, Linux and the browser."
  />
</svelte:head>

<Header over />
<main>
  <section class="hero">
    <picture>
      <source
        media="(max-aspect-ratio: 1/1)"
        srcset="images/knight-tall.webp"
      />
      <img
        src="images/knight.webp"
        srcset="images/knight-small.webp 1680w, images/knight.webp 3360w"
        sizes="max(100vw, 210svh)"
        width="3360"
        height="1440"
        fetchpriority="high"
        alt="An armored knight in a red cape looks out over a misty, forested gorge"
      />
    </picture>
    <div class="page">
      <div class="words">
        <h1>An open-source game engine for the agentic era</h1>
        <p>
          Write 2D and 3D games in C#, yourself or with a coding agent. They run
          on Windows, macOS, Linux and in the browser.
        </p>
        <div class="actions">
          <a class="button light" href="#install">Get started</a>
          <a class="button clear" href="#game">Play a game</a>
        </div>
      </div>
    </div>
  </section>

  <section class="page part" id="features">
    <h2>Features</h2>
    <div class="lights"><Lights /></div>
    <Features />
    <p class="more">
      Mantis also has terrain, game AI, multiplayer, spatial audio, menus,
      gamepad and touch input, and save files.
      <a
        href="https://github.com/TorstenDittmann/mantis/blob/main/docs/README.md"
        >Browse the guides</a
      >
    </p>
  </section>

  <section class="film oath">
    <img
      src="images/oathbreaker-side.webp"
      loading="lazy"
      alt="Radu spreads his cloak like red wings under a stained glass rose window"
    />
    <div class="page">
      <h2>Oathbreaker</h2>
      <p>
        A sword fighting game in a vampire's castle. Its armor, castle, movement
        and music are all made by code.
      </p>
      <div class="actions">
        <a class="button light" href="oathbreaker.html">Play Oathbreaker</a>
      </div>
    </div>
  </section>

  <section class="agents">
    <div class="page part">
      <h2>Your coding agent sees more than the picture</h2>
      <p class="lead">
        It can ask for the finished frame, the distance to everything, the plain
        colors and the direction each surface faces.
      </p>
      <div class="views"><Agents /></div>
      <p>
        <a
          href="https://github.com/TorstenDittmann/mantis/blob/main/docs/agents.md"
          >Set up your agent</a
        >
      </p>
    </div>
  </section>

  <section class="page part" id="game">
    <h2>Play Tumbledown</h2>
    <p class="lead">
      Knock down everything with a red banner, and leave the blue ones standing.
      <span class="mouse"
        >Aim with the mouse, hold the left button for power and let go to fire.</span
      >
      <span class="touch"
        >Drag to aim, hold Fire for power and let go to shoot.</span
      >
    </p>
    <div class="game"><Game
        name="Tumbledown"
        path="game"
        image="images/tumbledown.webp"
        alt="A stone viaduct collapses beside a small chapel in a forested quarry"
      /></div>
  </section>

  <section class="film">
    <img
      src="images/bridge/poster.webp"
      loading="lazy"
      alt="A rider on a red motorcycle passes a taxi on a bridge at night"
    />
    <div class="page">
      <h2>The Bridge Wakes</h2>
      <p>
        A 75-second film, drawn live in your browser. Spanbreaker is a race over
        the same bridge.
      </p>
      <div class="actions">
        <a class="button light" href="bridge-wakes.html">Watch the film</a>
        <a class="button clear" href="spanbreaker.html">Race the bridge</a>
        <a class="button clear" href="showcase.html">See all scenes</a>
      </div>
    </div>
  </section>

  <section class="page part install" id="install">
    <div>
      <h2>Get started</h2>
      <p class="lead">
        Mantis is in beta and free under the MIT license. The <a
          href="https://github.com/TorstenDittmann/mantis/blob/main/docs/beta-start.md"
          >beta guide</a
        > has more detail.
      </p>
    </div>
    <Install />
  </section>
</main>

<style>
  .touch {
    display: none;
  }
  @media (pointer: coarse) {
    .mouse {
      display: none;
    }
    .touch {
      display: inline;
    }
  }
  .hero,
  .film {
    position: relative;
    display: flex;
    overflow: hidden;
    background: #2b3a46;
    color: white;
  }
  .hero {
    align-items: center;
    height: clamp(600px, 92svh, 1000px);
  }
  .hero img,
  .film img {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    object-fit: cover;
  }
  .hero img {
    object-position: 88% 50%;
  }
  .hero::after {
    content: "";
    position: absolute;
    inset: 62% 0 0;
    background: linear-gradient(transparent, var(--ground));
  }
  .hero .page,
  .film .page {
    position: relative;
    z-index: 1;
  }
  .words {
    width: min(48%, 560px);
    margin-left: auto;
    text-shadow: 0 1px 24px #14212a80;
  }
  .words p {
    margin-top: 20px;
    font-size: 20px;
    line-height: 1.5;
    text-wrap: pretty;
  }
  .actions {
    display: flex;
    flex-wrap: wrap;
    gap: 12px;
    margin-top: 30px;
    text-shadow: none;
  }
  .part {
    padding-block: var(--gap);
  }
  .lights {
    margin-top: 32px;
  }
  .more {
    margin-top: clamp(44px, 5vw, 64px);
    max-width: 44em;
  }
  .agents {
    background: var(--panel);
  }
  .views {
    margin: 36px 0 28px;
  }
  .part > .lead {
    margin-top: 12px;
  }
  .game {
    margin-top: 32px;
  }
  .film {
    align-items: end;
    height: clamp(480px, 80svh, 820px);
  }
  .film::after {
    content: "";
    position: absolute;
    inset: 40% 0 0;
    background: linear-gradient(transparent, #0b1016cc);
  }
  .film .page {
    padding-bottom: clamp(36px, 5vw, 64px);
  }
  .film p {
    max-width: 34em;
    margin-top: 8px;
    font-size: 19px;
  }
  .film .actions {
    margin-top: 22px;
  }
  .oath {
    background: #0b1016;
  }
  .oath img {
    object-position: 75% 100%;
  }
  .oath p {
    max-width: 19em;
  }
  .install {
    display: grid;
    grid-template-columns: minmax(0, 5fr) minmax(0, 7fr);
    gap: 32px clamp(32px, 5vw, 80px);
  }
  .install .lead {
    margin-top: 12px;
  }
  /* Wide windows show the whole picture, so the text moves clear of the knight. */
  @media (min-aspect-ratio: 19/10) {
    .words {
      transform: translateX(clamp(0px, 30vw - 360px, 8vw));
    }
  }
  @media (max-width: 900px) {
    .install {
      grid-template-columns: minmax(0, 1fr);
    }
  }
  @media (max-aspect-ratio: 1/1) {
    /* The words stand below Radu instead of over him. */
    .oath img {
      height: 74%;
    }
    .oath::after {
      background: linear-gradient(transparent, #0b1016 56%);
    }
    .hero {
      align-items: end;
      height: min(100svh, 1100px);
    }
    .hero::after {
      inset: 30% 0 0;
      background: linear-gradient(transparent, #0f181ee6 60%, var(--ground));
    }
    .hero img {
      object-position: 30% 0;
    }
    .hero .page {
      padding-bottom: 32px;
    }
    .words {
      width: auto;
      max-width: 560px;
      margin-left: 0;
    }
    .words p {
      margin-top: 14px;
      font-size: 18px;
    }
    .actions {
      margin-top: 22px;
    }
  }
</style>
