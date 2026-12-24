using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Deepglow : Example
{
    protected override void Verify()
    {
        // The run brings all three hearts up: dug free, brought down from a pillar with the ground under it, and blown out of a shell.
        var (end, frames) = Replay(12271);
        Check.Equal("placed placed placed", string.Join(' ', end["state"]!["hearts"]!.AsArray().Select(h => (string)h!)));
        string[] kinds = [.. Events(frames).Select(e => (string)e["kind"]!)];
        int Count(string kind) => kinds.Count(k => k == kind);
        Check.That(Count("heart") == 3 && Count("placed") == 3 && Count("blast") == 4 && Count("complete") == 1, string.Join(' ', kinds.Where(k => k != "sound").Distinct()));
        Check.That(Count("dig") >= 3 && Count("shatter") == 3 && Count("collect") > 30, (Count("dig"), Count("shatter"), Count("collect")));
        Check.That((double)end["state"]!["ground"]!["dug"]! > 80, end["state"]!["ground"]!);
        // Nobody falls through the ground, however much of it is gone. The bed of the lowest hall holds.
        for (int tick = 0; tick < frames.Count; tick++)
            Check.That((double)State(frames, tick)["player"]!["at"]![1]! > -18, (tick, State(frames, tick)["player"]!.ToJsonString()));
    }
}
