using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Kerbside : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(1680);
        Loops("Kerbside", frames, 840);
        Check.Equal("330:stopped 870:left 1680:returned", Timeline(frames));
        // The taxi drives into the picture. The camera then looks down, and only reflections show the taxi and the guest.
        bool Seen(int tick, string who) => (bool)State(frames, tick)[who]!["seen"]!;
        Check.That(Seen(330, "taxi"), "The taxi stops in the picture.");
        for (int tick = 520; tick <= 1200; tick++) Check.That(!Seen(tick, "taxi") && !Seen(tick, "guest"), tick);
        // A press switches the live reflection off, and the film goes on.
        var replay = Path.Combine(Scratch, "switch.json");
        File.WriteAllText(replay, """[{"tick":500,"input":{"pressed":["jump"]}},{"tick":501,"input":{}}]""");
        var state = Run(0, "--no-build", "--replay", replay, "--until", 600)["state"]!;
        Check.That(!(bool)state["reflection"]!["live"]! && Same(state["taxi"], State(frames, 600)["taxi"]), state);
    }
}
