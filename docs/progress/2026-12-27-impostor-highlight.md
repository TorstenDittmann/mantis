**Rendering · Far trees keep the highlight their near ones have**

A finding from No Man's Village, where trees were light grey from afar and turned green as the player walked up to them.

The leaves of a crown lean their normals up, so it is lit as one mass. Such leaves reflect the sky towards every eye on the ground, and a [surface function](../surface-shaders.md) can take that away with `Surface.specular`. An [impostor](../impostors.md) had no such setting and kept the whole highlight. `ImpostorOptions.Specular` now says how much of it a card keeps, from 0 to 1. The default is 1, which draws as before.

The share travels in the same number that says whether a bake holds its own snow, so cards take no more memory and stored files stay valid. `compile.sh` lets `lit.frag` change it for cards on the way, because every prepared surface holds a hash of that file.

```sh
dotnet run tests/impostor-smoke.cs
dotnet run tests/season-smoke.cs
dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~Impostor|FullyQualifiedName~ShaderFeature"
```

On Mesa's software Vulkan and in Chromium both smoke tests pass, and a dull bake is darker than a glossy one by 0.13, 0.12 and 0.13. All 29 of the named unit tests pass. A clump of the game's oak that went from 81, 95, 67 to 120, 127, 92 of 255 where it became a card now goes to 91, 106, 66.

Not measured on a graphics card yet. Cards only gain one subtraction there.
