<script lang="ts">
  import { onMount } from "svelte";
  let interactive = $state(false);
  onMount(() => {
    interactive = true;
  });
  let open = $state(false);
  function close() {
    open = false;
  }
</script>

<svelte:window
  onkeydown={(event) => {
    if (event.key === "Escape") close();
  }}
/>
<header class="wrap">
  <a class="brand" href="./"><img src="mark.svg" alt="" />Mantis</a>
  <nav id="nav" class={{ open }}>
    <a onclick={close} href="./#features">Features</a><a
      onclick={close}
      href="showcase.html"
    >
      Showcase
    </a><a
      onclick={close}
      href="https://github.com/TorstenDittmann/mantis/tree/main/docs"
    >
      Docs <svg><use href="#external" /></svg>
    </a>
  </nav>
  <a class="github" href="https://github.com/TorstenDittmann/mantis">
    <svg viewBox="0 0 24 24" style="fill: currentColor; stroke: none">
      <path
        d="M12 .6a11.7 11.7 0 0 0-3.7 22.8c.6.1.8-.3.8-.6v-2.2c-3.3.7-4-1.4-4-1.4-.5-1.4-1.3-1.8-1.3-1.8-1.1-.8.1-.8.1-.8 1.2.1 1.9 1.3 1.9 1.3 1.1 1.8 2.7 1.3 3.4 1 .1-.8.4-1.3.8-1.6-2.7-.3-5.5-1.3-5.5-5.9 0-1.3.5-2.4 1.3-3.2-.2-.3-.6-1.6.1-3.2 0 0 1-.3 3.3 1.2a11.7 11.7 0 0 1 6 0C17.5 4.7 18.5 5 18.5 5c.7 1.6.3 2.9.1 3.2.8.8 1.3 1.9 1.3 3.2 0 4.6-2.8 5.6-5.5 5.9.5.4.8 1.1.8 2.2v3.3c0 .3.2.7.8.6A11.7 11.7 0 0 0 12 .6Z"
      />
    </svg>GitHub
  </a>
  <button
    id="menu"
    disabled={!interactive}
    aria-controls="nav"
    aria-expanded={open}
    onclick={() => (open = !open)}
    aria-label="Menu"
  >
    <svg viewBox="0 0 24 24"><path d="M2 8h20M2 16h20" /></svg>
  </button>
</header>
