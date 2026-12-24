<script lang="ts">
  import type { LayoutProps } from "./$types";
  let { children }: LayoutProps = $props();
</script>

{@render children()}
<footer>
  <nav class="page" aria-label="Footer">
    <a href="showcase.html">Showcase</a>
    <a href="guides.html">Guides</a>
    <a href="https://github.com/users/TorstenDittmann/projects/2">Roadmap</a>
    <a href="https://github.com/TorstenDittmann/mantis">GitHub</a>
    <a href="public/credits.txt">Credits</a>
    <a href="public/LICENSE.txt">MIT license</a>
  </nav>
</footer>

<style>
  footer {
    border-top: 1px solid var(--line);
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
