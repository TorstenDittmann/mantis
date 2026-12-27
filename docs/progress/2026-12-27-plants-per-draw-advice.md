**Rendering · Keep 4,096 plants per draw unless a measurement says otherwise**

Corrects the advice from [the setting's first handoff](2026-12-26-plants-per-draw.md), which suggested larger draws for dense grass without a measurement on a graphics card.

No Man's Village measured its dam on an RTX 5050 laptop with 32,768 plants per draw. It had 140 fewer draws, the same frame rate, at most 0.1 ms less recording, 356 instead of 222 KB of uploads per frame and more slow frames of 13 to 21 ms. [Terrain](../terrain.md) and the comment on `FoliageLayer.PlantsPerDraw` now say so. The default was and stays 4,096.
