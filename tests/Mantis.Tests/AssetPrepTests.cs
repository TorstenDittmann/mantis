using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Cli;
using Mantis.Game;
using Xunit;

namespace Mantis.Tests;

public sealed class AssetPrepTests : IDisposable
{
    // The RGB and RGBA fixtures from AssetTests.
    private const string Rgb = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAIAAAB7QOjdAAAABUlEQVR4nGNgEEBjomEAAAAKSURBVFaz9IkHAAKgAR4O7cnFAAAAAElFTkSuQmCC";
    private const string Rgba = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAAFCAYAAABvsz2cAAAABUlEQVR4nGNgEEBjomEAAAAhSURBVFaz9IkvamVUtfCO8wECJlUoYPYKiU23BAIWmAgA1ZQI6/erilwAAAAASUVORK5CYII=";
    private const string Spec = """
        {
          "sprites":{"b":"tall.png","a":"tiny.png","copy":"tiny.png"},
          "meshes":{"ship":"boat.obj"}, "materials":{"red":"#ff0000"},
          "license":"Original art", "licenses":{"boat.obj":"Artist credit"}
        }
        """;

    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("mantis-prepare-");
    private string FileAt(string path) => Path.Combine(_dir.FullName, path);

    public AssetPrepTests()
    {
        _dir.CreateSubdirectory("Art");
        _dir.CreateSubdirectory("Assets");
        File.WriteAllText(FileAt("Game.csproj"), "<Project/>");
        File.WriteAllText(FileAt("Assets/manifest.json"), "{}\n");
        File.WriteAllText(FileAt("Art/prepare.json"), Spec);
        File.WriteAllText(FileAt("Art/boat.obj"), "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3");
        File.WriteAllBytes(FileAt("Art/tall.png"), Convert.FromBase64String(Rgba));
        File.WriteAllBytes(FileAt("Art/tiny.png"), Convert.FromBase64String(Rgb));
    }

    public void Dispose()
    {
        // Git writes its objects as read-only files, which Windows does not delete.
        foreach (var file in _dir.EnumerateFiles("*", SearchOption.AllDirectories)) file.Attributes = FileAttributes.Normal;
        _dir.Delete(recursive: true);
    }

    private string CommandResult(int expected, params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Command.Execute(["prepare", "--project", _dir.FullName, .. args], output, error);
        Assert.True(expected == code, $"Expected exit {expected}, got {code}. {error} {output}");
        return code == 2 ? error.ToString() : output.ToString();
    }

    private JsonNode Prepare() => JsonNode.Parse(CommandResult(0))!;
    private JsonNode Metadata() => JsonNode.Parse(File.ReadAllText(FileAt("Assets/Prepared/metadata.json")))!;

    [Fact]
    public void FontsAreCopiedIntoThePreparedManifest()
    {
        File.Copy(Path.Combine(FontTests.Fixtures, "NotoSans-CondensedBold.woff2"), FileAt("Art/title.woff2"));
        File.WriteAllText(FileAt("Art/prepare.json"), """{"fonts":{"title":"title.woff2"}}""");
        Assert.Equal(1, (int)Prepare()["fonts"]!);
        var font = Assets.LoadDirectory(FileAt("Assets")).Font("title");
        Assert.Equal("Noto Sans", font.Family);
        Assert.Equal(700, font.Weight);
        File.WriteAllText(FileAt("Art/prepare.json"), """{"fonts":{"title":"title.png"}}""");
        Assert.Contains("needs .ttf or .otf or .woff or .woff2", CommandResult(2));
    }

