# The foundry

Every surface that the pieces of the game share grows here from numbers: cloth from its threads, wood from its rings, stone from its beds and joints, ice from cups that the wind has cut. There are no photographs and no scans.

| Name | Metres of a tile | What it is |
| --- | --- | --- |
| `canvas` | .16 | Tent duck, one thread over, one under |
| `gabardine` | .07 | The windproof cloth of smocks and mittens, a steep twill |
| `blanket` | .22 | Army wool, felted, with little balls |
| `knit` | .20 | The front of a hand-knitted jersey. The columns run along V |
| `rope` | .12 × .06 | Hemp of three strands. Its length runs along U, and V goes once around it |
| `pine` | 1.1 × .275 | A sawn board that has weathered. The grain runs along U |
| `walnut` | .36 × .09 | The oiled stock of a rifle. The grain runs along U |
| `gunsteel`, `tin`, `brass` | .20, .60, .16 | Metals that have been used for years |
| `rust`, `paint` | .80, .90 | Iron that the sea has eaten. White oil paint that comes off, to be tinted |
| `leather`, `skin`, `fur`, `paper` | .18, .06, .10, .21 | Boots and straps. The skin of a face, a middle tone to tint. The pelt below the hair, which lies along U. A page of the notebook |
| `slate` | 2.4 | Black rock of the mountains from the side. The beds run along U |
| `sandstone` | 1.8 | The blocks of the city: dressed once, then drilled by the wind |
| `polished` | 3.2 | The same stone where a shoggoth has gone to and fro for ages |
| `rubble` | 2 | Broken slate on the ground |
| `glacier`, `clearice` | 2.5, 2 | Old white ice in cups. Dark ice with sheets of cracks and air inside |

Snow belongs to the sky, see [its library](../sky/README.md).

## Use one

Name its group in the chapter, then dress a shape. UV is in metres.

```csharp
public override string[] Packs => ["c03", Matter.Pack("pine"), Matter.Pack("canvas")];

var wood = Matter.Of("pine", new Wear(Dirt: .4f, Edges: .7f, Frost: .3f) { Snow = .8f });   // keep it, do not make it each frame
var crate = Matter.Dress(Solid.RoundedBox(new(.8f, .5f, .5f), .01f).Mesh, wood, seed: 7);      // gives a shape without good UV its own
var cliff = new Mesh(points, corners) { Shading = Matter.Round("slate", new Wear(.4f, .5f) { Snow = 1 }) };   // from three sides of the world, for what never moves
```

| `Wear` | What it does |
| --- | --- |
| `Dirt` | Soot and dirt in hollows and in patches |
| `Edges` | Edges lose their color first. The function finds them from the shape, so give a shape small bevels with smooth normals |
| `Frost`, `Wet` | Rime that begins on edges and in hollows. A film of water that darkens and shines |
| `Snow`, `Hard` | The snow of the sky lies on what looks up, with tracks and light like the ground |
| `Uneven`, `Relief`, `Tint` | Light and dark over metres, how deep the relief is, and a color to multiply |

The vertex color tints too, and its alpha says how open a place is: 0 deep in a joint, 1 on the face. For a surface function of your own, `Matter.Pictures(name)` gives the two pictures: color with the height in alpha, and facts with the slope in RG, roughness in B and the light that reaches the place in alpha.

Each surface takes about 11 MB of graphics memory, so name only what a chapter shows. `Art/recipes.cs` pours and packs the surfaces that some chapter names with `Matter.Pack("slate")`, and nothing else.

## Look at one

```sh
MAD_SURFACES=slate dotnet run samples/Madness/Art/recipes.cs    # only if the game does not use it yet, then prepare and `recipes.cs -- packs`. look.sh does all three
MAD_STAGE=show:slate mantis capture --project samples/Madness --tick 60 --quality cinematic --out slate.png    # clean, used, frozen and wet, with the real light
dotnet run samples/Madness/Art/foundry/foundry.cs -- look slate.png slate                                       # the bare pictures in seconds, without the engine
```

## Grow another

Add a `Recipe` to the file it belongs to: its name, metres, pixels, and a function that fills height in metres, roughness and linear color. Then add its name to `Matter.cs` and to `Art/recipes/foundry.json`. `Art/recipes.cs` pours what is missing or older than its recipe.

1. Work in real sizes. A thread of canvas is a millimetre, a pore of skin a tenth of one.
2. Let color follow from height: dirt in hollows (`Hollow`), wear on crests (`Crest`).
3. Leave out what one would recognize a second time, such as one large stain. The function adds that over many metres.
4. Look at all three columns of the picture: from close by, one tile, and four tiles from afar.
