**JPEG pictures load at runtime**

- `Assets.ReadJpeg(stream)` reads baseline and progressive JPEGs beside `ReadPng` ([usage and limits](../assets.md#read-a-picture-yourself)). No Man's Village needs it for its loading pictures, which are progressive JPEGs. The [decoder](../../src/Mantis.Game/Assets.Jpeg.cs) began as that game's own.
- GLB scenes and [rigs](../animation.md#keep-the-textures-of-a-rig) keep embedded JPEG textures. Rigs used to skip them with a diagnostic, and scenes refused to load.
- `mantis prepare` still converts JPEG to PNG with Pillow. Changing that would rewrite prepared sample assets.
