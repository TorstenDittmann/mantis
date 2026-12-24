using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Starfall : Example
{
    public override bool Audited => false;

    protected override void Verify()
    {
        var (end, frames) = Replay(1290, "--expect", "mission.victory=true");
        var kinds = Events(frames).Select(e => (string)e["kind"]!).ToList();
        Check.That(kinds.Count(k => k == "wave-cleared") == 2 && kinds.Count(k => k == "boss-arrived") == 1, string.Join(",", kinds));
        Check.That(kinds.Contains("overdrive") && kinds.Contains("pulse") && kinds.Contains("victory"), string.Join(",", kinds));
        Check.Equal(19, (int)end["state"]!["mission"]!["kills"]!);
    }
}
