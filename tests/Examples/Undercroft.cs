using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Undercroft : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(720);
        Check.That(Same(State(frames, 0), State(frames, 720)) && (string?)State(frames, 480)["panel"] == "breached", "Undercroft");
        Check.Equal("420:breached 540:rebuilt", Timeline(frames));
    }
}
