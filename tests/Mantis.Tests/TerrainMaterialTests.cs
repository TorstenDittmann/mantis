using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class TerrainMaterialTests
{
    private static readonly TerrainNoise Hills = new(281, 0, new TerrainLayer(70, 9, 4));
    private static readonly TerrainPath Road = TerrainPath.Follow(Hills.Height, [new(-90, 10), new(-30, -12), new(10, 14), new(90, -5)], 4, 3);

    [Fact]
    public void ARoadIsLevelAcrossTilesAndCharactersStayOnIt()
    {
        var terrain = new Terrain((x, z) => Road.Shape(x, z, Hills.Height(x, z)));
        terrain.Stream(default, 110);
        var points = Road.Points;
        for (int i = 4; i < points.Count - 4; i++)
        {
            // A meter to either side of the center, the ground is as high as the center line.
            var along = Vector3.Normalize((points[i + 1] - points[i - 1]) with { Y = 0 });
            var across = new Vector3(-along.Z, 0, along.X);
            float slope = MathF.Abs(points[i + 1].Y - points[i - 1].Y) / Vector3.Distance(points[i + 1], points[i - 1]);
            foreach (int side in new[] { -1, 0, 1 })
            {
                var p = points[i] + across * side;
                Assert.Equal(points[i].Y, terrain.Height(p.X, p.Z), .05f + slope);
                Assert.Equal(1, Road.Coverage(p.X, p.Z));
            }
            Assert.Equal(0, Road.Coverage(points[i].X + across.X * 7.1f, points[i].Z + across.Z * 7.1f), .001f);
        }

        // Walk its whole length. The road crosses seven tiles.
        var half = new Vector3(.25f, .85f, .25f);
        var motor = new CharacterMotor(new(points[2].X, terrain.Height(points[2].X, points[2].Z), points[2].Z), half);
        var tiles = new HashSet<int>();
        int target = 3;
        for (int tick = 0; tick < 4000 && target < points.Count - 2; tick++)
        {
            var to = new Vector2(points[target].X - motor.Feet.X, points[target].Z - motor.Feet.Z);
            if (to.Length() < .5f)
            {
                target++;
                continue;
            }
            motor.Traverse(Vector2.Normalize(to) * 6, [], stepHeight: .3f, terrain: terrain);
            Assert.True(motor.Grounded);
            Assert.Equal(terrain.Height(motor.Feet.X, motor.Feet.Z), motor.Feet.Y, .01f);
            tiles.Add((int)MathF.Floor(motor.Feet.X / 32));
        }
        Assert.Equal(points.Count - 2, target);
        Assert.True(tiles.Count >= 6);
    }

    [Fact]
    public void ARiverbedIsDeepestInTheMiddleAndRunsDownhill()
    {
        var river = TerrainPath.Follow(Hills.Height, [new(-60, 0), new(0, 20), new(70, -10)], 6, 4, depth: 2, downhill: true);
        for (int i = 1; i < river.Points.Count; i++) Assert.True(river.Points[i].Y <= river.Points[i - 1].Y);
        var p = river.Points[20];
        Assert.Equal(p.Y - 2, river.Shape(p.X, p.Z, 100), .001f);
        Assert.Equal(100, river.Shape(p.X, p.Z + 60, 100));
        // One edit gives the same ground as a height function that contains the path.
        var carved = new Terrain(Hills.Height);
        var generated = new Terrain((x, z) => river.Shape(x, z, Hills.Height(x, z)));
        carved.Stream(default, 100);
        generated.Stream(default, 100);
        var areas = new List<TerrainArea>();
        carved.Changed += areas.Add;
        int changed = carved.Carve(river);
        Assert.Equal(changed, carved.EditCount);
        Assert.True(carved.EditCount > 1000);
        Assert.Single(areas);
        foreach (var tile in carved.Tiles) Assert.Equal(generated.Samples(tile), carved.Samples(tile));
    }

    [Fact]
    public void NearestMatchesABruteForceSearch()
    {
        var random = new Random(3);
        var points = Road.Points;
        int inside = 0;
        for (int n = 0; n < 4000; n++)
        {
            var p = new Vector2(random.NextSingle() * 200 - 100, random.NextSingle() * 60 - 30);
            float best = float.PositiveInfinity;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 a = new(points[i - 1].X, points[i - 1].Z), d = new Vector2(points[i].X, points[i].Z) - a;
                best = MathF.Min(best, Vector2.Distance(p, a + d * Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0, 1)));
            }
            if (MathF.Abs(best - Road.Reach) < .001f) continue;
            Assert.Equal(best < Road.Reach, Road.Nearest(p.X, p.Y, out float distance, out _));
            if (best >= Road.Reach) continue;
            Assert.Equal(best, distance, .001f);
            inside++;
        }
        Assert.True(inside > 200);
    }

    [Fact]
    public void LongDiagonalPathsVisitABandOfCells()
    {
        var path = new TerrainPath([new(-512, 3, 384), new(512, 5, -384)], width: 2, shoulder: 1);
        // Even at a shallow angle, a narrow path should visit cells along its length.
        Assert.InRange(path.Lattice(1).Count(), 1, (int)path.Length * 32);
        var flat = path.WithFlatEnds(28, 40);
        Assert.True(flat.Find(-532, 399, out var start));
        Assert.Equal(-25, start.Past, 4);
        Assert.True(flat.Find(540, -405, out var end));
        Assert.Equal(35, end.Past, 4);
    }

    [Theory]
    [InlineData(127, 89)]
    [InlineData(-51, -113)]
    [InlineData(-83, 3)]
    [InlineData(1, -85)]
    [InlineData(0, 100)]
    [InlineData(-100, 0)]
    public void CarvingAndGradingReachEverySampleAlongAStrip(int dx, int dz)
    {
        const float cell = .75f, inner = 1, outer = 3;
        Vector3 a = new(-47, 1, -37), b = a + new Vector3(dx, 0, dz);
        var carved = new Terrain((_, _) => 0, cell);
        var graded = new Terrain((_, _) => 0, cell);
        carved.Carve(new([a, b], 2 * inner, outer - inner));
        graded.Grade(a, b, inner, outer);

        // Check the entire rectangle independently of the rows and the path's spatial index.
        for (int z = (int)Math.Floor((Math.Min(a.Z, b.Z) - outer) / cell); z <= Math.Ceiling((Math.Max(a.Z, b.Z) + outer) / cell); z++)
            for (int x = (int)Math.Floor((Math.Min(a.X, b.X) - outer) / cell); x <= Math.Ceiling((Math.Max(a.X, b.X) + outer) / cell); x++)
            {
                double u = x * cell - a.X, v = z * cell - a.Z;
                double t = Math.Clamp((u * dx + v * dz) / (dx * dx + dz * dz), 0, 1);
                double distance = Math.Sqrt(Math.Pow(u - t * dx, 2) + Math.Pow(v - t * dz, 2));
                double weight = Math.Clamp((outer - distance) / (outer - inner), 0, 1);
                float expected = (float)(weight * weight * (3 - 2 * weight));
                Assert.Equal(expected, carved.Sample(x, z), 6);
                Assert.Equal(expected, graded.Sample(x, z), 6);
            }
    }

    [Fact]
    public void FlatEndsStopThePathStraightAcross()
    {
        var round = new TerrainPath([new(0, 5, 0), new(40, 5, 0)], width: 4, shoulder: 3);
        TerrainPath flat = round.WithFlatEnds(), cut = round.WithFlatEnds(0, 6);
        // Only places past an end differ.
        for (float x = 0; x <= 40; x += .7f)
            for (float z = -6; z < 6; z += .3f)
                foreach (var path in new[] { flat, cut })
                    Assert.Equal((round.Shape(x, z, 9), round.Coverage(x, z), round.Find(x, z, out var a), a), (path.Shape(x, z, 9), path.Coverage(x, z), path.Find(x, z, out var b), b));
        Assert.True(round.Find(42.4f, 3.2f, out var past));
        Assert.Equal((4, 2.4, 40), (Math.Round(past.Side, 4), Math.Round(past.Past, 4), past.Along));
        Assert.True(round.Find(-3, 0, out past));
        Assert.Equal(-3, past.Past);
        // The whole width of the bed ends at once, and blends into the ground behind it.
        Assert.True(flat.Find(41, 4, out past));
        Assert.Equal((4f, 1f), (past.Side, past.Past));
        foreach (float z in new[] { -2f, 0, 2 })
        {
            Assert.Equal(1, flat.Coverage(40, z));
            Assert.Equal(.5f, flat.Coverage(41.5f, z), 5);
            Assert.Equal(7, flat.Shape(-1.5f, z, 9), 5);
            Assert.False(flat.Find(43.01f, z, out _));
            Assert.Equal(0, cut.Coverage(-.001f, z));
            Assert.Equal(1, cut.Coverage(0, z));
            Assert.Equal(.5f, cut.Coverage(43, z), 5);
        }
        // A corner of the end can lie farther away than the reach of the path.
        var far = round.WithFlatEnds(50, 50);
        Assert.InRange(far.Coverage(85, 4.5f), .0001f, .1f);
        Assert.InRange(far.Coverage(-45, -4.5f), .0001f, .1f);
        // No step at a flat end that blends.
        for (float x = 38; x < 45; x += .05f)
            for (float z = -6; z < 6; z += .1f) Assert.InRange(MathF.Abs(flat.Coverage(x, z) - flat.Coverage(x + .05f, z)), 0, .03f);
        // A path that comes back past its own end is not cut off there.
        var hook = new TerrainPath([new(0, 5, 0), new(40, 5, 0), new(40, 5, 20), new(-20, 5, 20), new(-20, 5, 0), new(-3, 5, 0)], 4, 3);
        Assert.Equal(1, hook.WithFlatEnds(0, 0).Coverage(0, 0));
        Assert.Equal(0, hook.WithFlatEnds(0, 0).Coverage(-1.5f, 0));
        Assert.Equal(1, hook.Coverage(-1.5f, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => round.WithFlatEnds(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => round.WithFlatEnds(0, float.PositiveInfinity));
        // A river stops with its bed.
        var bed = new TerrainPath([new(0, 5, 0), new(40, 4, 0)], 6, 3, depth: 1).WithFlatEnds();
        Assert.True(new River(bed, 1).Sample(39.9f, 1, out _, out _, out _));
        Assert.False(new River(bed, 1).Sample(40.1f, 1, out _, out _, out _));
    }

    [Fact]
    public void TilesAlongAPathHoldEveryPlaceThatItChanges()
    {
        var terrain = new Terrain(Hills.Height);
        var road = new TerrainPath([new(-70, 0, 3), new(60, 0, 41)], 4, 3).WithFlatEnds();
        var tiles = terrain.TilesAlong(road);
        Assert.Equal(tiles.Count, tiles.Distinct().Count());
        Assert.InRange(tiles.Count, 5, 14);
        for (float x = -90; x < 90; x += .5f)
            for (float z = -40; z < 80; z += .5f)
                if (road.Coverage(x, z) > 0) Assert.Contains(new TerrainTile((int)MathF.Floor(x / 32), (int)MathF.Floor(z / 32)), tiles);
    }

    [Fact]
    public void APathCanChangeItsWidth()
    {
        Vector3[] line = [new(0, 5, 0), new(40, 4, 0), new(80, 3, 0)];
        var path = new TerrainPath(line, [2, 10, 4], shoulder: 3, depth: 1);
        Assert.Equal((10, 8), (path.Width, path.Reach));
        foreach (var (x, width) in new[] { (0f, 2f), (20, 6), (40, 10), (60, 7), (80, 4) })
        {
            Assert.True(path.Find(x, 0, out var middle));
            Assert.Equal(width, middle.Width, 4);
            // Beside it the ground does not change, and the bed ends at half the width.
            float reach = width / 2 + 3;
            Assert.False(path.Find(x, reach + .01f, out _));
            Assert.True(path.Find(x, reach - .01f, out _));
            Assert.Equal(9, path.Shape(x, -reach - .01f, 9));
            Assert.Equal(1, path.Coverage(x, width / 2));
            Assert.InRange(path.Coverage(x, reach - .01f), 0, .001f);
            Assert.Equal(middle.Height - 1, path.Shape(x, 0, 9), 4);
            Assert.Equal(middle.Height, path.Shape(x, width / 2, 9), 4);
        }
        Assert.Equal(10, path.At(1).Width);
        // No step anywhere.
        for (float x = 0; x < 80; x += .1f)
            for (float z = -9; z < 9; z += .1f)
                Assert.InRange(MathF.Abs(path.Shape(x, z, 9) - path.Shape(x + .1f, z + .1f, 9)), 0, .5f);
        // Equal widths are the ordinary path, bit for bit.
        TerrainPath one = new(line, 6, 3, 1), same = new(line, [6, 6, 6], 3, 1);
        for (float x = -5; x < 85; x += .7f)
            for (float z = -7; z < 7; z += .3f)
                Assert.Equal((one.Shape(x, z, 9), one.Coverage(x, z), one.Find(x, z, out var a), a), (same.Shape(x, z, 9), same.Coverage(x, z), same.Find(x, z, out var b), b));
        Vector2[] points = [new(0, 0), new(30, 10), new(80, 0)];
        TerrainPath wide = TerrainPath.Follow((_, _) => 0, points, [2, 8, 3], 3), narrow = TerrainPath.Follow((_, _) => 0, points, 2, 3);
        Assert.Equal(narrow.Points, wide.Points);
        Assert.True(wide.Find(30, 10, out var bend));
        Assert.Equal(8, bend.Width, 3);
        Assert.Throws<ArgumentException>(() => new TerrainPath(line, [2, 3], 3));
        Assert.Throws<ArgumentException>(() => TerrainPath.Follow((_, _) => 0, points, [2], 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TerrainPath(line, [2, -1, 3], 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TerrainPath(line, [2, float.NaN, 3], 3));
    }

    [Fact]
    public void MaterialsCoverEachOtherInOrder()
    {
        var materials = new TerrainMaterials(new("grass"), new("snow", Height: TerrainBand.Above(10, 4)),
            new("rock", Slope: new(1, 2, .5f)), new("road", Mask: (x, _) => x));
        Assert.Equal(new(1, 0, 0, 0), materials.Blend(0, 0, 0, 0));
        Assert.Equal(new(0, 1, 0, 0), materials.Blend(0, 0, 10, 0));
        Assert.Equal(new(.5f, .5f, 0, 0), materials.Blend(0, 0, 8, 0));
        Assert.Equal(new(0, 0, 1, 0), materials.Blend(0, 0, 12, 1.5f));
        Assert.Equal(new(0, 0, 0, 1), materials.Blend(9, 0, 12, 1.5f)); // Masks are clamped.
        Assert.Equal(new(.25f, .25f, .25f, .25f), materials.Blend(.25f, 0, 8, .75f) with { Z = .25f }, new Near(.13f));
        var random = new Random(1);
        for (int i = 0; i < 1000; i++)
        {
            var w = materials.Blend(random.NextSingle(), 0, random.NextSingle() * 20, random.NextSingle() * 3);
            Assert.Equal(1, w.X + w.Y + w.Z + w.W, .0001f);
        }
        Assert.Throws<ArgumentException>(() => new TerrainMaterials());
        Assert.Throws<ArgumentException>(() => new TerrainMaterials(new TerrainMaterial("a", Slope: TerrainBand.Above(1, 1))));
        Assert.Throws<ArgumentException>(() => new TerrainMaterials(new("a"), new("b", Height: new(2, 1, 1))));
        Assert.Throws<ArgumentException>(() => new TerrainMaterials(new("a"), new("b"), new("c"), new("d"), new("e")));
    }

    private sealed class Near(float tolerance) : IEqualityComparer<Vector4>
    {
        public bool Equals(Vector4 a, Vector4 b) => Vector4.Distance(a, b) < tolerance;
        public int GetHashCode(Vector4 v) => 0;
    }

    [Fact]
    public void SharesAreTheSameOnEveryRuntimeAndWithoutTheTile()
    {
        var terrain = new Terrain((x, z) => Road.Shape(x, z, Hills.Height(x, z)));
        var materials = new TerrainMaterials(new("grass"), new("rock", Slope: TerrainBand.Above(.3f, .2f)), new("road", Mask: Road.Coverage));
        var random = new Random(2);
        var points = Enumerable.Range(0, 500).Select(_ => new Vector2(random.NextSingle() * 90 - 45, random.NextSingle() * 90 - 45)).ToArray();
        var before = points.Select(p => materials.At(terrain, p.X, p.Y)).ToArray();
        terrain.Stream(default, 80);
        var after = points.Select(p => materials.At(terrain, p.X, p.Y)).ToArray();
        Assert.Equal(before, after);
        // Recorded on Linux x64. The other platforms in CI must produce the same bits.
        Assert.Equal("F4F0681CC1CFF283", Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(after.AsSpan())))[..16]);
        var top = Road.Points[30];
        Assert.Equal("road", materials.Find(terrain, top.X, top.Z).Name);
        Assert.Equal("grass", materials.Find(new Terrain((_, _) => 0), 0, 200).Name);
    }

    private static ShaderMaterial GroundShader() =>
        new SurfaceShader("ground", [], [], "@fragment fn main() {}", "void surface(inout Surface s, SurfaceInput i) {}",
            textures: [new("weights", MaterialTextureKind.Data)]).CreateMaterial(new(Vector4.One, 0, 1));

    [Fact]
    public void WeightMapsRoundAllFourChannelsInOrderAtEveryLevel()
    {
        var terrain = new Terrain((_, _) => 0);
        terrain.Load(default);
        using var ground = new TerrainGeometry(terrain)
        {
            Shading = GroundShader(),
            Materials = new(new("soil"), new("rock", Mask: (_, _) => .25f),
                new("grass", Mask: (_, _) => .5f), new("snow", Mask: (_, _) => .5f))
        };
        var map = Assert.IsType<TextureMap>(ground.Get(default, default).Mesh.Shading!.Texture("weights"));
        var bytes = map.Image.Prepared!.Fallback.Data;
        // The final shares are 3/16, 1/16, 1/4 and 1/2. The last one rounds up from 127.5.
        ReadOnlySpan<byte> expected = [48, 16, 64, 128];
        for (int i = 0; i < bytes.Length; i += 4) Assert.Equal(expected, bytes.AsSpan(i, 4));
    }

    [Fact]
    public void ParallelWeightsMatchEveryLevelAndKeepCameraAndShadowDrawsInOrder()
    {
        var terrain = new Terrain(Hills.Height);
        foreach (int x in new[] { 0, 1, 2, 10 }) terrain.Load(new(x, 0));
        var owner = Thread.CurrentThread;
        Vector4 Tint(Vector3 p, Vector3 n) => Thread.CurrentThread == owner ? new(p, n.Y) : throw new InvalidOperationException();
        static float Mask(float x, float z) => x > 200 ? throw new InvalidOperationException("Hidden tile.") : Road.Coverage(x, z);
        var soil = new TerrainMaterial("soil");
        var rock = new TerrainMaterial("rock", Slope: TerrainBand.Above(.1f, .25f));
        var serial = new TerrainMaterials(soil, rock, new("path", Mask: (x, z) =>
            Thread.CurrentThread == owner ? Mask(x, z) : throw new InvalidOperationException()));
        var parallel = new TerrainMaterials(soil, rock, new("path", Mask: Mask)) { ParallelMasks = true };
        Assert.False(serial.ParallelMasks);
        Assert.True(new TerrainMaterials(soil, rock).ParallelMasks);
        using var direct = new TerrainGeometry(terrain, Tint) { Materials = serial, Shading = GroundShader() };
        using var workers = new TerrainGeometry(terrain, Tint) { Materials = parallel, Shading = direct.Shading };
        direct.SetWeightDetail(new(1, 0), 4);
        workers.SetWeightDetail(new(1, 0), 4);

        var first = Compare();
        var again = Compare();
        Assert.All(first.Zip(again), pair => Assert.Same(pair.First.Mesh, pair.Second.Mesh));
        terrain.Set(48, 16, 10);
        terrain.Unload(new(2, 0));
        terrain.Load(new(2, 0));
        Compare();
        workers.Materials = serial;
        Compare();

        List<Batch> Compare()
        {
            var expected = Draw(direct);
            var actual = Draw(workers);
            Assert.Single(actual, b => b.Passes == RenderPass.Color);
            Assert.Equal(3, actual.Count(b => b.Passes == RenderPass.Shadow));
            Assert.Equal(expected.Count, actual.Count);
            foreach (var (a, b) in expected.Zip(actual))
            {
                Assert.Equal(a.Passes, b.Passes);
                Assert.Equal(a.Instances, b.Instances);
                Assert.Equal(Weights(a), Weights(b));
            }
            return actual;
        }

        static byte[] Weights(Batch batch) =>
            Assert.IsType<TextureMap>(batch.Mesh.Shading!.Texture("weights")).Image.Prepared!.Fallback.Data;

        static List<Batch> Draw(TerrainGeometry ground)
        {
            var sun = Lighting.DirectionalShadow(new(48, 0, 16), Vector3.UnitY, 110);
            var scene = new Scene
            {
                ViewProjection = Lighting.DirectionalShadow(new(16, 0, 16), Vector3.UnitY, 28),
                Lighting = new(sun, default, new(Vector3.UnitY, 1), default, default)
            };
            ground.AppendVisible(scene, 640, 480);
            return scene.Batches;
        }
    }

    [Fact]
    public void ParallelMasksReportTheFirstFailureInDrawOrderAndRetryMissingTiles()
    {
        var terrain = new Terrain((_, _) => 0);
        for (int i = 0; i < 4; i++) terrain.Load(new(2 * i, 0));
        var tiles = terrain.Tiles.ToArray();
        var first = new InvalidDataException("First failure.");
        bool fail = true;
        float Mask(float x, float z)
        {
            if (fail && x == tiles[1].X * TerrainTile.Size) throw first;
            if (fail && x == tiles[2].X * TerrainTile.Size) throw new InvalidDataException("Later failure.");
            return .5f;
        }
        using var geometry = new TerrainGeometry(terrain)
        {
            Materials = new(new("soil"), new("grass", Mask: Mask)) { ParallelMasks = true },
            Shading = GroundShader()
        };
        var scene = new Scene { ViewProjection = Lighting.DirectionalShadow(new(112, 0, 16), Vector3.UnitY, 256) };
        Assert.Same(first, Assert.Throws<InvalidDataException>(() => geometry.AppendVisible(scene, 640, 480)));
        var drawn = Assert.Single(scene.Batches);
        fail = false;
        scene.Batches.Clear();
        geometry.AppendVisible(scene, 640, 480);
        Assert.Equal(tiles.Length, scene.Batches.Count);
        Assert.Same(drawn.Mesh, scene.Batches[0].Mesh);
    }

    [Fact]
    public void TilesMadeTogetherAreTheSame()
    {
        var shader = new SurfaceShader("ground", [], [], "@fragment fn main() {}", "void surface(inout Surface s, SurfaceInput i) {}",
            textures: [new("weights", MaterialTextureKind.Data)]);
        List<(Vertex[] Vertices, uint[] Indices, byte[]? Weights)> Draw(bool together)
        {
            var terrain = new Terrain(Hills.Height);
            terrain.Stream(default, 90);
            using var geometry = new TerrainGeometry(terrain, (p, n) => new(p.X / 100, n.Y, p.Z / 100, 1))
            {
                Together = together, ColorDetail = 1, Shading = shader.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1)),
                Materials = new(new("grass"), new("rock", Slope: TerrainBand.Above(.3f, .2f))),
            };
            geometry.SetWeightDetail(default, 4);
            var scene = new Scene
            {
                LodPixelError = 2,
                ViewProjection = Matrix4x4.CreateLookAt(new(0, 60, 0), new(20, 0, 20), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1.2f, 1, .1f, 500)
            };
            geometry.AppendVisible(scene, 800, 800);
            return [.. scene.Batches.Select(b => (b.Mesh.Vertices.ToArray(), b.Mesh.Indices.ToArray(),
                (b.Mesh.Shading?.TextureAt(0) as TextureMap)?.Image.Prepared?.Chains[0].Data))];
        }
        var (one, all) = (Draw(false), Draw(true));
        Assert.True(one.Count > 4 && one.Any(b => b.Weights != null));
        Assert.Equal(one.Count, all.Count);
        for (int i = 0; i < one.Count; i++)
        {
            Assert.Equal(one[i].Vertices, all[i].Vertices);
            Assert.Equal(one[i].Indices, all[i].Indices);
            Assert.Equal(one[i].Weights, all[i].Weights);
        }
    }

    [Fact]
    public void TilesKeepTheirWeightsUntilTheGroundOrTheMaterialsChange()
    {
        var terrain = new Terrain(Hills.Height);
        terrain.Stream(default, 60);
        using var geometry = new TerrainGeometry(terrain) { Shading = GroundShader() };
        Assert.Same(geometry.Shading, geometry.Get(default, default).Mesh.Shading);
        var materials = geometry.Materials = new(new("grass"), new("rock", Slope: TerrainBand.Above(.3f, .2f)));
        var fine = Image(default);
        Assert.Equal(65, fine.Width);
        // Another detail level reuses the weights.
        var camera = LodProjection.Create(Matrix4x4.CreateLookAt(new(0, 400, 0), default, Vector3.UnitZ) *
            Matrix4x4.CreatePerspectiveFieldOfView(1, 1, 1, 900), 100, 100, 9);
        Assert.True(geometry.Level(default, camera) > 0);
        Assert.Same(fine, ((TextureMap)geometry.Get(default, camera).Mesh.Shading!.TextureAt(0)!).Image);

        // Texel centers land on their world position, and both tiles hold the same shares on their shared edge.
        var right = Image(new(1, 0));
        for (int z = 0; z <= 64; z++)
        {
            Assert.Equal(fine.Pixels.AsSpan((z * 65 + 64) * 4, 4), right.Pixels.AsSpan(z * 65 * 4, 4));
            var expected = materials.At(terrain, 32, z / 2f);
            Assert.InRange(right.Pixels[z * 65 * 4 + 1] - expected.Y * 255, -.51f, .51f);
        }
        // So do the smaller images that a distant camera reads. Inside the tile they average the full one.
        var (chain, next) = (fine.Prepared!.Fallback, right.Prepared!.Fallback);
        Assert.Equal(7, chain.Levels);
        for (int level = 1, size = 32; size >= 4; level++, size /= 2)
            for (int z = 0; z < size; z++)
                Assert.True(chain.Level(level).Slice((z * size + size - 1) * 4, 4).SequenceEqual(next.Level(level).Slice(z * size * 4, 4)));
        for (int k = 0; k < 4; k++)
        {
            long sum = 0;
            for (int i = k; i < fine.Pixels.Length; i += 4) sum += fine.Pixels[i];
            Assert.InRange(chain.Level(6)[k] - sum / (65f * 65), -1.1f, 1.1f);
        }
        var place = geometry.Get(new(1, 0), default).Instances[0].Color;
        Assert.Equal(.5f / 65, 32 * place.X + place.Z, .0001f);
        Assert.Equal(64.5f / 65, 64 * place.X + place.Z, .0001f);

        terrain.Set(48, 16, 30);
        Assert.Same(fine, Image(default));
        Assert.NotSame(right, Image(new(1, 0)));

        // One tile can have more weights. Its edge takes those of a neighbor with fewer, and their middle between them.
        right = Image(new(1, 0));
        geometry.SetWeightDetail(default, 8);
        var finest = Image(default);
        Assert.Equal(257, finest.Width);
        Assert.Equal(65, Image(new(1, 0)).Width);
        for (int z = 0; z < 256; z++)
            for (int k = 0; k < 4; k++)
            {
                int low = z / 4;
                float expected = float.Lerp(right.Pixels[low * 65 * 4 + k], right.Pixels[(low + 1) * 65 * 4 + k], z % 4 / 4f);
                Assert.InRange(finest.Pixels[(z * 257 + 256) * 4 + k] - expected, -1.01f, 1.01f);
            }
        for (int z = 1; z < 256; z += 7)
            for (int x = 1; x < 256; x += 5)
                Assert.InRange(finest.Pixels[(z * 257 + x) * 4 + 1] - materials.At(terrain, x / 8f, z / 8f).Y * 255, -.51f, .51f);
        var own = geometry.Get(default, default).Instances[0].Color;
        Assert.Equal(256.5f / 257, 32 * own.X + own.Z, .0001f);
        geometry.SetWeightDetail(default, null);
        Assert.Equal(chain.Data, Image(default).Prepared!.Fallback.Data);
        Assert.Throws<ArgumentOutOfRangeException>(() => geometry.SetWeightDetail(default, 17));

        geometry.WeightDetail = 1;
        Assert.Equal(33, Image(default).Width);

        Atlas Image(TerrainTile tile) => ((TextureMap)geometry.Get(tile, default).Mesh.Shading!.TextureAt(0)!).Image;
    }

    [Fact]
    public void LiveWeightsKeepCoverageAndRestartAfterEditsAndEviction()
    {
        var terrain = new Terrain(Hills.Height);
        terrain.Load(default);
        terrain.Load(new(1, 0));
        var owner = Thread.CurrentThread;
        int calls = 0;
        float Mask(float x, float z)
        {
            Assert.Same(owner, Thread.CurrentThread);
            calls++;
            return Road.Coverage(x, z);
        }
        var materials = new TerrainMaterials(new("soil"), new("rock", Slope: TerrainBand.Above(.1f, .25f)), new("path", Mask: Mask));
        using var live = new TerrainGeometry(terrain) { Materials = materials, Shading = GroundShader() };
        var stream = new DetailStream { TerrainSamples = 130, TerrainUploadBytes = 1 };
        var sun = Lighting.DirectionalShadow(new(32, 0, 16), Vector3.UnitY, 100);
        var scene = new Scene { ViewProjection = sun, Lighting = new(sun, default, new(Vector3.UnitY, 1), default, default), Details = stream };

        Atlas[] Draw()
        {
            calls = 0;
            scene.Batches.Clear();
            live.AppendVisible(scene, 640, 480);
            if (!stream.Wait) Assert.InRange(calls, 0, stream.TerrainSamples + 128);
            Assert.Equal(2 * terrain.Count, scene.Batches.Count);
            var maps = scene.Batches.Select(b => Assert.IsType<TextureMap>(b.Mesh.Shading!.Texture("weights")).Image).ToArray();
            for (int i = 0; i < maps.Length; i += 2) Assert.Same(maps[i], maps[i + 1]);
            return maps;
        }

        Assert.All(Draw(), map => Assert.Equal(1, map.Width));
        Assert.Equal(2, live.Waiting);
        Assert.Equal(130, calls);
        terrain.Set(16, 1, 20);
        Draw();
        terrain.Unload(default);
        Draw();
        terrain.Load(default);
        live.SetWeightDetail(default, 4);
        for (int n = 0; live.Waiting != 0; n++)
        {
            Assert.True(n < 800);
            Draw();
        }
        using var direct = new TerrainGeometry(terrain) { Materials = materials, Shading = live.Shading };
        direct.SetWeightDetail(default, 4);
        var settled = Draw();
        Assert.Equal(0, calls);
        scene.Batches.Clear();
        scene.Details = null;
        direct.AppendVisible(scene, 640, 480);
        for (int i = 0; i < settled.Length; i++)
            Assert.Equal(Assert.IsType<TextureMap>(scene.Batches[i].Mesh.Shading!.Texture("weights")).Image.Prepared!.Fallback.Data,
                settled[i].Prepared!.Fallback.Data);

        scene.Details = stream;
        terrain.Set(16, 1, 3);
        Assert.Equal(settled, Draw());
        stream.Wait = true;
        Assert.NotEqual(settled, Draw());
        Assert.Equal(0, live.Waiting);
        live.Clear();
        stream.Wait = false;
        stream.TerrainSamples = 100000;
        Draw();
        Assert.Equal(1, live.Waiting);
        Draw();
        Assert.Equal(0, live.Waiting);
    }

    [Fact]
    public void PrefetchStaysInsideTheMarginAndAWaitSupersedesPartialWork()
    {
        var terrain = new Terrain(static (_, _) => 0);
        terrain.Load(default);
        terrain.Load(new(1, 0));
        terrain.Load(new(8, 0));
        int calls = 0;
        float Mask(float x, float z)
        {
            Assert.True(x <= 64);
            calls++;
            return .25f;
        }
        using var ground = new TerrainGeometry(terrain) { Materials = new(new("soil"), new("grass", Mask: Mask)), Shading = GroundShader() };
        var stream = new DetailStream { Ahead = 16, TerrainSamples = 100000 };
        var scene = new Scene { Details = stream };
        void Look(float x)
        {
            scene.Batches.Clear();
            scene.ViewProjection = Lighting.DirectionalShadow(new(x, 0, 16), Vector3.UnitY, 12);
            ground.AppendVisible(scene, 640, 480);
            Assert.Single(scene.Batches);
        }

        Look(16);
        Assert.Equal(2 * 65 * 65, calls);
        Look(48);
        Assert.Equal(2 * 65 * 65, calls);
        Assert.Equal(0, ground.Waiting);
        ground.Clear();
        stream.TerrainSamples = 1;
        Look(48);
        Assert.Equal(1, ground.Waiting);
        stream.Wait = true;
        Look(48);
        Assert.Equal(0, ground.Waiting);
        Assert.Equal(65, Assert.IsType<TextureMap>(scene.Batches[0].Mesh.Shading!.Texture("weights")).Image.Width);
    }

    [Fact]
    public void CancelledWeightWorkerCannotPublishOverReloadedGround()
    {
        var terrain = new Terrain(static (_, _) => 0);
        terrain.Load(default);
        using var started = new ManualResetEventSlim();
        using var gate = new ManualResetEventSlim();
        int calls = 0;
        float Mask(float x, float z)
        {
            if (Interlocked.Increment(ref calls) == 1)
            {
                started.Set();
                gate.Wait(TimeSpan.FromSeconds(15));
                throw new InvalidDataException("cancelled tile");
            }
            return .5f;
        }
        var materials = new TerrainMaterials(new("soil"), new("moss", Mask: Mask)) { ParallelMasks = true };
        using var ground = new TerrainGeometry(terrain) { Background = true, Materials = materials, Shading = GroundShader() };
        var scene = new Scene { ViewProjection = Lighting.DirectionalShadow(new(16, 0, 16), Vector3.UnitY, 40), Details = new() };
        int Draw()
        {
            scene.Batches.Clear();
            ground.AppendVisible(scene, 640, 480);
            return Assert.IsType<TextureMap>(Assert.Single(scene.Batches).Mesh.Shading!.Texture("weights")).Image.Width;
        }
        try
        {
            Assert.Equal(1, Draw());
            Assert.True(started.Wait(TimeSpan.FromSeconds(10)));
            terrain.Set(8, 8, 1);
            terrain.Unload(default);
            terrain.Load(default);
            Assert.Equal(1, Draw());
            Assert.Equal(1, Volatile.Read(ref calls));
        }
        finally { gate.Set(); }
        Assert.True(SpinWait.SpinUntil(() => Draw() == 65, TimeSpan.FromSeconds(10)));
        Assert.Equal(0, ground.Waiting);
        Assert.Equal(1 + 65 * 65, calls);
    }

    [Fact]
    public void NextViewWarmsOutsideTheMarginWithoutChangingCurrentCoverage()
    {
        var terrain = new Terrain(static (_, _) => 0);
        terrain.Load(default);
        terrain.Load(new(3, 0));
        int calls = 0;
        var owner = Thread.CurrentThread;
        float Mask(float x, float z) { Assert.Same(owner, Thread.CurrentThread); calls++; return .5f; }
        using var ground = new TerrainGeometry(terrain)
        {
            Background = true, Materials = new(new("soil"), new("grass", Mask: Mask)), Shading = GroundShader()
        };
        var next = new Scene { ViewProjection = Lighting.DirectionalShadow(new(112, 0, 16), Vector3.UnitY, 12) };
        var scene = new Scene
        {
            ViewProjection = Lighting.DirectionalShadow(new(16, 0, 16), Vector3.UnitY, 12),
            Details = new() { TerrainPrefetch = next, Ahead = 0, TerrainSamples = 100000 }
        };
        ground.AppendVisible(scene, 640, 480);
        Assert.Single(scene.Batches);
        Assert.Equal(2 * 65 * 65, calls);
        scene.ViewProjection = next.ViewProjection;
        scene.Batches.Clear();
        ground.AppendVisible(scene, 640, 480);
        Assert.Equal(65, Assert.IsType<TextureMap>(Assert.Single(scene.Batches).Mesh.Shading!.Texture("weights")).Image.Width);
        Assert.Equal(2 * 65 * 65, calls);
    }
}
