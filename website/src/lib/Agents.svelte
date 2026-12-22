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
  <blockquote>“Make the cannonball twice as wide.”</blockquote>
  <!-- Both runs share one file, so they stay in step. -->
  <video
    src="previews/Cannonball.mp4"
    poster="images/cannonball.webp"
    width="1312"
    height="650"
    muted
    loop
    playsinline
    preload="none"
    aria-label="Two recordings of the same cannon shot. The small ball knocks one block out of a stone tower. The big ball breaks the tower apart."
    {@attach play}
  ></video>
  <figcaption>
    <span>Before</span>
    <span>After</span>
  </figcaption>
</figure>

<style>
  figure {
    margin: 0;
  }
  blockquote {
    margin: 0 0 16px;
    padding: 16px 20px;
    border: 1px solid var(--line);
    border-radius: 6px;
    background: var(--ground);
    font-size: clamp(18px, 1.6vw, 21px);
  }
  video {
    display: block;
    width: 100%;
    height: auto;
    border-radius: 6px;
  }
  figcaption {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 12px;
    padding-top: 12px;
    font-size: 16px;
    color: var(--muted);
  }
</style>
