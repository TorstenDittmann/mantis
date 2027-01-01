using System.Numerics;
using Mantis.Cli;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

[Collection("asset packs")]
public sealed class DetailStreamTests : IDisposable
{
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("mantis-detail-");
    private string At(string path) => Path.Combine(_dir.FullName, path);

    public void Dispose()
    {
        AssetPacks.Reset();
        _dir.Delete(true);
    }

    private static readonly BatchBounds Box = new(new(-.5f), new(.5f));

    private static StoredGeometry Cube(Action? loaded = null, BatchBounds? bounds = null, int extra = 0) =>
        new(Geometry.Cube.VertexCount + extra, Geometry.Cube.IndexCount, bounds ?? Box, _ =>
        {
            loaded?.Invoke();
            return ([.. Geometry.Cube.Vertices], [.. Geometry.Cube.Indices]);
        }, "crate");

    [Fact]
    public void StoredGeometryLoadsOnlyWhenSomethingReadsIt()
    {
        int loads = 0;
        var mesh = new Mesh(Cube(() => loads++));
        Assert.Equal((Geometry.Cube.VertexCount, Geometry.Cube.IndexCount), (mesh.VertexCount, mesh.IndexCount));
        // Culling and resident registration know the box from the start.
        var rocks = new ResidentScene();
        rocks.Add(new(mesh, [new(Matrix4x4.CreateTranslation(3, 0, 0), Vector4.One)]));
        var scene = new Scene();
        rocks.AppendTo(scene);
        Assert.Equal(new Vector3(2.5f, -.5f, -.5f), scene.Batches[0].Resident!.Bounds.Min);
        Assert.Equal(0, loads);
        Assert.Equal(Geometry.Cube.Vertices, mesh.Vertices);
        Assert.Equal(1, loads);
    }

    [Fact]
    public void WrongStoredDataIsNamed()
    {
        Assert.Contains("crate", Assert.Throws<InvalidDataException>(() => Cube(extra: 1).Load(default)).Message);
        Assert.Contains("outside its bounds", Assert.Throws<InvalidDataException>(() =>
            Cube(bounds: new(new(-.4f), new(.5f))).Load(default)).Message);
        var broken = new StoredGeometry(3, 3, Box, _ => (new Vertex[3], [0, 1, 3]));
        Assert.Contains("index", Assert.Throws<InvalidDataException>(() => broken.Load(default)).Message);
        Assert.Throws<ArgumentException>(() => new Mesh([], []) { Standby = Geometry.Cube });
        Assert.Throws<ArgumentException>(() => new StoredGeometry(3, 4, Box, _ => default));
    }

    private static DetailEntry Entry(DetailUrgency urgency, float distance, long bytes, long held = 0) =>
        new() { Urgency = urgency, Distance = distance, Bytes = bytes, Held = held };

    [Fact]
    public void DetailOrderAndBudgetMatchAStableSortAcrossTheScratchLimit()
    {
        var random = new Random(349);
        foreach (int count in new[] { 0, 1, 2, 16, 127, 128, 129, 256, 2048 })
        foreach (bool fresh in new[] { false, true })
        foreach (long budget in new[] { 0L, count * 2L, long.MaxValue })
        {
            var entries = new List<DetailEntry>();
            for (int i = 0; i < count; i++)
            {
                float distance = (i % 13) switch { 0 => float.PositiveInfinity, 1 => float.NaN, _ => random.Next(11) };
                var item = Entry((DetailUrgency)random.Next(5), distance, random.Next(11), random.Next(2));
                item.Wanted = i % 2 == 0;
                entries.Add(item);
            }
            var expected = entries.OrderBy(e => e.Urgency).ThenBy(e => !fresh && e.Held != 0 ? e.Distance * .8f : e.Distance).ToArray();
            for (int repeat = 0; repeat < 2; repeat++)
            {
                DetailEntry.Choose(entries, budget, fresh);
                long left = budget;
                for (int i = 0; i < count; i++)
                {
                    var entry = expected[i];
                    Assert.Same(entry, entries[i]);
                    bool wanted = entry.Urgency != DetailUrgency.None && entry.Bytes <= left;
                    Assert.Equal(wanted, entry.Wanted);
                    if (wanted) left -= entry.Bytes;
                }
            }
        }
    }

