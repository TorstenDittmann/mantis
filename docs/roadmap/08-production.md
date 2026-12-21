# 3D asset production and agent tools

[Roadmap](../roadmap.md#high-end-3d) · [Current asset formats](../assets.md) · [Preparation](../preparation.md) · [Agent interface](../agents.md) · [Renderer](07-rendering.md)

**Goal.** A developer or agent can bring a detailed scene from Blender into a standalone C# game, optimize it and diagnose visual problems through files, the CLI and MCP. Keep a graphical editor optional. Asset validation and gameplay verification must still run without graphics.

## Critical workflow

- [x] `PROD-01` Compile reusable scene compositions and nested prefabs with stable IDs, transforms and local material overrides. Change one shared door, rebuild and verify that both instances update, their overrides survive and a dependency cycle identifies its source. [Prefabs](../prefabs.md) and [two-door rebuild and validation tests](../../tests/Mantis.Tests/PrefabTests.cs)
- [x] `PROD-02` Expose a frame breakdown through the CLI and MCP. Correlate simulation time, CPU submission, individual GPU passes, draws, triangles, texture residency and uploads with a replay tick and camera. Report unavailable GPU measurements explicitly. [Frame breakdown](../render-profiling.md#inspect-one-frame), [MCP replay test](../../tests/commands-smoke.cs) and [cross-host probe](../../tests/framegraph-smoke.cs) · [Browser staging measurement](../progress/2026-12-20-browser-staging.md)

## Import and optimization

- [x] `IMPORT-01` Support glTF 2.0 core materials, multiple meshes and material slots, texture sets, UV channels, samplers, embedded and external images. Reimport a Blender scene and compare transforms, scale, color, alpha and texture assignments with a reference viewer. Diagnose unsupported extensions. [Scene API](../gltf.md), [indexed texture tests](../../tests/Mantis.Tests/GltfImageTests.cs), [Blender comparison](../../tests/reimport-blender.py), [CLI and MCP regression](../../tests/scene-assets-smoke.cs) and [Threshold film](https://learned-dog-9eee.yeet.page/threshold-dae13d7343c2/index.html)
- [x] `IMPORT-02` Prepare 2K, 4K and 8K texture sources with mipmaps, anisotropic filtering and target-specific GPU compression. Verify normal maps, alpha coverage and distant angled surfaces at each size. Report disk, download and GPU memory costs and supported fallback formats. [Texture preparation and cost table](../preparation.md#prepare-large-textures), [codec and cache tests](../../tests/Mantis.Tests/TextureCodecTests.cs), [prepare tests](../../tests/Mantis.Tests/AssetTextureTests.cs) and [desktop and browser texture test](../../tests/textures-smoke.cs)
- [x] `IMPORT-03` Generate missing tangents, simplified meshes, LOD chains and collision shapes during offline preparation. Inspect a mirrored UV seam, compare silhouettes and verify collisions with headless ray tests. [Mesh preparation](../mesh-details.md), [mirror and recipe tests](../../tests/Mantis.Tests/MeshPreparationTests.cs), [collision tests](../../tests/Mantis.Tests/MeshColliderTests.cs) and [cross-host silhouette and replay comparison](../../tests/mesh-details-smoke.cs)
- [ ] `IMPORT-04` Import a licensed photogrammetry asset and preserve attribution through export. Split dense geometry into streamable units, prepare texture levels and compare a close-up against the source within documented detail and memory budgets.
- [x] `IMPORT-05` Track dependencies by content, settings, tool version and target. Change one source texture and show precisely which outputs rebuild. Verify cache reuse, reproducible clean builds, interrupted build recovery and packaging of referenced assets. [Target selection and recovery](../preparation.md#select-assets-for-an-export), [cache and version tests](../../tests/Mantis.Tests/AssetTargetTests.cs), [abrupt exit test](../../tests/prepare-recovery-smoke.cs), [scene dependency test](../../tests/scene-assets-smoke.cs) and [detached export comparison](../../tests/asset-targets-smoke.cs)
- [x] `IMPORT-06` Provide a repeatable Blender export and reimport workflow usable from a script. Preserve sockets, hierarchy, material overrides, rig identities and clip names through a mesh edit. Report renamed or removed references. [Optional script](../reimport.md), [reference checks](../../tests/reimport-smoke.py), [binding tests](../../tests/Mantis.Tests/ReimportBindingTests.cs) and [end-to-end replay](../../tests/blender-reimport-smoke.cs)

## Review and debugging

- [x] `EDIT-01` Hot reload textures, models, materials and shaders in a running game. Preserve camera, tick and selection through a successful update. A compile error must identify the source line and keep the last good version visible until repair. [Hot reload](../hot-reload.md), [state transfer and publication tests](../../tests/Mantis.Tests/HotReloadTests.cs) and [live desktop edit, error and repair test](../../tests/hot-reload-smoke.cs)
- [x] `EDIT-02` Offer interactive material previews, camera bookmarks and browser scene inspection. Pick a rendered object, retrieve its ID, source asset, material and visibility decision, then compare pinned before and after views at the same tick. [Picking and bookmarks](../picking.md), [decision and pick map parity tests](../../tests/Mantis.Tests/ScenePickerTests.cs) and [Threshold CLI, MCP and browser comparison](../../tests/pick-smoke.cs)
- [x] `EDIT-03` Capture albedo, normals, roughness, depth, object IDs, direct and indirect lighting, reflections, shadows, motion vectors and overdraw. Verify a known faulty asset can be traced from a pixel to a specific input file and draw. [Debug captures](../render-debug.md), [encoding tests](../../tests/Mantis.Tests/RenderDebugTests.cs) and [desktop and browser comparison with a reversed-normal trace](../../tests/debug-smoke.cs)
- [x] `EDIT-04` Detect missing textures, broken geometry, invalid normals and excess detail during preflight. Rank optimization suggestions by measured cost. Recheck image quality, replay results and resource use after applying a suggested fix. [CPU geometry audit](../geometry-audit.md), [projection and ranking tests](../../tests/Mantis.Tests/GeometryAuditTests.cs), [CLI and MCP failures](../../tests/audit-agent-smoke.cs) and [Signal Box image, replay and memory comparison](../../tests/audit-smoke.cs)
- [ ] `EDIT-05` Automate visual and performance regression detection on the [showcase routes](11-showcases.md). Introduce a missing shadow and an expensive pass separately. Identify the first affected frame or pass and preserve the comparison and hardware record.

## Proposed command workflow

These examples describe future CLI and equivalent structured MCP operations. The [current agent guide](../agents.md) lists the interfaces available today. Use [frame profiling](../render-profiling.md#inspect-one-frame) to inspect a submitted frame through the CLI or MCP.

```sh
mantis import abandoned-house.glb
mantis optimize abandoned-house
mantis inspect materials
mantis generate-lods
mantis bake lighting
mantis capture --material-preview weathered-brick
mantis capture --pass indirect
mantis inspect visibility
mantis profile gpu
```

Start with a small courtyard door containing glass, painted timber and a brass handle. Change only the brass roughness map. An agent should be able to explain the rebuild, inspect the changed pixels and prove the door still opens on the same tick.
