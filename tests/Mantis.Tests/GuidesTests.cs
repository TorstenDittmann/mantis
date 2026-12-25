using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class GuidesTests
{
    [Fact]
    public void TheToolCarriesTheGuidesAndExamplesOfItsVersion()
    {
        string docs = Path.Combine(Repo(), "docs");
        Assert.All(Guides.All.Where(g => !g.Example), g => Assert.True(File.Exists(Path.Combine(docs, g.Name + ".md")), g.Name));
        Assert.Contains(Guides.All, g => g.Name == "making-games");
        // Plans and checks of the engine itself would only distract from a game.
        Assert.DoesNotContain(Guides.All, g => g.Name is "maintainers" or "progress" or "releases" or "README");
        Assert.Equal(Directory.GetFiles(Path.Combine(Repo(), "examples"), "*.cs").Select(f => "example-" + Path.GetFileNameWithoutExtension(f)).Order(),
            Guides.All.Where(g => g.Example).Select(g => g.Name).Order());
        Assert.All(Guides.All, g => Assert.True(g.Title.Length > 0 && (!g.Example || g.Summary.EndsWith('.')), g.Name));
    }

    [Theory]
    [InlineData("how do I make an enemy see the player", "example-enemy", "ai")]
    [InlineData("climbing ledges", "physics#climb-hang-and-mantle")]
    [InlineData("hinge with a motor", "physics#joints")]
    [InlineData("gamepad", "supported-systems#controllers")]
    [InlineData("random dungeon", "levels")]
    [InlineData("sword attack", "example-impact")]
    [InlineData("a boat on the ocean", "example-sea")]
    [InlineData("is it fun", "making-games#make-it-fun")]
    public void AQuestionFindsItsGuide(string question, params string[] topics)
    {
        var found = Guides.Search(question).Select(f => f.Topic).ToArray();
        Assert.All(topics, topic => Assert.Contains(topic, found.Take(4)));
        Assert.All(found, topic => Assert.NotEmpty(Guides.Read(topic)));
    }

    [Fact]
    public void ALongGuideListsItsSectionsAndASectionKeepsWhatIsBelowIt()
    {
        string intro = Guides.Read("physics");
        Assert.InRange(intro.Length, 200, Guides.Long);
        Assert.Contains("physics#joints", intro);
        Assert.True(Guides.Read("physics", all: true).Length > Guides.Long);
        Assert.StartsWith("### Joints", Guides.Read("physics.md#joints"));
        Assert.Contains("ProjectGame : CommandGame", Guides.Read("example-walk"));

        var guide = Guides.Parse("tar", "# Tar\nIt sticks. A lot.\n![Tar](tar.jpg)\n\n## Heat [it](a.md)\nWarm.\n```sh\n# Not a heading\n```\n### More\nHot.\n## Heat it\n[Walk](../examples/walk.cs), [code](../src/A.cs)\n");
        Assert.Equal(["tar", "heat-it", "more", "heat-it-1"], guide.Sections.Select(s => s.Id));
        Assert.Equal("It sticks.", guide.Summary);
        Assert.DoesNotContain("tar.jpg", guide.Text);
        Assert.Contains("[Walk](example-walk)", guide.Text);
        Assert.Contains($"/v{Command.PackageVersion}/src/A.cs", guide.Text);
    }

    [Fact]
    public void AWrongNameSuggestsAnother()
    {
        Assert.Contains("physics", Assert.Throws<ArgumentException>(() => Guides.Read("rigid physics")).Message);
        Assert.Contains("joints", Assert.Throws<ArgumentException>(() => Guides.Read("physics#nothing")).Message);
        Assert.Throws<ArgumentException>(() => Guides.Execute(["--web"], TextWriter.Null));
        Assert.Equal(1, Guides.Execute(["search", "qqqq"], TextWriter.Null));
        using var output = new StringWriter();
        Assert.Equal(0, Guides.Execute(["search", "wind", "--json"], output));
        Assert.NotEmpty(JsonNode.Parse(output.ToString())!["found"]!.AsArray());
    }

    // The instructions of a new project send an agent to guides by name.
    [Fact]
    public void ANewProjectNamesOnlyGuidesThatExist()
    {
        string text = File.ReadAllText(Path.Combine(Repo(), "templates", "game", "AGENTS.md"));
        var table = text.Split('\n').Where(l => l.StartsWith('|') && l.Contains('`'));
        string[] names = [.. table.SelectMany(l => Regex.Matches(l, "`([^`]+)`").Select(m => m.Groups[1].Value)),
            .. Regex.Matches(text, @"`mantis docs (?!search)(\S+)`").Select(m => m.Groups[1].Value)];
        Assert.True(names.Length > 40);
        Assert.All(names, name => Assert.NotEmpty(Guides.Read(name)));
    }

    private static string Repo()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "Mantis.slnx"))) folder = folder.Parent!;
        return folder.FullName;
    }
}
