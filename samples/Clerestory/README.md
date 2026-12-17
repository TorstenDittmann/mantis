# Clerestory

[Watch the film](https://stupid-cloud-0bf1.yeet.page/) · [Opening](https://stupid-cloud-0bf1.yeet.page/?tick=0) · [At the manuscript](https://stupid-cloud-0bf1.yeet.page/?tick=480&quality=review&profile=1) · [HDR pipeline](../../docs/hdr.md)

Take a 16-second camera trip down a vaulted library aisle. As the camera approaches the open manuscript, a two-stop exposure change reveals the colors in the rose window. The camera and exposure return to their starting positions at tick 960. There are no controls or external assets.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll`.

```sh
mantis run --project samples/Clerestory --verify --expect-complete --save clerestory.json
mantis inspect clerestory.json exposure --tick 480
mantis play --project samples/Clerestory
mantis sequence --project samples/Clerestory --tick 0 --until 960 --stride 240 --out artifacts/clerestory-frames
mantis export web --project samples/Clerestory --out artifacts/clerestory-web
```

The headless recording tracks camera position and exposure without building geometry. Compare the opening at +0.35 stops with tick 480 at −1.65 stops. Use `?tick=480` to pin a browser export.

## Light and materials

[Game.cs](Game.cs) sets the manual exposure on every frame. All world geometry uses physically based materials. The sun casts real shadows from the columns and arches. [Windows.cs](Windows.cs) generates the colored glass and lamp panes from a palette of linear radiances encoded into an emissive map. The material scales that map by 12 so bright colors can exceed 1 before tone mapping.

[Lighting.cs](Lighting.cs) paints the broad bands of refracted color and warm lamp pools into the floor's emissive texture. A transparent mesh carries the shafts, lamp halos and drifting dust. These are authored effects. The scene has one directional light.

[Manuscript.cs](Manuscript.cs) generates the illuminated initial, ruled margins and lines of ink on two curved pages. [Books.cs](Books.cs) and [Masonry.cs](Masonry.cs) assemble the library once, then reuse the same instance buffers throughout the loop.
