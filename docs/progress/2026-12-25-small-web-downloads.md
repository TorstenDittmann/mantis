# Small web downloads

`textures.press` stores sharp texture levels in a lossy form of our own, [`TexturePress`](../../src/Mantis.Rendering/TexturePress.cs): 8 × 8 cosine transforms, a step per role, smaller levels as differences to the halved larger ones, and an adaptive binary range coder with contexts. [`textures.js`](../../src/Mantis.Web/wwwroot/textures.js) decodes it in workers and encodes BC7 mode 6 or BC5. `models.round` rounds the numbers of rigs. Web exports share the lines of prepared shaders, see [`AssetLines`](../../src/Mantis.Game/AssetLines.cs) and [`WgslNames`](../../src/Mantis.Game/WgslNames.cs).

Measured on At the Mountains of Madness with `dotnet run -c Release samples/Madness/Web/luggage.cs -- SITE`: assets went from 462 MB to 178 MB. Pictures of the deck, the tent, the laboratory and the carvings differ by 53 to 92 dB, except for a shadow edge at 39 dB that nobody finds without a difference image. All 211 WGSL modules of the game compile in Chromium with their new names.

Checks: `dotnet test tests/Mantis.Tests -c Release` (2,681 passed) and `dotnet run tests/texture-press-smoke.cs`, which runs the page's worker in Chromium.

Not done: phones still download ASTC blocks, and `scenes` with meshes are not rounded. The program of a game stays as it is.

## The next level ahead of time

`Assets.FetchAhead(group)` puts a group's files into the browser's cache while nothing else loads. `tests/packs-web-smoke.cs` checks that they are downloaded once, after everything else, and not again by a second visit. Its last step, a page that gives up after three lost graphics devices within a minute, cannot pass on a computer that needs more than 20 seconds for a new device. On a 4-core container with software rendering each took 13 to 39 seconds, with and without this change.
