<script lang="ts">
  import { watchVisibility } from "./visibility";

  type Feature = {
    name: string;
    text: string;
    image: string;
    clip?: string;
    doc: string;
  };
  const docs = "https://github.com/TorstenDittmann/mantis/blob/main/docs/";
  const features: Feature[] = [
    {
      name: "Lighting",
      text: "Shadows from the sun, lamps and spotlights, reflections, fog and baked indirect light.",
      image: "lighting.webp",
      clip: "Lamplighter.mp4",
      doc: "local-lights.md",
    },
    {
      name: "Fire and smoke",
      text: "Ready-made fire, smoke, explosions, sparks and dust, plus your own GPU particles.",
      image: "fire.webp",
      clip: "Fire.mp4",
      doc: "fire-and-smoke.md",
    },
    {
      name: "Water",
      text: "Seas, tides and rivers that boats and crates float on, above and below the surface.",
      image: "water.webp",
      clip: "Water.mp4",
      doc: "water.md",
    },
    {
      name: "Destruction",
      text: "Structures carry their own weight and collapse when they lose a support.",
      image: "destruction.webp",
      doc: "structures.md",
    },
    {
      name: "Physics",
      text: "Rigid bodies, breakable joints, ropes and vehicles with suspension.",
      image: "physics.webp",
      clip: "Vehicle.mp4",
      doc: "physics.md",
    },
    {
      name: "Animation",
      text: "State machines, blend spaces, full-body IK, retargeting and ragdolls.",
      image: "animation.webp",
      clip: "Pelagic.mp4",
      doc: "animation.md",
    },
    {
      name: "Cloth and wind",
      text: "Capes, flags and nets that collide with bodies and move in gusts.",
      image: "cloth.webp",
      clip: "Cloth.mp4",
      doc: "cloth.md",
    },
    {
      name: "Materials",
      text: "PBR materials, glTF import and your own GLSL surface shaders.",
      image: "materials.webp",
      clip: "Ornithopter.mp4",
      doc: "materials.md",
    },
    {
      name: "Voxels",
      text: "Editable voxel worlds with streaming and saved edits.",
      image: "voxels.webp",
      doc: "voxels.md",
    },
    {
      name: "Terrain",
      text: "Seeded heightmaps with digging, roads, blended ground and scattered plants.",
      image: "terrain.webp",
      doc: "terrain.md",
    },
    {
      name: "Game AI",
      text: "Behavior trees, sight and hearing, navigation meshes and crowds.",
      image: "ai.webp",
      doc: "ai.md",
    },
    {
      name: "2D",
      text: "Sprites, sprite atlases and screen effects in the same engine.",
      image: "sprites.webp",
      doc: "assets.md",
    },
  ];
  let current = $state(0);
  let shown = $state(false);
  let playing = $state<string>();
  let feature = $derived(features[current]);

  function observe(node: HTMLElement) {
    return watchVisibility(
      node,
      (visible, reduced) => (shown = visible && !reduced),
    );
  }
</script>

{#snippet media(item: Feature, live: boolean)}
  <img
    src={"images/" + item.image}
    width="1280"
    height="800"
    loading="lazy"
    alt=""
  />
  {#if live && item.clip}
    <video
      src={"previews/" + item.clip}
      class={{ playing: playing === item.clip }}
      muted
      loop
      autoplay
      playsinline
      disablepictureinpicture
      aria-hidden="true"
      onplaying={() => (playing = item.clip)}
    ></video>
  {/if}
{/snippet}

<div class="features" {@attach observe}>
  <ul>
    {#each features as item, i (item.name)}
      <li class={{ open: i === current }}>
        <button
          aria-pressed={i === current}
          onclick={() => (current = i)}
          onpointerenter={(event) => {
            if (event.pointerType === "mouse") current = i;
          }}
        >
          {item.name}
        </button>
        <div class="detail">
          <div class="inline">{@render media(item, false)}</div>
          <p>{item.text} <a href={docs + item.doc}>Guide</a></p>
        </div>
      </li>
    {/each}
  </ul>
  <div class="screen">
    <div class="frame">
      {#key feature}
        <div>{@render media(feature, shown)}</div>
      {/key}
    </div>
    <p>{feature.text} <a href={docs + feature.doc}>Guide</a></p>
  </div>
</div>

<style>
  .features {
    display: grid;
    grid-template-columns: minmax(0, 5fr) minmax(0, 7fr);
    gap: clamp(28px, 4vw, 76px);
    margin-top: clamp(36px, 4.6vw, 80px);
    align-items: start;
  }
  li {
    border-top: 2px solid var(--ink);
  }
  li:last-child {
    border-bottom: 2px solid var(--ink);
  }
  button {
    display: block;
    width: 100%;
    min-height: 44px;
    padding: 0.2em 0;
    text-align: left;
    font: 800 clamp(24px, 2.5vw, 42px)/1.05 var(--display);
    font-stretch: 78%;
    letter-spacing: -0.02em;
    transition: font-stretch 0.35s cubic-bezier(0.3, 0, 0.1, 1);
  }
  .open button {
    font-stretch: 128%;
  }
  button:focus-visible {
    outline-offset: -3px;
  }
  .detail {
    display: none;
    padding-bottom: 18px;
  }
  p {
    max-width: 34em;
  }
  a {
    font-weight: 650;
    text-underline-offset: 3px;
    white-space: nowrap;
  }
  .inline {
    display: none;
  }
  .screen {
    position: sticky;
    top: max(24px, calc(50svh - 25vw));
  }
  .screen p {
    margin-top: 18px;
    font-size: clamp(17px, 1.35vw, 22px);
  }
  .frame {
    position: relative;
    aspect-ratio: 8/6;
    background: var(--ink);
    overflow: hidden;
  }
  .frame div {
    position: absolute;
    inset: 0;
    animation: open 0.55s cubic-bezier(0.3, 0, 0.1, 1);
  }
  @keyframes open {
    from {
      clip-path: polygon(0 0, 0 0, -20% 100%, 0 100%);
    }
    to {
      clip-path: polygon(0 0, 120% 0, 100% 100%, 0 100%);
    }
  }
  img,
  video {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    object-fit: cover;
  }
  video {
    opacity: 0;
  }
  .playing {
    opacity: 1;
  }
  @media (max-width: 800px) {
    .features {
      display: block;
    }
    .screen {
      display: none;
    }
    .detail {
      display: block;
    }
    button,
    .open button {
      font-stretch: 100%;
      font-size: 28px;
      padding-top: 14px;
      pointer-events: none;
    }
    .inline {
      display: block;
      position: relative;
      aspect-ratio: 8/5;
      margin: 6px 0 12px;
    }
  }
</style>
