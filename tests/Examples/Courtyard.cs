using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Courtyard : Example
{
    protected override void Verify()
    {
        // The visit ends beside the lit lantern. tests/courtyard-smoke.cs repeats it in every light and weather.
        var (end, _) = Replay(2731);
        Check.That((bool)end["state"]!["terrace"]!["reached"]! && (bool)end["state"]!["lantern"]!["lit"]!, end["state"]);
    }
}
