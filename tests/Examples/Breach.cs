using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Breach : Example
{
    protected override void Verify()
    {
        // The wall has no goal, so the run ends with the last input.
        var end = Run(0, "--verify");
        Check.That((bool)end["verified"]! && (int)end["tick"]! == 120 && !(bool)end["completed"]!, end);
        Check.Json("""{"wall":{"breached":true,"canCross":true}}""", end["state"]);
        Check.Json("""{"wall":{"breached":false,"canCross":false}}""", Run(0, "--until", 59)["state"]);
    }
}
