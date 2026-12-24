using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Storm : Example
{
    protected override void Verify()
    {
        // The pilot sails the whole crossing. tests/storm-smoke.cs also loses the ship and compares the crossing with the browser.
        var (_, frames) = Replay(25657);
        Check.Equal("2343:wall 6538:blast 13529:struck 15437:power 17027:wall 24156:home", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => e[(e.IndexOf(':') + 1)..] is "wall" or "blast" or "struck" or "power" or "home" or "lost")));
        Check.Equal(327, (int)State(frames, 25657)["cargo"]!["aboard"]!);
    }
}
