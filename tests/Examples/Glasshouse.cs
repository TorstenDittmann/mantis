using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Glasshouse : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(960);
        Loops("Glasshouse", frames, 480);
        Check.Equal("480:approached 960:returned", Timeline(frames));
    }
}
