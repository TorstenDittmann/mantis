<script lang="ts">
  import { page } from "$app/state";
  import { REPO } from "#lib/site.ts";
  import Mark from "./Mark.svelte";
  const links = [
    ["features.html", "Features"],
    ["showcase.html", "Showcase"],
    ["guides.html", "Guides"],
    ["open.html", "Open source"],
  ];
  const current = $derived(page.url.pathname.split("/").pop() ?? "");
  const on = (href: string) =>
    current === href || (href === "guides.html" && current.startsWith("guide-"));
  let scrolled = $state(false);
</script>

<svelte:window onscroll={() => (scrolled = scrollY > 8)} />
<header class={["nav", { on: scrolled }]}>
  <div class="w">
    <a class="brand" href="./"><Mark /><span>Mantis</span></a>
    <nav aria-label="Site">
      {#each links as [href, text] (href)}
        <a {href} aria-current={on(href) ? "page" : undefined}>{text}</a>
      {/each}
    </nav>
    <div class="nr">
      <a class="gh" href={REPO}>GitHub</a>
      <a class="btn sm" href="start.html">Get started</a>
    </div>
  </div>
</header>
