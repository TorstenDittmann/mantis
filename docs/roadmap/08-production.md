# 3D asset production and agent tools

[Roadmap](../roadmap.md#high-end-3d) · [Current asset formats](../assets.md) · [Preparation](../preparation.md) · [Agent interface](../agents.md) · [Renderer](07-rendering.md)

**Goal.** A developer or agent can bring a detailed scene from Blender into a standalone C# game, optimize it and diagnose visual problems through files, the CLI and MCP. Keep a graphical editor optional. Asset validation and gameplay verification must still run without graphics.

## Critical workflow

Issues: [`PROD-01`](https://github.com/TorstenDittmann/mantis/issues/267) · [`PROD-02`](https://github.com/TorstenDittmann/mantis/issues/268)

## Import and optimization

Issues: [`IMPORT-01`](https://github.com/TorstenDittmann/mantis/issues/269) · [`IMPORT-02`](https://github.com/TorstenDittmann/mantis/issues/270) · [`IMPORT-03`](https://github.com/TorstenDittmann/mantis/issues/271) · [`IMPORT-04`](https://github.com/TorstenDittmann/mantis/issues/272) · [`IMPORT-05`](https://github.com/TorstenDittmann/mantis/issues/273) · [`IMPORT-06`](https://github.com/TorstenDittmann/mantis/issues/274)

## Review and debugging

Issues: [`EDIT-01`](https://github.com/TorstenDittmann/mantis/issues/275) · [`EDIT-02`](https://github.com/TorstenDittmann/mantis/issues/276) · [`EDIT-03`](https://github.com/TorstenDittmann/mantis/issues/277) · [`EDIT-04`](https://github.com/TorstenDittmann/mantis/issues/278) · [`EDIT-05`](https://github.com/TorstenDittmann/mantis/issues/279)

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
