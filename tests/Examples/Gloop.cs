using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Gloop : Example
{
    protected override void Verify()
    {
        // From the first tank through every pipe to the plate. The digest covers each point of all soft bodies.
        var (end, frames) = Replay(2098);
        var result = end["state"]!["result"]!;
        Check.That((string?)result["phase"] == "served" && (int)result["pearls"]! == 22 && (int)result["ticks"]! == 1838, result);
        Check.Equal("c7d4747982fd6895", (string?)end["state"]!["digest"]);
        foreach (var frame in frames) Check.That((double)frame!["state"]!["jelly"]!["volume"]! is > .95 and < 1.02, frame.ToJsonString());
    }
}
