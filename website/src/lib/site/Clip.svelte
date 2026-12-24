<script lang="ts">
  import { footage, inView, picture } from "./media";
  let {
    name,
    poster,
    small = false,
    label = "",
  }: { name: string; poster: string; small?: boolean; label?: string } =
    $props();
</script>

<video
  {@attach inView(footage(name))}
  poster={picture(poster, small)}
  muted
  loop
  playsinline
  preload="none"
  aria-label={label || undefined}
  aria-hidden={label ? undefined : "true"}
  tabindex="-1"
></video>
