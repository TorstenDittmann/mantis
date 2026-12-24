using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Switchback : Example
{
    protected override void Verify()
    {
        // The recorded race. A change of the track or of its physics moves these ticks.
        var (_, frames) = Replay(2699);
        Check.Equal("90:go 904:smashed 929:smashed 2218:roll 2368:landed 2549:finished 2609:smashed", string.Join(" ", Timeline(frames).Split(' ')
            .Where(e => e.EndsWith("go") || e.EndsWith("smashed") || e.EndsWith("roll") || e.EndsWith("finished") || e == "2368:landed")));
        Check.That((int)State(frames, 2699)["car"]!["rolls"]! == 1 && (double)State(frames, 2699)["race"]!["clock"]! == 40.98, "Switchback");
    }
}
