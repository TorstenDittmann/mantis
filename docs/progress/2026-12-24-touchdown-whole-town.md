**Touchdown: a town without an edge, and a background that breaks**

Follows [water and rooms](2026-12-24-touchdown-water-and-rooms.md). Torsten's review of the film said that roads ended in the open and that some buildings stood untouched next to the tornado.

- `Set.cs` samples the wind at every plot over the whole shot. Buildings of `Backdrop.cs` that get more than 40 metres per second in view of the camera are now built from pieces and sections, with coarser plates than the ones in front (`far` in `Works.House` and `Works.Shop`, new `Works.Shed` and `Works.Steeple`). The others stay fixed plates.
- How well a building holds is a share of the strongest load at its place (`Hold`, with a range per shot in `Firm`). Damage therefore runs ahead of the core as a wave instead of stopping at the first row.
- Only what the core crossed before the cut starts as a ruin. Before, everything on its whole path did.
- Trees with weak roots tip over the root plate and lie down.
- Streets, the railway, power lines and maize run on, and farmland with hedges, farms and woods carries the ground to the horizon. Plots outside the view of a shot are skipped, and trees past 560 metres have a third level of detail.
- The cones of the water tower are cut into three rings, so the wreck has no large flat triangles.

What it showed:

- When everything near the core breaks at once, debris hides the subject. The truck and railway shots need buildings that hold out longer.
- A tree is mostly air. With the drag of a solid box its crown flies like a balloon.

Next: Torsten reviews the new render. Then add the sample to the README, `visuals.yml`, the examples smoke test and the maintainers' map.

## After the 4K film

- The row of houses in front of the tornado in shot two stood untouched until the last second and then broke all at once. `Suburb.cs` now gives each of them its own anchoring, so they open between seconds two and five.
- An uprooted tree slid along the ground without turning. `Pieces.Move` now lets a loose tree roll in the direction it moves while its crown touches the ground.
- `tests/Examples/Touchdown.cs` replays the film and checks that every shot keeps breaking.
