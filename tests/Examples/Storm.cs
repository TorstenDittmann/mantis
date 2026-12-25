using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Storm : Example
{
    protected override void Verify()
    {
        // The demo carries the medicine from the bridge to the bow. tests/storm-smoke.cs also loses it and compares the way with the browser.
        var (_, frames) = Replay(7094);
        Check.Equal("1621:blast 2290:burst 2468:struck 2814:open 4472:calm 5293:clip 6133:home", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => e[(e.IndexOf(':') + 1)..] is "blast" or "burst" or "struck" or "open" or "calm" or "clip" or "home" or "lost")));
        Check.Equal(200, (int)State(frames, 7094)["medicine"]!["doses"]!);
    }
}