    [Fact]
    public void TheBudgetGoesToWhatIsVisibleAndNear()
    {
        var far = Entry(DetailUrgency.Visible, 30, 40);
        var near = Entry(DetailUrgency.Visible, 10, 40);
        var behind = Entry(DetailUrgency.Near, 1, 40);
        var ahead = Entry(DetailUrgency.Ahead, 5, 20);
        DetailEntry.Choose([ahead, behind, far, near], 105, fresh: false);
        // What does not fit makes room for something smaller behind it.
        Assert.Equal([true, true, false, true], new[] { far, near, behind, ahead }.Select(e => e.Wanted));
    }

    [Fact]
    public void ADetailThatIsThereDoesNotAlternateWithItsNeighbor()
    {
        var there = Entry(DetailUrgency.Visible, 10.5f, 60, held: 60);
        var other = Entry(DetailUrgency.Visible, 10, 60);
        DetailEntry.Choose([there, other], 100, fresh: false);
        Assert.True(there.Wanted && !other.Wanted);
        // A frame that must not depend on earlier ones takes the nearer one.
        DetailEntry.Choose([there, other], 100, fresh: true);
        Assert.True(!there.Wanted && other.Wanted);
    }

    private static Scene Looking(Vector3 eye, Vector3 toward)
    {
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, eye + toward, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 500),
            Lighting = new(Matrix4x4.Identity, new(eye, 0), new(Vector3.UnitY, 1), default, default)
        };
        return scene;
    }

    [Theory]
    [InlineData(-10, (int)DetailUrgency.Visible)]
    [InlineData(-24, (int)DetailUrgency.Ahead)]
    [InlineData(-32, (int)DetailUrgency.Keep)]
    [InlineData(-60, (int)DetailUrgency.None)]
    [InlineData(10, (int)DetailUrgency.Near)]
    public void UrgencyFollowsTheRangeTheEyeAndTheView(float z, int expected)
    {
        var rocks = new ResidentScene();
        rocks.Add(new(new Mesh(Cube()), [new(Matrix4x4.CreateScale(2) * Matrix4x4.CreateTranslation(0, 0, z), Vector4.One)]), 0, 14);
        var scene = Looking(Vector3.Zero, -Vector3.UnitZ);
        rocks.AppendTo(scene);
        var view = new DetailView(scene, 1200, 800);
        var (urgency, distance, scale) = view.Of(scene.Batches[0], 12);
        Assert.Equal((DetailUrgency)expected, urgency);
        if (urgency != DetailUrgency.None) Assert.Equal(MathF.Abs(z) - 1, distance, 3);
        Assert.Equal(2, scale, 3);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BlendedLevelsAreNeededUntilTheyHaveDissolved(bool perInstance)
    {
        // One pixel of error at 20 units, so the finer level blends until 24.
        var scene = Looking(Vector3.Zero, -Vector3.UnitZ);
        float error = 20 * 2 * MathF.Tan(.5f) / 800;
        scene.LodPixelError = 1;
        DetailUrgency At(float z, bool blend, bool distance)
        {
            var rocks = new ResidentScene();
            var batch = new Batch(new Mesh(Cube()), [new(Matrix4x4.CreateTranslation(0, 0, -z), Vector4.One)]);
            var box = new BatchBounds(new(-.5f, -.5f, -z - .5f), new(.5f, .5f, -z + .5f));
            rocks.Add(batch, [(distance ? new(box, 0, 20) : ResidentRange.Detail(perInstance ? Box : box, 0, error, perInstance)) with { Blend = blend }]);
            scene.Batches.Clear();
            rocks.AppendTo(scene);
            return new DetailView(scene, 1200, 800).Of(scene.Batches[0], 1).Urgency;
        }
        foreach (bool distance in new[] { false, true })
        {
            Assert.Equal(DetailUrgency.Visible, At(19, false, distance));
            Assert.Equal(DetailUrgency.Visible, At(19, true, distance));
            Assert.NotEqual(DetailUrgency.Visible, At(23, false, distance));
            Assert.Equal(DetailUrgency.Visible, At(23, true, distance));
            Assert.NotEqual(DetailUrgency.Visible, At(26, true, distance));
        }
    }

    [Fact]
    public void TextureLevelsCoverTheClosestSurface()
    {
        var levels = new StoredLevels(1024, 512, 2, (_, _, _, _) => []);
        Assert.Equal(11, levels.Levels);
        Assert.Equal(11, levels.LevelsFor(5000, 5));
        Assert.Equal(11, levels.LevelsFor(float.NaN, 5));
        Assert.Equal(9, levels.LevelsFor(128, 5));
        Assert.Equal(10, levels.LevelsFor(129, 5));
        Assert.Equal(5, levels.LevelsFor(2, 5));
        var view = new DetailView(Looking(Vector3.Zero, -Vector3.UnitZ), 1200, 800);
        // Straight ahead a length covers focal / depth pixels. Toward the corners it can cover more.
        float exact = 400 / MathF.Tan(.5f) * 2 / 10;
        Assert.InRange(view.Pixels(2, 10), exact, exact * 1.5f);
    }

    private static MeshDetailSet Details()
    {
        MeshLevel Level(int faces)
        {
            var (mesh, tangents) = MeshTangents.Generate(new Mesh([.. Geometry.Cube.Vertices], Geometry.Cube.Indices[..(3 * faces)]));
            return new(mesh, tangents);
        }
        var full = Level(12);
        return new([full, Level(6), Level(2)], MeshCollider.Build(full.Mesh));
    }

    private static PreparedTexture Texture(int size)
    {
        TextureChain Chain(TextureFormat format, int seed)
        {
            var data = new byte[PreparedTexture.ChainBytes(format, size, size)];
            new Random(seed).NextBytes(data);
            return new(format, size, size, data);
        }
        return new(size, size, TextureRole.Color, 4, [Chain(TextureFormat.Bc7, 1), Chain(TextureFormat.Astc4x4, 2)]);
    }

    private string WriteAssets()
    {
        string assets = At("Assets");
        Directory.CreateDirectory(assets);
        File.WriteAllText(Path.Combine(assets, "manifest.json"), """{ "meshes": { "rock": { "path": "rock.mlod", "stream": true } } }""");
        using (var file = File.Create(Path.Combine(assets, "rock.mlod"))) Details().Write(file);
        using (var file = File.Create(Path.Combine(assets, "bark.mtex"))) Texture(256).Save(file);
        return assets;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StreamedMeshesReadTheirLevelsFromTheFile(bool packed)
    {
        string folder = WriteAssets();
        if (packed) AssetPacks.Write(folder, folder = At("packs"));
        var assets = packed ? Assets.LoadPacks(folder) : Assets.LoadDirectory(folder);
        var rock = assets.Streamed("rock");
        var source = Details();
        Assert.Equal(12, rock.Collider!.TriangleCount);
        var levels = rock.Levels(new(Vector4.One, 0, 1));
        Assert.Equal(3, levels.Length);
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(i < 2, levels[i].Stored != null);
            Assert.Same(i < 2 ? levels[i + 1] : null, levels[i].Standby);
            Assert.Equal(source.Levels[i].Mesh.Vertices, levels[i].Vertices);
            Assert.Equal(source.Levels[i].Mesh.Indices, levels[i].Indices);
        }
        Assert.Same(rock.Stored[0], assets.Mesh("rock").Stored);
        Assert.Throws<InvalidDataException>(() => assets.Details("rock"));
        Assert.Equal(3, assets.Metadata.Single().Levels!.Count);
        using var stopped = new CancellationTokenSource();
        stopped.Cancel();
        Assert.Throws<OperationCanceledException>(() => rock.Stored[0].Load(stopped.Token));
    }

    [Theory]
    [InlineData("""{ "path": "rock.mlod", "stream": false }""")]
    [InlineData("""{ "path": "rock.mlod", "strem": true }""")]
    [InlineData("""{ "stream": true }""")]
    [InlineData("""{ "path": "rock.obj", "stream": true }""")]
    public void InvalidStreamedEntriesAreRejected(string entry)
    {
        string folder = WriteAssets();
        File.WriteAllText(Path.Combine(folder, "manifest.json"), $$"""{ "meshes": { "rock": {{entry}} } }""");
        Assert.Contains("'rock'", Assert.Throws<InvalidDataException>(() => Assets.LoadDirectory(folder)).Message);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void StreamedImagesRestoreAnyNumberOfLevels(int more)
    {
        AssetPacks.Write(WriteAssets(), At("packs"));
        AssetPacks.MountDirectory(At("packs"));
        var image = Assets.StreamedImage(typeof(Vertex).Assembly, "bark.mtex", 1, preview: 16);
        var (preview, source) = (image.Prepared!, Texture(256));
        Assert.Equal((16, 5), (preview.Width, preview.Levels));
        foreach (var chain in source.Chains)
        {
            var sharper = image.Stored!.Load(preview, chain.Format, 5 + more, default).Chains.Single();
            Assert.Equal(16 << more, sharper.Width);
            Assert.Equal(chain.Data[chain.Offset(4 - more)..], sharper.Data);
        }
        // An image that is small enough has nothing to stream.
        Assert.Null(Assets.StreamedImage(typeof(Vertex).Assembly, "bark.mtex", 1, preview: 256).Stored);
        Assert.Throws<InvalidDataException>(() => Assets.StreamedImage(typeof(Vertex).Assembly, "leaf.mtex", 1));
    }

    [Fact]
    public void PreparationKeepsTheStreamSetting()
    {
        Directory.CreateDirectory(At("Art"));
        File.WriteAllText(At("Game.csproj"), "<Project/>");
        var lines = new List<string> { "vn 0 1 0" };
        for (int y = 0; y < 9; y++)
        for (int x = 0; x < 9; x++) lines.Add(FormattableString.Invariant($"v {x} {MathF.Sin(x * y * .3f):0.000} {y}"));
        for (int y = 0; y < 8; y++)
        for (int x = 0; x < 8; x++)
        {
            int a = y * 9 + x + 1;
            lines.Add($"f {a}//1 {a + 9}//1 {a + 1}//1");
            lines.Add($"f {a + 1}//1 {a + 9}//1 {a + 10}//1");
        }
        File.WriteAllLines(At("Art/hill.obj"), lines);
        void Prepare(string entry)
        {
            File.WriteAllText(At("Art/prepare.json"), $$"""{ "meshes": { "hill": {{entry}} } }""");
            Assert.Equal(0, AssetPrep.Execute(_dir.FullName, [], new StringWriter()));
        }
        Prepare("""{ "source": "hill.obj", "lod": [0.5] }""");
        Assert.Equal(2, Assets.LoadDirectory(At("Assets")).Details("hill").Levels.Count);
        Prepare("""{ "source": "hill.obj", "lod": [0.5], "stream": true }""");
        Assert.Single(Assets.LoadDirectory(At("Assets")).Streamed("hill").Stored);
        Assert.Contains("hill.stream", Assert.Throws<InvalidDataException>(() => Prepare("""{ "source": "hill.obj", "stream": true }""")).Message);
    }
}
