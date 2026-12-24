using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Storm : Example
{
    protected override void Verify()
    {
        // The demo plays the whole crossing. tests/storm-smoke.cs also loses the ship and compares the crossing with the browser.
        var (_, frames) = Replay(23615);
        Check.Equal("2310:wall 6532:blast 13564:struck 14360:power 15800:wall 22114:home", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => e[(e.IndexOf(':') + 1)..] is "wall" or "blast" or "struck" or "power" or "home" or "lost")));
        Check.Equal(362, (int)State(frames, 23615)["cargo"]!["aboard"]!);
    }
}
