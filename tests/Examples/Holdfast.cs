using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Holdfast : Example
{
    protected override void Verify()
    {
        // Every part of the way holds until the climber is past it. A change of the tower or of the physics moves these ticks.
        var (_, frames) = Replay(2521);
        Check.Equal("329:reached 594:reached 644:broke 913:reached 953:broke 1112:reached 1157:broke 1997:reached 2061:rang 2211:broke 2271:broke", string.Join(" ",
            Timeline(frames).Split(' ').Where(e => e.EndsWith("reached") || e.EndsWith("broke") || e.EndsWith("rang"))));
        var climber = State(frames, 2521)["climber"]!;
        Check.That((int)climber["falls"]! == 0 && (string?)climber["ground"] == "belfry", climber);
    }
}
