using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Boules : Example
{
    protected override void Verify()
    {
        // The second throw knocks a rival away and the third touches the jack. tests/online-smoke.cs plays it online.
        var (end, frames) = Replay(1479);
        Check.That((int)end["state"]!["round"]!["points"]! == 3 && Events(frames).Any(e => (string?)e["kind"] == "hit" && (string?)e["objectId"] == "jack"), end["state"]);
    }
}
