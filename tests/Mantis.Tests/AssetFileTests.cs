using System.Reflection;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

// Mounting assets is process-wide, as for packs.
[Collection("asset packs")]
public sealed class AssetFileTests : IDisposable
{
    private const string Mesh = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n";
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("mantis-files-");

    public void Dispose()
    {
        AssetPacks.Reset();
        _dir.Delete(true);
    }

    private string Project(string name)
    {
        string assets = Path.Combine(_dir.FullName, name);
        Directory.CreateDirectory(Path.Combine(assets, "town"));
        Directory.CreateDirectory(Path.Combine(assets, "Finishes"));
        File.WriteAllText(Path.Combine(assets, "manifest.json"), """{ "meshes": { "rock": "rock.obj", "hut": "town/hut.obj" } }""");
        File.WriteAllText(Path.Combine(assets, "packs.json"), """{ "groups": { "town": ["town/"] } }""");
        File.WriteAllText(Path.Combine(assets, "rock.obj"), Mesh);
        File.WriteAllText(Path.Combine(assets, "town", "hut.obj"), Mesh + "v 0 0 1\nf 1 2 4\n");
        File.WriteAllText(Path.Combine(assets, "notes.txt"), string.Concat(Enumerable.Repeat("plain data ", 200)));
        foreach (var (suffix, role) in new[] { ("color", TextureRole.Color), ("normal", TextureRole.Normal), ("orm", TextureRole.Data) })
            using (var stream = File.Create(Path.Combine(assets, "Finishes", $"brass.{suffix}.mtex")))
                Texture(1024, role).Save(stream);
        return assets;
    }

    // Blocks that differ in half of their bytes in one encoding and repeated blocks in the other. The first compress
    // better by byte position and the others in order, so both ways to store levels occur.
    private static PreparedTexture Texture(int size, TextureRole role)
    {
        TextureChain Chain(TextureFormat format, Func<int, byte> value)
        {
            var data = new byte[PreparedTexture.ChainBytes(format, size, size)];
            for (int i = 0; i < data.Length; i++) data[i] = value(i);
            return new(format, size, size, data);
        }
        var random = new Random(7);
        var noise = new byte[1 << 19];
        random.NextBytes(noise);
        return new(size, size, role, 8, [
            Chain(role == TextureRole.Normal ? TextureFormat.Bc5 : TextureFormat.Bc7, i => i % 16 < 8 ? (byte)(i % 16) : (byte)random.Next(256)),
            Chain(TextureFormat.Astc4x4, i => noise[(i / 48 * 16 + i % 16) % noise.Length])]);
    }

    /// <summary>Stands in for the page: answers from the export's folder and undoes the compression.</summary>
    private sealed class Folder : IAssetDownloads
    {
        private readonly string _path;
        private readonly Dictionary<string, JsonNode> _entries = [];
        public readonly HashSet<string> Groups = [AssetGroups.Core];
        public string Index { get; }

        public Folder(string path, string index)
        {
            _path = path;
            Index = File.ReadAllText(Path.Combine(path, index));
            foreach (var file in JsonNode.Parse(Index)!["files"]!.AsArray())
            {
                _entries.TryAdd((string)file!["file"]!, file);
                foreach (var encoding in file["detail"]?["encodings"]?.AsArray() ?? [])
                    _entries.TryAdd((string)encoding!["file"]!, encoding);
            }
        }

        public byte[] Content(string file)
        {
            byte[] wire = File.ReadAllBytes(Path.Combine(_path, file));
            Assert.Equal((int)_entries[file]["bytes"]!, wire.Length);
            if (_entries[file]["gzip"] != null)
            {
                using var source = new System.IO.Compression.GZipStream(new MemoryStream(wire), System.IO.Compression.CompressionMode.Decompress);
                using var data = new MemoryStream();
                source.CopyTo(data);
                wire = data.ToArray();
            }
            Assert.Equal((int)_entries[file]["size"]!, wire.Length);
            return wire;
        }

        public Task FetchAsync(string group, Action<double> progress, CancellationToken token)
        {
            Groups.Add(group);
            progress(1);
            return Task.CompletedTask;
        }

        public byte[]? Read(string file) => Groups.Contains((string?)_entries[file]["group"] ?? AssetGroups.Core) ? Content(file) : null;
        public void Release(string group) => Groups.Remove(group);
        public readonly List<string> Early = [];
        public void Ahead(string group) => Early.Add(group);
    }

    // An assembly without embedded assets, as in an export.
    private static readonly Assembly Bare = typeof(FactAttribute).Assembly;

