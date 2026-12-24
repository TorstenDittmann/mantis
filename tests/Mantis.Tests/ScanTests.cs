using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Mantis.Cli;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ScanTests : IDisposable
{
    private readonly DirectoryInfo _project = Directory.CreateTempSubdirectory("mantis-scan-");
    private string At(string relative) => Path.Combine(_project.FullName, relative);

    public ScanTests()
    {
        File.WriteAllText(At("Game.csproj"), "<Project/>");
        _project.CreateSubdirectory("Art");
    }

    public void Dispose() => _project.Delete(recursive: true);

    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAIAAAB7QOjdAAAABUlEQVR4nGNgEEBjomEAAAAKSURBVFaz9IkHAAKgAR4O7cnFAAAAAElFTkSuQmCC");

    // A closed lumpy stone, unwrapped with a seam from pole to pole like most scans have somewhere.
    internal static Mesh Stone(int around = 96, int up = 48)
    {
        var vertices = new Vertex[(around + 1) * (up + 1)];
        for (int y = 0; y <= up; y++)
            for (int x = 0; x <= around; x++)
            {
                float a = x % around * MathF.Tau / around, b = y * MathF.PI / up;
                var n = y == 0 ? Vector3.UnitY : y == up ? -Vector3.UnitY : new Vector3(MathF.Sin(b) * MathF.Cos(a), MathF.Cos(b), MathF.Sin(b) * MathF.Sin(a));
                float r = 1 + .08f * MathF.Sin(5 * n.X + 1) * MathF.Cos(4 * n.Y) + .03f * MathF.Sin(11 * n.Z + 2 * n.X);
                vertices[y * (around + 1) + x] = new(n * r, n, Vector4.One, new((float)x / around, (float)y / up));
            }
        var indices = new List<uint>();
        for (int y = 0; y < up; y++)
            for (int x = 0; x < around; x++)
            {
                uint i = (uint)(y * (around + 1) + x), j = i + (uint)around + 1;
                if (y > 0) indices.AddRange([i, i + 1, j + 1]);
                if (y < up - 1) indices.AddRange([i, j + 1, j]);
            }
        return new(vertices, [.. indices]);
    }

    private static readonly byte[] NoMaterials = Encoding.UTF8.GetBytes("{}");

    private static ScanBuilder.Result Build(Mesh mesh, bool collision = false, int triangles = 1024) =>
        ScanBuilder.Build([new(mesh, Matrix4x4.Identity, 0)], new(triangles, [.25f, .06f], collision), NoMaterials, default);

    private static ScanGeometry Open(byte[] bytes) => ScanGeometry.Read(new MemoryStream(bytes, false), (at, target) => bytes.AsSpan((int)at, target.Length).CopyTo(target), "stone");

    private static (Vertex[] Vertices, uint[] Indices) LevelOf(ScanPart part, int level) =>
        level < part.Stored.Count ? part.Stored[level].Load(default) : ([.. part.Coarsest.Vertices], [.. part.Coarsest.Indices]);

    [Fact]
    public void PartsStayClosedWhateverLevelEachOfThemDraws()
    {
        var source = Stone();
        var scan = Open(Build(source).Bytes);
        Assert.InRange(scan.Parts.Count, 8, 16);
        Assert.Equal(source.IndexCount / 3, scan.Parts.Sum(static p => p.Levels[0].Triangles));
        Assert.All(scan.Parts, static p => Assert.Equal(3, p.Levels.Count));
        for (int seed = 0; seed < 6; seed++)
        {
            // The first three choose one level for all parts, the others mix them.
            var pick = new Random(seed);
            var edges = new Dictionary<(Vector3, Vector3), int>();
            foreach (var part in scan.Parts)
            {
                var (vertices, indices) = LevelOf(part, seed < 3 ? seed : pick.Next(3));
                for (int i = 0; i < indices.Length; i++)
                {
                    var (a, b) = (vertices[indices[i]].Position, vertices[indices[i % 3 == 2 ? i - 2 : i + 1]].Position);
                    Assert.NotEqual(a, b);
                    edges[(a, b)] = edges.GetValueOrDefault((a, b)) + 1;
                }
            }
            Assert.All(edges, e => Assert.Equal(e.Value, edges.GetValueOrDefault((e.Key.Item2, e.Key.Item1))));
        }
    }

    [Fact]
    public void LevelsShrinkAndStayWithinTheErrorTheyName()
    {
        var source = Stone();
        var built = Build(source);
        var scan = Open(built.Bytes);
        Assert.Equal(source.IndexCount / 3, built.LevelTriangles[0]);
        Assert.InRange(built.LevelTriangles[1], source.IndexCount / 3 * .2, source.IndexCount / 3 * .3);
        // Parts this small are mostly border, which every level keeps.
        Assert.InRange(built.LevelTriangles[2], source.IndexCount / 3 * .05, source.IndexCount / 3 * .15);
        foreach (var part in scan.Parts)
        {
            Assert.Equal(0, part.Levels[0].Error);
            var fine = LevelOf(part, 0).Vertices;
            for (int l = 1; l < part.Levels.Count; l++)
            {
                Assert.InRange(part.Levels[l].Error, part.Levels[l - 1].Error + 1e-6f, .15f);
                var (vertices, indices) = LevelOf(part, l);
                float worst = fine.Max(v => Enumerable.Range(0, indices.Length / 3).Min(t =>
                    Away(v.Position, vertices[indices[3 * t]].Position, vertices[indices[3 * t + 1]].Position, vertices[indices[3 * t + 2]].Position)));
                Assert.InRange(worst, 0, part.Levels[l].Error * 1.01f + scan.Step);
            }
        }
    }

    // Distance to a triangle, by clamping to its plane or to the nearest edge.
    internal static float Away(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        bool Inside(Vector3 u, Vector3 v) => Vector3.Dot(Vector3.Cross(v - u, p - u), n) >= 0;
        if (Inside(a, b) && Inside(b, c) && Inside(c, a)) return MathF.Abs(Vector3.Dot(p - a, n));
        float Edge(Vector3 u, Vector3 v) => Vector3.Distance(p, u + (v - u) * Math.Clamp(Vector3.Dot(p - u, v - u) / (v - u).LengthSquared(), 0, 1));
        return MathF.Min(Edge(a, b), MathF.Min(Edge(b, c), Edge(c, a)));
    }

    [Fact]
    public void TheFinestLevelIsTheSourceOnAFineGrid()
    {
        var source = Stone(48, 24);
        var built = Build(source, collision: true);
        var scan = Open(built.Bytes);
        var stored = scan.Parts.SelectMany(static p => LevelOf(p, 0).Vertices).ToArray();
        Assert.InRange(scan.Step, 1e-7f, 1e-3f);
        // No triangle uses the last corner of either pole.
        foreach (var v in source.Indices.Distinct().Select(i => source.Vertices[(int)i]))
            Assert.Contains(stored, s => Vector3.Distance(s.Position, v.Position) <= scan.Step && Vector3.Dot(Vector3.Normalize(s.Normal), v.Normal) > .9999f
                && Vector2.Distance(s.UV, v.UV) < 1e-4f);
        Assert.Equal(source.IndexCount / 3, scan.Collider!.TriangleCount);
        Assert.True(scan.Collider.Raycast(new(0, 5, 0), -Vector3.UnitY, 10, out _));
        // Threads must not decide what a file holds.
        Assert.Equal(built.Bytes, Build(source, collision: true).Bytes);
    }

    [Fact]
    public void DamagedFilesAreRefused()
    {
        var bytes = Build(Stone(48, 24), collision: true, triangles: 512).Bytes;
        void Try(byte[] data)
        {
            try
            {
                foreach (var part in Open(data).Parts)
                    foreach (var stored in part.Stored) stored.Load(default);
            }
            catch (InvalidDataException) { }
        }
        Assert.Throws<InvalidDataException>(() => Open(bytes[..^1]));
        Assert.Throws<InvalidDataException>(() => Open([]));
        int head = 64 + BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(12));
        foreach (byte value in new byte[] { 0, 1, 127, 255 })
            for (int i = 0; i < head; i++)
            {
                byte[] damaged = [.. bytes];
                damaged[i] = value;
                Try(damaged);
            }
        var random = new Random(3);
        for (int i = 0; i < 200; i++)
        {
            byte[] damaged = [.. bytes];
            damaged[random.Next(head, bytes.Length)] ^= (byte)random.Next(1, 256);
            Try(damaged);
        }
    }

    // The stone as a glTF file with a picture beside it.
    private void WriteArt(string recipe, string name = "stone")
    {
        var mesh = Stone(64, 32);
        using var bin = new MemoryStream();
        using (var writer = new BinaryWriter(bin, Encoding.UTF8, leaveOpen: true))
        {
            foreach (var v in mesh.Vertices)
                foreach (float f in new[] { v.Position.X, v.Position.Y, v.Position.Z, v.Normal.X, v.Normal.Y, v.Normal.Z, v.UV.X, v.UV.Y }) writer.Write(f);
            foreach (uint i in mesh.Indices) writer.Write(i);
        }
        int n = mesh.VertexCount, m = mesh.IndexCount;
        var (min, max) = (mesh.Vertices.Aggregate(Vector3.One * 9, static (a, v) => Vector3.Min(a, v.Position)), mesh.Vertices.Aggregate(Vector3.One * -9, static (a, v) => Vector3.Max(a, v.Position)));
        File.WriteAllBytes(At($"Art/{name}.bin"), bin.ToArray());
        File.WriteAllBytes(At("Art/stone.png"), Png);
        File.WriteAllText(At($"Art/{name}.gltf"), FormattableString.Invariant($$"""
            {
              "asset":{"version":"2.0"},"buffers":[{"uri":"{{name}}.bin","byteLength":{{n * 32 + m * 4}}}],
              "bufferViews":[{"buffer":0,"byteLength":{{n * 32}},"byteStride":32},{"buffer":0,"byteOffset":{{n * 32}},"byteLength":{{m * 4}}}],
              "accessors":[{"bufferView":0,"componentType":5126,"count":{{n}},"type":"VEC3","min":[{{min.X}},{{min.Y}},{{min.Z}}],"max":[{{max.X}},{{max.Y}},{{max.Z}}]},
                {"bufferView":0,"byteOffset":12,"componentType":5126,"count":{{n}},"type":"VEC3"},
                {"bufferView":0,"byteOffset":24,"componentType":5126,"count":{{n}},"type":"VEC2"},
                {"bufferView":1,"componentType":5125,"count":{{m}},"type":"SCALAR"}],
              "images":[{"uri":"stone.png"}],"textures":[{"source":0}],"materials":[{"name":"granite","pbrMetallicRoughness":{"baseColorTexture":{"index":0},"metallicFactor":0} }],
              "scenes":[{"nodes":[0]}],"nodes":[{"mesh":0,"translation":[0,2,0]}],
              "meshes":[{"primitives":[{"attributes":{"POSITION":0,"NORMAL":1,"TEXCOORD_0":2},"indices":3,"material":0}]}]
            }
            """));
        File.WriteAllText(At("Art/prepare.json"), recipe);
    }

    private const string Credit = """{ "title": "Stone", "author": "A. Mason", "license": "CC-BY-4.0", "source": "https://example.com/stone" }""";
    private int Prepare(params string[] args) => AssetPrep.Execute(_project.FullName, args, TextWriter.Null);
    private string Failure(string recipe)
    {
        File.WriteAllText(At("Art/prepare.json"), recipe);
        return Assert.Throws<InvalidDataException>(() => Prepare()).Message;
    }

    [Fact]
    public void APreparedScanLoadsWithItsLevelsMaterialsAndCredit()
    {
        WriteArt($$"""
            {
              "textures": {},
              "scans": { "stone": { "source": "stone.gltf", "triangles": 1024, "collision": true }, "copy": "stone.gltf" },
              "licenses": { "stone.gltf": {{Credit}} }
            }
            """);
        Assert.Equal(0, Prepare());
        Assert.Equal(0, Prepare("--check"));
        var assets = Assets.LoadDirectory(At("Assets"));
        var scan = assets.Scan("stone");
        // Placements of the source are part of the scan.
        Assert.InRange(scan.Bounds.Min.Y, .8f, 1.2f);
        Assert.Equal(64 * 31 * 2, scan.Collider!.TriangleCount);
        Assert.Null(assets.Scan("copy").Collider);
        Assert.Equal(scan.Geometry.Parts.Count, scan.Meshes.Count);
        Assert.All(scan.Meshes, static levels =>
        {
            Assert.NotNull(levels[0].Maps!.BaseColor);
            Assert.Same(levels[1], levels[0].Standby);
            Assert.Null(levels[^1].Stored);
        });
        var world = new ResidentScene();
        int[] handles = scan.AddTo(world, Matrix4x4.CreateTranslation(3, 0, 0));
        Assert.Equal(scan.Meshes.Sum(static l => l.Count), handles.Length);
        // A game can show who made it, and the change that preparing made is on record.
        var credit = Assert.Single(assets.Credits);
        Assert.Equal("Stone by A. Mason, CC-BY-4.0", credit.ToString());
        Assert.Contains("simplified", credit.Changes);
        Assert.Contains("https://example.com/stone", AssetCredit.Format(assets.Credits));

        // Packs keep both, and read parts of the file.
        AssetPacks.Write(At("Assets"), At("Packs"));
        var packed = Assets.LoadPacks(At("Packs"));
        Assert.Equal(credit, Assert.Single(packed.Credits));
        Assert.Equal(scan.Meshes[0][0].Vertices, packed.Scan("stone").Meshes[0][0].Vertices);

        // Another recipe entry leaves the scan alone, and another setting does not.
        string before = Assert.Single(Directory.GetFiles(At("Assets/Prepared"), "*.mscan"), f => new FileInfo(f).Length == Directory.GetFiles(At("Assets/Prepared"), "*.mscan").Max(static p => new FileInfo(p).Length));
        File.WriteAllText(At("Art/prepare.json"), File.ReadAllText(At("Art/prepare.json")).Replace("\"textures\": {},", "\"textures\": {}, \"materials\": { \"red\": \"#ff0000\" },"));
        Assert.Equal(0, Prepare());
        Assert.True(File.Exists(before));
        File.WriteAllText(At("Art/prepare.json"), File.ReadAllText(At("Art/prepare.json")).Replace("1024", "512"));
        Assert.Equal(1, Prepare("--check"));
        Assert.Equal(0, Prepare());
        Assert.False(File.Exists(before));
    }

    [Fact]
    public void AScanWithoutACreditIsRefused()
    {
        WriteArt("{}");
        const string Scan = "\"textures\": {}, \"scans\": { \"stone\": \"stone.gltf\" }";
        Assert.Contains("needs an entry for 'stone.gltf' in 'licenses'", Failure($"{{ {Scan} }}"));
        Assert.Contains("needs an entry", Failure($$"""{ {{Scan}}, "licenses": { "stone.gltf": "CC0-1.0" } }"""));
        Assert.Contains("'licenses.stone.gltf.author'", Failure($$"""{ {{Scan}}, "licenses": { "stone.gltf": { "title": "Stone", "license": "CC0-1.0" } } }"""));
        Assert.Contains("Unknown setting 'licenses.stone.gltf.by'", Failure($$"""{ {{Scan}}, "licenses": { "stone.gltf": { "by": "me" } } }"""));
    }

    [Theory]
    [InlineData("\"lod\": [0.5, 0.5]", "strictly decreasing")]
    [InlineData("\"lod\": []", "1 to 4 ratios")]
    [InlineData("\"triangles\": 100", "256 to 262144")]
    [InlineData("\"triangles\": \"many\"", "256 to 262144")]
    [InlineData("\"collision\": 1", "true or false")]
    [InlineData("\"levels\": 3", "Unknown setting 'scans.stone.levels'")]
    public void WrongScanSettingsAreNamed(string setting, string message)
    {
        WriteArt("{}");
        Assert.Contains(message, Failure($$"""{ "textures": {}, "scans": { "stone": { "source": "stone.gltf", {{setting}} } }, "licenses": { "stone.gltf": {{Credit}} } }"""));
    }

    [Fact]
    public void AStreamedSceneKeepsTheLevelsOfItsTexturesInStorage()
    {
        WriteArt("{}");
        // Large enough that a preview is smaller than the picture.
        File.WriteAllBytes(At("Art/stone.png"), AssetPrep.Png(512, 512, new byte[512 * 512 * 4]));
        File.WriteAllText(At("Art/prepare.json"), """{ "textures": {}, "scenes": { "stone": { "source": "stone.gltf", "stream": true } } }""");
        Assert.Equal(0, Prepare());
        var streamed = Assets.LoadDirectory(At("Assets")).Scene("stone").Primitives[0].Mesh.Maps!.BaseColor!.Image;
        Assert.NotNull(streamed.Stored);
        // The unwrap covers the stone once, so one repeat of the picture is some units wide.
        Assert.InRange(streamed.Stored.Span, 2, 12);
        File.WriteAllText(At("Art/prepare.json"), """{ "textures": {}, "scenes": { "stone": "stone.gltf" } }""");
        Assert.Equal(1, Prepare("--check"));
        Assert.Equal(0, Prepare());
        Assert.Null(Assets.LoadDirectory(At("Assets")).Scene("stone").Primitives[0].Mesh.Maps!.BaseColor!.Image.Stored);

        Assert.Contains("must agree on 'stream'", Failure("""{ "textures": {}, "scenes": { "a": { "source": "stone.gltf", "stream": true }, "b": "stone.gltf" } }"""));
        Assert.Contains("needs a glTF source and a 'textures' section", Failure("""{ "scenes": { "a": { "source": "stone.gltf", "stream": true } } }"""));
        Assert.Contains("Unknown setting 'scenes.a.lod'", Failure("""{ "scenes": { "a": { "source": "stone.gltf", "lod": 1 } } }"""));
    }
}
