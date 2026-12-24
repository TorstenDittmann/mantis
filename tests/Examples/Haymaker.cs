using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Haymaker : Example
{
    protected override void Verify()
    {
        // One cut, plain and then with every effect. Slow motion makes the straw's fall longer, never the way to the cut.
        var (_, frames) = Replay(620);
        Check.Equal("70:whoosh 77:cut 118:land 340:whoosh 347:cut 347:boom 466:land", Timeline(frames));
        Check.That((double)State(frames, 80)["time"]!["rate"]! == 1 && (double)State(frames, 400)["time"]!["rate"]! < .2, "Haymaker");
    }
}
