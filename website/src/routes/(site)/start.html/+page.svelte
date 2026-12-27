<script lang="ts">
  import { agentConfig, agentPrompt, install } from "#lib/site.ts";
  import Code from "#lib/site/Code.svelte";
  import Head from "#lib/site/Head.svelte";
  import Starter from "#lib/site/Starter.svelte";
</script>

<Head
  name="start"
  title="Get started"
  lead="Mantis is in beta and free. You need a terminal and the .NET 11 SDK."
/>
<main>
  <div class="w st">
    <ol class="steps">
      {#each install as step, i (step.t)}
        <li>
          <h3>{step.t}</h3>
          <!-- eslint-disable-next-line svelte/no-at-html-tags -->
          <p>{@html step.p}</p>
          {#if step.code}<Code text={step.code} />{/if}
          {#if i === 2}<Starter />{/if}
        </li>
      {/each}
    </ol>
  </div>
  <section class="ag">
    <div class="w">
      <div class="agent-setup">
        <h2>Connect a coding agent</h2>
        <p>
          Every new game has an <code>AGENTS.md</code> file and the settings
          that connect Claude Code and Codex to the Mantis tools. Open your
          agent in the folder of the game and allow the server when it asks.
          For another agent, add this server to its MCP settings.
        </p>
        <Code text={agentConfig} lang="json" />
        <p>
          Then try this prompt on the starter game. The first difference is one
          more rescue at tick 15.
        </p>
        <Code text={agentPrompt} lang="text" wrap />
      </div>
    </div>
  </section>
</main>
