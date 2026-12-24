using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Pelagic : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(1440);
        Check.That(Same(State(frames, 0), State(frames, frames.Count - 1)), "Pelagic loop");
        Check.Equal(2, (int)State(frames, 120)["manta"]!["phase"]!);
        var expected = string.Join(" ", Enumerable.Range(1, 6).Select(i => $"{240 * i}:wingbeat").Append("1440:returned"));
        Check.Equal(expected, Timeline(frames));
    }
}
