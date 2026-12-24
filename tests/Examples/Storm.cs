using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Storm : Example
{
    protected override void Verify()
    {
        // The demo carries the medicine from the bridge to the bow. tests/storm-smoke.cs also loses it and compares the way with the browser.
        var (_, frames) = Replay(7110);
        Check.Equal("1620:blast 2309:burst 2491:struck 2843:open 4488:calm 5309:clip 6149:home", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => e[(e.IndexOf(':') + 1)..] is "blast" or "burst" or "struck" or "open" or "calm" or "clip" or "home" or "lost")));
        Check.Equal(200, (int)State(frames, 7110)["medicine"]!["doses"]!);
    }
}
