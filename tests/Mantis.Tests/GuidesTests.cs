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
        Assert.DoesNotContain(Guides.All, g => g.Name.StartsWith("unreal-", StringComparison.Ordinal) || g.Name is "maintainers" or "progress" or "releases" or "README");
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
    [InlineData("inventory", "recipes#pick-up-items-and-keep-an-inventory")]
    [InlineData("restart after death", "recipes#restart-after-death")]
    [InlineData("shoot a bullet", "recipes#shoot-a-bullet")]
    [InlineData("health bar", "recipes#show-a-health-bar-and-points")]
    [InlineData("high score", "recipes#keep-a-high-score")]
    [InlineData("CharacterController", "physics")]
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

    [Fact]
    public void ASearchSaysWhenNothingFits()
    {
        Assert.Null(Guides.Doubt("climb a ledge"));
        Assert.Null(Guides.Doubt("SeededRandom"));
        Assert.Contains("'grappling'", Guides.Doubt("a grappling hook"));
        Assert.StartsWith("Nothing found", Guides.Doubt("qqqq"));
        using var output = new StringWriter();
        Assert.Equal(0, Guides.Execute(["search", "grappling hook", "--json"], output));
        Assert.Contains("grappling", (string?)JsonNode.Parse(output.ToString())!["note"]);
    }

    [Fact]
    public void AClassAnswersWithItsMembersAndTheGuidesThatUseIt()
    {
        string text = Guides.Read("CharacterCapsule");
        Assert.Contains("`public void Place(Vector3 feet)` Put the character somewhere else", text);
        Assert.Contains("example-walk", text);
        Assert.Contains("src/Mantis.Core/CharacterCapsule.cs:", text);
        Assert.DoesNotContain("_world;", text);
        Assert.Contains("protected abstract void OnCommand(PlayerCommand command)", Guides.Read("commandgame"));
        Assert.Contains("members of Game", Guides.Read("CommandGame"));
        Assert.Contains("orbit by player input", Guides.Read("CameraDirector.Turn"));
        Assert.Contains("# Simulation.IsComplete", Guides.Read("CommandGame.IsComplete"));
        Assert.Contains("It has ", Assert.Throws<ArgumentException>(() => Guides.Read("CameraDirector.Fly")).Message);
        Assert.Contains(Guides.Search("SeededRandom"), f => f.Topic == "SeededRandom");
    }

    // Reflection knows the true list, so nothing that the reader stumbles over stays unnoticed.
    [Fact]
    public void EveryPublicTypeOfTheEngineCanBeLookedUp()
    {
        var read = Api.All.Select(t => $"{t.Space}.{t.Name}").ToHashSet();
        var real = new[] { typeof(Mantis.Core.RigidWorld), typeof(Mantis.Rendering.Solid), typeof(Mantis.Game.CommandGame), typeof(Mantis.Transport.Invitation) }
            .SelectMany(t => t.Assembly.GetExportedTypes()).Select(t => Regex.Replace(t.FullName!, "`[0-9]+", "").Replace('+', '.')).ToHashSet();
        Assert.True(real.SetEquals(read), string.Join("\n", real.Except(read).Order().Select(n => "missing " + n).Concat(read.Except(real).Order().Select(n => "extra " + n))));
        foreach (var type in new[] { typeof(Mantis.Core.RigidWorld), typeof(Mantis.Rendering.Scene), typeof(Mantis.Rendering.CameraDirector), typeof(Mantis.Game.GameProfile) })
        {
            var members = Api.All.Single(t => t.Space == type.Namespace && t.Name == type.Name).Members.Select(m => m.Name).ToHashSet();
            var expected = type.GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly)
                .Where(m => m is System.Reflection.PropertyInfo or System.Reflection.FieldInfo || m is System.Reflection.MethodInfo { IsSpecialName: false })
                .Select(m => m.Name == "Item" ? "this" : m.Name).Where(n => !n.Contains('<') && n is not ("Equals" or "GetHashCode" or "ToString" or "Deconstruct" or "PrintMembers"));
            Assert.Equal("", string.Join(", ", expected.Except(members)));
        }
    }

    [Fact]
    public void TheReaderGoesOverStringsAndBodies()
    {
        var types = new Dictionary<string, ApiSource.Kind>();
        ApiSource.Read("""
            namespace A.B;
            /// <summary>One <see cref="Two"/> &amp; more.</summary>
            [Some("}")] public sealed class One(int size) : Two
            {
                private readonly string _s = $"{(size > 1 ? "}" : "{")}" + @"a\" + '{';
                /// <summary>Go.</summary>
                /// <param name="far">How far.</param>
                public void Go(int far = 3, string s = ";") { if (far == '}') { } }
                public int Size { get; private set; } = 4;
                public float Wide => size * 2;
                int Hidden() => 1;
                public enum Side { Left, /* no */ Right = 2 }
            }
            internal class Two { public int No; }
            """, "a.cs", types);
        Assert.Equal(["A.B.One", "A.B.One.Side"], ApiSource.Public(types).Keys.Order());
        var one = types["A.B.One"];
        Assert.Equal("One Two & more.", ApiSource.Plain(one.Doc));
        Assert.Equal(["public void Go(int far = 3, string s = \";\")", "public int Size { get; }", "public float Wide"], one.Members.Select(m => m.Signature));
        Assert.Equal("Go. far: How far.", ApiSource.Plain(one.Members[0].Doc));
        Assert.Equal(["Left", "Right = 2"], types["A.B.One.Side"].Members.Select(m => m.Signature));
    }

    [Fact]
    public void TheCodeOfTheRecipesIsThatOfTheirExample()
    {
        string example = Regex.Replace(File.ReadAllText(Path.Combine(Repo(), "examples", "arena.cs")), @"\s+", " ");
        var blocks = Regex.Matches(File.ReadAllText(Path.Combine(Repo(), "docs", "recipes.md")).ReplaceLineEndings("\n"), "```csharp\n(.*?)```", RegexOptions.Singleline);
        Assert.True(blocks.Count > 10);
        Assert.All(blocks, block => Assert.Contains(Regex.Replace(block.Groups[1].Value, @"\s+", " ").Trim(), example));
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
