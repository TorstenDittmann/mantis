**Cover car paint with a clear coat, shape the light of lamps and add lens flares (MAT-05)**

Issue: [MAT-05](https://github.com/TorstenDittmann/mantis/issues/560). Materials had one glossy layer, lamps were even points and cones, and bright lights made no glare.

- `PbrMaterial.ClearCoat` and `ClearCoatRoughness` add a [second glossy layer](../materials.md#cover-paint-with-a-clear-coat) in `lit.frag`. Surface functions set both per pixel, and glTF scenes import the factors of `KHR_materials_clearcoat`. Impostors lose the coat, and its glTF textures are ignored.
- `LocalLight.Pattern` takes a [LampPattern](../local-lights.md#shape-the-light-of-a-lamp) from a picture, an IES file or a function. Surfaces, fog, live light and light bakes use it. The tiles live at the end of the light texture, so no shader needed another binding.
- `Scene.LensFlares` with `LocalLight.Flare` draws [flares](../post-effects.md#lens-flares) into the bloom picture. A small pass measures the free share of each light. Under temporal anti-aliasing that share swung by 5 to 7% with the camera jitter at first. It is now averaged over frames and follows real changes at once.
- [Lacquer](../../samples/Lacquer) shows all three: a sports car in a garage at night.

```sh
dotnet run tests/coat-pattern-flare-smoke.cs
dotnet run tests/examples-smoke.cs -- Lacquer
```

The check draws on the desktop and in Chromium and gives the same numbers on both, with software renderers. Coated balls are .3 to 2 levels of 255 from a reference that adds up the light from all directions, on average. A white coated ball in a white room returns at most 95.9% of the light, so the coat adds no energy. Coats below an area light are 1.5 levels off on average and 14.9 at most. Floors below patterned lamps differ by at most 1.1 levels, and bars of light in fog by .03 on average, .25 at half resolution. A flare follows the free share of its lamp within 7 points and varies by half a percent over 24 frames of temporal anti-aliasing.

Scenes without these features are the same as before. Single frames of Gaslight, Outpost, Kerbside, First Light, Castellan, Midnight, Footlight and Undercroft match main in every pixel, with the same targets and number of shader programs. Gaslight takes the same 113 draws and 1.1 MB of uploads, and its median frames overlap in three alternating runs on a software renderer: 38 to 43 ms before and 40 to 44 ms after.

`lit.frag` changed, so all samples with surface functions and the built-in particle, sky and water programs were prepared again. Other projects need one `mantis prepare`. Nobody has measured the cost of the new features on a real GPU yet.
