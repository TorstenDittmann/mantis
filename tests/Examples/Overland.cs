using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Overland : Example
{
    protected override void Verify()
    {
        // The truck delivers its whole load. The mounds twist the suspension from stop to stop, no tire pulls harder than
        // its load and grip allow, and the riverbed is crossed on gravel.
        var (_, frames) = Replay(2311);
        Check.Equal("passed passed passed passed passed passed delivered", string.Join(" ",
            frames.SelectMany(f => f!["events"]!.AsArray().Select(e => (string)e!["kind"]!))));
        double twist = 0;
        for (int tick = 0; tick < frames.Count; tick++)
        {
            var state = State(frames, tick);
            Check.That((double)state["truck"]!["upright"]! > .7 && (int)state["load"]!["aboard"]! == 6, (tick, state["truck"]));
            double[] travel = [.. Enumerable.Range(0, 4).Select(i => (double)state[$"wheel-{i}"]!["travel"]!)];
            twist = Math.Max(twist, Math.Abs(travel[0] - travel[1] - travel[2] + travel[3]) / 2);
            for (int i = 0; i < 4; i++)
            {
                var wheel = state[$"wheel-{i}"]!;
                Check.That(travel[i] is > -.2 and < .22, (tick, i, wheel));
                Check.That((bool)wheel["grounded"]! ? (double)wheel["traction"]! <= 1.4 * (double)wheel["load"]! + 1 : (double)wheel["load"]! == 0, (tick, i, wheel));
            }
        }
        Check.That(twist > .28, twist);
        Check.That((double)State(frames, 2311)["truck"]!["along"]! > 244 && Math.Abs((double)State(frames, 2311)["truck"]!["speed"]!) < .1, "parked");
        foreach (var (tick, ground) in new[] { (1, "dirt"), (1100, "gravel"), (1300, "dirt") })
            Check.Equal(ground, (string)State(frames, tick)["truck"]!["on"]!);
    }
}
