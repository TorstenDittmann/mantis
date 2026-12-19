<script lang="ts">
  import "../app.css";
  import type { LayoutProps } from "./$types";
  let { children }: LayoutProps = $props();
</script>

<svg style="display: none" xmlns="http://www.w3.org/2000/svg">
  <symbol id="arrow" viewBox="0 0 24 24">
    <path d="M3 12h17m-7-7 7 7-7 7" />
  </symbol>
  <symbol id="external" viewBox="0 0 24 24">
    <path d="M5 19 19 5M6 5h13v13" />
  </symbol>
  <symbol id="pause" viewBox="0 0 24 24">
    <path stroke-width="4" d="M8 5v14m8-14v14" />
  </symbol>
  <symbol id="play" viewBox="0 0 24 24">
    <path fill="currentColor" d="m7 5 12 7-12 7Z" />
  </symbol>
</svg>
{@render children()}
<footer class="wrap">
  <a class="brand" href="./"><img src="mark.svg" alt="" />Mantis</a>
  <a href="public/first-light-credits.txt">Credits</a><a
    href="public/LICENSE.txt"
  >
    MIT license
  </a>
  <a
    class="cta"
    href="https://github.com/TorstenDittmann/mantis/blob/main/docs/beta-start.md"
  >
    Get started <svg><use href="#arrow" /></svg>
  </a>
</footer>
