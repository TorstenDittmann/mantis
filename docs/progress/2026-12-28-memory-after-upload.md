**[GFX-10](https://github.com/TorstenDittmann/mantis/issues/1646) · Main memory that nothing reads after the upload**

A large world held several things in main memory twice, or for longer than anything read them.

- `Atlas.DropCpuCopy` lets go of the pixels of a material image, and of every encoding of a prepared one, once they are on the graphics card. Picking, light baking and a later upload get them back from the game's reload function. See [Drop the pixels of images](../mesh-memory.md#drop-the-pixels-of-images).
- A registration in a `ResidentScene` no longer keeps the array it came from. Once a page is packed, the page has the only copy, and later packs read from there. This needs no change in a game, except that it must not hold the arrays itself.
- Parts that `ResidentGroups` packs in the background share one copy of their instances between detail levels, as the pages of a scene already did.
- A stopped detail load frees its data on the next frame, also while a scene without a `DetailStream` is shown, such as a menu.
- The text of a shader that compiles at first use goes once its module exists.

wgpu keeps the parsed code of every program for as long as a pipeline uses it. Taking out the code that a program cannot reach was tried and left out. With the features of a typical outdoor scene, it removed under 1 % of `lit.frag`, and about 12 % with a prototype that also followed constants through the code. The shaders already come from a compiler that removes unused functions.

`dotnet run tests/images-smoke.cs` draws dropped material images on Vulkan and WebGPU, frees their pixels, takes them out of the scene and back in, and compares every pixel with new images. Unit tests cover reloads that return the wrong image, prepared encodings, the freed source arrays and background packs.
