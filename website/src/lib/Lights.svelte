<script lang="ts">
  // Three captures of samples/Courtyard at the same tick with seeds 0, 1 and 2.
  const moods = [
    {
      name: "Daylight",
      file: "daylight",
      alt: "A walled square in bright daylight, with a pink house, a striped awning and a fountain",
    },
    {
      name: "Sunset",
      file: "sunset",
      alt: "The same square at sunset, with long shadows and warm walls",
    },
    {
      name: "Rain",
      file: "rain",
      alt: "The same square on a rainy evening, with lamps reflected in the wet paving",
    },
  ];
  let current = $state(1);
</script>

<figure>
  <div class="view">
    {#each moods as mood, i (mood.file)}
      <img
        src={`images/square-${mood.file}.webp`}
        srcset={`images/square-${mood.file}-small.webp 1280w, images/square-${mood.file}.webp 2560w`}
        sizes="(max-width: 1300px) 100vw, 1200px"
        width="2560"
        height="1440"
        loading="lazy"
        alt={i === current ? mood.alt : ""}
        aria-hidden={i !== current}
        class={{ current: i === current }}
      />
    {/each}
    <div class="choices" role="group" aria-label="Light and weather">
      {#each moods as mood, i (mood.file)}
        <button aria-pressed={i === current} onclick={() => (current = i)}>
          {mood.name}
        </button>
      {/each}
    </div>
  </div>
  <figcaption>
    <h3>
      <a
        href="https://github.com/TorstenDittmann/mantis/blob/main/docs/atmosphere.md"
        >Light and weather</a
      >
    </h3>
    <p>
      Move the sun, light the lamps or make it rain. Shadows, reflections and
      wet ground follow.
    </p>
  </figcaption>
</figure>

<style>
  .view {
    position: relative;
    aspect-ratio: 2;
    overflow: hidden;
    border-radius: 6px;
    background: var(--panel);
  }
  img {
    position: absolute;
    inset: 0;
    width: 100%;
    height: 100%;
    object-fit: cover;
    opacity: 0;
    transition: opacity 0.5s;
  }
  .current {
    opacity: 1;
  }
  .choices {
    position: absolute;
    left: 20px;
    bottom: 20px;
    display: flex;
    padding: 4px;
    border-radius: 8px;
    background: #0f181ed9;
  }
  button {
    min-height: 44px;
    padding: 0 18px;
    border-radius: 5px;
    font-size: 16px;
    font-weight: 500;
  }
  button:hover {
    background: #ffffff1f;
  }
  [aria-pressed="true"],
  [aria-pressed="true"]:hover {
    background: white;
    color: var(--ground);
  }
  figcaption {
    padding-top: 18px;
  }
  h3 a {
    text-decoration: none;
  }
  h3 a:hover {
    text-decoration: underline;
  }
  p {
    margin-top: 4px;
    color: var(--muted);
  }
  @media (max-width: 640px) {
    .view {
      aspect-ratio: 4/5;
    }
    .choices {
      left: 12px;
      right: 12px;
      bottom: 12px;
    }
    button {
      flex: 1;
      padding: 0;
    }
  }
</style>