    [Fact]
    public void SheetsAndMapsArePreparedWithEveryFileTheyName()
    {
        Directory.CreateDirectory(FileAt("Art/maps"));
        foreach (string file in Directory.GetFiles(FlatImportTests.Fixture("tiled"))) File.Copy(file, FileAt("Art/maps/" + Path.GetFileName(file)));
        File.Copy(FlatImportTests.Fixture("aseprite/player.aseprite"), FileAt("Art/hero.aseprite"));
        File.WriteAllText(FileAt("Art/prepare.json"), """
            {"sheets":{"hero":"hero.aseprite"},"maps":{"cave":"maps/cave.tmx"},"licenses":{"hero.aseprite":"MIT","maps/ground.png":"Original"}}
            """);
        var report = Prepare();
        Assert.Equal((1, 1), ((int)report["sheets"]!, (int)report["maps"]!));
        var assets = Assets.LoadDirectory(FileAt("Assets"));
        Assert.Equal(14, assets.Sheet("hero").Pictures.Length);
        var art = assets.Map("cave");
        Assert.Equal(new Mantis.Core.Tile(16), art.Map.Tiles("ground")[3, 5]);
        Assert.Equal((60, 40), (art.At(new(0), 0).Image!.Width, art.At(new(0), 0).Image!.Height));
        // Every file that the map names counts as a source.
        var sources = Metadata()["dependencies"]!.AsObject().Select(d => d.Key).ToArray();
        Assert.Equal(["hero.aseprite", "maps/cave.tmx", "maps/crate.png", "maps/crate.tx", "maps/ground.png", "maps/ground.tsx", "maps/lamp.png", "maps/sky.png", "maps/things.tsx"], sources.Order(StringComparer.Ordinal));
        Assert.Equal("current", (string?)JsonNode.Parse(CommandResult(0, "--check"))!["status"]);
        File.AppendAllText(FileAt("Art/maps/ground.tsx"), "\n");
        Assert.Equal("stale", (string?)JsonNode.Parse(CommandResult(1, "--check"))!["status"]);
        File.Delete(FileAt("Art/maps/lamp.png"));
        Assert.Contains("Missing source 'Art/maps/lamp.png'", CommandResult(2));
    }

    [Fact]
    public void SoundsAreCopiedIntoThePreparedManifest()
    {
        File.WriteAllBytes(FileAt("Art/ping.wav"), AudioFileTests.Wave([0, .5f, -.5f, 0], 22050, 1, 1, 16));
        File.WriteAllText(FileAt("Art/prepare.json"), """{"sounds":{"ping":"ping.wav"},"license":"Original test sound"}""");
        Assert.Equal(1, (int)Prepare()["sounds"]!);
        var assets = Assets.LoadDirectory(FileAt("Assets"));
        Assert.Equal(22050, assets.Sound("ping").Rate);
        Assert.Contains(assets.Metadata, m => m is { Kind: "sound", Id: "ping" });
        Assert.Equal("current", (string?)JsonNode.Parse(CommandResult(0, "--check"))!["status"]);
        File.WriteAllText(FileAt("Art/prepare.json"), """{"sounds":{"ping":"ping.mp3"}}""");
        Assert.Contains("needs .wav or .ogg", CommandResult(2));
    }

    [Fact]
    public void ARecipeSaysHowASoundPlays()
    {
        File.WriteAllBytes(FileAt("Art/ping.wav"), AudioFileTests.Wave([.. Enumerable.Repeat(.5f, 8000)], 8000, 1, 1, 16));
        void Recipe(string ping) => File.WriteAllText(FileAt("Art/prepare.json"), "{\"sounds\":{\"plain\":\"ping.wav\",\"ping\":" + ping + "}}");
        Recipe("""{"path":"ping.wav","stream":true,"loopStart":0.25,"loopEnd":0.75}""");
        Assert.Equal(2, (int)Prepare()["sounds"]!);
        var assets = Assets.LoadDirectory(FileAt("Assets"));
        Assert.True(assets.Sound("ping").Streamed);
        Assert.Equal((2000, 6000), (assets.Sound("ping").LoopStart, assets.Sound("ping").LoopEnd));
        Assert.False(assets.Sound("plain").Streamed);
        // The same file with other settings is another result.
        Recipe("""{"path":"ping.wav","stream":false}""");
        Assert.Equal("stale", (string?)JsonNode.Parse(CommandResult(1, "--check"))!["status"]);
        Prepare();
        Assert.False(Assets.LoadDirectory(FileAt("Assets")).Sound("ping").Streamed);
        Recipe("""{"path":"ping.wav","volume":1}""");
        Assert.Contains("Received 'volume'", CommandResult(2));
        Recipe("""{"stream":true}""");
        Assert.Contains("sounds.ping.path", CommandResult(2));
    }

