**Leaves back in the pass that draws depth and motion at once**

With `FuseMotion` and `GpuDriven`, cut out meshes on resident pages that read their mask by second coordinates vanished: every pixel failed the mask. Draws that name their instances by index read no previous transforms, so the layout of that buffer had no attributes left. wgpu leaves such a layout out and moves the later ones down, and the second coordinates came from the wrong buffer. Each buffer now keeps one attribute.

Verify: `dotnet run tests/resident-smoke.cs`. The `Leaves` case of its [fixture](../../tests/resident-fixture.cs) compares the fused pass on the GPU's lists with direct draws. It fails without the change.
