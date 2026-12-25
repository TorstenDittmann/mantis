<script lang="ts">
  import { playLabel, playUrl, REPO, type Work } from "#lib/site.ts";
  let { work }: { work: Work } = $props();
</script>

<div class="acts">
  <a class="lk" href={playUrl(work)}>{playLabel(work)}</a>
  {#if work.play}
    <a class="lk" href="{REPO}/tree/main/samples/{work.src}">Source</a>
  {/if}
</div>
