using Mantis.TestSupport;

namespace Mantis.Examples;

sealed class Ridgeway : Example
{
    // The audit counts every plant at full detail, stops at its limit and reports that as a failure.
    public override bool AuditStopsAtLimit => true;

    protected override void Verify()
    {
        // The courier turns back from its detour once the cut is open, and the cut survives eviction. A year passes meanwhile.
        var (_, frames) = Replay(2568);
        var baked = Tool("bake", "--check", "--no-build");
        Check.That(baked.Code == 0, (baked.Output, baked.Error));
        Check.Equal("60:dug 120:broken 528:summer 1097:evicted 1108:delivered 1128:autumn 1378:restored 1728:winter 2153:returned 2328:spring", string.Join(" ",
            frames.SelectMany(f => f!["events"]!.AsArray().Select(e => $"{f["tick"]}:{e!["kind"]}"))));
        int crossed = 0;
        for (int tick = 2; tick < frames.Count; tick++)
        {
            var (was, now) = (State(frames, tick - 1)["courier"]!, State(frames, tick)["courier"]!);
            Check.That((bool)now["grounded"]! && Math.Abs((double)now["y"]! - (double)now["ground"]!) < .002, (tick, now));
            if ((double)was["x"]! < 0 == (double)now["x"]! < 0) continue;
            Check.That(Math.Abs((double)now["z"]!) < 2, (tick, now));
            crossed++;
        }
        Check.Equal(2, crossed);
        // The courier leaves the road, walks through the dug cut and crosses the riverbed.
        foreach (var (tick, ground) in new[] { (1, "dirt"), (150, "grass"), (330, "dirt"), (720, "gravel"), (2153, "dirt") })
            Check.Equal(ground, (string)State(frames, tick)["courier"]!["on"]!);
    }
}
