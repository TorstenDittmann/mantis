using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public class WebExportTests
{
    [Theory]
    [InlineData(new[] { "export", "web", "--out", "site" }, null)]
    [InlineData(new[] { "export", "web", "--out", "site", "--aot" }, true)]
    [InlineData(new[] { "export", "web", "--out", "site", "--no-aot" }, false)]
    public void WebExportsCompileAheadOfTimeUnlessAskedNotTo(string[] args, bool? expected)
    {
        Assert.Equal(expected, Hosts.AotOption(ref args));
        Assert.Equal(["export", "web", "--out", "site"], args);
    }

    [Fact]
    public void DesktopExportsKeepAotFlagsForTheUsualError()
    {
        string[] args = ["export", "desktop", "--out", "app", "--aot"];
        Assert.Null(Hosts.AotOption(ref args));
        Assert.Equal(5, args.Length);
    }

    [Fact]
    public void OnlyAMissingWasmToolsWorkloadFallsBackToTheInterpreter()
    {
        Assert.True(Hosts.MissingWasmTools(
            "Microsoft.NET.Sdk.ImportWorkloads.targets(38,5): error NETSDK1147: To build this project, the following workloads must be installed: wasm-tools"));
        Assert.False(Hosts.MissingWasmTools("error NETSDK1147: To build this project, the following workloads must be installed: maui-android"));
        Assert.False(Hosts.MissingWasmTools("error CS0103: The name 'wasm-tools' does not exist"));
    }

    [Fact]
    public void OnlyWebExportsHaveAPageForPlayers()
    {
        Assert.False(GameProject.ParseExport(["export", "web", "--out", "site"], null).Player);
        Assert.True(GameProject.ParseExport(["export", "web", "--player", "--out", "site"], null).Player);
        Assert.Throws<ArgumentException>(() => GameProject.ParseExport(["export", "desktop", "--out", "app", "--player"], null));
    }

    [Fact]
    public void ThePageNamesWhatItNeedsFirst()
    {
        string site = Directory.CreateTempSubdirectory("mantis-page-").FullName, framework = Directory.CreateDirectory(Path.Combine(site, "_framework")).FullName;
        try
        {
            foreach (string file in new[] { "page.js", "gpu.js" }) File.WriteAllText(Path.Combine(site, file), "");
            foreach (string file in new[] { "dotnet.js", "dotnet.runtime.abc.js", "dotnet.native.def.js", "dotnet.native.ghi.wasm", "Game.jkl.wasm" })
                File.WriteAllText(Path.Combine(framework, file), "");
            File.WriteAllText(Path.Combine(site, "index.html"), "<head></head>");
            GameProject.Preload(site);
            string page = File.ReadAllText(Path.Combine(site, "index.html"));
            Assert.Contains("<meta name=\"mantis-runtime\" content=\"dotnet.native.ghi.wasm\">", page);
            Assert.Equal(["page.js", "gpu.js", "_framework/dotnet.js", "_framework/dotnet.runtime.abc.js", "_framework/dotnet.native.def.js"],
                System.Text.RegularExpressions.Regex.Matches(page, "rel=\"modulepreload\" href=\"[.]/([^\"]+)\"").Select(m => m.Groups[1].Value));
        }
        finally { Directory.Delete(site, true); }
    }

    [Fact]
    public void ThePageForPlayersTakesTheFilesOfTheGame()
    {
        string folder = Directory.CreateTempSubdirectory("mantis-page-").FullName, own = Path.Combine(folder, "Web");
        string Site(string name)
        {
            string site = Directory.CreateDirectory(Path.Combine(folder, name)).FullName;
            foreach (string file in new[] { "index.html", "style.css", "main.js", "player.css" }) File.WriteAllText(Path.Combine(site, file), file);
            File.WriteAllText(Path.Combine(site, "player.html"), "<head><title>Mantis</title></head>");
            return site;
        }
        try
        {
            string plain = Site("plain");
            GameProject.Page(plain, null, "");
            Assert.Equal(["index.html", "main.js", "style.css"], Directory.GetFiles(plain).Select(Path.GetFileName).Order(StringComparer.Ordinal));

            // Without files of its own, a game gets the engine's page with its name.
            string named = Site("named");
            GameProject.Page(named, own, "Cat & Mouse");
            string page = File.ReadAllText(Path.Combine(named, "index.html"));
            Assert.Contains("<title>Cat &amp; Mouse</title>", page);
            Assert.Contains("<meta name=\"mantis-page\" content=\"player\">", page);
            Assert.Equal("player.css", File.ReadAllText(Path.Combine(named, "style.css")));

            Directory.CreateDirectory(Path.Combine(own, "art"));
            File.WriteAllText(Path.Combine(own, "index.html"), "<head></head>Mine");
            File.WriteAllText(Path.Combine(own, "art", "cover.jpg"), "cover");
            File.WriteAllText(Path.Combine(own, "tool.cs"), "");
            File.WriteAllText(Path.Combine(folder, "ASSETS.md"), "Drawn by hand");
            string mine = Site("mine");
            GameProject.Page(mine, own, "Cat");
            Assert.Contains("Mine", File.ReadAllText(Path.Combine(mine, "index.html")));
            Assert.Contains("mantis-page", File.ReadAllText(Path.Combine(mine, "index.html")));
            Assert.True(File.Exists(Path.Combine(mine, "art", "cover.jpg")));
            Assert.False(File.Exists(Path.Combine(mine, "tool.cs")));
            Assert.Equal("Drawn by hand", File.ReadAllText(Path.Combine(mine, "CREDITS.txt")));

            File.WriteAllText(Path.Combine(own, "main.js"), "");
            Assert.Throws<ArgumentException>(() => GameProject.Page(Site("clash"), own, "Cat"));
        }
        finally { Directory.Delete(folder, true); }
    }

    // The SDK leaves out the size of a relinked runtime, and the page's loading bar then ends long before the download.
    [Fact]
    public void TheBootConfigNamesTheSizeOfTheRuntime()
    {
        var folder = Directory.CreateTempSubdirectory("mantis-boot-").FullName;
        try
        {
            string config = Path.Combine(folder, "dotnet.js");
            File.WriteAllBytes(Path.Combine(folder, "dotnet.native.abc.wasm"), new byte[1234]);
            File.WriteAllText(config, """{"resources":{"wasmNative": [ { "name": "dotnet.native.abc.wasm", "integrity": "sha256-x" } ],"assembly": [ { "name": "Game.wasm", "payloadSize": 5 } ]}}""");
            Hosts.SizeRuntime(folder);
            var resources = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(config))!["resources"]!;
            Assert.Equal(1234, (int)resources["wasmNative"]![0]!["payloadSize"]!);
            Assert.Equal("dotnet.native.abc.wasm", (string)resources["wasmNative"]![0]!["name"]!);
            Assert.Equal(5, (int)resources["assembly"]![0]!["payloadSize"]!);

            // A runtime whose size is there already stays as it is.
            string sized = """{"wasmNative": [ { "payloadSize": 7, "name": "dotnet.native.abc.wasm" } ]}""";
            File.WriteAllText(config, sized);
            Hosts.SizeRuntime(folder);
            Assert.Equal(sized, File.ReadAllText(config));
        }
        finally { Directory.Delete(folder, true); }
    }
}
