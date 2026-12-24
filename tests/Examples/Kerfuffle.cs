using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Kerfuffle : Example
{
    protected override void Verify()
    {
        // tests/kerfuffle-smoke.cs checks the players and compares every tick with the browser.
        var (_, frames) = Replay(6241);
        Check.Equal("240:go 5674:finished 5814:finished 5913:finished 5941:finished", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => e.EndsWith("go") || e.EndsWith("finished"))));
    }
}
