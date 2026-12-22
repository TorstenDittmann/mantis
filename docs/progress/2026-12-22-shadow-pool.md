**Any local light may ask for a shadow**

A scene took four shadow requests and a fifth threw. Now up to 1,024 lights may ask, and `Scene.LocalShadowBudget` buys up to 96 projections. [LocalShadowSlots](../../src/Mantis.Rendering/LocalShadowSlots.cs) ranks the lights by brightness and size on screen each frame. A shadow's strength follows from the score at which its light would lose the place, so it fades instead of popping. Nothing is remembered between frames for that, so a seek shows the same shadows.

[LocalShadows](../../src/Mantis.Graphics/LocalShadows.cs) keeps each tile of the atlas until its light moves or a caster inside its projection changes. For a resident page it compares the placements inside the projection, so replacing a wall across town redraws nothing here. The matrices moved from the uniform block to the light texture. The block keeps the first four rows for surfaces prepared by an older SDK, which work as before with up to four requests and a budget of 24.

[shadow-pool-smoke.cs](../../tests/shadow-pool-smoke.cs) runs 17 steps on a night street with 30 lamps. RESULTS

MEASURED

Not done: hardware timing, and a separate layer for moving casters. A person walking under a lamp still redraws the static walls inside the same projection.

Two properties to know about. Two lights that rank exactly the same with room for one both go without a shadow. Lights just outside the view hold part of the budget, so a frame may draw fewer projections than it allows.
