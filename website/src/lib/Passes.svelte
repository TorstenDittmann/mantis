<script lang="ts">
  // One frame at the same tick, captured with mantis sequence --pass.
  const passes = [
    { name: "Normals", file: "normals", text: "Which way each surface faces." },
    { name: "Color", file: "albedo", text: "Materials before any light." },
    { name: "Shadows", file: "shadows", text: "Where the sun can reach." },
    { name: "Direct light", file: "direct", text: "Light from the lamps." },
    { name: "Reflections", file: "reflections", text: "The surroundings, mirrored." },
    { name: "Final frame", file: "final", text: "With rain, fog and bloom added." },
  ];
  let open = $state(passes.length - 1);
  const wide = 2.6;
  const slant = 3.5;
  let edges = $derived.by(() => {
    const total = passes.length - 1 + wide;
    let x = 0;
    return passes.map((_, i) => {
      const left = x;
      x += ((i === open ? wide : 1) / total) * 100;
      return [left, x];
    });
  });
  function shape(i: number) {
    const [left, right] = edges[i];
    const first = i === 0;
    const last = i === passes.length - 1;
    const a = first ? 0 : left + slant;
    const b = last ? 100 : right + slant;
    const c = last ? 100 : right - slant;
    const d = first ? 0 : left - slant;
    return `polygon(${a}% 0, ${b}% 0, ${c}% 100%, ${d}% 100%)`;
  }
</script>

<div class="frame">
  {#each passes as pass, i (pass.file)}
    <img
      src={`images/pass-${pass.file}.webp`}
      width="1920"
      height="1080"
      loading="lazy"
      alt=""
      style:clip-path={shape(i)}
    />
  {/each}
  {#each passes as pass, i (pass.file)}
    <button
      aria-label={pass.name}
      aria-pressed={i === open}
      style:left={edges[i][0] + "%"}
      style:width={edges[i][1] - edges[i][0] + "%"}
      onclick={() => (open = i)}
      onpointerenter={(event) => {
        if (event.pointerType === "mouse") open = i;
      }}
    ></button>
  {/each}
</div>
<ol>
  {#each passes as pass, i (pass.file)}
    <li class={{ open: i === open }}>
      <button onclick={() => (open = i)} aria-pressed={i === open}>
        {pass.name}
      </button>
      <p>{pass.text}</p>
    </li>
  {/each}
</ol>

<style>
  .frame {
    position: relative;
    aspect-ratio: 16/9;
    max-height: 86svh;
    width: 100%;
    overflow: hidden;
    background: black;
  }
  img {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    object-fit: cover;
    transition: clip-path 0.55s cubic-bezier(0.3, 0, 0.1, 1);
  }
  .frame button {
    position: absolute;
    top: 0;
    height: 100%;
  }
  .frame button:focus-visible {
    outline-color: var(--green);
    outline-offset: -6px;
  }
  ol {
    display: grid;
    grid-template-columns: repeat(6, 1fr);
    gap: 0 24px;
    padding: 22px var(--gutter) 0;
  }
  li button {
    min-height: 44px;
    font: 750 clamp(18px, 1.55vw, 26px)/1.1 var(--display);
    letter-spacing: -0.02em;
    text-align: left;
  }
  li.open button {
    color: var(--green);
  }
  li p {
    font-size: 15px;
    line-height: 1.4;
    color: #c5cebb;
  }
  @media (max-width: 900px) {
    .frame {
      aspect-ratio: 1;
    }
    ol {
      grid-template-columns: repeat(3, 1fr);
      gap: 14px 20px;
    }
  }
  @media (max-width: 560px) {
    ol {
      grid-template-columns: 1fr 1fr;
    }
  }
</style>
