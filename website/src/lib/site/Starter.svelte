<script lang="ts">
  // Plays the starter game in a loop. static/harbor.js is a port of templates/game.
  import { onMount } from "svelte";
  import { watchVisibility } from "../visibility";

  type Snapshot = { rescued: number };
  interface Harbor {
    run(range: number): Snapshot[];
    draw(
      canvas: HTMLCanvasElement,
      snapshot: Snapshot,
      options: { time: number; blend: number; previous: Snapshot },
    ): void;
  }
  let canvas: HTMLCanvasElement;
  let saved = $state(0);
  onMount(() => {
    const script = document.createElement("script");
    let frame = 0;
    let stop: (() => void) | undefined;
    script.src = "harbor.js";
    script.onload = () => {
      const harbor = (window as unknown as { Harbor: Harbor }).Harbor;
      const run = harbor.run(1);
      let elapsed = 0;
      let last = 0;
      let moving = false;
      let shown = false;
      const draw = (now: number) => {
        if (last && moving) elapsed += Math.min(100, now - last);
        last = now;
        const time = elapsed / 1000;
        const tick = (time * 15) % 237;
        const snapshot = run[Math.min(210, Math.floor(tick))];
        // The replay issues one command per second. Ease across the first
        // third of the interval so the boat has time to reach the next tile.
        const start = Math.floor(tick / 15) * 15;
        const t = Math.min(1, (tick - start) / 5);
        saved = snapshot.rescued;
        harbor.draw(canvas, snapshot, {
          time,
          previous: run[Math.max(0, start - 1)],
          blend: t * t * (3 - 2 * t),
        });
        if (moving) frame = requestAnimationFrame(draw);
      };
      const refresh = () => {
        cancelAnimationFrame(frame);
        last = 0;
        if (shown) frame = requestAnimationFrame(draw);
      };
      const resize = new ResizeObserver(refresh);
      resize.observe(canvas);
      const unwatch = watchVisibility(canvas, (visible, reduced) => {
        shown = visible;
        moving = visible && !reduced;
        refresh();
      });
      stop = () => {
        unwatch();
        resize.disconnect();
      };
    };
    document.head.append(script);
    return () => {
      script.onload = null;
      stop?.();
      cancelAnimationFrame(frame);
      script.remove();
    };
  });
</script>

<figure class="demo">
  <canvas bind:this={canvas}>
    The starter game: a boat sails between reefs and rescues three ducklings.
  </canvas>
  <figcaption>
    <span>Starter game from <code>mantis new</code></span>
    <b>{saved} / 3 rescued</b>
  </figcaption>
</figure>

<style>
  figcaption {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 14px;
  }
  b {
    flex: none;
    color: var(--fg);
    white-space: nowrap;
    font-variant-numeric: tabular-nums;
  }
</style>
