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
<footer>
  <nav class="page" aria-label="Footer">
    <a href="showcase.html">Showcase</a>
    <a href="https://github.com/TorstenDittmann/mantis/tree/main/docs">Docs</a>
    <a href="https://github.com/users/TorstenDittmann/projects/2">Roadmap</a>
    <a href="https://github.com/TorstenDittmann/mantis">GitHub</a>
    <a href="public/credits.txt">Credits</a>
    <a href="public/LICENSE.txt">MIT license</a>
  </nav>
</footer>

<style>
  footer {
    border-top: 1px solid var(--line);
    background: white;
  }
  nav {
    display: flex;
    flex-wrap: wrap;
    gap: 0 32px;
    padding-block: 28px;
  }
  a {
    display: flex;
    align-items: center;
    min-height: 44px;
    font-size: 16px;
    color: var(--muted);
    text-decoration: none;
  }
  a:hover {
    text-decoration: underline;
  }
  a:last-child {
    margin-left: auto;
  }
  @media (max-width: 700px) {
    a:last-child {
      margin-left: 0;
    }
  }
</style>
