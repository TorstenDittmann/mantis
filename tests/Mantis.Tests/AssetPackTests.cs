using System.Text;
using Mantis.Cli;
using Mantis.Game;
using Xunit;

namespace Mantis.Tests;

[Collection("asset packs")]
public sealed class AssetPackTests : IDisposable
{
    private const string Triangle = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n";
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("mantis-packs-");

    public void Dispose() => _dir.Delete(true);

    private string Assets => Path.Combine(_dir.FullName, "Assets");

    private void WriteAssets(bool groups = true)
    {
        void Write(string path, string text)
        {
            string file = Path.Combine(Assets, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }
        Write("manifest.json", """
            {
              "materials": { "stone": "#808080" },
              "meshes": { "rock": "props/rock.obj", "house": "town/house.obj", "well": "town/deep/well.obj", "pine": "forest/pine.obj" },
              "prefabs": { "square": "town/square.json" }
            }
            """);
        Write("props/rock.obj", Triangle);
        Write("town/house.obj", Triangle + "v 0 0 1\nf 1 2 4\n");
        Write("town/deep/well.obj", Triangle);
        Write("forest/pine.obj", Triangle);
        // A group prefab may place core meshes and core materials.
        Write("town/square.json", """{ "nodes": [ { "id": "a", "mesh": "house" }, { "id": "b", "mesh": "rock", "material": "stone" } ] }""");
        if (groups) Write("packs.json", """{ "groups": { "town": ["town/"], "forest": ["forest/pine.obj"] } }""");
    }

    private static string[] Ids(Game.Assets assets) => assets.Metadata.Select(m => $"{m.Kind}:{m.Id}").Order().ToArray();

    [Fact]
    public void PacksLoadTheSameIdsAsTheDirectoryWithGroupsSplitOut()
    {
        WriteAssets();
        string packs = Path.Combine(_dir.FullName, "packs");
        var tables = AssetPacks.Write(Assets, packs);
        Assert.Equal(["core", "forest", "town"], tables.Keys.Order());
        Assert.Equal(["forest/pine.obj"], tables["forest"].Entries.Select(e => e.Path));
        Assert.Equal(["town/deep/well.obj", "town/house.obj", "town/square.json"], tables["town"].Entries.Select(e => e.Path));
        Assert.Contains(tables["core"].Entries, e => e.Path == "packs.json");
        Assert.All(tables.Values.SelectMany(t => t.Entries), e =>
            Assert.Equal(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(Assets, e.Path)))), e.Hash));

        foreach (var assets in new[] { Game.Assets.LoadDirectory(Assets), Game.Assets.LoadPacks(packs) })
        {
            Assert.Equal(["material:stone", "mesh:rock"], Ids(assets));
            Assert.Equal(["town", "forest"], assets.Groups);
            Assert.Throws<InvalidDataException>(() => assets.Mesh("house"));
            var town = assets.LoadGroup("town").Wait();
            Assert.Equal(["mesh:house", "mesh:well", "prefab:square"], Ids(town));
            Assert.Equal(6, town.Mesh("house").Indices.Length);
            Assert.Same(assets.Mesh("rock"), town.Mesh("rock"));
            Assert.Same(assets, town.Parent);
            Assert.Equal("town", town.Group);
            Assert.Equal(["a", "b"], town.Prefab("square").Parts.ToArray().Select(p => p.Id));
            Assert.Throws<InvalidDataException>(() => town.Mesh("pine"));
            Assert.Same(town, assets.LoadGroup("town").Wait());
            Assert.Equal(["town"], assets.LoadedGroups);
        }
        Assert.Equal("packs", Game.Assets.LoadPacks(packs).Source);
    }

    [Fact]
    public void SoundsWithOptionsFollowTheirFileIntoAGroup()
    {
        string tone = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Source())!, "..", "fixtures", "audio", "tone-mono.ogg"));
        Directory.CreateDirectory(Path.Combine(Assets, "town"));
        File.Copy(tone, Path.Combine(Assets, "town", "bell.ogg"));
        File.Copy(tone, Path.Combine(Assets, "click.ogg"));
        File.WriteAllText(Path.Combine(Assets, "manifest.json"), """
            { "sounds": { "click": "click.ogg", "bell": { "path": "town/bell.ogg", "stream": true } } }
            """);
        File.WriteAllText(Path.Combine(Assets, "packs.json"), """{ "groups": { "town": ["town/"] } }""");
        string packs = Path.Combine(_dir.FullName, "packs");
        Assert.Equal(["town/bell.ogg"], AssetPacks.Write(Assets, packs)["town"].Entries.Select(e => e.Path));

        foreach (var assets in new[] { Game.Assets.LoadDirectory(Assets), Game.Assets.LoadPacks(packs) })
        {
            Assert.Equal(["sound:click"], Ids(assets));
            Assert.Throws<InvalidDataException>(() => assets.Sound("bell"));
            var town = assets.LoadGroup("town").Wait();
            Assert.Equal(["sound:bell"], Ids(town));
            Assert.True(town.Sound("bell").Streamed);
            Assert.Same(assets.Sound("click"), town.Sound("click"));
        }
    }

    private static string Source([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;

    [Fact]
    public void WithoutGroupsEverythingIsCore()
    {
        WriteAssets(groups: false);
        var assets = Game.Assets.LoadDirectory(Assets);
        Assert.Empty(assets.Groups);
        Assert.Equal(["material:stone", "mesh:house", "mesh:pine", "mesh:rock", "mesh:well", "prefab:square"], Ids(assets));
        Assert.Contains("Declare groups", Assert.Throws<ArgumentException>(() => assets.LoadGroup("town")).Message);
    }

    [Fact]
    public async Task ProgressCancellationAndUnload()
    {
        WriteAssets();
        string packs = Path.Combine(_dir.FullName, "packs");
        AssetPacks.Write(Assets, packs);
        var assets = Game.Assets.LoadPacks(packs);

        using (var cancel = new CancellationTokenSource())
        {
            cancel.Cancel();
            var stopped = assets.LoadGroup("forest", cancel.Token);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => stopped.Task);
            Assert.True(stopped.Task.IsCanceled);
            Assert.False(stopped.IsCompleted);
        }
        var load = assets.LoadGroup("forest");
        var forest = await load.Task;
        Assert.Equal(1, load.Progress);
        Assert.True(load.IsCompleted);
        Assert.Same(forest, load.Assets);
        Assert.Equal(["mesh:pine"], Ids(forest));

        Assert.True(assets.Unload("forest"));
        Assert.False(assets.Unload("forest"));
        Assert.Empty(assets.LoadedGroups);
        Assert.NotSame(forest, assets.LoadGroup("forest").Wait());
    }

    private sealed class Served(byte[] body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(body) });
    }

    // A page that answers every path leaves embedded assets in place, so this never mounts the shared packs.
    [Fact]
    public async Task MountingReportsTheCorePackDownload()
    {
        byte[] page = new byte[200_000];
        var reports = new List<(long Loaded, long? Total)>();
        using var client = new HttpClient(new Served(page));
        Assert.False(await AssetPacks.MountAsync(new Uri("https://example.test/game/assets"), client,
            progress: (loaded, total) => reports.Add((loaded, total))));
        Assert.NotEmpty(reports);
        Assert.True(reports.Zip(reports.Skip(1)).All(p => p.First.Loaded < p.Second.Loaded));
        Assert.Equal((page.Length, (long?)page.Length), reports[^1]);
    }

    [Fact]
    public void HotReloadBringsBackLoadedGroupsWithTheEdits()
    {
        WriteAssets();
        var running = Game.Assets.LoadDirectory(Assets);
        running.LoadGroup("town").Wait();
        File.WriteAllText(Path.Combine(Assets, "town", "house.obj"), Triangle);
        var edited = Game.Assets.LoadDirectory(Assets);
        edited.RestoreGroups(running);
        var load = edited.LoadGroup("town");
        Assert.True(load.IsCompleted);
        Assert.Equal(3, load.Assets.Mesh("house").Indices.Length);
        Assert.Equal(6, running.LoadGroup("town").Wait().Mesh("house").Indices.Length);
        Assert.Equal(["town"], edited.LoadedGroups);

        // A group removed from packs.json is skipped rather than failing the reload.
        File.WriteAllText(Path.Combine(Assets, "packs.json"), """{ "groups": { "forest": ["forest/"] } }""");
        var regrouped = Game.Assets.LoadDirectory(Assets);
        regrouped.RestoreGroups(edited);
        Assert.Empty(regrouped.LoadedGroups);
        Assert.Equal(3, regrouped.Mesh("house").Indices.Length);
    }

    [Fact]
    public void ACorruptEntryFailsItsHash()
    {
        WriteAssets();
        string packs = Path.Combine(_dir.FullName, "packs");
        var tables = AssetPacks.Write(Assets, packs);
        var entry = tables["town"].Find("town/house.obj")!;
        string file = Path.Combine(packs, "town.mpak");
        var bytes = File.ReadAllBytes(file);
        bytes[entry.Offset] ^= 1;
        File.WriteAllBytes(file, bytes);
        var assets = Game.Assets.LoadPacks(packs);
        var error = Assert.Throws<InvalidDataException>(() => assets.LoadGroup("town").Wait());
        Assert.Contains("does not match its hash", error.Message);
    }

    [Fact]
    public void PackTablesRejectDamage()
    {
        WriteAssets();
        string packs = Path.Combine(_dir.FullName, "packs");
        AssetPacks.Write(Assets, packs);
        var bytes = File.ReadAllBytes(Path.Combine(packs, "core.mpak"));
        Assert.NotNull(AssetPack.ReadTable(bytes));
        var wrong = bytes.ToArray();
        wrong[0] = (byte)'X';
        Assert.Throws<InvalidDataException>(() => AssetPack.ReadTable(wrong));
        Assert.Throws<InvalidDataException>(() => AssetPack.ReadTable(bytes.AsMemory(0, 40)));
    }

    [Theory]
    [InlineData("""{ "groups": { "core": ["a/"] } }""", "not 'core'")]
    [InlineData("""{ "groups": { "Town": ["a/"] } }""", "Invalid group name")]
    [InlineData("""{ "groups": { "town": [] } }""", "needs an array")]
    [InlineData("""{ "groups": { "town": ["../a/"] } }""", "invalid path")]
    [InlineData("""{ "groups": { "town": ["manifest.json"] } }""", "core group")]
    [InlineData("""{ "groups": { "a": ["x/"], "b": ["x/"] } }""", "listed twice")]
    [InlineData("""{ "levels": {} }""", "single 'groups'")]
    public void GroupRulesAreValidated(string json, string message)
    {
        var error = Assert.Throws<InvalidDataException>(() => AssetGroups.Read(new MemoryStream(Encoding.UTF8.GetBytes(json))));
        Assert.Contains(message, error.Message);
    }

    [Fact]
    public void TheLongestPatternWins()
    {
        var groups = AssetGroups.Read(new MemoryStream("""{ "groups": { "town": ["town/"], "inn": ["town/inn/", "town/sign.obj"] } }"""u8.ToArray()));
        Assert.Equal("inn", groups.GroupOf("town/inn/bed.obj"));
        Assert.Equal("inn", groups.GroupOf("town/sign.obj"));
        Assert.Equal("town", groups.GroupOf("town/well.obj"));
        Assert.Equal("core", groups.GroupOf("townhall.obj"));
    }

    [Fact]
    public void ExportOptionsParse()
    {
        var all = GameProject.ParseExport(["export", "desktop", "--out", "x", "--target", "all", "--archive", "--assets", "packs"], null);
        Assert.Equal(["win-x64", "linux-x64", "linux-arm64", "osx-arm64", "osx-x64", "osx"], all.Targets);
        Assert.Equal("packs", all.Assets);
        Assert.True(all.Archive);
        var one = GameProject.ParseExport(["export", "desktop", "--out", "x", "--target", "osx,win-x64"], null);
        Assert.Equal(["osx", "win-x64"], one.Targets);
        Assert.Null(one.Assets);
        var web = GameProject.ParseExport(["export", "web", "--out", "x", "--assets", "embedded", "--no-aot"], null);
        Assert.Equal("embedded", web.Assets);
        Assert.False(web.Aot);
        Assert.Throws<ArgumentException>(() => GameProject.ParseExport(["export", "desktop", "--out", "x", "--target", "amiga"], null));
        Assert.Throws<ArgumentException>(() => GameProject.ParseExport(["export", "desktop", "--out", "x", "--archive"], null));
        Assert.Throws<ArgumentException>(() => GameProject.ParseExport(["export", "web", "--out", "x", "--target", "all"], null));
        Assert.Throws<ArgumentException>(() => GameProject.ParseExport(["export", "desktop", "--out", "x", "--assets", "zip"], null));
    }

    [Fact]
    public void GameOwnedHostsAreExecutablesOnMantisNative()
    {
        string Project(string name, string body)
        {
            string dir = Path.Combine(_dir.FullName, name);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, name + ".csproj"), $"<Project Sdk=\"Microsoft.NET.Sdk\">{body}</Project>");
            return dir;
        }
        string host = Project("Fort", """
            <PropertyGroup><OutputType>Exe</OutputType><AssemblyName>FortGame</AssemblyName><Product>Fort Night</Product></PropertyGroup>
            <ItemGroup><ProjectReference Include="../../src/Mantis.Native/Mantis.Native.csproj" /></ItemGroup>
            """);
        string file = OwnedHost.Find(host)!;
        Assert.Equal(Path.Combine(host, "Fort.csproj"), file);
        Assert.Equal("FortGame", OwnedHost.AssemblyName(file));
        Assert.Equal("Fort Night", GameProject.ShipInfo.Read(host, file).Name);
        Assert.Null(OwnedHost.Find(Path.Combine(_dir.FullName, "missing")));
        Assert.Throws<ArgumentException>(() => OwnedHost.Find(Project("Library", "<ItemGroup><ProjectReference Include=\"Mantis.Native.csproj\" /></ItemGroup>")));
        Assert.Throws<ArgumentException>(() => OwnedHost.Find(Project("Tool", "<PropertyGroup><OutputType>Exe</OutputType></PropertyGroup>")));
        string plain = Project("Plain", "<PropertyGroup><OutputType>Exe</OutputType></PropertyGroup><ItemGroup><PackageReference Include=\"Mantis.Native\" /></ItemGroup>");
        Assert.Equal("Plain", OwnedHost.AssemblyName(OwnedHost.Find(plain)!));
    }

    [Fact]
    public void UniversalExecutablesHoldBothSlices()
    {
        static byte[] Thin(uint cpu, uint sub, int size)
        {
            var bytes = new byte[size];
            BitConverter.GetBytes(0xfeedfacfu).CopyTo(bytes, 0);
            BitConverter.GetBytes(cpu).CopyTo(bytes, 4);
            BitConverter.GetBytes(sub).CopyTo(bytes, 8);
            bytes[^1] = (byte)cpu;
            return bytes;
        }
        string arm = Path.Combine(_dir.FullName, "arm"), intel = Path.Combine(_dir.FullName, "intel"), fat = Path.Combine(_dir.FullName, "fat");
        File.WriteAllBytes(arm, Thin(0x0100000c, 0, 70000));
        File.WriteAllBytes(intel, Thin(0x01000007, 3, 5000));
        MachO.WriteUniversal([arm, intel], fat);
        var bytes = File.ReadAllBytes(fat);
        uint Big(int at) => System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(at));
        Assert.Equal(0xcafebabe, Big(0));
        Assert.Equal(2u, Big(4));
        Assert.Equal(0x0100000cu, Big(8));
        Assert.Equal(16384u, Big(16));
        Assert.Equal(70000u, Big(20));
        Assert.Equal(0x01000007u, Big(28));
        Assert.Equal(3u, Big(32));
        Assert.Equal(16384u * 6, Big(36));
        Assert.Equal(File.ReadAllBytes(intel), bytes.AsSpan((int)Big(36), 5000).ToArray());
        Assert.Equal(File.ReadAllBytes(arm), bytes.AsSpan(16384, 70000).ToArray());
    }
}
