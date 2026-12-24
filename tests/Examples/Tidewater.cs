using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Tidewater : Example
{
    protected override void Verify()
    {
        // The river carries the crates to the cove, the tide lifts the boat, and the boulder splashes.
        var (_, frames) = Replay(2879);
        var events = frames.SelectMany(f => f!["events"]!.AsArray().Select(e => (Tick: (int)f["tick"]!, Kind: (string)e!["kind"]!, Id: (string)e["objectId"]!))).ToArray();
        int At(string kind) => events.Single(e => e.Kind == kind).Tick;
        Check.Equal(60, At("opened"));
        Check.Equal(1500, At("pushed"));
        Check.That(At("splashed") is > 1560 and < 1640 && At("afloat") is > 900 and < 1400 && At("moored") > 2000, string.Join(" ", events));
        Check.Equal(6, events.Count(e => e.Kind == "delivered"));
        double before = (double)State(frames, 200)["boat"]!["z"]!;
        Check.That(Math.Abs((double)State(frames, 800)["boat"]!["z"]! - before) < .05, "the stranded boat moved at low tide");
        for (int i = 0; i < 6; i++)
        {
            // They float at every tick after the first second, and never drown or fly.
            for (int tick = 120; tick < frames.Count; tick += 30)
                Check.That((double)State(frames, tick)[$"crate-{i}"]!["submerged"]! is >= 0 and <= 1 && (double)State(frames, tick)[$"crate-{i}"]!["speed"]! < 7, (tick, i));
            Check.That((double)State(frames, frames.Count - 1)[$"crate-{i}"]!["z"]! > 6, i);
        }
    }
}
