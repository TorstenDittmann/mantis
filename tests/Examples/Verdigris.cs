using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Verdigris : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(720);
        Loops("Verdigris", frames, 360);
        Check.Equal("360:reversed 720:reversed", Timeline(frames));
    }
}
