<script lang="ts">
  import { inView, picture } from "./media";
  let {
    name,
    poster,
    small = false,
  }: {
    name: string;
    poster: string;
    small?: boolean;
  } = $props();
  let started = $state(false);
</script>

<span class="clip" aria-hidden="true">
  <img src={picture(poster, small)} alt="" loading="lazy" decoding="async" />
  <video
    {@attach inView(name)}
    class={{ started }}
    onplaying={() => (started = true)}
    onerror={() => (started = false)}
    muted
    loop
    playsinline
    preload="none"
    tabindex="-1"
  ></video>
</span>

<style>
  .clip {
    position: relative;
    display: block;
    width: 100%;
    height: 100%;
  }
  img,
  video {
    width: 100%;
    height: 100%;
    object-fit: cover;
  }
  video {
    position: absolute;
    inset: 0;
    opacity: 0;
    transition: opacity 240ms ease;
  }
  .started {
    opacity: 1;
  }
</style>
