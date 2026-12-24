using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Kopje : Example
{
    protected override void Verify()
    {
        // tests/scan-smoke.cs compares the pictures.
        var (_, frames) = Replay(900);
        Check.Equal("420:arrived 540:left 900:returned", Timeline(frames));
    }
}
