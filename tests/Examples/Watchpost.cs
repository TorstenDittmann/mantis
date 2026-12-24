using System.Text.Json.Nodes;
using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Watchpost : Example
{
    protected override void Verify()
    {
        // The guard hears the can, chases the intruder, loses sight at the east wall, searches and resumes its patrol.
        var (_, frames) = Replay(820);
        Check.Equal("1:patrol route 30:walk to noise 41:chase intruder 387:search last sighting 537:patrol route",
            string.Join(" ", frames.SelectMany(f => f!["events"]!.AsArray().Where(e => (string?)e!["kind"] == "decision")
                .Select(e => $"{f["tick"]}:{e!["objectId"]}"))));
        var lost = State(frames, 387)["decision"]!;
        Check.That((string?)lost["rule"] == "remembers intruder" &&
            ((string?)lost["observations"]![0]!)!.Contains("blocked by the east wall"), lost);
        // Inspect finds the transition and the one before it on the recorded trace, without rerunning the game.
        var inspect = Tool("inspect", Path.Combine(Scratch, "watchpost.json"), "decision", "--tick", 500);
        Check.That(inspect.Code == 0, inspect.Error);
        var change = JsonNode.Parse(inspect.Output)!["lastChange"]!;
        Check.That((int)change["tick"]! == 387 && (string?)change["previous"]!["to"] == "chase intruder", change);
        var resumed = State(frames, 537)["decision"]!;
        Check.That((string?)resumed["rule"] == "otherwise" && resumed["observations"]!.ToJsonString().Contains("151 ticks ago"), resumed);
    }
}
