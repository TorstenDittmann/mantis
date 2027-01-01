using Mantis.Cli;
using System.Runtime.CompilerServices;
using Xunit;

namespace Mantis.Tests;

public sealed class BuildStampTests : IDisposable
{
    private readonly DirectoryInfo _work = Directory.CreateTempSubdirectory("mantis stamp ");
    private readonly string _game, _host, _root;

    public BuildStampTests()
    {
        _game = Path.Combine(_work.FullName, "Game");
        _host = Path.Combine(_game, "obj", "mantis", "headless");
        _root = Path.Combine(_work.FullName, "Engine");
        Put(_game, "Game.csproj", File.ReadAllText(Path.Combine(Root(), "templates", "game", "Game.csproj")));
        Put(_game, "Game.cs", "class Game;");
        Put(_game, "Assets/manifest.json", "{}");
        Put(_game, "obj/project.assets.json", "{}");
        Put(_host, "Headless.csproj", "<Project />");
        Put(_host, "obj/project.assets.json", "{}");
        Put(_host, "bin/Release/net11.0/Headless.dll", "host");
        Put(_host, "bin/Release/net11.0/Game.dll", "game");
        Put(_root, "src/Mantis.Core/Mantis.Core.csproj", "<Project />");
        Put(_root, "src/Mantis.Core/Clock.cs", "class Clock;");
        Put(_root, "src/Mantis.Core/obj/project.assets.json", "{}");
    }

    public void Dispose() => _work.Delete(recursive: true);

    private static void Put(string folder, string name, string text)
    {
        string path = Path.Combine(folder, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static string Root([CallerFilePath] string source = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "..", ".."));

    private BuildStamp Read() => BuildStamp.Read(_game, _host, _root)!;

    [Fact]
    public void OnlyAnUntouchedBuildIsCurrent()
    {
        Assert.False(Read().Current);
        Read().Write();
        Assert.True(Read().Current);

        // Each change to a source, project or output needs MSBuild. Only project changes need a restore.
        void Stale(string folder, string name, string text, bool restored)
        {
            string path = Path.Combine(folder, name);
            string? before = File.Exists(path) ? File.ReadAllText(path) : null;
            Put(folder, name, text);
            Assert.False(Read().Current, name);
            Assert.Equal(restored, Read().Restored);
            if (before == null) File.Delete(path);
            else File.WriteAllText(path, before);
            Read().Write();
            Assert.True(Read().Current, name);
        }
        Stale(_game, "Game.cs", "class Game { }", true);
        Stale(_game, "New.cs", "class New;", true);
        Stale(_game, "Assets/manifest.json", "{ }", true);
        Stale(_root, "src/Mantis.Core/Clock.cs", "class Clock { }", true);
        Stale(_root, "VERSION", "0.4.0", true);
        Stale(_root, "REVISION", new string('a', 40), true);
        Stale(_host, "bin/Release/net11.0/Game.dll", "damaged", true);
        Stale(_root, "src/Mantis.Core/Mantis.Core.csproj", "<Project></Project>", false);
        Stale(_work.FullName, "Directory.Build.props", "<Project />", false);
        Stale(_game, "obj/project.assets.json", "{ }", false);

        // Exports and notes are not part of a build.
        Put(_game, "artifacts/web/index.html", "<html>");
        Put(_game, "README.md", "Notes");
        Put(_game, "docs/story.md", "Once");
        Assert.True(Read().Current);

        // The same size with a new time is an edit. So is a file restored with an older time.
        File.SetLastWriteTimeUtc(Path.Combine(_game, "Game.cs"), new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        Assert.False(Read().Current);
        Read().Write();
        File.Delete(Path.Combine(_host, "bin", "Release", "net11.0", "Game.dll"));
        Assert.False(Read().Current);
    }

    [Fact]
    public void AnEditDuringTheBuildAndAFailedBuildAreNotCurrent()
    {
        var before = Read();
        Put(_game, "Game.cs", "class Game { int late; }");
        before.Write();
        Assert.False(Read().Current);

        Read().Write();
        BuildStamp.Clear(_host);
        Assert.False(Read().Current);
        Put(_host, "build.json", "{");
        Assert.False(Read().Current);
    }

    [Theory]
    [InlineData("""<ItemGroup><Compile Include="../Shared/*.cs" /></ItemGroup>""")]
    [InlineData("""<ItemGroup><Compile Include="/shared/Game.cs" /></ItemGroup>""")]
    [InlineData("""<ItemGroup><Compile Include="A.cs; C:\shared\Game.cs" /></ItemGroup>""")]
    [InlineData("""<ItemGroup><Compile Include="$(SharedCode)/Game.cs" /></ItemGroup>""")]
    [InlineData("""<ItemGroup><Reference Include="Store"><HintPath>../Store.dll</HintPath></Reference></ItemGroup>""")]
    [InlineData("""<PropertyGroup><Stamp>$([System.DateTime]::Now)</Stamp></PropertyGroup>""")]
    [InlineData("""<PropertyGroup Condition="Exists('../flag')"><DefineConstants>FLAG</DefineConstants></PropertyGroup>""")]
    [InlineData("""<Import Project="Shared.props" />""")]
    [InlineData("""<Target Name="Generate" BeforeTargets="Build"><Exec Command="date" /></Target>""")]
    public void ProjectsThatReachOutsideTheGameAlwaysUseMSBuild(string item)
    {
        Read().Write();
        Put(_game, "Game.csproj", $"<Project Sdk=\"Microsoft.NET.Sdk\">{item}</Project>");
        Assert.Null(BuildStamp.Read(_game, _host, _root));
    }

    [Fact]
    public void ALinkedSourceFileAlwaysUsesMSBuild()
    {
        if (OperatingSystem.IsWindows()) return; // Creating links there needs a privilege.
        Put(_work.FullName, "Shared.cs", "class Shared;");
        File.CreateSymbolicLink(Path.Combine(_game, "Shared.cs"), Path.Combine(_work.FullName, "Shared.cs"));
        Assert.Null(BuildStamp.Read(_game, _host, _root));
    }

    [Fact]
    public void GeneratedAndSampleProjectsAreUnderstood()
    {
        Assert.True(BuildStamp.Understood(Path.Combine(Root(), "templates", "game", "Game.csproj")));
        Assert.True(BuildStamp.Understood(Path.Combine(Root(), "Directory.Build.props")));
        // BridgeWakes can embed files from a folder that a site export chooses. Spanbreaker compiles the source of BridgeWakes,
        // Portcullis and Haymaker the mannequin of Drillyard, and Nightcap the voice of Footlight.
        // Kerbside and Midnight use the houses of The Metropolis. Etch uses the mechanism of Ornithopter. These projects always build again.
        string[] outside = ["BridgeWakes", "Spanbreaker", "Portcullis", "Haymaker", "Nightcap", "Kerbside", "Midnight", "Etch"];
        foreach (string path in Directory.GetFiles(Path.Combine(Root(), "samples"), "Game.csproj", SearchOption.AllDirectories))
            Assert.Equal(!outside.Any(name => path.Contains(name, StringComparison.Ordinal)), BuildStamp.Understood(path));
    }
}
