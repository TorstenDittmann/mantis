# Worlds and physics

[Roadmap](../roadmap.md) · [Voxel API](../voxels.md) · [Performance protocol](../testing.md#performance)

**Goal.** A game can traverse, change and revisit a large world within known resource limits, with repeatable collision and visibility results.

## Issues

[`WORLD-01`](https://github.com/TorstenDittmann/mantis/issues/207) · [`WORLD-02`](https://github.com/TorstenDittmann/mantis/issues/208) · [`WORLD-03`](https://github.com/TorstenDittmann/mantis/issues/209) · [`WORLD-04`](https://github.com/TorstenDittmann/mantis/issues/210) · [`WORLD-05`](https://github.com/TorstenDittmann/mantis/issues/211) · [`WORLD-06`](https://github.com/TorstenDittmann/mantis/issues/212) · [`WORLD-07`](https://github.com/TorstenDittmann/mantis/issues/213) · [`WORLD-08`](https://github.com/TorstenDittmann/mantis/issues/214) · [`WORLD-09`](https://github.com/TorstenDittmann/mantis/issues/215)

## Keep coverage current

Use the [traversal benchmark](../world-budgets.md) to compare geometry and staging limits as walls change. Verify uploads return to zero on a steady frame. Keep editable geometry separate from any coarse representation. The loader treats missing chunks as air and retains edits only when [sparse persistence](../voxels.md#keep-edits-across-eviction) is enabled.
