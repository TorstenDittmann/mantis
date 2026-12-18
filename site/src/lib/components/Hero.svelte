<script lang="ts">
	import type { Variant } from '#lib/variants.ts';
	import { BETA, GH, features, img } from '#lib/data.ts';
	import { demos } from '#lib/data.ts';
	import Demo from './Demo.svelte';
	import Snippets from './Snippets.svelte';

	let { v }: { v: Variant } = $props();

	const strip = features.map((f) => demos[f.demo].image);
</script>

{#snippet text(center = false)}
	<div class="text" class:center>
		{#if v.kicker}<p class="kicker">{v.kicker}</p>{/if}
		<h1>{v.headline}</h1>
		<p class="sub">{v.sub}</p>
		<div class="actions">
			<a class="btn primary" href={BETA}>Get started</a>
			<a class="btn ghost" href={GH}>GitHub</a>
		</div>
	</div>
{/snippet}

{#if v.hero === 'split'}
	<section class="hero split wrap">
		{@render text()}
		<Demo id={v.heroDemo} autoplay />
	</section>
{:else if v.hero === 'theater'}
	<section class="hero theater">
		<div class="wrap wide"><Demo id={v.heroDemo} autoplay /></div>
		<div class="wrap">{@render text()}</div>
	</section>
{:else if v.hero === 'backdrop' || v.hero === 'wordmark'}
	<section class="hero backdrop" class:wordmark={v.hero === 'wordmark'}>
		<Demo id={v.heroDemo} autoplay cover passive />
		<div class="shade"></div>
		<div class="wrap">{@render text()}</div>
	</section>
{:else if v.hero === 'centered'}
	<section class="hero centered wrap">{@render text(true)}</section>
	<div class="wrap"><Demo id={v.heroDemo} autoplay /></div>
{:else if v.hero === 'collage'}
	<section class="hero split wrap">
		{@render text()}
		<div class="mosaic">
			<div class="big"><Demo id={v.heroDemo} autoplay /></div>
			{#each ['pelagic', 'lamplighter', 'starfall'] as name}
				<img src={img(name)} alt="" width="1280" height="720" />
			{/each}
		</div>
	</section>
{:else if v.hero === 'marquee'}
	<section class="hero centered wrap">{@render text(true)}</section>
	<div class="marquee" aria-hidden="true">
		<div class="track">
			{#each [...strip, ...strip] as name, i (i)}<img src={img(name)} alt="" width="1280" height="720" />{/each}
		</div>
	</div>
{:else if v.hero === 'code' || v.hero === 'chat'}
	<section class="hero split wrap">
		{@render text()}
		<div class="stack">
			<Snippets kind={v.hero} />
			<Demo id={v.heroDemo} autoplay />
		</div>
	</section>
{:else if v.hero === 'giant'}
	<section class="hero giant wrap">
		{#if v.kicker}<p class="kicker">{v.kicker}</p>{/if}
		<h1>{v.headline}</h1>
		<div class="row">
			<p class="sub">{v.sub}</p>
			<div class="actions">
				<a class="btn primary" href={BETA}>Get started</a>
				<a class="btn ghost" href={GH}>GitHub</a>
			</div>
		</div>
	</section>
	<div class="wrap"><Demo id={v.heroDemo} autoplay /></div>
{/if}

<style>
	.hero {
		padding-block: 72px 64px;
	}
	.text {
		display: grid;
		align-content: center;
	}
	.text.center {
		text-align: center;
		justify-items: center;
	}
	.text.center .sub {
		margin-inline: auto;
	}
	.split {
		display: grid;
		grid-template-columns: 1fr 1.25fr;
		gap: 56px;
		align-items: center;
	}
	.stack {
		display: grid;
		gap: 14px;
	}
	.theater {
		padding-top: 32px;
	}
	.theater .wide {
		max-width: 1440px;
		margin-bottom: 48px;
	}
	.theater .text {
		grid-template-columns: 1.2fr 1fr;
		column-gap: 56px;
		align-items: end;
	}
	.theater .text .kicker,
	.theater .text h1 {
		grid-column: 1;
	}
	.theater .text .sub,
	.theater .text .actions {
		grid-column: 2;
	}
	.theater .text .sub {
		grid-row: 1 / span 2;
		align-self: end;
		margin: 0;
	}
	.backdrop {
		position: relative;
		min-height: min(88vh, 900px);
		display: grid;
		align-items: end;
		padding-block: 120px 72px;
		overflow: hidden;
		color: #fff;
		--fg: #fff;
		--dim: rgb(255 255 255 / 0.78);
	}
	.shade {
		position: absolute;
		inset: 0;
		background:
			linear-gradient(to top, rgb(0 0 0 / 0.85), rgb(0 0 0 / 0.1) 55%),
			linear-gradient(to right, rgb(0 0 0 / 0.5), transparent 60%);
		pointer-events: none;
	}
	.backdrop .wrap {
		position: relative;
	}
	.backdrop .text {
		max-width: 640px;
	}
	.wordmark h1 {
		font-size: clamp(5rem, 16vw, 13rem);
		line-height: 0.85;
	}
	.centered {
		padding-bottom: 48px;
	}
	.mosaic {
		display: grid;
		grid-template-columns: repeat(3, 1fr);
		gap: 10px;
	}
	.mosaic .big {
		grid-column: 1 / -1;
	}
	.mosaic img {
		width: 100%;
		aspect-ratio: 16 / 10;
		object-fit: cover;
		border-radius: calc(var(--radius) - 4px);
	}
	.marquee {
		overflow: hidden;
		mask-image: linear-gradient(to right, transparent, #000 8%, #000 92%, transparent);
		padding-bottom: 24px;
	}
	.track {
		display: flex;
		gap: 14px;
		width: max-content;
		animation: scroll 80s linear infinite;
	}
	.track img {
		width: 380px;
		aspect-ratio: 16 / 10;
		object-fit: cover;
		border-radius: var(--radius);
	}
	@keyframes scroll {
		to {
			transform: translateX(-50%);
		}
	}
	@media (prefers-reduced-motion: reduce) {
		.track {
			animation: none;
		}
	}
	.giant h1 {
		font-size: clamp(3.4rem, 9vw, 8rem);
		line-height: 0.95;
		max-width: 12ch;
	}
	.giant .row {
		display: flex;
		flex-wrap: wrap;
		justify-content: space-between;
		align-items: end;
		gap: 24px;
		margin-top: 32px;
	}
	.giant .sub {
		margin: 0;
	}
	@media (max-width: 900px) {
		.split,
		.theater .text {
			grid-template-columns: 1fr;
		}
		.theater .text .sub,
		.theater .text .actions {
			grid-column: 1;
			grid-row: auto;
		}
		.theater .text .sub {
			margin-top: 16px;
		}
	}
</style>
