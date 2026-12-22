<header>
  <a class="logo" href="./"><img src="mark.svg" alt="" />Mantis</a>
  <nav aria-label="Main">
    <a href="./#features">Features</a>
    <a href="showcase.html">Showcase</a>
    <a href="https://github.com/TorstenDittmann/mantis/tree/main/docs">Docs</a>
    <a href="https://github.com/TorstenDittmann/mantis">GitHub</a>
  </nav>
</header>

<style>
  header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    flex-wrap: wrap;
    gap: 4px 24px;
    padding: 18px var(--gutter);
  }
  .logo {
    display: flex;
    align-items: center;
    gap: 12px;
    font: 800 25px/1 var(--display);
    letter-spacing: -0.03em;
    text-decoration: none;
    min-height: 44px;
  }
  img {
    width: 36px;
    filter: brightness(0);
  }
  nav {
    display: flex;
    gap: clamp(16px, 2.6vw, 40px);
  }
  nav a {
    display: flex;
    align-items: center;
    min-height: 44px;
    font-weight: 600;
    text-decoration: none;
  }
  nav a:hover {
    text-decoration: underline;
    text-decoration-thickness: 2px;
    text-underline-offset: 5px;
  }
  @media (max-width: 560px) {
    header {
      padding-block: 12px 6px;
    }
    nav {
      width: 100%;
      justify-content: space-between;
      font-size: 16px;
    }
  }
</style>
