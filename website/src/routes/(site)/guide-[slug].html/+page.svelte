<script lang="ts">
  import Guide from "#lib/site/Guide.svelte";
  import type { PageProps } from "./$types";
  let { data }: PageProps = $props();
</script>

{#key data.slug}<Guide {data} />{/key}
