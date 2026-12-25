<script lang="ts">
  import Meta from "#lib/Meta.svelte";
  import { pages, trail, type PageName } from "#lib/pages.ts";
  let { name, title, lead }: { name: PageName; title: string; lead: string } =
    $props();
  const path = $derived(name + ".html");
</script>

<Meta {...pages[name]} {path} card={name} data={[trail([title, path])]} />
<header class="ph w">
  <h1>{title}</h1>
  <p>{lead}</p>
</header>
