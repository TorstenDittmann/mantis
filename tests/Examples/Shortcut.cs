using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Shortcut : Example
{
    protected override void Verify()
    {
        // Porters use the gate, then the breach. Once the gate closes, nobody passes where it stands.
        var (_, frames) = Replay(1487);
        Check.Equal("300:breached 660:closed", string.Join(" ", frames.SelectMany(f => f!["events"]!.AsArray()
            .Where(e => (string?)e!["kind"] != "delivered").Select(e => $"{f["tick"]}:{e!["kind"]}"))));
        int gate = 0, breach = 0;
        for (int tick = 1; tick < frames.Count; tick++)
            for (int i = 0; i < 6; i++)
            {
                var (was, now) = (State(frames, tick - 1)[$"porter-{i}"]!, State(frames, tick)[$"porter-{i}"]!);
                Check.That((bool)now["reachable"]!, (tick, i, now));
                double x = (double)now["x"]!, z = (double)now["z"]!;
                // The feet stay half a body away from the wall, except inside an opening.
                bool atGate = z is > 3.89 and < 5.71, atBreach = z is > -4.71 and < -2.89;
                Check.That(Math.Abs(x) > .499 || (atGate && tick < 660) || (atBreach && tick >= 300), (tick, i, now));
                if ((double)was["x"]! < 0 == x < 0) continue;
                if (atGate) gate++;
                else breach++;
            }
        Check.That(gate >= 6 && breach >= 12, (gate, breach));
        Check.That((int)State(frames, 1487)["mesh"]!["tilesBuilt"]! - (int)State(frames, 0)["mesh"]!["tilesBuilt"]! <= 4, "local updates");
    }
}
