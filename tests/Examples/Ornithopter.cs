using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Ornithopter : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(960);
        var (first, moving, half, last) = (State(frames, 0), State(frames, 60), State(frames, 480), State(frames, 960));
        Check.That(Same(first, last) && !Same(first["studio"], half["studio"]), "studio");
        Check.That(Same(first["crank"], half["crank"]) && !Same(half["crank"], moving["crank"]), "crank");
        Check.That(Same(first["camera"], half["camera"]) && !Same(half["camera"], moving["camera"]), "camera");
        Check.Equal(8, Events(frames).Count(e => (string?)e["kind"] == "revolution"));
    }
}
