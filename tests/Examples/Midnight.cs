using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Midnight : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(720);
        Loops("Midnight", frames, 360);
        // The headlamps approach from the left and the cab crosses the door at five seconds.
        Check.That((double)State(frames, 240)["taxiX"]! < 0);
        Check.Equal(0d, (double)State(frames, 300)["taxiX"]!);
        Check.That((double)State(frames, 360)["taxiX"]! > 0);
    }
}
