<script lang="ts">
  let {
    title,
    lead,
    description = lead,
  }: { title: string; lead: string; description?: string } = $props();
</script>

<svelte:head>
  <title>{title} · Mantis</title>
  <meta name="description" content={description} />
</svelte:head>
<header class="ph w">
  <h1>{title}</h1>
  <p>{lead}</p>
</header>
