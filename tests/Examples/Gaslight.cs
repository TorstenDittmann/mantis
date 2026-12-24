using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Gaslight : Example
{
    protected override void Verify()
    {
        var (_, frames) = Replay(1200);
        // The dark garland moves one step every half second.
        Check.Equal("0,9,8,0", string.Join(",", new[] { 0, 30, 60, 300 }.Select(t => (int)State(frames, t)["darkGarland"]!)));
        Check.That((double)State(frames, 0)["camera"]!["z"]! > 0 && 0 > (double)State(frames, 600)["camera"]!["z"]!, "camera path");
        Check.Equal("600:crane 900:overview", Timeline(frames));
        // Visitors keep walking and stop at the stalls.
        var crowd = State(frames, 1200)["crowd"]!;
        Check.That((int)crowd["browsing"]! is > 5 and < 56 && (double)crowd["walked"]! > 400, crowd);
    }
}
