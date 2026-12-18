<script lang="ts">
	import type { Variant } from '#lib/variants.ts';
	import { AGENTS, BETA, DOCS, GH, RELEASE } from '#lib/data.ts';
	import Hero from './Hero.svelte';
	import Features from './Features.svelte';
	import Snippets from './Snippets.svelte';
	import Lightbox from './Lightbox.svelte';

	let { v, n }: { v: Variant; n: string } = $props();
</script>

<div class="page t-{v.theme} f-{v.font}" class:overlay-nav={v.hero === 'backdrop' || v.hero === 'wordmark'}>
	<header class="nav wrap">
		<a class="brand" href="./">
			<svg viewBox="0 0 32 32" aria-hidden="true"><path d="M8 24V9l8 8 8-8v15" /></svg>mantis
		</a>
		<nav>
			<a href="#features">Features</a>
			<a href={DOCS}>Docs</a>
			<a href={GH}>GitHub</a>
		</nav>
	</header>

	<Hero {v} />

	{#if v.agent}
		<section class="sec wrap agent">
			<div>
				<h2>Built for agents</h2>
				<p>
					Mantis ships an MCP server. Claude Code, Cursor or Codex can build the game, run it and compare
					two versions.
				</p>
				<p>Every new project includes an AGENTS.md that tells your agent how to work on it.</p>
				<a class="more" href={AGENTS}>Connect an agent →</a>
			</div>
			<Snippets kind="chat" />
		</section>
	{/if}

	<Features layout={v.layout} />

	<section class="sec wrap cta">
		<h2>Try the beta</h2>
		<p>Install it, run <code>mantis new</code> and point your agent at the folder.</p>
		<div class="actions">
			<a class="btn primary" href={BETA}>Install the beta</a>
			<a class="btn ghost" href={RELEASE}>Download 0.4.0-beta.4</a>
		</div>
	</section>

	<footer class="wrap foot">
		<span>Mantis · MIT license</span>
		<a href="../">All variants</a>
	</footer>

	<div class="badge">Variant {n} · {v.name}</div>
	<Lightbox />
</div>
