<script lang="ts">
	import { demos } from '#lib/data.ts';
	import { lightbox, close } from '#lib/lightbox.svelte.ts';

	const demo = $derived(lightbox.id ? demos[lightbox.id] : null);
</script>

<svelte:window onkeydown={(e) => e.key === 'Escape' && close()} />

{#if demo?.url}
	<div class="backdrop" role="dialog" aria-modal="true" aria-label={demo.alt}>
		<button class="scrim" aria-label="Close" onclick={close}></button>
		<div class="frame">
			<iframe src={demo.url} title={demo.alt} allow="autoplay; fullscreen; gamepad" allowfullscreen></iframe>
			<div class="bar">
				<span>Running live in your browser with WebGL 2</span>
				<a href={demo.url} target="_blank" rel="noopener">Open in a new tab ↗</a>
				<button onclick={close}>Close</button>
			</div>
		</div>
	</div>
{/if}

<style>
	.backdrop {
		position: fixed;
		inset: 0;
		z-index: 50;
		display: grid;
		place-items: center;
		padding: 24px;
	}
	.scrim {
		position: absolute;
		inset: 0;
		background: rgb(0 0 0 / 0.82);
		border: 0;
		cursor: zoom-out;
	}
	.frame {
		position: relative;
		width: min(1400px, 100%);
		display: grid;
		gap: 10px;
	}
	iframe {
		width: 100%;
		aspect-ratio: 16 / 9;
		max-height: calc(100vh - 110px);
		border: 0;
		border-radius: 12px;
		background: #000;
	}
	.bar {
		display: flex;
		gap: 20px;
		align-items: center;
		color: #bbb;
		font: 0.85rem var(--font);
	}
	.bar a {
		color: #fff;
		margin-left: auto;
	}
	.bar button {
		font: inherit;
		color: #fff;
		background: none;
		border: 1px solid #444;
		border-radius: 6px;
		padding: 5px 12px;
		cursor: pointer;
	}
</style>
