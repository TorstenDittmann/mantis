using System.Text.Json.Nodes;
using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class MarbleRun : Example
{
    protected override void Verify()
    {
        // tests/marble-run-smoke.cs opens the gate at other ticks and compares every tick with the browser.
        var (_, frames) = Replay(1913);
        string[] events = Timeline(frames).Split(' '), finished = [.. events.Where(e => e.EndsWith(":finished"))];
        Check.Equal("61:open 865:stairs 1394:finished 1673:finished", $"{events[0]} {events[1]} {finished[0]} {finished[^1]}");
    }
}
