**Characters sent ahead no longer tear**

With `CompactGeometry`, a rig's mesh that went to the GPU before any pose drew it, through `Stream` or `Preload`, was packed like a static mesh. The compute pass that deforms it reads the full vertex. A rig that still had its CPU copy was sent again in full, but after `SkinnedModel.DropCpuCopy` there was nothing left to send, so the pass read the packed bytes as positions and drew torn shapes across the picture. The vertices of a rig are now sent in full from the start.

Verify: `dotnet run tests/skinning-smoke.cs`. Its `streamed` run sends the rig ahead without a CPU copy and compares each frame with the CPU deformation. It fails without the change.
