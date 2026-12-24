using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Clerestory : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(960);
        Loops("Clerestory", frames, 480);
        double[] stops = [.. new[] { 0, 480, 960 }.Select(t => (double)State(frames, t)["exposure"]!["stops"]!)];
        Check.That(stops.SequenceEqual([.35, -1.65, .35]), string.Join(",", stops));
        Check.Equal("480:dimmed 960:returned", Timeline(frames));
    }
}
