<script lang="ts">
  import { groups, RELEASE, REPO, ROADMAP, VERSION } from "#lib/site.ts";
  import Mark from "./Mark.svelte";
</script>

<footer class="foot">
  <div class="w">
    <div class="fb">
      <a class="brand" href="./"><Mark /><span>Mantis</span></a>
      <p>A free game engine in C#. MIT license. {VERSION}.</p>
    </div>
    <nav aria-label="Engine">
      <h2>Engine</h2>
      {#each groups as group (group.id)}
        <a href="features.html#{group.id}">{group.name}</a>
      {/each}
    </nav>
    <nav aria-label="Learn">
      <h2>Learn</h2>
      <a href="start.html">Get started</a>
      <a href="guides.html">Guides</a>
      <a href="guide-agents.html">Set up a coding agent</a>
      <a href="showcase.html">Showcase</a>
    </nav>
    <nav aria-label="Project">
      <h2>Project</h2>
      <a href={REPO}>GitHub</a>
      <a href={RELEASE}>Download</a>
      <a href={ROADMAP}>Roadmap</a>
      <a href="{REPO}/issues">Issues</a>
      <a href="public/credits.txt">Credits</a>
      <a href="public/LICENSE.txt">MIT license</a>
    </nav>
  </div>
</footer>
