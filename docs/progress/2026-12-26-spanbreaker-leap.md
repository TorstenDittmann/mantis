**Games · Spanbreaker prepares the shaders of its last leap**

Since [hidden leaves cost no light](2026-12-25-hidden-trees.md), a surface that cuts pixels out has two programs: one for a frame that draws the camera's depth first, and one for a frame that does not. The race draws that depth and the leap at its end does not. So two shaders were built during the leap, at tick 9250. `Looks` now shows that moment while the game loads.

A game that turns off the last effect that needs the depth in the middle of play has to prepare that view as well: contact shadows, ambient occlusion, reflections or hierarchical depth.

```sh
dotnet run tests/spanbreaker-smoke.cs
```
