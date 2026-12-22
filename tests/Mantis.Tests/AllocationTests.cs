using Xunit;

namespace Mantis.Tests;

/// <summary>
/// Tests that compare <see cref="GC.GetAllocatedBytesForCurrentThread"/> with zero or a tight limit. They run while no other
/// test does. A garbage collection that another thread causes can add up to about 8 KB to the counter of a thread that
/// allocated nothing: it ends that thread's allocation buffer, and the unused rest counts as allocated.
/// </summary>
[CollectionDefinition(nameof(AllocationTests), DisableParallelization = true)]
public sealed class AllocationTests
{
    /// <summary>
    /// The fewest bytes one of three calls added to this thread's counter. The runtime can still add some once with no other
    /// test running: it tiers up a hot loop, or background work an earlier test left behind collects. Neither repeats on a
    /// thread that allocates nothing, because its allocation buffer is then empty. An allocation in <paramref name="run"/>
    /// shows in every call.
    /// </summary>
    internal static long Fewest(Action run)
    {
        long fewest = long.MaxValue;
        for (int attempt = 0; attempt < 3 && fewest != 0; attempt++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            run();
            fewest = Math.Min(fewest, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        return fewest;
    }
}
