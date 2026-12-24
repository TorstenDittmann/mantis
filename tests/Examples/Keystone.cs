using System.Text.Json.Nodes;
using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Keystone : Example
{
    protected override void Verify()
    {
        // The hall stands without one pillar and falls without the second. Nobody walks into the rubble, and the ruin is
        // the same after it was streamed out.
        var (_, frames) = Replay(2040);
        Check.Equal("300:lit 377:fired 445:settled 900:lit 920:fired 1309:settled 1500:left 1560:returned", string.Join(" ",
            frames.SelectMany(f => f!["events"]!.AsArray().Where(e => (string?)e!["kind"] != "delivered").Select(e => $"{f["tick"]}:{e!["kind"]}"))));
        JsonNode HallAt(int tick) => State(frames, tick)["hall"]!;
        Check.That((int)HallAt(0)["loose"]! == 0 && (double)HallAt(0)["stress"]! < .5, HallAt(0));
        // The first blast costs one pillar. The others carry more.
        Check.That((int)HallAt(899)["loose"]! < 8 && (double)HallAt(899)["stress"]! is > .8 and < 1, HallAt(899));
        Check.That((int)HallAt(1309)["loose"]! > 50 && (int)HallAt(1309)["standing"]! > 10, HallAt(1309));
        Check.Equal((string?)HallAt(1499)["stones"], (string?)HallAt(1560)["stones"]);
        Check.That(HallAt(1499)["stones"] is not null && HallAt(1530)["stones"] is null, "streaming");
        Check.Equal((int)State(frames, 1499)["mesh"]!["surfaces"]!, (int)State(frames, 1560)["mesh"]!["surfaces"]!);
        int hall = 0, gate = 0;
        for (int tick = 1; tick < frames.Count; tick++)
            for (int i = 0; i < 6; i++)
            {
                var (was, now) = (State(frames, tick - 1)[$"porter-{i}"]!, State(frames, tick)[$"porter-{i}"]!);
                Check.That((bool)now["reachable"]! && (double)now["y"]! == 0, (tick, i, now));
                double x = (double)now["x"]!, z = (double)now["z"]!;
                // The danger area is empty from each blast until the last stone rests.
                bool closed = tick is (>= 377 and < 445) or (>= 920 and < 1309);
                Check.That(!closed || Math.Abs(x) >= 6.09 || z is <= -6.49 or >= .09, (tick, i, now));
                if ((double)was["x"]! < 0 == x < 0) continue;
                if (z < -1.2) hall++;
                else gate++;
                Check.That(z < -1.2 == tick < 920, (tick, i, now));
            }
        Check.That(hall >= 12 && gate >= 6, (hall, gate));
    }
}
