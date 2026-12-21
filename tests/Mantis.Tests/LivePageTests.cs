using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class LivePageTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("mantis-live-").FullName;
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void ServingAndWritingTakeDifferentOptions()
    {
        Assert.Equal(new LivePage.Options(LivePage.DefaultPort, null, null), LivePage.Parse([]));
        Assert.Equal(new LivePage.Options(8000, null, null), LivePage.Parse(["--port", "8000"]));
        Assert.Equal(new LivePage.Options(LivePage.DefaultPort, "site", "Taller gate"), LivePage.Parse(["--out", "site", "--note", "Taller gate"]));
        foreach (string[] args in (string[][])[["--port", "80"], ["--port"], ["--note", "x"], ["--out", "a", "--port", "8000"],
            ["--out", "a", "--out", "b"], ["--out", "a", "--note", new string('x', 201)], ["--watch", "x"]])
            Assert.Throws<ArgumentException>(() => LivePage.Parse(args));
    }

    [Theory]
    [InlineData(10, 0)]
    [InlineData(11, 2)]
    [InlineData(20, 2)]
    [InlineData(25, 3)]
    public void PartsJoinToTheOriginalFile(int length, int expected)
    {
        string file = Path.Combine(_folder, "core.mpak");
        byte[] bytes = [.. Enumerable.Range(0, length).Select(i => (byte)i)];
        File.WriteAllBytes(file, bytes);
        Assert.Equal(expected, LivePage.Split(file, 10));
        Assert.Equal(expected == 0, File.Exists(file));
        if (expected > 0)
            Assert.Equal(bytes, Enumerable.Range(0, expected).SelectMany(i => File.ReadAllBytes($"{file}.{i}.bin")));
    }

    [Fact]
    public void EditedNamesAddedChangedAndRemovedFiles() => Assert.Equal(["added", "changed", "removed"], LivePage.Edited(
        new() { ["same"] = "1", ["changed"] = "1", ["removed"] = "1" }, new() { ["same"] = "1", ["changed"] = "2", ["added"] = "1" }));

    [Fact]
    public void OnlyFilesInsideTheBuildAreServed()
    {
        string site = Directory.CreateDirectory(Path.Combine(_folder, "site")).FullName;
        File.WriteAllText(Path.Combine(site, "index.html"), "page");
        File.WriteAllText(Path.Combine(_folder, "secret"), "no");
        Directory.CreateDirectory(site + "-other");
        File.WriteAllText(Path.Combine(site + "-other", "secret"), "no");
        Assert.NotNull(LivePage.Find(site, "index.html"));
        foreach (string path in (string[])["../secret", "../site-other/secret", Path.Combine(_folder, "secret"), "missing", "."])
            Assert.Null(LivePage.Find(site, path));
    }
}
