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
