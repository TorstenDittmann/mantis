using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Touchdown : Example
{
    // Drops, sparks and dust that have ended keep their place in the buffer at size zero, which the audit reports as an error.
    public override bool Audited => false;

    protected override void Verify()
    {
        // The wind breaks something in every shot, and more of it from second to second.
        var (_, frames) = Replay(1800);
        int[] cuts = [0, 360, 720, 1020, 1380, 1740];
        for (int i = 0; i < 5; i++)
        {
            var (first, last) = (State(frames, cuts[i] + 60), State(frames, cuts[i + 1] - 1));
            Check.Equal(i, (int)last["shot"]!);
            Check.That((int)last["pieces"]! > 10000 && (int)last["broken"]! > (int)first["broken"]! + 1000, ("shot", i, last));
        }
    }
}
