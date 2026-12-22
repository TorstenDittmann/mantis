using Xunit;

namespace Mantis.Tests;

/// <summary>
/// Tests that compare <see cref="GC.GetAllocatedBytesForCurrentThread"/> with zero or a tight limit. They run while no other
/// test does. A garbage collection that another thread causes can add up to about 8 KB to the counter of a thread that
/// allocated nothing: it ends that thread's allocation buffer, and the unused rest counts as allocated.
/// </summary>
[CollectionDefinition(nameof(AllocationTests), DisableParallelization = true)]
public sealed class AllocationTests { }
