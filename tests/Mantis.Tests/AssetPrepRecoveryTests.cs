using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class AssetPrepRecoveryTests : IDisposable
{
    private readonly DirectoryInfo _project = Directory.CreateTempSubdirectory("mantis-recovery-");
    private string At(string relative) => Path.Combine(_project.FullName, relative);
    private const string Pending = ".mantis-prepare";

    public AssetPrepRecoveryTests()
    {
        File.WriteAllText(At("Game.csproj"), "<Project/>");
        _project.CreateSubdirectory("Art");
        File.WriteAllText(At("Art/prepare.json"), """{"materials":{"red":"#ff0000"}}""");
    }

    public void Dispose() => _project.Delete(recursive: true);

    [Fact]
    public void CheckDoesNotAcquireAWriteLeaseOrMutatePendingFiles()
    {
        _project.CreateSubdirectory(Pending);
        File.WriteAllText(At(Pending + "/notes.txt"), "mine");
        var error = Assert.Throws<InvalidDataException>(() =>
            AssetPrep.Execute(_project.FullName, ["--check"], TextWriter.Null));
        Assert.Contains("without --check", error.Message);
        Assert.False(Directory.Exists(At("obj")));
        Assert.Throws<InvalidDataException>(() => AssetPrep.Execute(_project.FullName, [], TextWriter.Null));
        Assert.Equal("mine", File.ReadAllText(At(Pending + "/notes.txt")));
        Assert.False(Directory.Exists(At("Assets")));
    }

    [Fact]
    public void RecoveryWaitsForTheProjectLeaseBeforeInspectingOrChangingTheJournal()
    {
        _project.CreateSubdirectory(Pending);
        using var held = ProjectLease.Acquire(_project.FullName, default);
        using var stop = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        Assert.Throws<OperationCanceledException>(() =>
            AssetPrep.Execute(_project.FullName, [], TextWriter.Null, stop.Token));
        Assert.True(Directory.Exists(At(Pending)));
        Assert.False(Directory.Exists(At("Assets")));
    }

    [Fact]
    public void UnknownScratchTreesAndUnrelatedAssetsSurviveEveryPublish()
    {
        const string scratch = ".mantis-prepare-0123456789abcdef0123456789abcdef";
        _project.CreateSubdirectory(scratch);
        _project.CreateSubdirectory("Assets");
        File.WriteAllText(At(scratch + "/notes.txt"), "mine");
        File.WriteAllText(At("Assets/notes.txt"), "keep");
        Assert.Equal(0, AssetPrep.Execute(_project.FullName, [], TextWriter.Null));
        File.WriteAllText(At("Art/prepare.json"), """{"materials":{"gold":"#ffcc00"}}""");
        Assert.Equal(0, AssetPrep.Execute(_project.FullName, [], TextWriter.Null));
        Assert.Equal("mine", File.ReadAllText(At(scratch + "/notes.txt")));
        Assert.Equal("keep", File.ReadAllText(At("Assets/notes.txt")));
        Assert.Equal(scratch, Assert.Single(_project.GetDirectories(".mantis-prepare*")).Name);
    }

    [Fact]
    public void SymlinkedLeaseDirectoryCannotRedirectWrites()
    {
        if (OperatingSystem.IsWindows()) return;
        _project.CreateSubdirectory("elsewhere");
        Directory.CreateSymbolicLink(At("obj"), At("elsewhere"));
        Assert.Throws<InvalidDataException>(() => AssetPrep.Execute(_project.FullName, [], TextWriter.Null));
        Assert.Empty(Directory.EnumerateFileSystemEntries(At("elsewhere")));
    }
}
