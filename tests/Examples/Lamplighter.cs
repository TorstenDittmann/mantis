using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Lamplighter : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(960);
        Loops("Lamplighter", frames, 480);
        var powers = string.Join(" ", Enumerable.Range(0, 5).Select(i => State(frames, 240 * i))
            .Select(s => $"{(double)s["lamp"]!["power"]!},{(double)s["arch"]!["power"]!}"));
        Check.Equal("1,1 1,0 0,1 0,0 1,1", powers);
        Check.That(!Same(State(frames, 0)["lamp"]!["x"], State(frames, 96)["lamp"]!["x"]), "the lamp does not move");
        Check.That(Same(State(frames, 0)["lamp"], State(frames, 192)["lamp"]), "the lamp does not return");
    }
}
