using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Crosstown : Example
{
    protected override void Verify()
    {
        // The courier crosses at a green light and then walks out in front of a car, which brakes.
        // tests/crosstown-smoke.cs compares every tick with the browser.
        var (_, frames) = Replay(2311);
        Check.Equal("392:stepped-out 558:crossed 2073:stepped-out 2074:braked 2239:crossed 2311:delivered", Timeline(frames));
        Check.That((int)State(frames, 2311)["people"]!["arrivals"]! > 10, State(frames, 2311)["people"]);
    }
}
