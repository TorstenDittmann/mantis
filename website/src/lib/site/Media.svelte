<script lang="ts">
  import Clip from "./Clip.svelte";
  import { picture } from "./media";
  let {
    item,
    small = false,
  }: { item: { name: string; img: string; clip?: string }; small?: boolean } =
    $props();
</script>

{#if item.clip}
  <Clip name={item.clip} poster={item.img} {small} />
{:else}
  <img src={picture(item.img, small)} alt={item.name} loading="lazy" />
{/if}
