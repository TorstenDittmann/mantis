**Partial image updates**

- `UiTexture` and `Atlas` have `Update(region, pixels)`. After writing to the pixels directly, call `UiTexture.MarkChanged(region)` or `Atlas.MarkPixelsChanged(region)`. Hosts upload about the changed area, and rebuild the same part of a material image's smaller mip levels. No Man's Village needs this for the map in the player's hands, which it replaces whole a few times a second.
- [ImageChanges](../../src/Mantis.Rendering/ImageRegion.cs) keeps up to 16 changed rectangles with their revisions, so every host catches up from the revision it holds. When the list is full, the two rectangles that fit together best join.
- [ImagePatches.cs](../../src/Mantis.Graphics/ImagePatches.cs) copies the rectangles for interface textures, material images and the scene atlas. New glyphs now upload without the rest of their page.
- A cutout's cached sun shadow, and one that a vertex function shapes with textures, redraws when the image changes.
- Prepared images and render textures cannot change and throw. Changed parts upload in the frame that first draws them, not over several frames.

Verification on Linux with Lavapipe and Chromium's SwiftShader WebGPU:

- `dotnet run tests/images-smoke.cs` changes a 301 x 173 picture, used as an interface image, the scene atlas and a mapped material, and the alpha of a cutout. Every frame equals one drawn from new images bit for bit on both hosts. A 9 x 7 change in all three uploads 764 bytes, where new images take 638,308.
- `ImageUpdateTests` check that no change is lost and that each smaller level covers every texel that reads a change.

Not tested on a hardware GPU.
