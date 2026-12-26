using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class RainMapTests
{
    private static readonly Weather Wet = new() { Rain = 1, Wetness = 1 };

    private static Batch Box(Vector3 center, Vector3 size, float turn = 0) => new(Geometry.Cube,
        [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(center), Vector4.One)]);

    private static Batch Ground => Box(new(0, -.5f, 0), new(400, 1, 400));

    private static Scene World(Weather weather, Vector3 eye, params Batch[] batches)
    {
        var scene = new Scene
        {
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, 1), new(0, 1, 0, 1), default, default), Weather = weather
        };
        scene.Batches.AddRange(batches);
        return scene;
    }

    private static Weather Cover(RainMap map, Weather weather, params Batch[] casters)
    {
        map.Update(weather, new(0, 1.7f, 0), casters);
        return weather with { Map = map };
    }

    // Distance into a turned rectangle, negative outside.
    private static float Inside(Vector2 at, Vector3 center, Vector3 size, float turn)
    {
        var local = Vector2.Transform(at - new Vector2(center.X, center.Z), Matrix3x2.CreateRotation(turn));
        return MathF.Min(size.X / 2 - MathF.Abs(local.X), size.Z / 2 - MathF.Abs(local.Y));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4.5f, 0)]
    [InlineData(-3, 6)]
    public void ATurnedRoofSheltersExactlyWhatItCovers(float windX, float windZ)
    {
        var (center, size, turn) = (new Vector3(3, 3, -2), new Vector3(6, .1f, 4), .6f);
        var weather = Cover(new RainMap(512), new Weather { Rain = 1, Snow = 1, Wind = new(windX, windZ) },
            Ground, Box(center, size, turn));
        for (int kind = 0; kind < 2; kind++)
        {
            var falling = weather with { Rain = 1 - kind, Snow = kind };
            var slant = RainMap.Snap(new Vector2(windX, windZ) / falling.FallSpeed);
            int dry = 0;
            for (float x = -12; x < 14; x += .17f)
                for (float z = -13; z < 13; z += .17f)
                {
                    // The path passes the top or the bottom of the slab. Skip what only its side stops.
                    float top = Inside(new Vector2(x, z) - slant * 3.05f, center, size, turn);
                    float bottom = Inside(new Vector2(x, z) - slant * 2.95f, center, size, turn);
                    float cover = falling.Cover(new(x, 0, z));
                    if (MathF.Min(top, bottom) > .19f) { Assert.Equal(1, cover); dry++; }
                    if (MathF.Max(top, bottom) < -.19f) Assert.Equal(0, cover);
                }
            Assert.InRange(dry, 400, 900);
        }
        // Above the roof it rains.
        Assert.Equal(0, weather.Cover(new(3, 3.05f, -2)));
        Assert.Equal(1, new Weather { Rain = 1, Shelters = [new(new(20, 3, 20), new(24, 4, 24))], Map = weather.Map }
            .Cover(new(22, 0, 22)));
    }

    [Theory]
    [InlineData(3, .02f, 0)]
    [InlineData(3, .3f, 0)]
    [InlineData(3, .5f, 0)]
    [InlineData(3, .5f, 4)]
    [InlineData(10, .5f, 4)]
    public void CoarseTerrainShadowsDoNotShelterTheGround(float amplitude, float error, float wind)
    {
        var hills = new TerrainNoise(7, 0, new TerrainLayer(40, amplitude, 4));
        var terrain = new Terrain(hills.Height, .5f, 1024);
        terrain.Stream(default, 40);
        using var ground = new TerrainGeometry(terrain) { ShadowError = error };
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateOrthographic(200, 200, -200, 200), Weather = new Weather { Rain = 1, Wind = new(wind, 0) },
            Lighting = new Lighting(Matrix4x4.CreateRotationX(MathF.PI / 2) * Matrix4x4.CreateOrthographic(200, 200, -200, 200), default, new(0, 1, 0, 1), default, default)
        };
        ground.AppendVisible(scene, 256, 256);
        Assert.Contains(scene.Batches, b => b.Passes == RenderPass.Shadow);
        // The coarse grids are really coarse.
        Assert.Equal(error > .1f, scene.Batches.Any(b => b.Passes == RenderPass.Shadow && b.Mesh.IndexCount < 32 * 32 * 6));
        var map = new RainMap(512, .125f);
        map.Update(scene, wait: true);
        for (float x = -25; x < 25; x += .37f)
            for (float z = -25; z < 25; z += .37f)
            {
                Assert.True(terrain.FindSurface(x, z, out float height, out var normal));
                Assert.Equal(0, map.Cover(Precipitation.Rain, new(x, height, z), normal));
            }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4.5f)]
    public void DropsLandWhereCoverBegins(float wind)
    {
        var map = new RainMap(512);
        Assert.False(map.Land(Precipitation.Rain, default, out _));
        var weather = Cover(map, Wet with { Wind = new(wind, 0) }, Ground, Box(new(3, 3, -2), new(6, .2f, 4), .6f));
        float slant = RainMap.Snap(new Vector2(wind, 0) / Weather.RainSpeed).X;
        int roof = 0;
        for (float x = -12; x < 14; x += .23f)
            for (float z = -13; z < 13; z += .23f)
            {
                var from = new Vector3(x, 8, z);
                Assert.True(map.Land(Precipitation.Rain, from, out var at));
                // It moved along the drop's path, and lies on the ground or on the roof.
                Assert.Equal(x + slant * (8 - at.Y), at.X, 3);
                Assert.Equal(z, at.Z, 3);
                Assert.True(MathF.Abs(at.Y) < .001f || at.Y is > 2.89f and < 3.101f);
                // Cover blends four heights, and at least a quarter comes from the one that the drop hit.
                Assert.InRange(map.Cover(Precipitation.Rain, at + new Vector3(0, .01f, 0), default), 0, .7501f);
                if (at.Y < 1) continue;
                roof++;
                // A point below the roof on the same path finds the same place.
                Assert.True(map.Land(Precipitation.Rain, new(x + slant * 7, 1, z), out var above));
                Assert.Equal(at.Y, above.Y, 3);
            }
        Assert.InRange(roof, 300, 700);
        Assert.False(map.Land(Precipitation.Rain, new(200, 1, 0), out _));
        Assert.False(map.Land(Precipitation.Snow, new(0, 1, 0), out _));
    }

    [Fact]
    public void AnArchwaySheltersItsPassageAndNothingElse()
    {
        // A vault of narrow stones along X between two piers.
        var stones = new List<Instance>();
        for (int i = 0; i < 12; i++)
        {
            float a = MathF.PI * (i + .5f) / 12;
            stones.Add(new(Matrix4x4.CreateScale(.3f, .56f, 3) * Matrix4x4.CreateRotationZ(a)
                * Matrix4x4.CreateTranslation(-2 * MathF.Cos(a), 2 + 2 * MathF.Sin(a), 0), Vector4.One));
        }
        var weather = Cover(new RainMap(256), Wet, Ground, new(Geometry.Cube, [.. stones]),
            Box(new(-2, 1, 0), new(.3f, 2, 3)), Box(new(2, 1, 0), new(.3f, 2, 3)));
        for (float x = -1.7f; x < 1.75f; x += .1f)
            for (float z = -1.3f; z < 1.35f; z += .1f)
            {
                Assert.Equal(1, weather.Cover(new(x, 0, z)));
                Assert.Equal(0, weather.Cover(new(x, 0, z < 0 ? z - 1.8f : z + 1.8f)));
            }
        // The top of the vault is wet, and so are the outer faces of the piers.
        Assert.Equal(0, weather.Cover(new(0, 4.15f, 0)));
        Assert.Equal(0, weather.Cover(new(2.45f, 1, 0), Vector3.UnitX));
        Assert.Equal(1, weather.Cover(new(1.85f, 1, 0), -Vector3.UnitX));
    }

    [Fact]
    public void AHoleInTheRoofLetsRainInAndTheRestOfTheRoomStaysDry()
    {
        var groups = new ResidentGroups();
        var resident = new ResidentScene();
        ResidentPart Roof(bool open)
        {
            var part = new ResidentPart();
            for (int x = 0; x < 8; x++)
                for (int z = 0; z < 8; z++)
                    if (!open || x is not (3 or 4) || z is not (3 or 4))
                        part.In(resident).Add(Box(new(x - 3.5f, 3, z - 3.5f), new(1, .2f, 1)) with { ShadowMotion = ShadowVertexMotion.Fixed });
            return part;
        }
        int roof = groups.Add(Roof(false));
        var map = new RainMap(512);
        Weather Frame()
        {
            var scene = World(Wet, new(0, 1.7f, 0), Ground);
            groups.Update(scene, wait: true);
            resident.AppendTo(scene);
            map.Update(scene, wait: true);
            return scene.Weather!;
        }
        var weather = Frame();
        for (float x = -3.8f; x < 3.9f; x += .1f)
            for (float z = -3.8f; z < 3.9f; z += .1f) Assert.Equal(1, weather.Cover(new(x, 0, z)));
        Assert.Equal(0, weather.Cover(new(4.2f, 0, 0)));
        long before = map.DrawnTiles;
        Frame();
        Assert.Equal(before, map.DrawnTiles);

        groups.Replace(roof, Roof(true));
        weather = Frame();
        for (float x = -3.8f; x < 3.9f; x += .1f)
            for (float z = -3.8f; z < 3.9f; z += .1f)
            {
                float inside = 1 - MathF.Max(MathF.Abs(x), MathF.Abs(z));
                float cover = weather.Cover(new(x, 0, z));
                if (inside > .19f) Assert.Equal(0, cover);
                if (inside < -.19f) Assert.Equal(1, cover);
            }
        // Only the squares over the roof draw again, not the 256 of the whole map.
        Assert.InRange(map.DrawnTiles - before, 1, 16);
    }

    [Fact]
    public void SixtyRoofsShelterAtOnce()
    {
        var roofs = Enumerable.Range(0, 60).Select(i =>
            (Center: new Vector3(i % 10 * 11 - 50, 3 + i % 4, i / 10 * 11 - 27), Turn: i * .37f)).ToArray();
        var size = new Vector3(7, .2f, 5);
        var weather = Cover(new RainMap(), Wet, [Ground, .. roofs.Select(r => Box(r.Center, size, r.Turn))]);
        foreach (var (center, turn) in roofs)
            for (float x = -5; x < 5; x += .23f)
                for (float z = -5; z < 5; z += .23f)
                {
                    var at = new Vector2(center.X + x, center.Z + z);
                    float inside = Inside(at, center, size, turn);
                    if (inside > .19f) Assert.Equal(1, weather.Cover(new(at.X, 0, at.Y)));
                    if (inside < -.19f && roofs.All(r => Inside(at, r.Center, size, r.Turn) < -.19f))
                        Assert.Equal(0, weather.Cover(new(at.X, 0, at.Y)));
                }
    }

    [Fact]
    public void SlopesAndWallsDoNotShelterThemselves()
    {
        for (float pitch = -1.2f; pitch <= 1.21f; pitch += .2f)
        {
            var turn = Matrix4x4.CreateRotationZ(pitch) * Matrix4x4.CreateRotationY(.4f);
            var weather = Cover(new RainMap(256), Wet, Ground,
                new Batch(Geometry.Cube, [new(Matrix4x4.CreateScale(6, .2f, 6) * turn * Matrix4x4.CreateTranslation(0, 4, 0), Vector4.One)]));
            var up = Vector3.TransformNormal(Vector3.UnitY, turn);
            for (float x = -1.9f; x < 2; x += .1f)
                for (float z = -2.5f; z < 2.6f; z += .3f)
                {
                    Assert.Equal(0, weather.Cover(Vector3.Transform(new(x, .1f, z), turn) + new Vector3(0, 4, 0), up));
                    Assert.Equal(1, weather.Cover(Vector3.Transform(new(x, -.1f, z), turn) + new Vector3(0, 4, 0), -up));
                }
        }
        // Wind drives rain onto one side of a wall and keeps the other dry.
        var wall = Cover(new RainMap(256), Wet with { Wind = new(4.5f, 0) }, Ground, Box(new(0, 2, 0), new(.4f, 4, 8)));
        Assert.Equal(0, wall.Cover(new(-.2f, 1, 0), -Vector3.UnitX));
        Assert.Equal(1, wall.Cover(new(.2f, 1, 0), Vector3.UnitX));
        Assert.Equal(1, wall.Cover(new(1.5f, 0, 0)));
        Assert.Equal(0, wall.Cover(new(2.6f, 0, 0)));
    }

    [Fact]
    public void AMapThatFollowedTheEyeEqualsOneDrawnFromNothing()
    {
        var random = new Random(5);
        var boxes = Enumerable.Range(0, 200).Select(_ => Box(new(random.NextSingle() * 120 - 60, random.NextSingle() * 6,
            random.NextSingle() * 120 - 60), new(1 + 5 * random.NextSingle(), .3f, 1 + 5 * random.NextSingle()), random.NextSingle() * 6)).ToList();
        var followed = new RainMap(256, .25f);
        var weather = Wet with { SnowCover = 1 };
        var eye = Vector3.Zero;
        for (int step = 0; step < 60; step++)
        {
            eye += new Vector3(random.NextSingle() * 6 - 2, 0, random.NextSingle() * 6 - 3);
            if (step % 3 == 0) boxes[random.Next(boxes.Count)] = Box(eye with { Y = 3 }, new(4, .2f, 3), step);
            if (step % 7 == 0) boxes.RemoveAt(random.Next(boxes.Count));
            if (step % 20 == 19) weather = weather with { Wind = new(step / 20f, 1) };
            // The same content in new arrays, as a game that lists its scene again each frame.
            var scene = World(weather, eye, [.. boxes.Select(b => b with { Instances = [.. b.Instances] })]);
            followed.Update(scene, wait: step % 2 == 0);
            if (step % 5 != 0) continue;
            followed.Update(scene, wait: true);
            var fresh = new RainMap(256, .25f);
            fresh.Update(scene, wait: true);
            for (int i = 0; i < 2; i++)
            {
                Assert.Equal((fresh.Layers[i].X, fresh.Layers[i].Z, fresh.Layers[i].Slant),
                    (followed.Layers[i].X, followed.Layers[i].Z, followed.Layers[i].Slant));
                Assert.True(fresh.Layers[i].Heights.AsSpan().SequenceEqual(followed.Layers[i].Heights), $"step {step}, layer {i}");
            }
        }
    }

    [Fact]
    public void AChangeShowsWhenItsRedrawIsDone()
    {
        var map = new RainMap(256);
        var eye = new Vector3(0, 1.7f, 0);
        // The first frame has nothing older to show, so it draws at once.
        var scene = World(Wet, eye, Ground);
        map.Update(scene, wait: false);
        Assert.False(map.Pending);
        Assert.Equal(0, scene.Weather!.Cover(default));
        var roof = Box(new(0, 3, 0), new(4, .2f, 4));
        scene = World(Wet, eye, Ground, roof);
        map.Update(scene, wait: false);
        Assert.True(map.Pending);
        Assert.Equal(0, scene.Weather!.Cover(default));
        Assert.True(SpinWait.SpinUntil(() =>
        {
            map.Update(scene, wait: false);
            return !map.Pending;
        }, TimeSpan.FromSeconds(30)));
        Assert.Equal(1, scene.Weather!.Cover(default));
        // Waiting overtakes a redraw that is under way.
        map.Update(World(Wet, eye, Ground), wait: false);
        scene = World(Wet, eye, Ground, Box(new(5, 3, 0), new(4, .2f, 4)));
        map.Update(scene, wait: true);
        Assert.Equal(0, scene.Weather!.Cover(default));
        Assert.Equal(1, scene.Weather!.Cover(new(5, 0, 0)));
        // Far from the drawn heights, a frame does not wait for a worker either.
        scene = World(Wet, eye + new Vector3(300, 0, 0), Ground, Box(new(300, 3, 0), new(4, .2f, 4)));
        map.Update(scene, wait: false);
        Assert.Equal(1, scene.Weather!.Cover(new(300, 0, 0)));
        // Where rain only begins, no picture waits for the first heights, unless it grows before they are done.
        var begins = new RainMap(256);
        var faint = new Weather { Rain = .01f, Wetness = .02f };
        begins.Update(scene = World(faint, eye, Ground, roof), wait: false);
        Assert.True(begins.Pending);
        Assert.Equal(0, scene.Weather!.Cover(default));
        begins.Update(scene = World(Wet, eye, Ground, roof), wait: false);
        Assert.Equal(1, scene.Weather!.Cover(default));
        begins = new RainMap(256);
        begins.Update(scene = World(faint, eye, Ground, roof), wait: true);
        Assert.Equal(1, scene.Weather!.Cover(default));
        // Dry weather needs no map.
        long drawn = map.DrawnTiles;
        map.Update(World(new Weather(), eye, Ground), wait: true);
        Assert.Equal(drawn, map.DrawnTiles);
    }

    [Fact]
    public void AChangingSceneReusesTheMemoryOfARedraw()
    {
        var map = new RainMap();
        var weather = new Weather { Rain = 1 };
        var roof = Geometry.Cube;
        var casters = new List<Batch>();
        for (int i = 0; i < 400; i++)
            casters.Add(new(roof, [new(Matrix4x4.CreateTranslation(i % 20 * 3, 4, i / 20 * 3), Vector4.One)]));
        var moved = new Batch[20];
        for (int i = 0; i < moved.Length; i++)
            moved[i] = new(roof, [new(Matrix4x4.CreateTranslation(i, 6, 1), Vector4.One)]);
        for (int i = 0; i < 10; i++) Step(i);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 10; i < 20; i++) Step(i);
        long each = (GC.GetAllocatedBytesForCurrentThread() - before) / 10;
        Assert.True(each < 12_000, $"A redraw with one changed caster among 400 allocates {each} bytes.");

        void Step(int i)
        {
            casters[7] = moved[i];
            map.Update(weather, default, casters);
        }
    }

    [Fact]
    public void OnlySolidCastersOfTheNearestDetailShelter()
    {
        var center = new Vector3(0, 3, 0);
        var roof = Box(center, new(4, .2f, 4));
        float At(Batch batch, RainMap? map = null) => Cover(map ?? new RainMap(256), Wet, Ground, batch).Cover(default);
        Assert.Equal(1, At(roof));
        Assert.Equal(0, At(roof with { Passes = RenderPass.Color }));
        Assert.Equal(1, At(roof with { Passes = RenderPass.Color }, new RainMap(256) { Casters = _ => true }));
        Mesh With(Surface surface = Surface.Standard, SurfaceMaps? maps = null) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices)
            { Surface = surface, Maps = maps, Uv1 = maps == null ? null : new Vector2[Geometry.Cube.Vertices.Length] };
        Assert.Equal(0, At(roof with { Mesh = With(Surface.Foliage) }));
        Assert.Equal(0, At(roof with { Mesh = With(maps: new SurfaceMaps(Alpha: AlphaMode.Mask)) }));
        Assert.Equal(1, At(roof with { Mesh = With(maps: new SurfaceMaps()) }));
        Assert.Equal(0, At(new DynamicInstances(roof.Instances).Bind(Geometry.Cube), new RainMap(256) { Casters = _ => true }));

        // The far stand-in of a page is larger than the roof it stands for.
        var levels = new ResidentScene();
        levels.Add(roof, until: 50);
        levels.Add(Box(center, new(12, .2f, 12)), from: 50);
        var scene = World(Wet, new(0, 1.7f, 0), Ground);
        levels.AppendTo(scene);
        var map = new RainMap(256);
        map.Update(scene, wait: true);
        Assert.Equal(1, scene.Weather!.Cover(default));
        Assert.Equal(0, scene.Weather!.Cover(new(4, 0, 0)));

        // Moving the vertices of a mesh in place redraws it.
        var bent = new Mesh([.. Geometry.Cube.Vertices], Geometry.Cube.Indices);
        scene = World(Wet, new(0, 1.7f, 0), Ground, roof with { Mesh = bent });
        map.Update(scene, wait: true);
        for (int i = 0; i < bent.Vertices.Length; i++)
            bent.Vertices[i] = bent.Vertices[i] with { Position = bent.Vertices[i].Position + Vector3.UnitX };
        bent.MarkVerticesChanged();
        map.Update(scene, wait: true);
        Assert.Equal(0, scene.Weather!.Cover(default));
        Assert.Equal(1, scene.Weather!.Cover(new(4, 0, 0)));
    }

    [Fact]
    public void AGameCanAnswerWithItsOwnHeights()
    {
        bool open = false;
        int asked = 0;
        // A flat roof at three units over everything west of zero, with a hatch.
        var map = new RainMap(256)
        {
            Lookup = line =>
            {
                asked++;
                var at = line.At(3);
                bool hatch = open && MathF.Abs(at.X + 5) < 1 && MathF.Abs(at.Z) < 1;
                return at.X < 0 && !hatch ? 3 : float.NegativeInfinity;
            }
        };
        var weather = Cover(map, Wet with { Wind = new(4.5f, 0) });
        Assert.Equal(256 * 256, asked);
        Assert.Equal(1, weather.Cover(new(1.3f, 0, 0)));
        Assert.Equal(0, weather.Cover(new(1.7f, 0, 0)));
        Assert.Equal(1, weather.Cover(new(-3.5f, 0, 0)));
        open = true;
        map.Invalidate(new(new(-6, 2.9f, -1), new(-4, 3.1f, 1)));
        asked = 0;
        weather = Cover(map, Wet with { Wind = new(4.5f, 0) });
        Assert.InRange(asked, 1, 4 * 32 * 32);
        Assert.Equal(0, weather.Cover(new(-3.5f, 0, 0)));
        Assert.Equal(1, weather.Cover(new(-1.5f, 0, 0)));
    }

    [Fact]
    public void ShadersGetTheWindowAndSlantOfEachMap()
    {
        var map = new RainMap(512, .25f);
        var scene = World(new Weather { Rain = 1, Wind = new(90, 0), SteadyWind = new(4.5f, -2.25f) }, new(100, 2, -40), Ground);
        map.Update(scene, wait: true);
        var buffer = new WeatherBuffer();
        buffer.Update(scene);
        Assert.Same(map, buffer.Map);
        // The window starts on a square, half a map from the eye along the slant: (100 + 1) * 4 - 256, rounded to 32.
        Assert.Equal([160, -416, .5f, -.25f], buffer.Heights[..4]);
        Assert.Equal([0, 0, 0, 0, .25f, 512, 1, 0], buffer.Heights[4..]);
        scene.Weather = scene.Weather! with { Snow = 1 };
        map.Update(scene, wait: true);
        buffer.Update(scene);
        Assert.Equal(1, buffer.Heights[11]);
        Assert.InRange(new Vector2(buffer.Heights[6], buffer.Heights[7]).Length(), 3.5f, RainMap.MaxSlant + .05f);

        Assert.Throws<ArgumentOutOfRangeException>(() => new RainMap(300));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RainMap(512, 0));
        Assert.Throws<ArgumentException>(() => map.Invalidate(new(Vector3.One, Vector3.Zero)));
        // Gusts move the drops and leave the map alone.
        var storm = new WeatherTimeline(3, new WeatherKey(0) { Rain = 1, Wind = new(5, 0), Gusts = 1 }).Render(500);
        Assert.Equal(new Vector2(5, 0), storm.SteadyWind);
        Assert.NotEqual(storm.Wind, storm.SteadyWind);
    }
}
