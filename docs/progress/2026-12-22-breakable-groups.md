**Replace a breakable part as one group**

Requested by No Man's Village, and general to any destructible world. [`ResidentGroups`](../visibility.md#breakable-parts) owns all placements of a part across colour scenes, shadow scenes and hierarchies. It prepares a replacement on a worker, uploads it within a byte budget, nearest first, and swaps every scene in the same frame. Immediate and waiting modes cover walls that must open at once, captures and seeks.

A scene keeps drawing its last complete pages while the changed ones are packed on a worker. The renderer uploads those pages early through `Scene.Upcoming`. `InstanceBlocks` can now be measured on several threads. The vertex cache order of a new mesh is also computed on the worker.

Verified on Linux x64 with `ResidentGroupsTests` and the Release suite. `dotnet run tests/groups-smoke.cs` passed on llvmpipe and in Chromium: 30 frames matched streets built from nothing pixel by pixel, with cached sun shadows, and 1,000 replacements returned to the same GPU buffers. The unit test makes 10,000 replacements. Breaking 20 walls of 31,000 vertices in one tick took 7.4 ms in its worst frame, down from 217 ms when replaced at once. [Method and table](../visibility.md#breakable-parts).

Not done: physical hardware, releasing old buffers over several frames, and proxies that span several parts. The upload budget covers parts only. Uploads for a new area remain with [#262](https://github.com/TorstenDittmann/mantis/issues/262).
