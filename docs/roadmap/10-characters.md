# Characters, physics and gameplay systems

[Roadmap](../roadmap.md#high-end-3d) · [Current animation](../animation.md) · [Worlds and physics](03-worlds.md) · [Audio](../audio.md) · [Showcases](11-showcases.md)

**Goal.** A character can climb, carry equipment, respond to an impact and navigate a changing environment. Test motion and contact in gameplay, close-ups and crowds. Evaluate established open-source physics and navigation libraries against licensing, replay behavior, CPU-only deployment, target support and measured cost.

## Character animation

Issues: [`ANIM-01`](https://github.com/TorstenDittmann/mantis/issues/292) · [`ANIM-02`](https://github.com/TorstenDittmann/mantis/issues/293) · [`ANIM-03`](https://github.com/TorstenDittmann/mantis/issues/294) · [`ANIM-04`](https://github.com/TorstenDittmann/mantis/issues/295) · [`ANIM-05`](https://github.com/TorstenDittmann/mantis/issues/296) · [`ANIM-06`](https://github.com/TorstenDittmann/mantis/issues/297) · [`ANIM-07`](https://github.com/TorstenDittmann/mantis/issues/298) · [`ANIM-08`](https://github.com/TorstenDittmann/mantis/issues/299) · [`ANIM-09`](https://github.com/TorstenDittmann/mantis/issues/300)

## Physics and traversal

Issues: [`PHYS-01`](https://github.com/TorstenDittmann/mantis/issues/301) · [`PHYS-02`](https://github.com/TorstenDittmann/mantis/issues/302) · [`PHYS-03`](https://github.com/TorstenDittmann/mantis/issues/303) · [`PHYS-04`](https://github.com/TorstenDittmann/mantis/issues/304) · [`PHYS-05`](https://github.com/TorstenDittmann/mantis/issues/305)

## AI, sound and camera direction

Issues: [`AI-01`](https://github.com/TorstenDittmann/mantis/issues/306) · [`AI-02`](https://github.com/TorstenDittmann/mantis/issues/307) · [`AUDIO-01`](https://github.com/TorstenDittmann/mantis/issues/308) · [`CAM-01`](https://github.com/TorstenDittmann/mantis/issues/309) · [`CAM-02`](https://github.com/TorstenDittmann/mantis/issues/310)

Use [Pelagic](../../samples/Pelagic) as the small CPU skinning reference. Follow with a licensed humanoid rig and an uneven path for [The Expedition](11-showcases.md#showcase-checklist). Preserve headless access to any joint or root transform needed by the simulation.
