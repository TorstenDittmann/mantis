using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Lacquer : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(1680);
        Loops("Lacquer", frames, 840);
        Check.Equal("110:lit 250:lit 1480:dark 1680:returned", Timeline(frames));
        double Lit(int tick, string what) => (double)State(frames, tick)["lamps"]![what]!;
        Check.That(Lit(100, "ceiling") == 0 && Lit(240, "ceiling") > .9 && Lit(240, "headlamps") == 0 && Lit(400, "headlamps") > .9 && Lit(1600, "headlamps") < .01);
        // The post passes in front of each lit headlamp once, never both at a time, and covers them for a while.
        int Passes(string side, out int covered)
        {
            var hidden = Enumerable.Range(300, 601).Select(t => (bool)State(frames, t)["behindPost"]![side]!).ToArray();
            covered = hidden.Count(h => h);
            return hidden.Zip(hidden.Skip(1)).Count(p => !p.First && p.Second);
        }
        Check.Equal((1, 1), (Passes("left", out int left), Passes("right", out int right)));
        Check.That(left > 15 && right > 15, (left, right));
        for (int tick = 300; tick <= 900; tick++)
            Check.That(!((bool)State(frames, tick)["behindPost"]!["left"]! && (bool)State(frames, tick)["behindPost"]!["right"]!), tick);
        // A press takes the lacquer off, and the film goes on.
        var replay = Path.Combine(Scratch, "switch.json");
        File.WriteAllText(replay, """[{"tick":500,"input":{"pressed":["jump"]}},{"tick":501,"input":{}}]""");
        var state = Run(0, "--no-build", "--replay", replay, "--until", 600)["state"]!;
        Check.That(!(bool)state["lacquer"]! && Same(state["camera"], State(frames, 600)["camera"]), state);
    }
}
