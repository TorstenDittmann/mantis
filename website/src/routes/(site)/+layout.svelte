<script lang="ts">
  import "../../site.css";
  import Foot from "$lib/site/Foot.svelte";
  import Nav from "$lib/site/Nav.svelte";
  import type { LayoutProps } from "./$types";
  let { children }: LayoutProps = $props();
</script>

<div class="mk">
  <Nav />
  {@render children()}
  <Foot />
</div>
