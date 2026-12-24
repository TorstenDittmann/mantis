**Touchdown: real water, furnished rooms, duller streets and cars**

Follows [the structures round](2026-12-24-touchdown-structures.md). Torsten's review of the 4K film said that the street and the cars were too glossy, that shop windows stayed up after their building fell, that the water of the tower was not water, and that houses were empty.

- `Flood.cs` solves the shallow-water equations for 620 cubic metres on a grid of 40-centimetre cells and changes one mesh in place. Thrown sheets of water are particles that fall back into it.
- `Rooms.cs` furnishes houses and shops with 23 CC0 models. Their windows are clear glass (`clear.glsl`) with the real room behind it. Only the distant blocks in `Backdrop.cs` still show photographs.
- `Art/cars.py` models ten vehicles in Blender. A body is a loft, and doors, lids, lamps and windows are cut out of it as solids. The outer skin keeps the normals of the uncut loft, so reflections stay smooth.
- Everything imported is CC0. The sign lettering is drawn for the sample.
- Shop fronts are sections that carry the wall above, so they fall with it.
- Wet asphalt is rough, puddles are brown and rippled, headlights are weaker, and paint is chalky under dirt. No engine code changed.

What it showed:

- A dry cell next to moving water must take over its speed. If it starts from rest, the front of a flood crawls and piles up into a wall.
- Foam whose coordinates depend on the surface normal turns into marble swirls. Height along a fixed direction works on steep fronts.

Next: Torsten reviews the new render. Then add the sample to the README, `visuals.yml`, the examples smoke test and the maintainers' map.
