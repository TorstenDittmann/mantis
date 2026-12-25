# The foundry

Every surface that the pieces of the game share grows here from numbers: wood from its rings, thatch from its stalks, a wall from loam and chopped straw, cloth from its threads. There are no photographs and no scans. The way of making them comes from Madness.

| Name | Metres of a tile | What it is |
| --- | --- | --- |
| `cedar` | 1.8 × .45 | Boards that sun and rain have turned silver, with raised rings and splits. The grain runs along U, as in all wood |
| `hinoki` | 1.8 × .45 | Clean cypress, planed, a little darkened |
| `smoked` | 1.8 × .45 | Beams above a hearth: hewn with an adze, black and shining from a hundred years of smoke |
| `floor` | 1.8 × .45 | Dark floor boards, polished by feet |
| `bamboo` | .5 × .125 | Old bamboo. V goes once around it. The knots belong to the shape |
| `clay` | 1.6 | The loam wall of a farmhouse with straw, cracks and places where it has crumbled |
| `lime` | 2 | White lime plaster with stains of rain |
| `loam` | 2 | The beaten earth floor of a kitchen. Trodden paths too |
| `granite`, `fieldstone` | 1.2, 1.4 | Dressed by a mason, and as the river left it. Both with lichen |
| `drywall` | 2.6 × 1.3 | A wall of field stones without mortar, five courses high. V runs down, and it does not turn |
| `ash` | .6 | Hearth ash with crumbs of charcoal |
| `thatch`, `reedends` | 1.2, .5 | A reed roof from above, down along V, and its cut edge from below |
| `tatami`, `mat`, `straw` | .30, .40, .24 × .12 | Woven rush, a rough straw mat, a bundle or cord of rice straw along U |
| `washi` | .60 | Paper of a sliding door. With `Thin` light comes through between its fibres |
| `tile` | .60 | Smoked grey roof tile |
| `lacquer` | .50 | Give it its color with `Tint` |
| `castiron`, `glaze`, `stoneware` | .30, .24, .30 | A kettle, a tea bowl, a water jar |
| `steel`, `brass`, `rust`, `paint` | .20, .16, .80, .90 | Metals that have been used for years, and old paint to tint |
| `canvas`, `gabardine`, `blanket`, `knit` | .16, .07, .22, .20 | Plain weave (hemp or cotton, with `Tint`), twill, felted wool, knitting |
| `rope`, `leather`, `skin`, `fur`, `paper` | .12 × .06, .18, .06, .10, .21 | Hemp rope along U, leather, a middle tone of skin to tint, the pelt under hair, writing paper |

## Use one

```csharp
var wood = Matter.Of("cedar", new Wear(Dirt: .4f, Edges: .7f, Moss: .3f));                     // UV in metres. Keep it, do not make it each frame
var post = Matter.Dress(Solid.RoundedBox(new(2, .15f, .15f), .01f).Mesh, wood, seed: 7);       // gives a shape without good UV its own
var rock = new Mesh(points, corners) { Shading = Matter.Round("fieldstone", new Wear(.4f, .5f, .8f)) }; // from three sides of the world, for what never moves
var paper = Matter.Of("washi", new Wear(.2f, 0) { Thin = new(.75f, .7f, .55f) });
```

Nothing has to be declared: `Art/recipes.cs` makes every surface that some file of the game asks for by its name in quotes, as in `Matter.Of("cedar", ...)`. `Matter.Pictures(name)` gives the two pictures for a surface function of your own.

| `Wear` | What it does |
| --- | --- |
| `Dirt` | Soot and dirt in hollows and in patches |
| `Edges` | Edges lose their color first. The function finds them from the shape, so give a shape small bevels with smooth normals |
| `Moss` | Green cushions on what looks up, from hollows outward |
| `Wet` | A film of water that darkens and shines |
| `Uneven`, `Relief`, `Tint`, `Thin` | Light and dark over metres, how deep the relief is, a color to multiply, and light that comes through |

The vertex color tints too, and its alpha says how open a place is: 0 deep in a joint, 1 on the face. Each surface takes about 11 MB of graphics memory while the game uses it, so prefer one of these with a tint to a new one.

## Look at one

```sh
dotnet run samples/NightParade/Art/foundry/foundry.cs -- look clay.png clay             # the bare picture in seconds: from close by, one tile, four tiles
NIGHT_SURFACES=clay EYE="0,1,3.6:0,.85,0:40" bash look.sh clay.png show:clay            # in the engine: clean, used, wet with moss
```

## Grow another

A surface that only you need belongs in a file of your piece, such as `island.cs` with a class `IslandWorks` and an array `All`. Include it in `foundry.cs`, then add its name to `Homes/Matter.cs` and to `Art/recipes/foundry.json`. Each `Recipe` has its name, metres, pixels, and a function that fills height in metres, roughness and linear color.

1. Work in real sizes. A stalk of rush is two millimetres thick. The recipe's size is what it grows with. The picture keeps about a pixel per millimetre of it, see `Pixels` in core.cs.
2. Let color follow from height: dirt in hollows (`Hollow`), wear on crests (`Crest`).
3. Leave out what one would recognize a second time, such as one large stain. The function adds that over many metres.
4. Look at all three columns of the picture.
