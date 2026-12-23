# Baked indirect light

[Environment lighting](environment-lighting.md) · [Local lights](local-lights.md) · [Reflections](reflections.md) · [Materials](materials.md)

For rooms that change, see [live indirect light](live-light.md).

Sunlight that enters a room bounces off the floor and the walls and picks up their color. Mantis traces that light once on the CPU and stores it. Static surfaces read it from lightmaps. Characters, doors and props read it from a grid of probes. The sun, shadows and local lights stay dynamic, so only the bounce is stored.

## Describe the light

Override `LightBakes` in your [game](projects.md). List the static batches and the lights that do not change. Assign the result to the scene and draw the batches it returns.

```csharp
private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
private static readonly Batch[] Walls = BuildWalls();
private readonly Batch[] _lit = Files.BakedLight("courtyard")?.Apply(Walls) ?? Walls;

public override IEnumerable<LightBake> LightBakes()
{
    yield return new LightBake("courtyard")
    {
        Sun = SunDirection,
        Environment = Sky,
        ProbeVolume = new(new(-8, .3f, -6), new(8, 3, 6))   // Where characters go.
    }.Add(Walls);
}

public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
{
    var scene = new Scene
    {
        // Camera, lighting, sun shadows ...
        Environment = Sky,
        BakedLight = Files.BakedLight("courtyard")
    };
    scene.Batches.AddRange(_lit);
    AddCharacters(scene);                                    // They read the probes.
    return scene;
}
```

Then bake, and commit the file it writes.

```sh
mantis bake --project MyGame
```

The command calls `LightBakes` at tick 0 and writes `Assets/Baked/courtyard.mlight`. It needs no GPU and no manifest entry. The next build embeds the file, and exports ship it on the desktop and in the browser. Until the first bake `Files.BakedLight` returns null and the scene keeps its ordinary ambient light.

Use the same sun direction and environment for the bake and the scene. Only [PBR materials](materials.md) read baked light. Other surfaces draw as before.

## Choose the settings

| Property | Default | Meaning |
| --- | --- | --- |
| `Sun` | none | Unit direction to the sun. |
| `Environment` | constant ambient | The sky that lights the scene. Null uses the ambient light that a scene without an environment draws with. |
| `LocalLights` | none | Lamps that never change. Leave out lights that flicker, move or switch off. |
| `Texture` | white | The scene atlas, for materials that use packed regions. |
| `ProbeVolume` | none | World box that movable objects visit. |
| `ProbeSpacing` | 1.5 m | Largest distance between probes. Use at least two across a room. |
| `TexelsPerMeter` | 4 | Lightmap density. |
| `Samples` | 512 | Paths per texel and per probe. Lower it to 64 for a quick look. |
| `Bounces` | 4 | Surfaces each path can visit. |

`Add(batch, lightmap: false)` lets small or detailed props block and reflect light without a lightmap of their own. They read the probes. Cutouts, double-sided meshes, skinned meshes and meshes with a [vertex function](surface-shaders.md) always do. Batches that cast no shadow, water, smoke and skies take no part.

The bake reads the base color and emission of each material with their images. A project [surface function](surface-shaders.md) cannot run on the CPU. If one computes the color, pass its average linear value, such as `Add(batch, albedo: new(.5f, .2f, .1f))`.

## Rebake after an edit

`mantis bake` compares the scene with the stored file and skips a bake that is current. After an edit it traces only the parts whose rays pass near the change. The rest comes from a cache in `obj/mantis/light`. The result is byte for byte what a bake from nothing gives on the same machine. Two machines can round differently, so bake on one and commit the file.

- `--id NAME` bakes one description.
- `--check` writes nothing and returns 1 when light is missing or stale. Use it in CI.
- `--force` ignores the cache.

The JSON receipt lists `blocks` and `blocksTraced`, lightmap instances, probes, `invalidProbes` inside walls, the file size and the time. `mantis check` reports the state of the embedded files under `bakedLight`. MCP has the same operation as `bake`. A [game-owned host](game-loop.md) has no such command. Call `LightBaker.Bake` from its own tool and save the result with `BakedLight.Save`.

## Avoid leaks and seams

- Make walls at least one texel thick. That is 25 cm at the default density. Thinner walls need more texels per meter.
- Close the building. A roof that ends short of the wall lets sky in, as it would outdoors.
- Texels sit on the edges of each flat chart, so two boxes that meet in a floor sample the same points and show no seam.
- Texels hidden inside other geometry are dropped and filled from their neighbors. Where a surface passes under a wall from a dark room into the sun, the dark side wins.
- Each probe stores the distance to the surfaces around it. A figure ignores probes behind a wall.

## How it draws

`Apply` finds each static instance by shape and position, so the order of batches does not matter. An instance that moved or that the bake does not know reads the probes. The overload `Apply(batches, out int missing)` counts them. The returned batches work with [`StaticGeometry` and `ResidentScene`](visibility.md). Distant [reduced meshes](mesh-details.md) have no lightmap and read the probes.

Lightmaps store the light and its main direction, so [normal maps](surface-maps.md) still show in shade. Probes store direction for each color channel. Within half a cell outside `ProbeVolume` they keep full strength, then fade to the environment over the next half cell. Baked light replaces the diffuse part of the environment. Reflections still come from the environment and [reflection probes](reflections.md), dimmed where the bake is darker than the sky, so a closed room does not mirror it.

All of it shares one texture with the environment maps, eight bytes per pixel. A scene without `BakedLight` uses the same shader programs as before. A project with prepared surface functions must run `mantis prepare` once with this SDK before it can assign `Scene.BakedLight`. It gets an error that says so otherwise.

## Verify

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~BakedLight'
dotnet run tests/bake-agent-smoke.cs
dotnet run tests/baked-light-smoke.cs -- --out artifacts/baked-light
```

[`BakedLightTests`](../tests/Mantis.Tests/BakedLightTests.cs) compare the tracer with exact solutions and check leaks, seams and rebakes. The [command test](../tests/bake-agent-smoke.cs) edits a wall and rebakes through the CLI and MCP without a GPU. The [visual test](../tests/baked-light-smoke.cs) walks a figure from a sunny yard into a room with a red wall on the desktop and in the browser, then paints the wall blue.

## Limitations

- One `BakedLight` per scene. Bake the whole level into it.
- The light does not follow a moving sun, an opened door or a destroyed wall. [Live light](live-light.md) does. For a [day-night cycle](day-night.md#use-baked-light), `Scene.BakedLightTint` changes its brightness and color. The bounce stays where it was baked.
- [Camera views](camera-views.md) and transparent surfaces read the probes and lightmaps like the main view, but nothing is baked through glass. Leave windows out of the bake.
