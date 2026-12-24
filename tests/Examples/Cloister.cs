using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Cloister : Example
{
    protected override void Verify()
    {
        // The walk ends in the vestry with the door open. tests/cloister-smoke.cs checks the acoustics on the way.
        var (_, frames) = Replay(1080);
        Check.That((string?)State(frames, 1080)["listener"]!["room"] == "vestry" && (double)State(frames, 1080)["door"]!["open"]! == 1,
            State(frames, 1080));
    }
}