    // A curved sheet of vertices, or a file whose accessors share a view and must stay as it is.
    private static byte[] Sheet(int side, string views, string accessors)
    {
        using var body = new MemoryStream();
        using var write = new BinaryWriter(body);
        for (int i = 0; i < side * side; i++)
        {
            write.Write(i % side * .01f);
            write.Write(MathF.Sqrt(i / side + 1));
            write.Write(MathF.Sqrt(i % side + 2) * .5f);
        }
        for (int i = 0; i < side * side; i++) write.Write((byte)(i / 7));
        while (body.Length % 4 != 0) write.Write((byte)0);
        for (int i = 0; i < side * side; i++) write.Write((uint)i);
        string json = $$"""{"asset":{"version":"2.0"},"meshes":[{"primitives":[{"attributes":{"POSITION":0,"COLOR_0":1},"indices":2}]}],"bufferViews":[{{views}}],"accessors":[{{accessors}}],"buffers":[{"byteLength":{{body.Length}}}]}""";
        json = json.PadRight((json.Length + 3) / 4 * 4);
        using var file = new MemoryStream();
        using var glb = new BinaryWriter(file);
        glb.Write(0x46546c67);
        glb.Write(2);
        glb.Write((int)(28 + json.Length + body.Length));
        glb.Write(json.Length);
        glb.Write(0x4e4f534a);
        glb.Write(System.Text.Encoding.ASCII.GetBytes(json));
        glb.Write((int)body.Length);
        glb.Write(0x004e4942);
        glb.Write(body.ToArray());
        return file.ToArray();
    }

    [Fact]
    public void ModelsAndEnvironmentsTravelInAnotherOrder()
    {
        const int side = 61, count = side * side, colors = (count + 3) / 4 * 4;
        string views = $$"""{"buffer":0,"byteLength":{{count * 12}}},{"buffer":0,"byteOffset":{{count * 12}},"byteLength":{{count}}},{"buffer":0,"byteOffset":{{count * 12 + colors}},"byteLength":{{count * 4}}}""";
        string Accessor(int view, int type, string shape) => $$"""{"bufferView":{{view}},"componentType":{{type}},"count":{{count}},"type":"{{shape}}"}""";
        byte[] sheet = Sheet(side, views, string.Join(',', Accessor(0, 5126, "VEC3"), Accessor(1, 5121, "SCALAR"), Accessor(2, 5125, "SCALAR")));
        byte[] shared = Sheet(side, views, string.Join(',', Accessor(0, 5126, "VEC3"), Accessor(1, 5121, "SCALAR"), Accessor(2, 5125, "SCALAR"), Accessor(0, 5126, "VEC3"), Accessor(1, 5121, "SCALAR"), Accessor(2, 5126, "SCALAR")));
        var light = new byte[8 * 4096 + 6];
        for (int i = 0; i + 1 < light.Length; i += 2) BitConverter.TryWriteBytes(light.AsSpan(i), (Half)MathF.Sin(i * .001f + i / 2 % 4));
        Assert.Null(AssetPlanes.Split("shared.glb", shared));
        Assert.Null(AssetPlanes.Split("broken.glb", sheet[..200]));
        Assert.Null(AssetPlanes.Split("notes.txt", light));

        string assets = Project("Assets"), output = Path.Combine(_dir.FullName, "out");
        foreach (var (name, data) in new[] { ("sheet.glb", sheet), ("shared.glb", shared), ("night.mibl", light) })
            File.WriteAllBytes(Path.Combine(assets, name), data);
        var folder = new Folder(output, AssetFiles.Write(assets, output));
        var entries = JsonNode.Parse(folder.Index)!["files"]!.AsArray().ToDictionary(f => (string)f!["path"]!, f => f!);
        Assert.True((bool)entries["sheet.glb"]["planar"]!);
        Assert.True((bool)entries["night.mibl"]["planar"]!);
        Assert.Null(entries["shared.glb"]["planar"]);
        Assert.True((int)entries["sheet.glb"]["bytes"]! < (int)entries["shared.glb"]["bytes"]! * .7);
        AssetFiles.Mount(folder.Index, folder);
        foreach (var (name, data) in new[] { ("sheet.glb", sheet), ("shared.glb", shared), ("night.mibl", light) })
        {
            using var stream = Assets.Open(Bare, name)!;
            using var back = new MemoryStream();
            stream.CopyTo(back);
            Assert.Equal(data, back.ToArray());
        }
    }

