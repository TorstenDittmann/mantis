using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Etch : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(840);
        Loops("Etch", frames, 420);
        Check.Equal(0d, (double)State(frames, 0)["open"]!);
        var drawing = State(frames, 190);
        Check.Equal(1d, (double)drawing["open"]!);
        Check.Equal(0d, (double)drawing["lift"]!);
        Check.Equal(0d, (double)drawing["color"]!);
        Check.Equal(1d, (double)State(frames, 420)["lift"]!);
        Check.Equal(1d, (double)State(frames, 420)["color"]!);
    }
}
