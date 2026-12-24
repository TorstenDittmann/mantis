using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Castellan : Example
{
    protected override void Verify()
    {
        // Three castles, and the crown of the last. tests/castellan-smoke.cs compares every tick with the browser.
        var (end, frames) = Replay(2804);
        Check.Equal("0:raised 270:left 320:raised 560:left 610:raised 2167:found 2288:opened 2327:opened 2345:found 2580:opened 2634:crowned", Timeline(frames));
        Check.Equal("Oakbarrow", (string?)end["state"]!["castle"]!["name"]);
    }
}