    [Fact]
    public void FilesLoadLikeADirectoryAndGroupsArriveOnDemand()
    {
        string assets = Project("Assets"), output = Path.Combine(_dir.FullName, "out");
        var folder = new Folder(output, AssetFiles.Write(assets, output));
        AssetFiles.Mount(folder.Index, folder);
        // A new version of an assembly's assets replaces the cached ones, so ask the source directly.
        using (var notes = Assets.Open(Bare, "notes.txt")!)
            Assert.Equal(File.ReadAllBytes(Path.Combine(assets, "notes.txt")), new BinaryReader(notes).ReadBytes(1 << 20));
        Assert.Null(Assets.Open(Bare, "town/hut.obj"));
        Assert.Null(Assets.Open(Bare, "missing.txt"));

        var core = Assets.Load(Bare);
        Assert.Equal("files", core.Source);
        Assert.Equal(3, core.Mesh("rock").Vertices.Length);
        Assert.Throws<InvalidDataException>(() => core.Mesh("hut"));
        var town = core.LoadGroup("town");
        Assert.Equal(6, town.Wait().Mesh("hut").Vertices.Length);
        Assert.Equal(1, town.Progress);
        Assert.True(core.Unload("town"));
        Assert.Equal([AssetGroups.Core], folder.Groups);
    }

    [Fact]
    public void TexturesStartAsPreviewsAndRestoreEveryEncodingExactly()
    {
        string assets = Project("Assets"), output = Path.Combine(_dir.FullName, "out");
        var folder = new Folder(output, AssetFiles.Write(assets, output));
        AssetFiles.Mount(folder.Index, folder);
        AssetFiles.TakeDetails();
        int added = 0;
        void Count() => added++;
        AssetFiles.DetailsAdded += Count;
        // Finishes are cached per assembly, so use one that no other test asks for.
        var maps = Finishes.Find(typeof(Assert).Assembly, "brass");
        AssetFiles.DetailsAdded -= Count;
        Assert.NotNull(maps);
        Assert.Equal(3, added);
        // Another anisotropy is another set of maps with the same images.
        var flat = Finishes.Find(typeof(Assert).Assembly, "brass", anisotropy: 1)!;
        Assert.Equal((8, 1), (maps.Normal!.Anisotropy, flat.Normal!.Anisotropy));
        Assert.Same(maps.Normal.Image, flat.Normal.Image);
        var details = AssetFiles.TakeDetails();
        Assert.Equal(3, details.Count);
        Assert.Empty(AssetFiles.TakeDetails());
        foreach (var detail in details)
        {
            var preview = detail.Image!.Prepared!;
            Assert.Equal((AssetFiles.PreviewSize, 1024), (preview.Width, detail.Width));
            using var stream = File.OpenRead(Path.Combine(assets, detail.Path));
            var source = PreparedTexture.Load(stream);
            Assert.Equal(source.Chains.Select(c => c.Format), detail.Formats);
            foreach (var chain in source.Chains)
            {
                byte[] levels = detail.Levels(chain.Format, folder.Content(detail.File(chain.Format)));
                Assert.Equal(chain.Data, preview.RestoreLevels(chain.Format, detail.Width, detail.Height, levels).Chains[0].Data);
            }
        }
        var stored = JsonNode.Parse(folder.Index)!["files"]!.AsArray().SelectMany(f => f!["detail"]?["encodings"]?.AsArray() ?? []);
        Assert.Contains(stored, e => e!["planar"] != null);
        Assert.Contains(stored, e => e!["planar"] == null);
    }

    [Fact]
    public void PressedTexturesTravelInPlaceOfTheirBlocks()
    {
        string assets = Project("Assets"), output = Path.Combine(_dir.FullName, "out"), path = Path.Combine(assets, "Finishes", "brass.color.mtex");
        PreparedTexture source;
        using (var stream = File.OpenRead(path)) source = PreparedTexture.Load(stream);
        byte[] pressed = [.. Enumerable.Range(0, 300).Select(i => (byte)(i * 7))];
        using (var stream = File.Create(path)) new PreparedTexture(source.Width, source.Height, source.Role, source.Anisotropy, source.Chains) { Pressed = pressed }.Save(stream);
        var folder = new Folder(output, AssetFiles.Write(assets, output));
        var encodings = JsonNode.Parse(folder.Index)!["files"]!.AsArray().Single(f => (string)f!["path"]! == "Finishes/brass.color.mtex")!["detail"]!["encodings"]!.AsArray();
        // Only the BC blocks have another form. A phone still downloads its own.
        Assert.Equal([true, null], encodings.Select(e => (bool?)e!["pressed"]));
        Assert.Equal(pressed, folder.Content((string)encodings[0]!["file"]!));
    }

    [Fact]
    public void AGroupCanBeFetchedAheadWithoutLoadingIt()
    {
        string assets = Project("Assets"), output = Path.Combine(_dir.FullName, "out");
        var folder = new Folder(output, AssetFiles.Write(assets, output));
        AssetFiles.Mount(folder.Index, folder);
        // No other test loads the assets of this assembly, and loading one twice gives the same object.
        var core = Assets.Load(typeof(Assert).Assembly);
        core.FetchAhead("town");
        Assert.Equal(["town"], folder.Early);
        Assert.DoesNotContain("town", folder.Groups);
        Assert.Throws<ArgumentException>(() => core.FetchAhead("city"));
        // A group that is loaded or on its way needs nothing.
        core.LoadGroup("town").Wait();
        core.FetchAhead("town");
        Assert.Single(folder.Early);
    }

