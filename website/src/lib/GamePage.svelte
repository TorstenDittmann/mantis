<script lang="ts">
  import Game from "#lib/Game.svelte";
  import type { GameScene } from "#lib/scenes.ts";
  let { scene }: { scene: GameScene } = $props();
</script>

<Game
  name={scene.name}
  path={"games/" + scene.name}
  image={scene.poster}
  clip={"clip" in scene ? scene.clip : undefined}
  alt={scene.alt}
  computer={scene.computer}
/>
<div class="page about">
  <div>
    <h1>{scene.name}</h1>
    <p class="lead">{scene.description}</p>
    <a
      href={"https://github.com/TorstenDittmann/mantis/tree/main/samples/" +
        scene.name}>View source</a
    >
  </div>
  <dl>
    {#each scene.controls as [key, action] (key)}
      <div>
        <dt>{key}</dt>
        <dd>{action}</dd>
      </div>
    {/each}
  </dl>
</div>

<style>
  .about {
    display: grid;
    grid-template-columns: minmax(0, 1.2fr) minmax(0, 1fr);
    gap: 28px clamp(28px, 5vw, 96px);
    align-items: start;
    padding-block: clamp(28px, 3.6vw, 56px);
  }
  .lead {
    margin-top: 12px;
  }
  a {
    display: inline-flex;
    align-items: center;
    min-height: 44px;
    margin-top: 10px;
  }
  dl {
    margin: 0;
  }
  dl div {
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(0, 1.4fr);
    gap: 16px;
    padding-block: 9px;
    border-bottom: 1px solid var(--line);
  }
  dt {
    font-weight: 600;
  }
  dd {
    margin: 0;
    color: var(--muted);
  }
  @media (max-width: 800px) {
    .about {
      grid-template-columns: minmax(0, 1fr);
    }
  }
</style>
