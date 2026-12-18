<script lang="ts">
	import type { Layout } from '#lib/variants.ts';
	import { demos, features, img } from '#lib/data.ts';
	import { open } from '#lib/lightbox.svelte.ts';

	let { layout }: { layout: Layout } = $props();

	const spans = ['w2 h2', 'w2', '', '', '', '', 'w2 h2', '', '', 'w2', '', '', 'w2', '', ''];
	const items = features.map((f, i) => ({ ...f, d: demos[f.demo], span: spans[i] }));
	const rows = items.slice(0, 6);
</script>

{#snippet tile(it: (typeof items)[number], cls: string)}
	{#if it.d.url}
		<button class="tile {cls}" onclick={() => open(it.demo)} aria-label="{it.title}: play live">
			<img src={img(it.d.image)} alt={it.d.alt} width="1280" height="720" loading="lazy" />
			<span class="live"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M8 5v14l11-7z" /></svg>Play live</span>
			<span class="cap"><b>{it.title}</b><span>{it.caption}</span></span>
		</button>
	{:else}
		<div class="tile {cls}">
			<img src={img(it.d.image)} alt={it.d.alt} width="1280" height="720" loading="lazy" />
			<span class="cap"><b>{it.title}</b><span>{it.caption}</span></span>
		</div>
	{/if}
{/snippet}

<section id="features" class="sec">
	<div class="wrap head">
		<h2>Features</h2>
		<p>Rendered by Mantis. Select a scene to run it live in your browser.</p>
	</div>

	{#if layout === 'bento'}
		<div class="wrap bento">
			{#each items as it (it.demo)}{@render tile(it, it.span)}{/each}
		</div>
	{:else if layout === 'grid'}
		<div class="wrap grid">
			{#each items as it (it.demo)}{@render tile(it, 'card')}{/each}
		</div>
	{:else if layout === 'strip'}
		<div class="strip">
			{#each items as it (it.demo)}{@render tile(it, 'scard')}{/each}
		</div>
	{:else if layout === 'rows'}
		<div class="wrap rows">
			{#each rows as it, i (it.demo)}
				<div class="row" class:flip={i % 2}>
					{@render tile(it, 'rimg')}
					<div class="rtext"><h3>{it.title}</h3><p>{it.caption}</p></div>
				</div>
			{/each}
		</div>
		<div class="wrap grid small">
			{#each items.slice(6) as it (it.demo)}{@render tile(it, 'card')}{/each}
		</div>
	{:else}
		<div class="wrap gallery">
			{#each items as it, i (it.demo)}{@render tile(it, i % 5 === 0 ? 'full' : 'half')}{/each}
		</div>
	{/if}
</section>

<style>
	.head {
		margin-bottom: 36px;
	}
	.head p {
		color: var(--dim);
		margin: 8px 0 0;
	}
	.tile {
		position: relative;
		display: block;
		overflow: hidden;
		border-radius: var(--radius);
		border: 1px solid var(--line);
		background: var(--panel);
		padding: 0;
		font: inherit;
		color: #fff;
		text-align: left;
		cursor: default;
		isolation: isolate;
		min-height: 0;
	}
	button.tile {
		cursor: pointer;
	}
	.tile img {
		position: absolute;
		inset: 0;
		width: 100%;
		height: 100%;
		object-fit: cover;
		z-index: -2;
		transition: transform 0.6s ease;
	}
	.tile::after {
		content: '';
		position: absolute;
		inset: 0;
		z-index: -1;
		background: linear-gradient(to top, rgb(0 0 0 / 0.78), rgb(0 0 0 / 0.1) 45%, transparent 70%);
	}
	button.tile:hover img {
		transform: scale(1.04);
	}
	.cap {
		position: absolute;
		left: 18px;
		right: 18px;
		bottom: 16px;
		display: grid;
		gap: 2px;
	}
	.cap b {
		font-size: 1.02rem;
		font-weight: 650;
	}
	.cap span {
		font-size: 0.85rem;
		color: rgb(255 255 255 / 0.75);
	}
	.live {
		position: absolute;
		top: 12px;
		right: 12px;
		display: inline-flex;
		align-items: center;
		gap: 6px;
		font: 600 0.75rem/1 var(--font);
		background: rgb(0 0 0 / 0.55);
		border: 1px solid rgb(255 255 255 / 0.18);
		border-radius: 999px;
		padding: 6px 10px;
		opacity: 0;
		transform: translateY(-4px);
		transition:
			opacity 0.2s,
			transform 0.2s;
	}
	.live svg {
		width: 12px;
		height: 12px;
		fill: currentColor;
	}
	button.tile:hover .live,
	button.tile:focus-visible .live {
		opacity: 1;
		transform: none;
	}
	@media (hover: none) {
		.live {
			opacity: 1;
			transform: none;
		}
	}

	.bento {
		display: grid;
		grid-template-columns: repeat(4, 1fr);
		grid-auto-rows: 220px;
		grid-auto-flow: dense;
		gap: 14px;
	}
	.w2 {
		grid-column: span 2;
	}
	.h2 {
		grid-row: span 2;
	}
	.h2 .cap b {
		font-size: 1.5rem;
	}
	.grid {
		display: grid;
		grid-template-columns: repeat(3, 1fr);
		gap: 16px;
	}
	.grid.small {
		margin-top: 16px;
	}
	.card {
		aspect-ratio: 16 / 11;
	}
	.strip {
		display: flex;
		gap: 16px;
		overflow-x: auto;
		scroll-snap-type: x mandatory;
		padding: 0 max(20px, calc((100vw - 1180px) / 2)) 16px;
		scrollbar-width: thin;
	}
	.scard {
		flex: 0 0 min(420px, 80vw);
		aspect-ratio: 4 / 5;
		scroll-snap-align: start;
	}
	.rows {
		display: grid;
		gap: 56px;
	}
	.row {
		display: grid;
		grid-template-columns: 1.4fr 1fr;
		gap: 48px;
		align-items: center;
	}
	.row.flip .rtext {
		order: -1;
	}
	.rimg {
		aspect-ratio: 16 / 9;
	}
	.rimg .cap {
		display: none;
	}
	.rtext h3 {
		font-size: 1.8rem;
		margin: 0;
	}
	.rtext p {
		color: var(--dim);
		font-size: 1.1rem;
		margin: 8px 0 0;
	}
	.gallery {
		display: grid;
		grid-template-columns: repeat(2, 1fr);
		gap: 16px;
	}
	.full {
		grid-column: 1 / -1;
		aspect-ratio: 21 / 9;
	}
	.half {
		aspect-ratio: 16 / 10;
	}
	.full .cap b {
		font-size: 1.8rem;
	}
	@media (max-width: 900px) {
		.bento {
			grid-template-columns: repeat(2, 1fr);
			grid-auto-rows: 180px;
		}
		.grid {
			grid-template-columns: repeat(2, 1fr);
		}
		.row {
			grid-template-columns: 1fr;
			gap: 20px;
		}
		.row.flip .rtext {
			order: 0;
		}
	}
	@media (max-width: 560px) {
		.bento,
		.grid,
		.gallery {
			grid-template-columns: 1fr;
		}
		.bento {
			grid-auto-rows: 210px;
		}
		.w2,
		.h2 {
			grid-column: auto;
			grid-row: auto;
		}
		.h2 .cap b,
		.full .cap b {
			font-size: 1.05rem;
		}
		.full {
			grid-column: auto;
			aspect-ratio: 16 / 10;
		}
	}
</style>
