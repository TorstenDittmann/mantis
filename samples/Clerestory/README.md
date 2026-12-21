# Clerestory

[![The rose window and illuminated manuscript](../../docs/clerestory.jpg)](https://warm-sun-b5f8.yeet.page/clerestory-73ba5aa9/index.html)

[Watch the film](https://warm-sun-b5f8.yeet.page/clerestory-73ba5aa9/index.html) · [Opening](https://warm-sun-b5f8.yeet.page/clerestory-73ba5aa9/index.html?tick=0) · [At the manuscript](https://warm-sun-b5f8.yeet.page/clerestory-73ba5aa9/index.html?tick=480&quality=review&profile=1) · [HDR pipeline](../../docs/hdr.md)

Take a 16-second camera trip down a vaulted library aisle. As the camera approaches the open manuscript, a two-stop exposure change reveals the colors in the rose window. The camera and exposure return to their starting positions at tick 960. There are no controls or external assets.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Clerestory --verify --expect-complete --save clerestory.json
mantis inspect clerestory.json exposure --tick 480
mantis play --project samples/Clerestory
mantis sequence --project samples/Clerestory --tick 0 --until 960 --stride 240 --out artifacts/clerestory-frames
mantis export web --project samples/Clerestory --out artifacts/clerestory-web
```

The headless recording tracks camera position and exposure without building geometry. Compare the opening at +0.35 stops with tick 480 at −1.65 stops. Use `?tick=480` to pin a browser export.

## Rebuild the Sculta models

The twelve [Sculta-Pipe sources](Art/) ship with their [compiled meshes](Assets/). After installing the [pinned compiler](../../docs/sculta.md), run the following from the repository root to update a model.

```sh
dotnet run tools/sample_models.cs -- --project Clerestory --write
mantis check --project samples/Clerestory
mantis audit --project samples/Clerestory --tick 480
```

- At tick 0, compare the [gallery](Art/gallery.sculta), [cluster piers](Art/pier.sculta) and [vault](Art/vault.sculta). The [lancets](Art/lancet.sculta) sit in front of the side glazing.
- At tick 240 the nearest [writing desk](Art/readingTable.sculta) shows the ink wells, quills and [gilt bindings](Art/binding.sculta). The [shelf pilasters](Art/pilaster.sculta) and [lanterns](Art/lantern.sculta) repeat along the aisle.
- At tick 480, look for the [rose window](Art/tracery.sculta) repeated in miniature on the manuscript. The [lectern](Art/lectern.sculta) and [floor standards](Art/standard.sculta) sit on the inlaid [dais](Art/dais.sculta).

All models are original Mantis artwork under the repository’s [MIT license](../../LICENSE).

## Light and materials

[Game.cs](Game.cs) sets the manual exposure on every frame. All world geometry uses physically based materials. The sun casts real shadows from the columns and arches. [Windows.cs](Windows.cs) generates the colored glass and lamp panes from a palette of linear radiances encoded into an emissive map. The material scales that map by 12 so bright colors can exceed 1 before tone mapping.

The light that bounces off the walls, floor and shelves is [baked](../../docs/baked-light.md) from the sun and the two reading lamps. Run `mantis bake --project samples/Clerestory` after changing the set or those lights. It takes about five minutes on four cores.

[Lighting.cs](Lighting.cs) paints the broad bands of refracted color and warm lamp pools into the floor's emissive texture. A transparent mesh carries the shafts, lamp halos and drifting dust. These are authored effects. Four point lights supplement the sun. Two light the manuscript from the floor lamps, one lights the rose and one adds warm light over the tables.

[Manuscript.cs](Manuscript.cs) generates the illuminated initial, solar diagram, ruled margins and lines of ink on two curved pages. [Books.cs](Books.cs) and [Masonry.cs](Masonry.cs) assemble the library once, then reuse the same instance buffers throughout the loop.
