using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class BakedLightTests
{
    private static readonly Mesh Cube = Paint(new(.8f));

    private static Mesh Paint(Vector3 color, Vector3 emissive = default) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(color, 1), 0, .8f, emissive) };

    private static Batch Box(Vector3 low, Vector3 high, Mesh? mesh = null) =>
        new(mesh ?? Cube, [new(Matrix4x4.CreateScale(high - low) * Matrix4x4.CreateTranslation((low + high) / 2), Vector4.One)]);

    // A closed room from x=0 to 4 with a red wall at x=4, next to an open sunny floor at x<0.
    private static List<Batch> Room(float wall = .3f, bool door = false)
    {
        List<Batch> batches =
        [
            Box(new(-6, -.5f, -3), new(4 + wall, 0, 3)),
            Box(new(-wall, 2.5f, -2 - wall), new(4 + wall, 2.5f + wall, 2 + wall)),
            Box(new(4, 0, -2), new(4 + wall, 2.5f, 2), Paint(new(.9f, .05f, .05f))),
            Box(new(-wall, 0, -2 - wall), new(4 + wall, 2.5f, -2)),
            Box(new(-wall, 0, 2), new(4 + wall, 2.5f, 2 + wall))
        ];
        if (door)
        {
            batches.Add(Box(new(-wall, 0, -2), new(0, 2.5f, -.75f)));
            batches.Add(Box(new(-wall, 0, .75f), new(0, 2.5f, 2)));
        }
        else batches.Add(Box(new(-wall, 0, -2), new(0, 2.5f, 2)));
        return batches;
    }

    private static readonly Vector3 LowSun = Vector3.Normalize(new(-1, .45f, 0));

    private static LightBake Describe(IEnumerable<Batch> batches, int samples = 64, bool probes = true, Vector3? sun = null, float density = 4) =>
        new LightBake("room")
        {
            Sun = sun ?? LowSun, Samples = samples, TexelsPerMeter = density, ProbeSpacing = 1,
            ProbeVolume = probes ? new(new(-2.5f, .4f, -1.5f), new(3.5f, 2.4f, 1.5f)) : null
        }.Add(batches);

    private static byte[] Bytes(BakedLight light)
    {
        var stream = new MemoryStream();
        light.Save(stream);
        return stream.ToArray();
    }

    // Irradiance over pi at a world point of an instance, sampled like lit.frag.
    private static Vector3 Surface(BakedLight light, Batch batch, Vector3 point, Vector3 normal)
    {
        var applied = Assert.Single(light.Apply([batch]));
        Assert.NotNull(applied.Lightmap);
        var model = applied.Instances[0].Model;
        var indices = applied.Mesh.Indices;
        for (int t = 0; t < indices.Length; t += 3)
        {
            Vector3 At(int k) => Vector3.Transform(applied.Mesh.Vertices[indices[t + k]].Position, model);
            Vector3 a = At(0), e1 = At(1) - a, e2 = At(2) - a, n = Vector3.Normalize(Vector3.Cross(e1, e2)), d = point - a;
            if (MathF.Abs(Vector3.Dot(n, normal)) < .99f || MathF.Abs(Vector3.Dot(n, d)) > .01f) continue;
            float d11 = e1.LengthSquared(), d12 = Vector3.Dot(e1, e2), d22 = e2.LengthSquared(), p1 = Vector3.Dot(d, e1), p2 = Vector3.Dot(d, e2);
            float det = d11 * d22 - d12 * d12, u = (d22 * p1 - d12 * p2) / det, v = (d11 * p2 - d12 * p1) / det;
            if (u < -1e-3f || v < -1e-3f || u + v > 1.001f) continue;
            var c = applied.Lightmap.Coordinates;
            var uv = c[indices[t]] * (1 - u - v) + c[indices[t + 1]] * u + c[indices[t + 2]] * v;
            int chart = (int)(applied.Lightmap.Charts[0].X + MathF.Round(uv.Z));
            Vector4 rect = Texel(light, chart % light.Width, light.TableRow + chart / light.Width);
            var p = new Vector2(rect.X, rect.Y) + new Vector2(uv.X, uv.Y) * new Vector2(rect.Z - 1, rect.W - 1);
            int x = (int)p.X, y = (int)p.Y;
            var value = Vector4.Lerp(Vector4.Lerp(Texel(light, x, y), Texel(light, x + 1, y), p.X - x),
                Vector4.Lerp(Texel(light, x, y + 1), Texel(light, x + 1, y + 1), p.X - x), p.Y - y);
            return new(value.X, value.Y, value.Z);
        }
        throw new InvalidOperationException("The point is not on this batch.");
    }

    private static Vector4 Texel(BakedLight light, int x, int y)
    {
        var p = light.Pixels.AsSpan((y * light.Width + x) * 4, 4);
        return new((float)p[0], (float)p[1], (float)p[2], (float)p[3]);
    }

    private static float Sum(Vector3 v) => v.X + v.Y + v.Z;

    [Fact]
    public void AnOpenFloorReadsTheConstantSkyAndNothingElse()
    {
        var floor = Box(new(-4, -1, -4), new(4, 0, 4));
        var (light, _) = LightBaker.Bake(Describe([floor], probes: false));
        foreach (var x in new[] { -4f, -1.3f, 0, 3.99f })
        {
            var c = Surface(light, floor, new(x, 0, x / 2), Vector3.UnitY);
            Assert.InRange(c.X, .119f, .121f);
            Assert.Equal(c.X, c.Z, 3);
        }
    }

    [Fact]
    public void ChangingAWideLampInvalidatesTheProbesNearItsEnds()
    {
        // Only one end of the lamp reaches the floor. Its center is ten units away.
        var floor = Box(new(9, -.5f, -1), new(11, 0, 1));
        var lamp = LocalLight.Area(new(0, 1, 0), new(20), 3, -Vector3.UnitY, 40, 2);
        var at = new Vector3(10, .5f, 0);
        var cache = new LightBakeCache();
        foreach (LocalLight[] lamps in new LocalLight[][] { [], [lamp], [lamp with { Intensity = new(6) }], [] })
        {
            var bake = new LightBake("wide") { LocalLights = lamps, Samples = 64, ProbeVolume = new(at, at) }.Add(floor, false);
            var (light, report) = LightBaker.Bake(bake, cache);
            Assert.Equal(1, report.BlocksBaked);
            Assert.Equal(Bytes(LightBaker.Bake(bake).Light), Bytes(light));
            using var stream = new MemoryStream();
            cache.Save(stream);
            stream.Position = 0;
            cache = LightBakeCache.Load(stream);
            Assert.Equal(0, LightBaker.Bake(bake, cache).Report.BlocksBaked);
        }
    }

    [Fact]
    public void ARedWallTintsTheFloorNextToIt()
    {
        var wall = Box(new(2, 0, -4), new(2.5f, 3, 4), Paint(new(.9f, .05f, .05f)));
        var floor = Box(new(-6, -1, -4), new(2, 0, 4));
        var (light, _) = LightBaker.Bake(Describe([floor, wall], probes: false));
        var near = Surface(light, floor, new(1.5f, 0, 0), Vector3.UnitY);
        var far = Surface(light, floor, new(-5.5f, 0, 0), Vector3.UnitY);
        Assert.True(near.X > 1.6f * near.Z, $"near {near}");
        Assert.True(far.X < 1.25f * far.Z, $"far {far}");
    }

    [Fact]
    public void AClosedRoomStaysDark()
    {
        var room = Room();
        var (light, report) = LightBaker.Bake(Describe(room));
        var outside = Surface(light, room[0], new(-2, 0, 0), Vector3.UnitY);
        Assert.True(Sum(outside) > .3f, $"outside {outside}");
        // Right up to the wall that carries full sun on its other side.
        foreach (var x in new[] { .02f, .25f, 1, 2, 3.98f })
        {
            var inside = Surface(light, room[0], new(x, 0, 0), Vector3.UnitY);
            Assert.True(Sum(inside) < .004f, $"floor at {x}: {inside}");
        }
        for (int i = 0; i < report.Probes; i++)
        {
            var p = light.Grid.Position(i);
            int column = i % (light.Width / LightBaker.ProbeWidth) * LightBaker.ProbeWidth, row = light.ProbeRow + i / (light.Width / LightBaker.ProbeWidth) * LightBaker.ProbeHeight;
            float c = Texel(light, column, row).X;
            if (p.X > 0) Assert.True(c < .002f, $"probe {p}: {c}");
            else if (p.X < -.4f) Assert.True(c > .03f, $"probe {p}: {c}");
        }
    }

    [Fact]
    public void LampsBounceWithTheirLayersFalloffAndArea()
    {
        var room = Room();
        float Bounced(params LocalLight[] lamps)
        {
            var bake = new LightBake("room") { Sun = LowSun, Samples = 64, TexelsPerMeter = 4, LocalLights = lamps }.Add(room);
            return Sum(Surface(LightBaker.Bake(bake).Item1, room[0], new(1, 0, 0), Vector3.UnitY));
        }
        // Below the ceiling, far enough from the walls to be more than one unit away.
        var lamp = LocalLight.Point(new(2, 1.25f, 0), new(3), 8);
        var panel = LocalLight.Area(lamp.Position, lamp.Intensity, lamp.Range, Vector3.UnitX, .2f, .2f);
        float dark = Bounced(), lit = Bounced(lamp), away = Bounced(panel with { Direction = -Vector3.UnitY, Up = Vector3.UnitZ });
        Assert.True(lit > dark + .05f, $"{dark} {lit}");
        Assert.Equal(dark, Bounced(lamp with { Layers = 2 }));
        Assert.True(Bounced(lamp with { Falloff = 0 }) > 1.2f * lit);
        Assert.InRange(Bounced(panel), dark + .01f, .9f * lit);
        Assert.InRange(away, dark + .01f, .9f * lit);
    }

    [Fact]
    public void SunThroughADoorBringsTheRoomsColorBack()
    {
        var room = Room(door: true);
        var (light, _) = LightBaker.Bake(Describe(room, samples: 256));
        // The sun reaches the red wall, which then lights the ceiling side of the room.
        var ceiling = Surface(light, room[1], new(3.2f, 2.5f, 0), -Vector3.UnitY);
        Assert.True(ceiling.X > 1.3f * ceiling.Z && ceiling.X > .01f, $"ceiling {ceiling}");
    }

    [Fact]
    public void SplitFloorsMeetWithoutASeam()
    {
        var room = Room(door: true);
        room.RemoveAt(0);
        Batch left = Box(new(-6, -.5f, -3), new(1.37f, 0, 3)), right = Box(new(1.37f, -.5f, -3), new(4.3f, 0, 3));
        room.AddRange([left, right]);
        var (light, _) = LightBaker.Bake(Describe(room, samples: 512, probes: false));
        for (float z = -1.75f; z <= 1.75f; z += .5f)
        {
            float a = Sum(Surface(light, left, new(1.37f, 0, z), Vector3.UnitY)), b = Sum(Surface(light, right, new(1.37f, 0, z), Vector3.UnitY));
            Assert.True(MathF.Abs(a - b) < .08f * (a + b) / 2 + .002f, $"z {z}: {a} and {b}");
        }
    }

    [Fact]
    public void ThreadCountAndOrderDoNotChangeTheFile()
    {
        var room = Room(door: true);
        var first = Bytes(LightBaker.Bake(Describe(room, 16), threads: 1).Light);
        room.Reverse();
        Assert.Equal(first, Bytes(LightBaker.Bake(Describe(room, 16), threads: 3).Light));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(5)]
    public void AOneOffBakeMatchesBothCachePaths(int inside)
    {
        // With no blockers, with several rings of hidden probes, and with no visible probe.
        var bake = new LightBake("grid")
        {
            Samples = 17, ProbeSpacing = 1, ProbeVolume = new(new(-2), new(2))
        };
        if (inside > 0) bake.Add(Box(new(-inside * .5f), new(inside * .5f)), lightmap: false);
        var (once, report) = LightBaker.Bake(bake, threads: 1);
        Assert.Equal(inside * inside * inside, report.InvalidProbes);
        Assert.Equal(125, report.BlocksBaked);
        // The fragment shader addresses tiles by shift and mask and only reads
        // the validity flag for a zero mean distance, even on a tile border.
        int columns = once.Width / LightBaker.ProbeWidth, hidden = 0;
        Assert.True(int.IsPow2(columns));
        for (int i = 0; i < report.Probes; i++)
        {
            int x = i % columns * LightBaker.ProbeWidth, y = once.ProbeRow + i / columns * LightBaker.ProbeHeight;
            if (Texel(once, x + 3, y).X >= .5f) continue;
            hidden++;
            for (int dy = 1; dy < LightBaker.ProbeHeight; dy++)
                for (int dx = 0; dx < LightBaker.ProbeWidth; dx++)
                    Assert.Equal(0f, Texel(once, x + dx, y + dy).X);
        }
        Assert.Equal(report.InvalidProbes, hidden);
        var cache = new LightBakeCache();
        var (first, _) = LightBaker.Bake(bake, cache, threads: 3);
        var (second, reused) = LightBaker.Bake(bake, cache, threads: 2);
        Assert.Equal(0, reused.BlocksBaked);
        Assert.Equal(Bytes(once), Bytes(first));
        Assert.Equal(Bytes(once), Bytes(second));
    }

    [Theory]
    [InlineData("add")]
    [InlineData("move")]
    [InlineData("remove")]
    [InlineData("paint")]
    [InlineData("lamp")]
    public void ARebakeOfAnEditMatchesAFullBake(string edit)
    {
        // The edit happens far from a second closed room, whose blocks must survive.
        var scene = Room(door: true);
        scene.AddRange(Room().Select(b => b with
        {
            Instances = [new(b.Instances[0].Model * Matrix4x4.CreateTranslation(0, 0, 20), Vector4.One)]
        }));
        var crate = Box(new(1, 0, -1), new(2, 1, 0), Paint(new(.1f, .2f, .9f)));
        List<LocalLight> lamps = [];
        if (edit != "add") scene.Add(crate);
        var cache = new LightBakeCache();
        LightBaker.Bake(Make(), cache);
        // The cache also survives a trip through a file.
        var stream = new MemoryStream();
        cache.Save(stream);
        stream.Position = 0;
        cache = LightBakeCache.Load(stream);

        var unchanged = LightBaker.Bake(Make(), cache).Report;
        Assert.Equal(0, unchanged.BlocksBaked);
        switch (edit)
        {
            case "add": scene.Add(crate); break;
            case "move": scene[^1] = Box(new(2, 0, -1), new(3, 1, 0), crate.Mesh); break;
            case "remove": scene.Remove(crate); break;
            case "paint": scene[^1] = crate with { Mesh = Paint(new(.9f, .8f, .1f)) }; break;
            case "lamp": lamps.Add(LocalLight.Point(new(2, 2, 0), new(2, 1, .5f), 3)); break;
        }
        var (partial, report) = LightBaker.Bake(Make(), cache);
        var (full, _) = LightBaker.Bake(Make());
        Assert.InRange(report.BlocksBaked, 1, report.Blocks * 3 / 4);
        Assert.Equal(Bytes(full), Bytes(partial));

        LightBake Make() => new LightBake("two-rooms")
        {
            Sun = LowSun, Samples = 16, TexelsPerMeter = 3, LocalLights = lamps, ProbeSpacing = 2,
            ProbeVolume = new(new(.5f, .5f, -1.5f), new(3.5f, 2, 21.5f))
        }.Add(scene);
    }

    [Fact]
    public void AMovedOrUnknownObjectFallsBackToProbes()
    {
        var room = Room();
        var (light, _) = LightBaker.Bake(Describe(room, 16));
        var all = light.Apply(room, out int missing);
        Assert.Equal(0, missing);
        Assert.All(all, b => Assert.NotNull(b.Lightmap));
        // The last bits of a transform may differ on another machine.
        var drift = room[2] with { Instances = [new(room[2].Instances[0].Model * Matrix4x4.CreateTranslation(1e-5f, 0, -1e-5f), Vector4.One)] };
        Assert.NotNull(Assert.Single(light.Apply([drift], out missing)).Lightmap);
        Assert.Equal(0, missing);
        var moved = Box(new(9, 0, 0), new(10, 1, 1));
        Assert.Null(Assert.Single(light.Apply([moved], out missing)).Lightmap);
        Assert.Equal(1, missing);
        // One batch can hold both kinds.
        var mixed = new Batch(Cube, [room[0].Instances[0], moved.Instances[0]]);
        var charts = Assert.Single(light.Apply([mixed], out missing)).Lightmap!.Charts;
        Assert.True(charts[0].X >= 0 && charts[1].X == -1 && missing == 1);
    }

    [Fact]
    public void ClustersKeepEachInstancesOwnChart()
    {
        var tiles = new Batch(Cube, [.. Enumerable.Range(0, 40).Select(i =>
            new Instance(Matrix4x4.CreateTranslation(i * 7 % 40 * 1.5f, 0, 0), Vector4.One))]);
        var (light, _) = LightBaker.Bake(Describe([tiles], 16, probes: false, density: 1));
        var lit = Assert.Single(light.Apply([tiles]));
        var expected = lit.Instances.Zip(lit.Lightmap!.Charts).ToDictionary(p => p.First.Model.Translation.X, p => p.Second);
        Assert.Equal(40, expected.Values.Distinct().Count());
        var scene = new Scene { ViewProjection = Matrix4x4.CreateOrthographic(200, 200, -100, 100), Lighting = new Lighting() };
        var data = lit.Instances.Select(i => new Vector4(i.Model.Translation, 1)).ToArray();
        new StaticGeometry([lit with { Data = data }], 8).AppendVisible(scene);
        Assert.True(scene.Batches.Count > 1);
        Assert.Equal(40, scene.Batches.Sum(b => b.Instances.Length));
        foreach (var batch in scene.Batches)
            for (int i = 0; i < batch.Instances.Length; i++)
            {
                Assert.Equal(expected[batch.Instances[i].Model.Translation.X], batch.Lightmap!.Charts[i]);
                Assert.Equal(new Vector4(batch.Instances[i].Model.Translation, 1), batch.Data![i]);
            }
    }

    [Fact]
    public void SurfacesPreparedByAnOlderSdkAskForPreparation()
    {
        var (light, _) = LightBaker.Bake(Describe(Room(), 16, probes: false));
        const string wgsl = "@fragment fn main() {}";
        Scene With(string program) => new()
        {
            Lighting = new Lighting(), BakedLight = light,
            Batches = { new Batch(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
            {
                Shading = new SurfaceShader("old", [], [], program, "void main() {}").CreateMaterial(Cube.Material!.Value)
            }, [new(Matrix4x4.Identity, Vector4.One)]) }
        };
        RenderGraph.ForScene(With("var<private> bakedLight: f32; " + wgsl));
        Assert.Contains("mantis prepare", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(With(wgsl))).Message);
    }

    [Fact]
    public void FilesRoundTripAndRejectDamage()
    {
        var room = Room();
        var (light, report) = LightBaker.Bake(Describe(room, 16));
        var bytes = Bytes(light);
        var loaded = BakedLight.Load(new MemoryStream(bytes));
        Assert.Equal(bytes, Bytes(loaded));
        Assert.Equal(report.InputHash, loaded.InputHash);
        Assert.Equal(report.InputHash, LightBaker.InputHash(Describe(room, 16)));
        Assert.NotEqual(report.InputHash, LightBaker.InputHash(Describe(room[1..], 16)));
        Assert.All(loaded.Apply(room), b => Assert.NotNull(b.Lightmap));
        bytes[bytes.Length / 2] ^= 1;
        Assert.Throws<InvalidDataException>(() => BakedLight.Load(new MemoryStream(bytes)));
        Assert.Throws<InvalidDataException>(() => BakedLight.Load(new MemoryStream(bytes[..^8])));
        Assert.Empty(LightBakeCache.Load(new MemoryStream([1, 2, 3])).Blocks);
    }

    [Fact]
    public void ChartsCoverEveryTriangleOnceWithoutOverlap()
    {
        // A closed ring of 48 slabs bends all the way round, so it needs several charts.
        List<Vertex> vertices = [];
        List<uint> indices = [];
        for (int i = 0; i <= 48; i++)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / 48);
            foreach (float y in new[] { 0f, 1f }) vertices.Add(new(new(c, y, s), new(c, 0, s), Vector4.One, default));
            if (i < 48) { uint n = (uint)(2 * i); indices.AddRange([n, n + 1, n + 2, n + 2, n + 1, n + 3]); }
        }
        var charts = LightCharts.Unwrap([.. vertices], [.. indices]);
        Assert.InRange(charts.Charts.Length, 3, 12);
        Assert.Equal(Enumerable.Range(0, indices.Count / 3), charts.Charts.SelectMany(c => c.Triangles).Order());
        for (int c = 0; c < charts.Charts.Length; c++)
            foreach (int t in charts.Charts[c].Triangles)
                for (int k = 0; k < 3; k++)
                {
                    uint v = charts.Shared ? indices[3 * t + k] : charts.Indices[3 * t + k];
                    Assert.Equal(c, (int)charts.Coordinates[v].Z);
                    Assert.Equal(vertices[(int)indices[3 * t + k]].Position, vertices[charts.Shared ? (int)v : charts.Remap[v]].Position);
                }
        Assert.Equal(6, LightCharts.Unwrap(Geometry.Cube.Vertices, Geometry.Cube.Indices).Charts.Length);
        Assert.True(LightCharts.Unwrap(Geometry.Cube.Vertices, Geometry.Cube.Indices).Shared);
    }
}
