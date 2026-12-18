<script lang="ts">
	import { demos, img } from '#lib/data.ts';
	import { open } from '#lib/lightbox.svelte.ts';

	type Props = {
		id: string;
		/** Load the live build as soon as the player scrolls into view. */
		autoplay?: boolean;
		/** Fill the parent instead of keeping a 16:9 frame. */
		cover?: boolean;
		/** Let the page underneath receive no pointer events (for backdrops). */
		passive?: boolean;
	};

	let { id, autoplay = false, cover = false, passive = false }: Props = $props();

	const demo = $derived(demos[id]);
	let live = $state(false);
	let loaded = $state(false);
	let el: HTMLDivElement;

	$effect(() => {
		if (!autoplay || !demo.url) return;
		const io = new IntersectionObserver(
			(entries) => {
				if (entries.some((e) => e.isIntersecting)) {
					live = true;
					io.disconnect();
				}
			},
			{ rootMargin: '200px' }
		);
		io.observe(el);
		return () => io.disconnect();
	});
</script>

<div class="demo" class:cover class:passive class:loaded bind:this={el}>
	<img src={img(demo.image)} alt={demo.alt} width="1280" height="720" />
	{#if live && demo.url}
		<iframe
			src={demo.url}
			title={demo.alt}
			allow="autoplay; fullscreen; gamepad"
			allowfullscreen
			loading="lazy"
			onload={() => (loaded = true)}
		></iframe>
	{/if}
	{#if !passive}
		<div class="controls">
			{#if demo.url && !live}
				<button class="play" onclick={() => (live = true)} aria-label="Play live in this page">
					<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M8 5v14l11-7z" /></svg>
					Play live
				</button>
			{/if}
			{#if demo.url}
				<button class="expand" onclick={() => open(id)} aria-label="Open full screen">
					<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 9V4h5M20 9V4h-5M4 15v5h5M20 15v5h-5" /></svg>
				</button>
			{/if}
		</div>
		{#if live && !loaded}<span class="status">Loading WebGL…</span>{/if}
	{/if}
</div>

<style>
	.demo {
		position: relative;
		aspect-ratio: 16 / 9;
		overflow: hidden;
		border-radius: var(--radius);
		background: #000;
		isolation: isolate;
	}
	.demo.cover {
		aspect-ratio: auto;
		position: absolute;
		inset: 0;
		border-radius: 0;
	}
	img,
	iframe {
		position: absolute;
		inset: 0;
		width: 100%;
		height: 100%;
		border: 0;
		object-fit: cover;
	}
	iframe {
		opacity: 0;
		transition: opacity 0.6s ease;
	}
	.loaded iframe {
		opacity: 1;
	}
	.passive iframe {
		pointer-events: none;
	}
	.controls {
		position: absolute;
		left: 14px;
		right: 14px;
		bottom: 14px;
		display: flex;
		justify-content: space-between;
		align-items: center;
		pointer-events: none;
	}
	.controls > * {
		pointer-events: auto;
	}
	button {
		display: inline-flex;
		align-items: center;
		gap: 8px;
		font: 600 0.85rem/1 var(--font);
		color: #fff;
		background: rgb(0 0 0 / 0.55);
		border: 1px solid rgb(255 255 255 / 0.18);
		backdrop-filter: blur(8px);
		border-radius: 999px;
		padding: 9px 14px;
		cursor: pointer;
		transition: background 0.15s;
	}
	button:hover {
		background: rgb(0 0 0 / 0.75);
	}
	.expand {
		margin-left: auto;
		padding: 8px;
	}
	svg {
		width: 16px;
		height: 16px;
		fill: currentColor;
	}
	.expand svg {
		fill: none;
		stroke: currentColor;
		stroke-width: 2;
	}
	.status {
		position: absolute;
		top: 14px;
		left: 14px;
		font: 0.75rem var(--mono);
		color: #fff;
		background: rgb(0 0 0 / 0.5);
		padding: 5px 9px;
		border-radius: 6px;
	}
</style>
