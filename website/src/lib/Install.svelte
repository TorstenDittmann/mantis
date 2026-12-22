<script lang="ts">
  const version = "0.4.0-beta.9";
  const release =
    "https://github.com/TorstenDittmann/mantis/releases/tag/v" + version;
  const commands = `dotnet tool install Mantis.Cli.Local --tool-path ./tools --source ./packages --version ${version}
./tools/mantis new MyGame
./tools/mantis play --project MyGame --watch`;
  let copied = $state(false);
  async function copy() {
    try {
      await navigator.clipboard.writeText(commands);
      copied = true;
      setTimeout(() => (copied = false), 2000);
    } catch {
      copied = false;
    }
  }
</script>

<ol class="steps">
  <li>
    Install the <a href="https://dotnet.microsoft.com/download/dotnet/11.0"
      >.NET 11 SDK</a
    >.
  </li>
  <li>
    Download <a href={release}>Mantis {version}</a> and extract it.
  </li>
  <li>Run these commands in the extracted folder.</li>
</ol>
<div class="terminal">
  <button onclick={copy}>{copied ? "Copied" : "Copy"}</button>
  <pre>{commands}</pre>
</div>

<style>
  .steps {
    display: grid;
    gap: 8px;
    font-size: clamp(18px, 1.5vw, 24px);
    counter-reset: step;
  }
  li {
    position: relative;
    padding-left: 1.4em;
    counter-increment: step;
  }
  li::before {
    content: counter(step) ".";
    position: absolute;
    left: 0;
    font-weight: 700;
  }
  a {
    font-weight: 650;
    text-underline-offset: 4px;
  }
  .terminal {
    margin-top: 28px;
    background: var(--ink);
    color: var(--paper);
  }
  pre {
    padding: 4px clamp(18px, 2vw, 32px) 26px;
    font-size: clamp(12px, 0.95vw, 15px);
    line-height: 2;
    white-space: pre-wrap;
    overflow-wrap: anywhere;
  }
  button {
    display: block;
    margin-left: auto;
    min-height: 48px;
    padding: 0 clamp(18px, 2vw, 32px);
    color: var(--green);
    font-weight: 650;
  }
  button:hover {
    color: white;
  }
</style>
