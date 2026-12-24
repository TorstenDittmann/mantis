<script lang="ts">
  // Plays the starter game in a loop. static/harbor.js is a port of templates/game.
  import { onMount } from "svelte";
  type Snapshot = object;
  interface Harbor {
    run(range: number): Snapshot[];
    draw(
      canvas: HTMLCanvasElement,
      snapshot: Snapshot,
      options: { time: number; blend: number },
    ): void;
  }
  let canvas: HTMLCanvasElement;
  onMount(() => {
    const calm = matchMedia("(prefers-reduced-motion: reduce)").matches;
    const script = document.createElement("script");
    let frame = 0;
    script.src = "harbor.js";
    script.onload = () => {
      const harbor = (window as unknown as { Harbor: Harbor }).Harbor;
      const run = harbor.run(1);
      let tick = 0;
      let part = 0;
      let last = 0;
      const draw = (now: number) => {
        const delta = Math.min(0.1, (now - last) / 1000);
        last = now;
        if (!calm) {
          part += delta * 15;
          while (part >= 1) {
            part--;
            tick = tick > 235 ? 0 : tick + 1;
          }
        }
        const box = canvas.getBoundingClientRect();
        if (box.bottom > 0 && box.top < innerHeight)
          harbor.draw(canvas, run[Math.min(210, tick)], {
            time: calm ? 0 : now / 1000,
            blend: tick < 210 ? Math.min(1, part * 1.6) : 1,
          });
        if (!calm) frame = requestAnimationFrame(draw);
      };
      frame = requestAnimationFrame(draw);
    };
    document.head.append(script);
    return () => {
      cancelAnimationFrame(frame);
      script.remove();
    };
  });
</script>

<figure class="demo">
  <canvas
    bind:this={canvas}
  >
    The starter game: a boat sails between reefs and rescues three ducklings.
  </canvas>
  <figcaption>
    The game that <code>mantis new</code> writes, ported to this page.
  </figcaption>
</figure>
