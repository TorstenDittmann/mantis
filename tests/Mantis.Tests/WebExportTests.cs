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
}
