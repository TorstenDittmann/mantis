using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Storm : Example
{
    protected override void Verify()
    {
        // tests/storm-smoke.cs repeats the strike and compares the trip with the browser.
        var (_, frames) = Replay(2251);
        Check.Equal("742:struck 790:exploded 1067:exploded 1344:exploded 2100:home", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => e.EndsWith("struck") || e.EndsWith("exploded") || e.EndsWith("home"))));
    }
}