    [Fact]
    public void ShadersShareTheirLinesAndNameTheirVariablesAlike()
    {
        static string Module(string extra, int from) => $$"""
            var<private> shade: vec4<f32>;

            fn light_u0028_vf3_u003b(n_{{from}}: ptr<function, vec3<f32>>, at_{{from}}: vec2<f32>) -> vec3<f32> {
                var sum_{{from}}: vec3<f32>;

            {{extra}}    let _e{{from + 1}} = (*n_{{from}});
                let _e{{from + 2}} = at_{{from}};
                sum_{{from}} = (_e{{from + 1}} * _e{{from + 2}}.x);
                return sum_{{from}};
            }

            @fragment 
            fn main(@builtin(position) position: vec4<f32>) -> @location(0) vec4<f32> {
                let _e{{from}} = position;
                return _e{{from}};
            }

            """.ReplaceLineEndings("\n");
        string assets = Project("Assets"), output = Path.Combine(_dir.FullName, "out");
        string Write(string name, string wgsl)
        {
            File.WriteAllText(Path.Combine(assets, name), new JsonObject { ["format"] = "test", ["wgsl"] = wgsl, ["glsl"] = "a_1 = 1;\n" }.ToJsonString(new() { WriteIndented = true }));
            return name;
        }
        Write("one.surface", Module("", 10));
        Write("town/two.surface", Module("", 700));
        Write("three.screen", Module("    shade = vec4<f32>(1f);\n", 33));
        var folder = new Folder(output, AssetFiles.Write(assets, output));
        AssetFiles.Mount(folder.Index, folder);
        string Read(string name)
        {
            using var stream = Assets.Open(Bare, name)!;
            return (string)JsonNode.Parse(stream)!["wgsl"]!;
        }
        Assert.Null(Assets.Open(Bare, "town/two.surface"));
        folder.Groups.Add("town");
        string one = Read("one.surface"), two = Read("town/two.surface"), three = Read("three.screen");
        Assert.Contains("fn light_u0028_vf3_u003b(_0: ptr<function, vec3<f32>>, _1: vec2<f32>) -> vec3<f32> {\n    var _2: vec3<f32>;", one);
        Assert.Contains("_2 = (_3 * _4.x);", one);
        // The entry point keeps its names, and so does everything outside of functions.
        Assert.Contains("fn main(@builtin(position) position: vec4<f32>)", one);
        Assert.Equal(one[..one.IndexOf("@fragment")], two[..two.IndexOf("@fragment")]);
        Assert.Contains("    shade = vec4<f32>(1f);\n", three);
        Assert.Contains("_e33 = position", three);
        var entries = JsonNode.Parse(folder.Index)!["files"]!.AsArray();
        Assert.Single(entries, e => (string)e!["path"]! == AssetFiles.LinesPath);
        Assert.InRange((int)entries.Single(e => (string)e!["path"]! == "town/two.surface")!["size"]!, 1, 40);
    }

    [Fact]
    public void AnEditRenamesOnlyTheFilesItChanged()
    {
        string assets = Project("Assets");
        string[] Export(string name)
        {
            string output = Path.Combine(_dir.FullName, name);
            AssetFiles.Write(assets, output);
            return [.. Directory.GetFiles(output).Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal)];
        }
        var first = Export("first");
        Assert.Equal(first, Export("again"));
        File.WriteAllText(Path.Combine(assets, "rock.obj"), Mesh.Replace("v 1 0 0", "v 2 0 0"));
        var edited = Export("edited");
        // The rock and the index.
        Assert.Equal(2, first.Except(edited).Count());
        Assert.Equal(2, edited.Except(first).Count());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("not json")]
    [InlineData("""{ "version": 2, "files": [] }""")]
    [InlineData("""{ "version": 1, "files": [{ "path": "a" }] }""")]
    public void RejectsAnIndexItCannotRead(string index) =>
        Assert.Throws<InvalidDataException>(() => AssetFiles.Mount(index, null!));

    [Fact]
    public void WebExportsChooseHowAssetsShip()
    {
        Assert.Equal("files", Cli.GameProject.ParseExport(["export", "web", "--out", "x", "--assets", "files"], null).Assets);
        Assert.Throws<ArgumentException>(() => Cli.GameProject.ParseExport(["export", "desktop", "--out", "x", "--assets", "files"], null));
    }
}
