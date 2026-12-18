<script lang="ts">
	import { variants, pad } from '#lib/variants.ts';
	import { demos, img } from '#lib/data.ts';
</script>

<svelte:head><title>Mantis landing page variants</title></svelte:head>

<main class="page t-teal f-geist">
	<div class="wrap idx">
		<h1>20 landing page variants</h1>
		<p class="sub">Each one changes the hero, theme, typeface, headline and feature layout. Scenes play live in the page.</p>
		<div class="vgrid">
			{#each variants as v, i}
				<a class="vcard t-{v.theme} f-{v.font}" href="{pad(i + 1)}/">
					<img src={img(demos[v.heroDemo].image)} alt="" width="1280" height="720" loading="lazy" />
					<span class="meta"><b>{pad(i + 1)}</b> {v.name}</span>
					<span class="h">{v.headline}</span>
				</a>
			{/each}
		</div>
	</div>
</main>

<style>
	.idx {
		padding-block: 64px;
	}
	.vgrid {
		display: grid;
		grid-template-columns: repeat(auto-fill, minmax(260px, 1fr));
		gap: 16px;
		margin-top: 40px;
	}
	.vcard {
		display: grid;
		gap: 6px;
		padding: 12px 12px 16px;
		border-radius: 14px;
		background: var(--bg);
		color: var(--fg);
		border: 1px solid var(--line);
		text-decoration: none;
		font-family: var(--font);
		transition: transform 0.15s;
	}
	.vcard:hover {
		transform: translateY(-2px);
	}
	.vcard img {
		border-radius: 8px;
		aspect-ratio: 16 / 9;
		object-fit: cover;
		margin-bottom: 6px;
	}
	.meta {
		font: 0.75rem var(--mono, monospace);
		color: var(--dim);
	}
	.meta b {
		color: var(--accent);
	}
	.h {
		font-weight: var(--hw);
		letter-spacing: var(--hls);
		font-size: 1.15rem;
		line-height: 1.2;
	}
</style>