    [Fact]
    public void GameOwnedHostsPrepareAndCheckWithoutBuilding()
    {
        File.Delete(FileAt("Game.csproj"));
        // An ordinary executable on Mantis.Native, as samples/Picket is. Nothing here builds or runs it.
        File.WriteAllText(FileAt("Yard.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><OutputType>Exe</OutputType><AssemblyName>YardHost</AssemblyName></PropertyGroup>
              <ItemGroup><ProjectReference Include="../src/Mantis.Native/Mantis.Native.csproj" /></ItemGroup>
            </Project>
            """);
        string Run(int expected, params string[] args)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            int code = Command.Execute([.. args, "--project", _dir.FullName], output, error);
            Assert.True(expected == code, $"Expected exit {expected}, got {code}. {error} {output}");
            return code == 2 ? error.ToString() : output.ToString();
        }

        // Prepared assets are required before check, as before an export.
        Assert.Contains("Missing asset preparation receipt", Run(2, "check"));
        Assert.Equal("prepared", (string?)Prepare()["status"]);
        Assert.Equal("current", (string?)JsonNode.Parse(CommandResult(0, "--check"))!["status"]);
        var report = JsonNode.Parse(Run(0, "check"))!;
        Assert.Equal("YardHost", (string?)report["host"]);
        Assert.Equal("universal", (string?)report["prepared"]);
        Assert.Contains(report["assets"]!.AsArray(), a => (string?)a!["id"] == "ship");

        // Groups load as the game would load them, and the packs an export would write read back.
        File.WriteAllText(FileAt("Assets/packs.json"), """{"groups":{"extra":["Prepared/"]}}""");
        report = JsonNode.Parse(Run(0, "check"))!;
        Assert.Equal("extra", (string?)report["groups"]![0]);
        Assert.Equal(["core", "extra"], report["packs"]!.AsArray().Select(p => (string)p!["group"]!));
        Assert.Contains(report["assets"]!.AsArray(), a => (string?)a!["id"] == "ship" && (string?)a["group"] == "extra");

        // A source edit makes the prepared assets stale, and check says so without writing.
        File.WriteAllText(FileAt("Art/boat.obj"), "v 0 0 0\nv 2 0 0\nv 0 2 0\nf 1 2 3");
        Assert.Contains("Prepared assets are stale. Run prepare", Run(2, "check"));
        Assert.Contains("A game-owned host supports", Run(2, "run"));
    }

    [Fact]
    public void BakesAreReusedByContentsAndSettingsAcrossRecipeEdits()
    {
        var hdr = "#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y 1 +X 1\n"u8.ToArray();
        File.WriteAllBytes(FileAt("Art/lamp.hdr"), [.. hdr, 224, 187, 49, 131]);
        File.Copy(FileAt("Art/lamp.hdr"), FileAt("Art/other.hdr"));
        const string recipe = """
            {"environments":{
               "alias":{"source":"lamp.hdr","size":4,"samples":8},
               "loft":{"source":"other.hdr","size":4,"samples":8},
               "sky":{"source":"lamp.hdr","size":8,"samples":8}},
             "licenses":{"lamp.hdr":"test lighting"}}
            """;
        File.WriteAllText(FileAt("Art/prepare.json"), recipe);
        Assert.Contains("stale", CommandResult(1, "--check"));
        Assert.False(Directory.Exists(FileAt("Assets/Prepared")));
        var prepared = Prepare();
        Assert.Equal(3, (int)prepared["environments"]!);
        Assert.Equal(2, prepared["environmentsBaked"]!.AsArray().Count);
        Assert.Equal("test lighting", (string?)Metadata()["dependencies"]!["lamp.hdr"]!["license"]);
        var manifest = File.ReadAllText(FileAt("Assets/manifest.json"));
        var files = JsonNode.Parse(manifest)!["environments"]!;
        string alias = (string)files["alias"]!;
        Assert.EndsWith(".mibl", alias);
        Assert.Equal(alias, (string?)files["loft"]);
        Assert.NotEqual(alias, (string?)files["sky"]);
        var original = File.ReadAllBytes(FileAt("Assets/" + alias));
        Assert.True((bool)Prepare()["cached"]!);

        File.WriteAllBytes(FileAt("Art/other.hdr"), [.. hdr, 122, 66, 12, 129]);
        var edited = Prepare();
        Assert.Equal("loft", (string?)Assert.Single(edited["environmentsBaked"]!.AsArray()));
        Assert.Equal(original, File.ReadAllBytes(FileAt("Assets/" + alias)));
        File.WriteAllText(FileAt("Art/prepare.json"), recipe.Replace("\"size\":8", "\"size\":12"));
        Assert.Equal("sky", (string?)Assert.Single(Prepare()["environmentsBaked"]!.AsArray()));

        string working = File.ReadAllText(FileAt("Assets/manifest.json"));
        File.WriteAllBytes(FileAt("Art/other.hdr"), [0, 1, 2]);
        Assert.Contains("Art/other.hdr", CommandResult(2));
        Assert.Equal(working, File.ReadAllText(FileAt("Assets/manifest.json")));
        Assert.Equal(original, File.ReadAllBytes(FileAt("Assets/" + alias)));
    }

    [Theory]
    [InlineData("{\"source\":\"x.hdr\",\"size\":0}", "size")]
    [InlineData("{\"source\":\"x.hdr\",\"samples\":4097}", "samples")]
    [InlineData("{\"source\":\"x.hdr\",\"power\":1}", "power")]
    [InlineData("{}", "source")]
    [InlineData("\"x.png\"", ".hdr")]
    public void InvalidEnvironmentRecipesAreRejectedBeforeReadingSources(string entry, string expected)
    {
        File.WriteAllText(FileAt("Art/prepare.json"), "{\"environments\":{\"studio\":" + entry + "}}");
        Assert.Contains(expected, CommandResult(2));
        Assert.False(Directory.Exists(FileAt("Assets/Prepared")));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("[1]")]
    [InlineData("[\"WIND\",\"WIND\"]")]
    [InlineData("[\"A\\n#error\"]")]
    [InlineData("[\"1BAD\"]")]
    [InlineData("[\"WIND_MODE\"]")]
    [InlineData("[\"wind\"]")]
    [InlineData("[\"ABCDEFGHIJKLMNOPQRSTUVWXYZ1234567\"]")]
    public void InvalidSurfaceDefinesAreRejectedBeforeReadingSources(string flags)
    {
        File.WriteAllText(FileAt("Art/prepare.json"),
            "{\"surfaces\":{\"grass\":{\"source\":\"blade.glsl\",\"defines\":" + flags + "}}}");
        Assert.Contains("surfaces.grass.defines", CommandResult(2));
        Assert.False(Directory.Exists(FileAt("Assets/Prepared")));
    }

    [Fact]
    public void CancelledEnvironmentPreparationLeavesTheLastReceiptIntact()
    {
        Prepare();
        string before = File.ReadAllText(FileAt("Assets/Prepared/metadata.sha256"));
        File.WriteAllBytes(FileAt("Art/light.hdr"),
            [.. "#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y 1 +X 1\n"u8, 96, 188, 29, 130]);
        File.WriteAllText(FileAt("Art/prepare.json"), """{"environments":{"light":"light.hdr"}}""");
        var token = new CancellationToken(true);
        Assert.Throws<OperationCanceledException>(() => AssetPrep.Execute(_dir.FullName, ["--check"], TextWriter.Null, token));
        Assert.Throws<OperationCanceledException>(() =>
            Mantis.Rendering.EnvironmentMap.Bake(1, 1, [Vector3.One], 32, 128, token));
        Assert.Equal(before, File.ReadAllText(FileAt("Assets/Prepared/metadata.sha256")));
    }

    [Fact]
    public void PackedAtlasMatchesRuntimeIncludingCornersAlphaAndAliasedSprites()
    {
        Assert.Contains("stale", CommandResult(1, "--check"));
        Assert.False(Directory.Exists(FileAt("Assets/Prepared")));
        var result = Prepare();
        Assert.False((bool)result["cached"]!);
        using var stream = File.OpenRead(FileAt("Assets/manifest.json"));
        var assets = Assets.Load(stream, name => File.OpenRead(FileAt("Assets/" + name)));
        Assert.Equal(3, assets.Mesh("ship").Indices.Length);
        Assert.Equal(new Vector4(1, 0, 0, 1), assets.Material("red"));
        var meta = Metadata();
        Assert.Equal("Original art", (string?)meta["license"]);
        Assert.Equal("Artist credit", (string?)meta["dependencies"]!["boat.obj"]!["license"]);
        Assert.True(JsonNode.DeepEquals(meta["atlas"]!["sprites"]!["a"], meta["atlas"]!["sprites"]!["copy"]));
        var atlas = assets.Atlas;
        Assert.Equal([255, 255, 255, 255], atlas.Pixels[..4]);
        foreach (var (id, name) in new[] { ("a", "tiny.png"), ("b", "tall.png") })
        {
            using var original = File.OpenRead(FileAt("Art/" + name));
            var image = Assets.ReadPng(original);
            var bounds = assets.Metadata.Single(m => m.Id == id);
            var uv = meta["atlas"]!["sprites"]![id]!["uv"]!;
            Assert.Equal(new Vector2((float)uv[0]!, (float)uv[1]!), assets.Sprite(id).Vertices[0].UV);
            Assert.Equal(new Vector2((float)uv[2]!, (float)uv[3]!), assets.Sprite(id).Vertices[2].UV);
            for (int y = -1; y <= image.Height; y++)
                for (int x = -1; x <= image.Width; x++)
                {
                    int src = 4 * (Math.Clamp(y, 0, image.Height - 1) * image.Width + Math.Clamp(x, 0, image.Width - 1));
                    int dst = 4 * ((bounds.Y + y) * atlas.Width + bounds.X + x);
                    Assert.Equal(image.Pixels[src..(src + 4)], atlas.Pixels[dst..(dst + 4)]);
                }
        }
    }

    [Fact]
    public void CacheUsesContentAndReusesTexturesForOtherEdits()
    {
        string recipe = FileAt("Art/prepare.json"), atlas = FileAt("Assets/Prepared/atlas.png");
        var first = Prepare();
        var receipt = Metadata();
        var png = File.ReadAllBytes(atlas);
        File.WriteAllText(recipe, Spec.Replace("\"b\":\"tall.png\",\"a\":\"tiny.png\"", "\"a\":\"tiny.png\",\"b\":\"tall.png\""));
        Assert.True((bool)Prepare()["cached"]!);
        Assert.Contains("current", CommandResult(0, "--check"));

        File.WriteAllText(recipe, Spec.Replace("#ff0000", "#00ff00"));
        Assert.Contains("stale", CommandResult(1, "--check"));
        Assert.True(JsonNode.DeepEquals(receipt, Metadata()));
        var recolor = Prepare();
        Assert.True((bool)recolor["atlasReused"]!);
        Assert.Equal(png, File.ReadAllBytes(atlas));
        File.WriteAllText(recipe, Spec);
        Assert.Equal((string?)first["fingerprint"], (string?)Prepare()["fingerprint"]);
        Assert.True(JsonNode.DeepEquals(receipt, Metadata()));

        File.WriteAllBytes(FileAt("Art/tiny.png"), Convert.FromBase64String(Rgba));
        var updated = Prepare();
        Assert.False((bool)updated["atlasReused"]!);
        Assert.Equal("tiny.png", (string?)Assert.Single(updated["changed"]!.AsArray()));
        Assert.NotEqual(png, File.ReadAllBytes(atlas));
        File.WriteAllBytes(FileAt("Art/tiny.png"), Convert.FromBase64String(Rgb));
        Prepare();
        Assert.Equal(png, File.ReadAllBytes(atlas));
        Assert.True(JsonNode.DeepEquals(receipt, Metadata()));
    }

    [Theory]
    [InlineData("Assets/manifest.json")]
    [InlineData("Assets/Prepared/atlas.png")]
    [InlineData("Assets/Prepared/metadata.json")]
    [InlineData("Assets/Prepared/my-file.txt")]
    public void AHandEditAlwaysSurvives(string file)
    {
        Prepare();
        File.WriteAllText(FileAt(file), "keep me");
        Assert.Contains("Refusing", CommandResult(2));
        Assert.Equal("keep me", File.ReadAllText(FileAt(file)));
    }

    [Theory]
    [InlineData("merge")]
    [InlineData("diff3")]
    public void TwoBranchesThatBothPreparedAssetsMerge(string style)
    {
        Git("init", "-q", "-b", "main");
        Git("config", "merge.conflictStyle", style);
        File.WriteAllText(FileAt(".gitattributes"), "* -text\n");
        File.WriteAllText(FileAt(".gitignore"), "obj/\n");
        const string Baked = """{ "source": "boat.obj", "lod": [0.5] }""";
        Recipe("\"red\": \"#ff0000\"", "\"ship\": \"boat.obj\"");
        Prepare();
        Commit("base");
        Git("checkout", "-q", "-b", "theirs");
        File.WriteAllText(FileAt("Art/raft.obj"), "v 0 0 0\nv 2 0 0\nv 0 2 0\nf 1 2 3");
        Recipe("\"red\": \"#ff0000\"", "\"ship\": \"boat.obj\",\n\"raft\": { \"source\": \"raft.obj\", \"lod\": [0.5] }");
        Prepare();
        Commit("raft");
        Git("checkout", "-q", "main");
        Recipe("\"blue\": \"#0000ff\",\n\"red\": \"#ff0000\"", "\"keel\": " + Baked + ",\n\"ship\": \"boat.obj\"");
        Prepare();
        Commit("keel");
        Run(["merge", "-q", "theirs"], fails: true);
        Assert.Contains("<<<<<<<", File.ReadAllText(FileAt("Assets/Prepared/metadata.sha256")));

        // The recipe is source, so a person resolves it first.
        File.WriteAllText(FileAt("Art/prepare.json"), "<<<<<<< HEAD\n{}\n=======\n{ }\n>>>>>>> theirs\n");
        Assert.Contains("Resolve the merge conflict", CommandResult(2));
        Recipe("\"blue\": \"#0000ff\", \"red\": \"#ff0000\"", "\"keel\": " + Baked + ", \"ship\": \"boat.obj\", \"raft\": { \"source\": \"raft.obj\", \"lod\": [0.5] }");
        Assert.Contains("without --check", CommandResult(2, "--check"));
        var report = Prepare();
        Assert.Equal("prepared", (string)report["status"]!);
        // Both branches baked their mesh already.
        Assert.Empty(report["meshesBaked"]!.AsArray());
        var assets = Assets.LoadDirectory(FileAt("Assets"));
        Assert.Equal(["keel", "raft", "ship"], assets.Metadata.Where(a => a.Kind == "mesh").Select(a => a.Id).Order());
        CommandResult(0, "--check");

        // The same files as a build from nothing.
        var merged = Snapshot();
        Directory.Delete(FileAt("Assets/Prepared"), true);
        File.Delete(FileAt("Assets/manifest.json"));
        Prepare();
        Assert.Equal(merged, Snapshot());

        void Recipe(string materials, string meshes) => File.WriteAllText(FileAt("Art/prepare.json"),
            $"{{\n\"sprites\": {{ \"a\": \"tiny.png\" }},\n\"materials\": {{\n{materials}\n}},\n\"meshes\": {{\n{meshes}\n}},\n\"license\": \"Original art\"\n}}\n");
        Dictionary<string, string> Snapshot() => Directory.GetFiles(FileAt("Assets"), "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal).ToDictionary(f => f, f => Convert.ToHexString(File.ReadAllBytes(f)));
        void Commit(string message)
        {
            Git("add", "-A");
            Git("commit", "-q", "-m", message);
        }
        void Git(params string[] arguments) => Run(arguments, false);
        void Run(string[] arguments, bool fails)
        {
            using var git = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("git",
                ["-C", _dir.FullName, "-c", "user.name=Test", "-c", "user.email=test@example.invalid", "-c", "commit.gpgsign=false", .. arguments]) { RedirectStandardOutput = true, RedirectStandardError = true })!;
            git.StandardOutput.ReadToEnd();
            string error = git.StandardError.ReadToEnd();
            git.WaitForExit();
            Assert.True(fails == (git.ExitCode != 0), $"git {string.Join(' ', arguments)}: {error}");
        }
    }

    [Fact]
    public void RebuildDropsGeneratedFilesThatNobodyListsButNoOthers()
    {
        Prepare();
        // One side of a merge taken for the receipt and the manifest, with a file of the other left over.
        string stray = FileAt($"Assets/Prepared/{new string('a', 64)}.obj"), mine = FileAt("Assets/Prepared/notes.txt");
        File.WriteAllText(stray, "v 0 0 0");
        Assert.Contains("--rebuild", CommandResult(2));
        Assert.True(File.Exists(stray));
        File.WriteAllText(mine, "keep");
        Assert.Contains("notes.txt", CommandResult(2, "--rebuild"));
        Assert.True(File.Exists(mine) && File.Exists(stray));
        File.Delete(mine);
        CommandResult(0, "--rebuild");
        Assert.False(File.Exists(stray));
        Assert.Contains("\"cached\": true", CommandResult(0).Replace("\"cached\":true", "\"cached\": true"));
        // Without anything wrong it writes the same files again.
        string before = File.ReadAllText(FileAt("Assets/Prepared/metadata.json"));
        CommandResult(0, "--rebuild");
        Assert.Equal(before, File.ReadAllText(FileAt("Assets/Prepared/metadata.json")));
        CommandResult(2, "--rebuild", "--check");
        // A manifest written by hand has no receipt.
        Directory.Delete(FileAt("Assets/Prepared"), true);
        CommandResult(2, "--rebuild");
    }

    [Fact]
    public void ExistingManualManifestAndBadRecipesLeaveTheProjectUntouched()
    {
        string manifest = FileAt("Assets/manifest.json");
        File.WriteAllText(manifest, """{"materials":{"original":"#445566"}}""");
        Assert.Contains("Refusing", CommandResult(2));
        Assert.Contains("original", File.ReadAllText(manifest));
        Assert.False(Directory.Exists(FileAt("Assets/Prepared")));
        File.WriteAllText(manifest, "{}");
        Prepare();
        string previous = File.ReadAllText(manifest);
        File.WriteAllText(FileAt("Art/prepare.json"), Spec.Replace("tiny.png", "../tiny.png"));
        Assert.Contains("relative path", CommandResult(2));
        File.WriteAllText(FileAt("Art/prepare.json"), Spec.Replace("#ff0000", "#XX"));
        Assert.Contains("red", CommandResult(2));
        File.WriteAllText(FileAt("Art/prepare.json"), Spec);
        File.WriteAllText(FileAt("Art/boat.obj"), "bad input");
        string error = CommandResult(2);
        Assert.Contains("OBJ line 1", error);
        Assert.Contains("Art/boat.obj", error);
        File.WriteAllText(FileAt("Art/tiny.png"), "bad PNG");
        Assert.Contains("tiny.png", CommandResult(2));
        Assert.Equal(previous, File.ReadAllText(manifest));
    }

    [Fact]
    public void ProjectMcpUsesOnlyTheSelectedDirectoryAndRejectsLinks()
    {
        var tools = new AgentTools(_dir.FullName);
        Assert.Throws<ArgumentException>(() => tools.Call("prepare", new() { ["out"] = "other" }));
        Assert.True(tools.Call("prepare", new() { ["check"] = true }).IsError);
        Assert.False(tools.Call("prepare", new()).IsError);
        Assert.Equal("current", (string?)tools.Call("prepare", new() { ["check"] = true }).Data["status"]);
        if (OperatingSystem.IsWindows()) return;
        File.CreateSymbolicLink(FileAt("Art/link.png"), FileAt("Art/tiny.png"));
        File.WriteAllText(FileAt("Art/prepare.json"), Spec.Replace("tiny.png", "link.png"));
        Assert.Contains("Symbolic links", CommandResult(2));
        File.WriteAllText(FileAt("Art/prepare.json"), Spec);
        Directory.Move(FileAt("Assets"), FileAt("backed-up"));
        Directory.CreateSymbolicLink(FileAt("Assets"), FileAt("backed-up"));
        Assert.Contains("Symbolic links", CommandResult(2));
    }
}
