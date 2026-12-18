<script lang="ts">
	import Page from '#lib/components/Page.svelte';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();
</script>

<svelte:head>
	<title>Mantis · {data.v.headline}</title>
	<meta name="description" content={data.v.sub} />
</svelte:head>

<Page v={data.v} n={data.n} />
