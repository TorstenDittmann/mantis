**Rigs that a game poses itself.** Follow-up to [ANIM-01](https://github.com/TorstenDittmann/mantis/issues/292), from porting a game with its own animation blending.

- `SkinPose.SetLocal` is public, so a game can hand its own pose to either skinning mode. It rejects a pose with another bone count or other parents and keeps the current one.
- `MotionClip.Tracks`, `BoneTrack.Bone` and `BoneTrack.Path` are public. `MotionClip.Sample(Span<Bone>, seconds, loop)` writes one clip over local transforms and touches only the clip's own channels.
- `Assets.ReadRig(Stream)` loads a rig without a manifest, beside `ReadScene`.
- A rig GLB may contain textures. Embedded PNGs stay on the meshes as `SurfaceMaps`, with one part per textured material of a node. Any other image is skipped and named in `SkinnedModel.Diagnostics` and the asset metadata. Rigs without textures import as before.

The [animation guide](../animation.md#pose-a-rig-yourself) has examples. `AssetRigTests` and `SkinningTests` cover the API, and the body in [skinning-smoke.cs](../../tests/skinning-smoke.cs) is now textured, so the GPU and CPU deformations are compared with maps on Vulkan and in the browser.

`mantis prepare` still copies rigs unchanged. Converting their JPEGs and encoding their textures, as it does for scenes, is a possible next step.
