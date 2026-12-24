using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Drillyard : Example
{
    public override bool Audited => false;

    protected override void Verify()
    {
        // Foot sliding and seeks into fades are measured by tests/drillyard-smoke.cs.
        var (end, frames) = Replay(2880);
        Check.Equal("600:jump 600:state 618:state 639:land 639:state 720:drill 748:state 900:drill 900:state 924:reload",
            Timeline(frames).Split(' ').Where(e => int.Parse(e.Split(':')[0]) is >= 600 and <= 924).Aggregate((a, b) => a + " " + b));
        Check.Equal("reload", (string?)State(frames, 940)["runner"]!["upper"]);
        Check.Equal(2, State(frames, 752)["runner"]!["blend"]!.AsObject().Count);
        Check.That((bool)end["state"]!["feet"]!["left"]!["planted"]! && (string?)end["state"]!["runner"]!["state"] == "move", end["state"]);
    }
}
