# Boules assets

Every imported picture and model is public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) and comes from [Poly Haven](https://polyhaven.com/license). The credits are a courtesy. The boules, the jack, the pebbles, the sleepers and all sounds are made by the sample's code.

| Surface | Texture | Author |
| --- | --- | --- |
| Lane | `stadium_limestone_gravel_floor` | Dimitrios Savva |
| Wall | `yellow_stone_wall` | Sơn Nguyễn |
| Sleepers | `rough_wood` | Rob Tuytel |

The olives, potted plants, ferns, barrels, chest, jug and watering can are the reduced scans of [The Courtyard](../Courtyard/ASSETS.md#plants-furniture-and-building-materials).

The interface uses Noto Sans under the [SIL Open Font License](Assets/ui-OFL.txt).

[Art/pack.cs](Art/pack.cs) downloads the textures and writes both scenes:

```sh
dotnet run samples/Boules/Art/pack.cs
```
