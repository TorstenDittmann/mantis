# Loading in steps, and the stall after the start

**Goal:** no freeze behind the loading bar and none when it goes away.

## Causes

- A game's first `Draw` built its whole scene in one go. The page froze for 1.7 s in Spanbreaker and 4.4 s in The Wilderness, measured in software-rendered Chromium on four cores. The bar stood still too, because it animated a background position on the page's own thread.
- The notice went away with the first frame. That frame carries 154 MB of uploads in Spanbreaker, and the graphics process worked on them for another 0.3 s on an Intel laptop, so play began with a frame of 0.4 s.
- One color texture of The Bridge Wakes measures 1,254 × 1,254. GPUs take block formats only with whole blocks, so the page decoded it on its own thread, 170 ms in the third second of play.

## Changes

- `Game.Loading` builds the world in steps and yields how much is done. The web page and `mantis play` run it before the looks. The Bridge Wakes, Spanbreaker and The Wilderness use it.
- The page waits for the graphics card before it hides the notice. The loading bar moves with a transform, which goes on while the page is busy.
- `mantis prepare` stretches images to whole blocks. A scene with an uneven prepared texture is packed again, others stay.

See [Build the world in steps](../pipeline-cache.md#build-the-world-in-steps).
