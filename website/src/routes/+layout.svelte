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
<footer class="dark">
  <nav aria-label="Footer">
    <a href="showcase.html">Showcase</a>
    <a href="https://github.com/TorstenDittmann/mantis/tree/main/docs">Docs</a>
    <a href="https://github.com/users/TorstenDittmann/projects/2">Roadmap</a>
    <a href="https://github.com/TorstenDittmann/mantis">GitHub</a>
    <a href="public/LICENSE.txt">MIT license</a>
    <a href="public/credits.txt">Credits</a>
  </nav>
  <p class="word" aria-hidden="true">Mantis</p>
</footer>

<style>
  footer {
    padding: 44px var(--gutter) 0;
    overflow: hidden;
  }
  nav {
    display: flex;
    flex-wrap: wrap;
    gap: 4px clamp(20px, 3vw, 48px);
  }
  a {
    display: flex;
    align-items: center;
    min-height: 44px;
    text-decoration: none;
    font-weight: 550;
  }
  a:hover {
    color: var(--green);
  }
  .word {
    font: 900 21.2vw/0.76 var(--display);
    font-stretch: 116%;
    letter-spacing: -0.05em;
    margin: 0.16em 0 -0.03em -0.04em;
    color: var(--paper);
    white-space: nowrap;
  }
</style>
