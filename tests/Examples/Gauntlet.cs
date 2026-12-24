using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Gauntlet : Example
{
    protected override void Verify()
    {
        // The crate holds the gate open, a laser and a blade strike once each, and the block shades the way past the other laser.
        var (_, frames) = Replay(1313);
        Check.Equal("128:opened 271:reached 420:hurt 495:recovered 885:reached 953:hurt 1028:recovered 1313:escaped", Timeline(frames));
        Check.Equal("laser blade", string.Join(" ", Events(frames).Where(e => (string?)e["kind"] == "hurt").Select(e => (string)e["reason"]!)));
        Check.That((double)State(frames, 600)["lasers"]!["steadyEnd"]! > 3.3 && (double)State(frames, 780)["lasers"]!["steadyEnd"]! < -2.8, "shadow");
    }
}
