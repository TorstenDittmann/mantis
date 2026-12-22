<script lang="ts">
  let { over = false }: { over?: boolean } = $props();
</script>

<header class={{ over }}>
  <div class="page">
    <a class="logo" href="./"><img src="mark.svg" alt="" />Mantis</a>
    <nav aria-label="Main">
      <a href="./#features">Features</a>
      <a href="showcase.html">Showcase</a>
      <a href="https://github.com/TorstenDittmann/mantis/tree/main/docs">Docs</a
      >
      <a href="https://github.com/TorstenDittmann/mantis">GitHub</a>
    </nav>
  </div>
</header>

<style>
  .over {
    position: absolute;
    inset: 0 0 auto;
    z-index: 1;
    color: white;
  }
  .page {
    display: flex;
    align-items: center;
    justify-content: space-between;
    flex-wrap: wrap;
    gap: 0 24px;
    padding-block: 18px;
  }
  a {
    display: flex;
    align-items: center;
    min-height: 44px;
    font-weight: 500;
    text-decoration: none;
  }
  .logo {
    gap: 10px;
    font-size: 21px;
    font-weight: 600;
    letter-spacing: -0.01em;
  }
  img {
    width: 28px;
    filter: brightness(0);
  }
  .over img {
    filter: brightness(0) invert(1);
  }
  .over a:hover {
    color: white;
  }
  nav {
    display: flex;
    gap: clamp(18px, 2.6vw, 36px);
  }
  nav a:hover {
    text-decoration: underline;
  }
  @media (max-width: 560px) {
    .page {
      padding-block: 10px;
    }
    nav {
      width: 100%;
      justify-content: space-between;
      font-size: 16px;
    }
  }
</style>
