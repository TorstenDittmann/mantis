using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class AfterTheRain : Example
{
    public override bool Audited => false;

    protected override void Verify()
    {
        // The walk ends at the tower with all eight lanterns burning. tests/after-rain-smoke.cs repeats it in every weather.
        var (end, _) = Replay(2905);
        Check.That((int)end["state"]!["lanterns"]!["passed"]! == 8 && (int)end["state"]!["lanterns"]!["lit"]! == 8, end["state"]);
    }
}
