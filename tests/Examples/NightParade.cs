using System.Text.Json.Nodes;
using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class NightParade : Example
{
    protected override void Verify()
    {
        // The game goes on to the next hunt, so the recording ends without a goal: one hunt from the litter to its page.
        var trace = Path.Combine(Scratch, "nightparade.json");
        var end = Run(0, "--verify", "--save", trace);
        var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
        var chapters = frames.Select(f => (string)f!["state"]!["chapter"]!).ToList();
        Check.That((bool)end["verified"]!, end);
        Check.Equal("Litter Clearing Trail Ambush Trail Den Judge Page", string.Join(" ", chapters.Where((c, i) => i == 0 || c != chapters[i - 1])));
        var last = end["state"]!;
        Check.That((bool)last["right"]! && (string)last["verdict"]! == "Settled" && (int)last["falls"]! == 0 && (int)last["hits"]! > 20, last);
    }
}
