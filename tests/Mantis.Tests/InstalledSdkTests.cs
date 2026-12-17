using System.Xml.Linq;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class InstalledSdkTests : IDisposable
{
    private readonly DirectoryInfo _work = Directory.CreateTempSubdirectory("mantis upgrade ");

    public void Dispose() => _work.Delete(recursive: true);

    [Fact]
    public void StagingRetainsPreviousVersionsAndRepairsOnlyDamagedGeneratedCopies()
    {
        string game = _work.CreateSubdirectory("Game").FullName;
        string source = _work.CreateSubdirectory("Package").FullName;
        string file = Path.Combine(source, "Engine.cs");
        File.WriteAllText(file, "previous");
        string previous = InstalledSdk.Prepare(game, source);
        File.WriteAllText(file, "new");
        string current = InstalledSdk.Prepare(game, source);
        Assert.NotEqual(previous, current);
        string generated = Path.Combine(current, "Engine.cs");
        string output = Path.Combine(current, "obj", "cache");
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(output, "warm");
        Assert.Equal(current, InstalledSdk.Prepare(game, source));
        Assert.Equal("warm", File.ReadAllText(output));

        File.WriteAllText(generated, "bad"); // Same size, different contents.
        Assert.Equal(current, InstalledSdk.Prepare(game, source));
        Assert.Equal("new", File.ReadAllText(generated));
        string backup = Assert.Single(Directory.GetDirectories(Path.GetDirectoryName(current)!, ".damaged-*"));
        Assert.Equal("bad", File.ReadAllText(Path.Combine(backup, "Engine.cs")));
        File.Delete(generated);
        Assert.Equal(current, InstalledSdk.Prepare(game, source));
        Assert.Equal("new", File.ReadAllText(generated));
        Assert.Equal("previous", File.ReadAllText(Path.Combine(previous, "Engine.cs")));
    }

    [Fact]
    public void OnlyGeneratedLocalHintsAdvance()
    {
        string game = _work.CreateSubdirectory("Game").FullName;
        string hint = Path.Combine(game, "Mantis.local.props");
        string old = Path.Combine(game, "obj", "mantis", "sdk-0123456789abcdef1234");
        string next = Path.Combine(game, "obj", "mantis", "sdk-abcdef0123456789abcd");
        InstalledSdk.RefreshHint(game, next);
        Assert.False(File.Exists(hint));
        InstalledSdk.Hint(old).Save(hint);
        InstalledSdk.RefreshHint(game, next);
        Assert.Equal(next, XDocument.Load(hint).Descendants("MantisRoot").Single().Value);

        var custom = InstalledSdk.Hint(old);
        custom.Add(new XElement("Import", new XAttribute("Project", "custom.props")));
        foreach (string text in new[]
        {
            custom.ToString(), "<Project", InstalledSdk.Hint(Path.Combine(game, "Checkout")).ToString(),
            InstalledSdk.Hint(Path.Combine(_work.FullName, "sdk-0123456789abcdef1234")).ToString()
        })
        {
            File.WriteAllText(hint, text);
            InstalledSdk.RefreshHint(game, next);
            Assert.Equal(text, File.ReadAllText(hint));
        }
    }
}
