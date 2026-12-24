using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Breakwater : Example
{
    public override bool Audited => false;

    protected override void Verify()
    {
        var (_, frames) = Replay(729, "--expect", "mission.extracted=true");
        Check.Equal("barricade", (string?)frames[102]!["events"]![0]!["reason"]);
        Check.That((bool)State(frames, 120)["barricade"]!["solid"]! && !(bool)State(frames, 121)["barricade"]!["solid"]!, "barricade");
        Check.Equal(8.0, (double)State(frames, 140)["player"]!["x"]!);
        var stunned = frames[178]!["events"]!.AsArray().Where(e => (string?)e!["kind"] == "stunned").Select(e => (string)e!["objectId"]!);
        Check.Equal("sentry,warden", string.Join(",", stunned));
        Check.That((bool)State(frames, 387)["mission"]!["hasIntel"]!, "intel");
        Check.Equal("extracted", (string?)frames[729]!["events"]!.AsArray()[^1]!["kind"]);
        var failed = Run(1, "--no-build", "--until", 120, "--expect", "barricade.solid=false");
        Check.That(Truthy(failed["failure"]!["actual"]) && !Truthy(failed["failure"]!["expected"]), failed["failure"]);
    }
}
