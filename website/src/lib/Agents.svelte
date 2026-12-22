<script lang="ts">
  import { watchVisibility } from "./visibility";

  function play(video: HTMLVideoElement) {
    return watchVisibility(video, (shown, reduced) => {
      if (shown && !reduced) video.play().catch(() => {});
      else video.pause();
    });
  }
</script>

<figure>
  <video
    src="previews/Tumbledown.mp4"
    poster="images/agent.webp"
    width="960"
    height="600"
    muted
    loop
    playsinline
    preload="none"
    aria-label="A cannon knocks down stone towers, walls and a viaduct, one level after another"
    {@attach play}
  ></video>
  <figcaption>The agent's test run through all eight levels.</figcaption>
</figure>

<style>
  figure {
    margin: 0;
  }
  video {
    display: block;
    width: 100%;
    height: auto;
    border-radius: 6px;
  }
  figcaption {
    padding-top: 12px;
    font-size: 16px;
    color: var(--muted);
  }
</style>
