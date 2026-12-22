<script lang="ts">
  const version = "0.4.0-beta.9";
  const release =
    "https://github.com/TorstenDittmann/mantis/releases/tag/v" + version;
  const install = `dotnet tool install Mantis.Cli.Local --tool-path ./tools --source ./packages --version ${version}`;
  const play = `./tools/mantis new MyGame
./tools/mantis play --project MyGame --watch`;
  let copied = $state("");
  async function copy(text: string) {
    try {
      await navigator.clipboard.writeText(text);
      copied = text;
      setTimeout(() => (copied = ""), 2000);
    } catch {
      copied = "";
    }
  }
</script>

{#snippet commands(text: string)}
  <div class="commands">
    <pre>{text}</pre>
    <button onclick={() => copy(text)}>
      {copied === text ? "Copied" : "Copy"}
    </button>
  </div>
{/snippet}

<ol>
  <li>
    <p>
      Install the <a href="https://dotnet.microsoft.com/download/dotnet/11.0"
        >.NET 11 SDK</a
      >, then download <a href={release}>Mantis {version}</a> and extract it.
    </p>
  </li>
  <li>
    <p>Open a terminal in the extracted folder and install the tool.</p>
    {@render commands(install)}
  </li>
  <li>
    <p>Create a game and play it. The window reloads assets as you edit them.</p>
    {@render commands(play)}
  </li>
</ol>

<style>
  ol {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    gap: 28px;
    counter-reset: step;
  }
  li {
    position: relative;
    padding-left: 36px;
    counter-increment: step;
  }
  li::before {
    content: counter(step) ".";
    position: absolute;
    left: 0;
    font-weight: 600;
  }
  .commands {
    display: flex;
    align-items: start;
    margin-top: 12px;
    border-radius: 6px;
    background: var(--ink);
    color: white;
  }
  pre {
    flex: 1;
    min-width: 0;
    padding: 14px 0 14px 18px;
    font-size: 14.5px;
    line-height: 1.7;
    overflow-x: auto;
  }
  button {
    min-width: 76px;
    min-height: 48px;
    padding: 0 16px;
    font-size: 15px;
    font-weight: 500;
    color: #c6d2d9;
  }
  button:hover {
    color: white;
  }
</style>
