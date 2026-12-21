# Environments and visual effects

[Roadmap](../roadmap.md#high-end-3d) · [Worlds](03-worlds.md) · [Lighting](07-rendering.md) · [Showcases](11-showcases.md)

**Goal.** Build an outdoor scene whose terrain, vegetation, sky, water and effects respond to the same world conditions. Preserve gameplay state and event order when presentation quality changes or rendering is disabled.

## Terrain and vegetation

Issues: [`ENV-01`](https://github.com/TorstenDittmann/mantis/issues/280) · [`LAND-01`](https://github.com/TorstenDittmann/mantis/issues/281) · [`LAND-02`](https://github.com/TorstenDittmann/mantis/issues/282) · [`LAND-03`](https://github.com/TorstenDittmann/mantis/issues/283)

## Atmosphere and weather

Issues: [`ENV-02`](https://github.com/TorstenDittmann/mantis/issues/284) · [`SKY-01`](https://github.com/TorstenDittmann/mantis/issues/285) · [`SKY-02`](https://github.com/TorstenDittmann/mantis/issues/286)

## Water

[First Light](../../samples/FirstLight#water-and-spray) demonstrates rock deflection, breaking waves and foam at a plunge pool on the standard desktop and browser hosts. The sample uses fixed terrain and a steady current. The shared engine, underwater and interactive checks below remain open.

Issues: [`ENV-03`](https://github.com/TorstenDittmann/mantis/issues/287) · [`WATER-01`](https://github.com/TorstenDittmann/mantis/issues/288)

## Reusable effects

Issues: [`VFX-01`](https://github.com/TorstenDittmann/mantis/issues/289) · [`VFX-02`](https://github.com/TorstenDittmann/mantis/issues/290) · [`VFX-03`](https://github.com/TorstenDittmann/mantis/issues/291)

Start with [The Crossing](../../samples/Crossing). Recreate one smoke burst through the reusable emitter API and use the existing breach tick as a timing reference. Let gameplay own damaging impacts and collision. Reconstruct cosmetic effects from recorded events with a documented warmup window where necessary.
