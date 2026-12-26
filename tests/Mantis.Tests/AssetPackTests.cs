using System.Text;
using System.Xml.Linq;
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
    public async Task GroupLeasesReleaseOnlyTheirOwnInterest()
    {
        WriteAssets();
        var assets = Game.Assets.LoadDirectory(Assets);
        using var token = new CancellationTokenSource();
        using var first = assets.AcquireGroup("town", token.Token);
        using var second = assets.AcquireGroup("town");
        token.Cancel();
        first.Dispose();
        var town = await second.Task;
        Assert.Contains("town", assets.LoadedGroups);
        using var third = town.AcquireGroup("town");
        Assert.Same(town, await third.Task);
        Assert.False(assets.Unload("town"));
        second.Dispose();
        Assert.Contains("town", assets.LoadedGroups);
        third.Dispose();
        Assert.Empty(assets.LoadedGroups);
        var pinned = assets.LoadGroup("forest");
        using (var shared = assets.AcquireGroup("forest")) Assert.Same(await pinned.Task, await shared.Task);
        Assert.True(assets.Unload("forest"));
    }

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
    public void BrokenFilesOfEveryGroupAreNamedAtOnce()
    {
        WriteAssets();
        foreach (string path in new[] { "town/house.obj", "forest/pine.obj" }) File.WriteAllText(Path.Combine(Assets, path), "broken");
        string[] groups = ["Asset 'house' (Assets/town/house.obj)", "Asset 'pine' (Assets/forest/pine.obj)"];
        string[] Named(Action load) => [.. Assert.Throws<InvalidDataException>(load).Message.Split(Environment.NewLine)
            .Select(line => line[..line.IndexOf(" failed to load.", StringComparison.Ordinal)])];
        Assert.Equal(groups, Named(() => Game.Assets.LoadDirectory(Assets).LoadAllGroups()));
        // The prefab in the town uses the rock. It is not broken itself, so nothing says so.
        File.WriteAllText(Path.Combine(Assets, "props/rock.obj"), "broken");
        File.WriteAllText(Path.Combine(Assets, "town/house.obj"), Triangle);
        Assert.Equal(["Asset 'rock' (Assets/props/rock.obj)", groups[1]], Named(() => Game.Assets.LoadDirectory(Assets)));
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
        Assert.Equal(["xbox-pc"], GameProject.ParseExport(["export", "desktop", "--out", "x", "--target", "xbox-pc"], null).Targets);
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
    public void XboxPackagesDescribeTheGame()
    {
        string file = Path.Combine(_dir.FullName, "Game.csproj");
        XboxPackage Read(string version, string more = "")
        {
            File.WriteAllText(file, $"<Project><PropertyGroup><Product>Tom &amp; Mia</Product><Version>{version}</Version>" +
                $"<MantisBundleId>dev.example.tom</MantisBundleId><MantisIcon>icon.png</MantisIcon>{more}</PropertyGroup></Project>");
            return XboxPackage.Read(GameProject.ShipInfo.Read(_dir.FullName, file), file);
        }
        var pixels = new byte[512 * 512 * 4];
        for (int i = 0; i < pixels.Length; i += 4) (pixels[i], pixels[i + 3]) = ((byte)200, i % (512 * 4) < 256 * 4 ? (byte)255 : (byte)0);
        File.WriteAllBytes(Path.Combine(_dir.FullName, "icon.png"), AssetPrep.Png(512, 512, pixels));

        string target = Path.Combine(_dir.FullName, "xbox");
        var draft = Read("1.2.3-beta");
        Assert.True(draft.Placeholder);
        draft.Write(target, "Tom  Mia.exe");
        var game = XDocument.Load(Path.Combine(target, "game", "MicrosoftGame.config")).Root!;
        Assert.Equal(["dev.example.tom", "CN=Example", "1.2.3.0"], game.Element("Identity")!.Attributes().Select(a => a.Value));
        Assert.Equal("Tom  Mia.exe", (string?)game.Element("ExecutableList")!.Element("Executable")!.Attribute("Name"));
        Assert.Equal("Tom & Mia", (string?)game.Element("ShellVisuals")!.Attribute("DefaultDisplayName"));
        // Games without Xbox services must leave these out.
        Assert.Null(game.Element("MSAAppId"));
        Assert.Null(game.Element("TitleId"));
        foreach (var (name, size) in new[] { ("StoreLogo", 100), ("Square150x150Logo", 150), ("Square44x44Logo", 44), ("Square480x480Logo", 480) })
        {
            string path = ((string)game.Element("ShellVisuals")!.Attribute(name)!).Replace('\\', Path.DirectorySeparatorChar);
            using var stream = File.OpenRead(Path.Combine(target, "game", path));
            var logo = Mantis.Game.Assets.ReadPng(stream);
            Assert.Equal((size, size), (logo.Width, logo.Height));
            Assert.Equal([200, 0, 0, 255], logo.Pixels[..4]);
            Assert.Equal(0, logo.Pixels[^1]);
        }
        using (var stream = File.OpenRead(Path.Combine(target, "game", "logos", "SplashScreenImage.png")))
        {
            var splash = Mantis.Game.Assets.ReadPng(stream);
            Assert.Equal((1920, 1080), (splash.Width, splash.Height));
            Assert.Equal([0, 0, 0, 255], splash.Pixels[..4]);
            Assert.Equal([200, 0, 0, 255], splash.Pixels.AsSpan((540 * 1920 + 800) * 4, 4).ToArray());
        }
        Assert.DoesNotContain("\n", File.ReadAllText(Path.Combine(target, "package.cmd")).Replace("\r\n", ""));

        const string identity = "<MantisXboxName>12Studio.Tom</MantisXboxName><MantisXboxPublisher>CN=ABCD-12</MantisXboxPublisher>" +
            "<MantisXboxPublisherName>Studio</MantisXboxPublisherName>";
        var ready = Read("2", identity + "<MantisXboxStoreId>9NBLGGH4R315</MantisXboxStoreId>");
        Assert.False(ready.Placeholder);
        Assert.Equal(("12Studio.Tom", "CN=ABCD-12", "2.0.0.0"), (ready.Name, ready.Publisher, ready.Version));
        Assert.Throws<ArgumentException>(() => Read("1.0", "<MantisXboxName>Half</MantisXboxName>"));
        Assert.Throws<ArgumentException>(() => Read("1.0", identity + "<MantisXboxStoreId>short</MantisXboxStoreId>"));
        foreach (string version in new[] { "1.2.3.4", "1.70000", "0.0.0" }) Assert.Throws<ArgumentException>(() => Read(version));
        File.WriteAllBytes(Path.Combine(_dir.FullName, "icon.png"), AssetPrep.Png(128, 128, new byte[128 * 128 * 4]));
        Assert.Contains("512", Assert.Throws<ArgumentException>(() => Read("1.0")).Message);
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
