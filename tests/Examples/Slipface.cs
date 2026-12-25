using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Slipface : Example
{
    protected override void Verify()
    {
        // The recorded crossing. A change of the land, the truck or the loose ground moves these ticks.
        var (end, frames) = Replay(6824);
        string[] told = ["deflated", "inflated", "passed", "bogged", "recovered", "arrived"];
        Check.Equal("6:deflated 1116:passed 1876:passed 2566:inflated 2588:passed 3320:passed 4145:passed 4506:deflated 5444:passed 6353:passed 6524:arrived",
            string.Join(' ', Timeline(frames).Split(' ').Where(e => told.Contains(e.Split(':')[^1]))));
        // It crosses all three grounds, sinks into each of them and digs itself on in the snow.
        foreach (string ground in (string[])["sand", "mud", "snow"])
            Check.That(frames.Select((_, tick) => State(frames, tick)["truck"]!).Any(t => (string?)t["on"] == ground && (double)t["sunk"]! > .1), ground);
        Check.That((int)end["state"]!["way"]!["shovels"]! == 8, end["state"]!["way"]!);
        // The ruts of the whole way are still there, most of them packed away behind the truck, and no grain is lost.
        Check.That((int)end["state"]!["ground"]!["touched"]! > 300 && Math.Abs((double)end["state"]!["ground"]!["added"]!) < 1e-6, end["state"]!["ground"]!);
        for (int tick = 0; tick < frames.Count; tick += 60)
            Check.That((double)State(frames, tick)["truck"]!["upright"]! > .6, (tick, State(frames, tick)["truck"]!.ToJsonString()));
    }
}
