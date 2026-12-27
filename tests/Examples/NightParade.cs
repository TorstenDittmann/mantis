using System.Text.Json.Nodes;
using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class NightParade : Example
{
    /// <summary>The whole forest lies in one draw per level, and the GPU picks what is in view.</summary>
    public override bool AuditStopsAtLimit => true;

    protected override void Verify()
    {
        // Its assets stay out of Git.
        Command.Steps("dotnet run samples/NightParade/Art/recipes.cs", $"dotnet {Path.GetRelativePath(Repo.Root, Repo.Cli)} prepare --project samples/NightParade", "dotnet run samples/NightParade/Art/recipes.cs -- packs");
        // The title shows the litter. Then the island lies open, the town has a contract, and one hunt goes from the litter to its page and back to the town.
        var trace = Path.Combine(Scratch, "nightparade.json");
        var end = Run(0, "--verify", "--save", trace);
        var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
        var chapters = frames.Select(f => (string)f!["state"]!["chapter"]!).ToList();
        Check.That((bool)end["verified"]!, end);
        Check.Equal("Litter Free Litter Clearing Trail Ambush Trail Den Judge Page Free", string.Join(" ", chapters.Where((c, i) => i == 0 || c != chapters[i - 1])));
        var last = frames.Last(f => (string)f!["state"]!["chapter"]! == "Page")!["state"]!;
        Check.That((string)end["state"]!["place"]! == "momiji", end);
        Check.That((bool)last["right"]! && (string)last["verdict"]! == "Settled" && (int)last["falls"]! == 0 && (int)last["hits"]! > 20, last);
    }
}
