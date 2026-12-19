<script lang="ts">
  import { type Snippet } from "svelte";
  import { watchVisibility } from "./visibility";
  let {
    clip,
    class: styleName,
    current = $bindable(),
    children,
  }: {
    clip: string;
    class: string;
    current: string | null;
    children: Snippet<[Snippet]>;
  } = $props();
  let playing = $state(false);
  function stop() {
    if (current === clip) current = null;
  }
  function start() {
    if (
      !document.hidden &&
      !matchMedia("(prefers-reduced-motion: reduce)").matches
    )
      current = clip;
  }
  function observe(card: HTMLElement) {
    return watchVisibility(card, (shown, reduced) => {
      if (!shown || reduced) stop();
    });
  }
  function play(video: HTMLVideoElement) {
    void video.play().catch(() => {
      if (video.isConnected) stop();
    });
    return () => {
      playing = false;
      video.pause();
      video.removeAttribute("src");
      video.load();
    };
  }
</script>

{#snippet video()}
  {#if current === clip}
    <video
      class={["preview-film", { playing }]}
      muted
      loop
      playsinline
      disablepictureinpicture
      aria-hidden="true"
      src={"previews/" + clip + ".mp4"}
      {@attach play}
      onplaying={() => (playing = true)}
      onerror={stop}
    ></video>
  {/if}
{/snippet}
<!-- svelte-ignore a11y_no_noninteractive_tabindex (Keyboard focus offers the same preview as hover.) -->
<article
  {@attach observe}
  class={styleName}
  data-preview={clip}
  tabindex="0"
  onpointerenter={(e) => {
    if (e.pointerType !== "touch") start();
  }}
  onpointerleave={stop}
  onpointercancel={stop}
  onfocus={(event) => {
    if (event.currentTarget.matches(":focus-visible")) start();
  }}
  onblur={stop}
>
  {@render children(video)}
</article>
