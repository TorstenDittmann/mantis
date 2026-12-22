**Any local light may ask for a shadow**

A scene took four shadow requests and a fifth threw. Now up to 1,024 lights may ask, and `Scene.LocalShadowBudget` buys up to 96 projections. [LocalShadowSlots](../../src/Mantis.Rendering/LocalShadowSlots.cs) ranks the lights by brightness and size on screen each frame. A shadow's strength follows from the score at which its light would lose the place, so it fades instead of popping. Nothing is remembered between frames for that, so a seek shows the same shadows.

[LocalShadows](../../src/Mantis.Graphics/LocalShadows.cs) keeps each tile of the atlas until its light moves or a caster inside its projection changes. For a resident page it compares the placements inside the projection, so replacing a wall across town redraws nothing here. The matrices moved from the uniform block to the light texture. The block keeps the first four rows for surfaces prepared by an older SDK, which work as before with up to four requests and a budget of 24.

[shadow-pool-smoke.cs](../../tests/shadow-pool-smoke.cs) runs 17 steps on a night street with 30 lamps. On lavapipe and in Chromium no pixel of any step is more than 1/255 from a fresh seek. Replacing a wall lets a lamp's light through on the next frame and redraws only the projections that see it. `LocalShadowTests` turn and walk a camera past the lamps and check that no shadow changes by more than a quarter of its strength per step.

Measured on the same street on a 4-core Linux container with llvmpipe at 640 × 360, mean of 80 frames, before and after:

| Lamps asking, budget | Camera | Projections | Redrawn per frame | Shadow draws per frame |
| --- | --- | ---: | ---: | ---: |
| 4, 24 before | walking | 17.1 | 17.1 | 43.2 |
| 4, 24 after | walking | 17.1 | 0.1 | 2.2 |
| 30, 24 after | walking | 21.0 | 0.1 | 2.2 |
| 30, 96 after | walking | 93.7 | 0.0 | 2.0 |
| 30, 96 after | still, a wall falls or returns every 7 to 8 frames | 93.7 | 0.8 | 3.8 |

The other two draws belong to the sun. The CPU time of the shadow pass fell from about 0.10 ms to 0.07 ms for four lamps and is 0.05 ms for thirty. The whole frame stays at 28 to 33 ms in every row, before and after. That is software rendering, so it says nothing about a GPU.

Not done: hardware timing, and a separate layer for moving casters. A person walking under a lamp still redraws the static walls inside the same projection.

Two properties to know about. Two lights that rank exactly the same with room for one both go without a shadow. Lights just outside the view hold part of the budget, so a frame may draw fewer projections than it allows.
