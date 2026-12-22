<script lang="ts">
  import { watchVisibility } from "./visibility";

  const docs = "https://github.com/TorstenDittmann/mantis/blob/main/docs/";
  const features = [
    {
      name: "Fire and smoke",
      text: "Campfires, explosions, sparks and dust are ready to use.",
      image: "fire.webp",
      clip: "Fire.mp4",
      doc: "fire-and-smoke.md",
    },
    {
      name: "Water",
      text: "Boats and crates float on seas, tides and rivers.",
      image: "water.webp",
      clip: "Water.mp4",
      doc: "water.md",
    },
    {
      name: "Destruction",
      text: "Buildings carry their own weight and fall when a support breaks.",
      image: "destruction.webp",
      doc: "structures.md",
    },
    {
      name: "Physics",
      text: "Rigid bodies, joints, ropes, and vehicles with suspension.",
      image: "physics.webp",
      clip: "Vehicle.mp4",
      doc: "physics.md",
    },
    {
      name: "Animation",
      text: "Blend clips, plant feet on uneven ground and switch to ragdolls.",
      image: "animation.webp",
      clip: "Pelagic.mp4",
      doc: "animation.md",
    },
    {
      name: "Cloth and wind",
      text: "Capes, flags and nets move with the body and the wind.",
      image: "cloth.webp",
      clip: "Cloth.mp4",
      doc: "cloth.md",
    },
    {
      name: "Materials",
      text: "Import glTF models with their materials, or write your own shaders.",
      image: "materials.webp",
      clip: "Ornithopter.mp4",
      doc: "materials.md",
    },
    {
      name: "Voxels",
      text: "Worlds you can dig into and build on, with saved changes.",
      image: "voxels.webp",
      doc: "voxels.md",
    },
    {
      name: "2D",
      text: "Sprites and screen effects run in the same engine as 3D.",
      image: "sprites.webp",
      doc: "assets.md",
    },
  ];
  let playing = $state<Record<string, boolean>>({});

  function play(video: HTMLVideoElement) {
    return watchVisibility(video, (shown, reduced) => {
      if (shown && !reduced) video.play().catch(() => {});
      else video.pause();
    });
  }
</script>

<ul>
  {#each features as item (item.name)}
    <li>
      <div class="media">
        <img
          src={"images/" + item.image}
          width="1280"
          height="800"
          loading="lazy"
          alt=""
        />
        {#if item.clip}
          <video
            src={"previews/" + item.clip}
            class={{ playing: playing[item.name] }}
            muted
            loop
            playsinline
            preload="none"
            disablepictureinpicture
            aria-hidden="true"
            onplaying={() => (playing[item.name] = true)}
            {@attach play}
          ></video>
        {/if}
      </div>
      <h3><a href={docs + item.doc}>{item.name}</a></h3>
      <p>{item.text}</p>
    </li>
  {/each}
</ul>

<style>
  ul {
    display: grid;
    grid-template-columns: repeat(3, minmax(0, 1fr));
    gap: clamp(36px, 4vw, 56px) clamp(20px, 2.6vw, 36px);
    margin-top: clamp(40px, 5vw, 64px);
  }
  .media {
    position: relative;
    aspect-ratio: 8/5;
    overflow: hidden;
    border-radius: 6px;
    background: var(--panel);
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
  h3 {
    margin-top: 16px;
  }
  a {
    text-decoration: none;
  }
  a:hover {
    text-decoration: underline;
  }
  p {
    margin-top: 4px;
    color: var(--muted);
    text-wrap: pretty;
  }
  @media (max-width: 900px) {
    ul {
      grid-template-columns: repeat(2, minmax(0, 1fr));
    }
  }
  @media (max-width: 560px) {
    ul {
      grid-template-columns: minmax(0, 1fr);
    }
  }
</style>
