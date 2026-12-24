<script lang="ts">
  import { highlight } from "./highlight";
  let {
    text,
    lang = "sh",
    wrap = false,
  }: { text: string; lang?: string; wrap?: boolean } = $props();
  let copied = $state(false);
  async function copy() {
    await navigator.clipboard.writeText(text);
    copied = true;
    setTimeout(() => (copied = false), 1800);
  }
</script>

<div class={["code", { prompt: wrap }]}>
  <!-- eslint-disable-next-line svelte/no-at-html-tags -->
  <!-- svelte-ignore a11y_no_noninteractive_tabindex -->
  <pre tabindex="0"><code>{@html highlight(text, lang)}</code></pre>
  <button type="button" onclick={copy}>{copied ? "Copied" : "Copy"}</button>
</div>
