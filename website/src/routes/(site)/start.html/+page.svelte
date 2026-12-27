<script lang="ts">
  import { agentConfig, agentPrompt, install, setupPrompt } from "#lib/site.ts";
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
  <section class="ag">
    <div class="w">
      <div class="agent-setup">
        <h2>Let your agent do it</h2>
        <p>
          Paste this into Claude Code, Codex or another agent that can run
          commands on your computer. It installs Mantis, creates a game and
          connects itself. Or follow the steps below.
        </p>
        <Code text={setupPrompt} lang="text" wrap />
      </div>
    </div>
  </section>
  <div class="w st">
    <ol class="steps">
      {#each install as step, i (step.t)}
        <li>
          <h3>{step.t}</h3>
          <!-- eslint-disable-next-line svelte/no-at-html-tags -->
          <p>{@html step.p}</p>
          {#if step.code}<Code text={step.code} />{/if}
          {#each step.more ?? [] as part (part.p)}
            <!-- eslint-disable-next-line svelte/no-at-html-tags -->
            <p>{@html part.p}</p>
            {#if part.code}<Code text={part.code} />{/if}
          {/each}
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
          Every new game has an <code>AGENTS.md</code> file. From 0.4.0-beta.15
          on it also has the settings that connect Claude Code and Codex to the
          Mantis tools: open your agent in the folder of the game and allow the
          server when it asks. With an earlier version or another agent, add
          this server to its MCP settings.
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
