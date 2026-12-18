<script lang="ts">
	let { kind }: { kind: 'code' | 'chat' } = $props();
</script>

{#if kind === 'code'}
	<div class="code">
		<div class="title">Game.cs</div>
		<pre><code><span class="k">public sealed class</span> <span class="t">ProjectGame</span> : <span class="t">Game</span>
&#123;
    <span class="k">private const int</span> RescueRange = <span class="n">1</span>;

    <span class="k">protected override void</span> <span class="f">OnTick</span>(<span class="t">GameInput</span> input)
    &#123;
        <span class="k">if</span> (input != <span class="t">GameInput</span>.Use) <span class="k">return</span>;
        <span class="k">foreach</span> (<span class="k">var</span> duck <span class="k">in</span> Ducks)
            <span class="k">if</span> (<span class="f">Near</span>(duck)) <span class="f">Rescue</span>(duck);
    &#125;
&#125;</code></pre>
	</div>
{:else}
	<div class="chat">
		<div class="msg you"><span>You</span>Make the rescue range a bit longer.</div>
		<div class="calls"><i>edit Game.cs</i><i>run</i><i>compare</i></div>
		<div class="msg bot">
			<span>Agent</span>Done. RescueRange is now 2. I ran both versions and the new one rescues a duck earlier.
		</div>
	</div>
{/if}

<style>
	.code {
		border: 1px solid var(--line);
		border-radius: var(--radius);
		background: var(--panel);
		overflow: hidden;
		min-width: 0;
	}
	.title {
		font: 0.75rem var(--mono);
		color: var(--dim);
		padding: 10px 18px;
		border-bottom: 1px solid var(--line);
	}
	pre {
		margin: 0;
		padding: 18px;
		overflow-x: auto;
		font: 0.82rem/1.75 var(--mono);
		color: var(--fg);
	}
	.k {
		color: #c39ad8;
	}
	.t {
		color: #7cc4e0;
	}
	.f {
		color: #e2c48a;
	}
	.n {
		color: #e0a36a;
	}
	.chat {
		display: grid;
		gap: 12px;
		padding: 20px;
		border: 1px solid var(--line);
		border-radius: calc(var(--radius) + 4px);
		background: var(--panel);
	}
	.msg {
		padding: 14px 16px;
		border-radius: 12px;
		line-height: 1.5;
	}
	.msg span {
		display: block;
		font: 600 0.7rem var(--mono);
		text-transform: uppercase;
		letter-spacing: 0.08em;
		color: var(--dim);
		margin-bottom: 6px;
	}
	.you {
		background: color-mix(in srgb, var(--fg) 6%, transparent);
	}
	.bot {
		border: 1px solid color-mix(in srgb, var(--accent) 45%, transparent);
		background: color-mix(in srgb, var(--accent) 6%, transparent);
	}
	.bot span {
		color: var(--accent);
	}
	.calls {
		display: flex;
		flex-wrap: wrap;
		gap: 6px;
	}
	.calls i {
		font: normal 0.74rem var(--mono);
		color: var(--dim);
		border: 1px dashed var(--line);
		border-radius: 6px;
		padding: 4px 8px;
	}
	.calls i::before {
		content: '→ ';
		color: var(--accent);
	}
</style>
