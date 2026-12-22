**Decals on resident surfaces**

Requested by No Man's Village, and general to any world drawn from resident pages. [`DecalSurface`](../decals.md#choose-a-surface) names what a decal lies on: a batch, a `ResidentScene` handle, a `ResidentGroups` part or geometry in world space. `DecalSet.Add` takes several in one call, and the result is one decal. Its part on a resident surface leaves in the frame that shows a replacement, or is projected again with `Reproject`. It draws only while the level of detail it lies on is in range.

`TriangleIndex` finds the triangles under a box, so a projection onto a million triangles costs the same as onto two hundred. It builds in the background after the first projection, or earlier with `DecalProjector.Prepare`. [Times](../decals.md#large-meshes). The front of a triangle now follows its vertex normals, so meshes with reversed winding take decals.

Verified on Linux x64 with `DecalTests` and the Release suite. `dotnet run tests/decals-smoke.cs` passed on llvmpipe and in Chromium: resident frames match the batch frames, including eviction, a broken wall and a wall that keeps its marks.

Not done: physical hardware, and impact effects, which still find their decal target by batch ID. A hierarchy takes decals only through a group.
