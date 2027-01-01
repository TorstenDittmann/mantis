using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class DynamicInstancesTests
{
    private static Instance At(float x) => new(Matrix4x4.CreateTranslation(x, 0, 0), Vector4.One);

    [Fact]
    public void OnlyOwnedBuffersAreMutableAndAliasesSeeEveryEdit()
    {
        Instance[] source = [At(0), At(1)];
        var buffer = new DynamicInstances(source);
        var first = buffer.Bind(Geometry.Cube, RenderPass.Color);
        var alias = new Batch(Geometry.Cube, first.Instances);
        var immutable = first with { Instances = source };
        Assert.NotSame(source, first.Instances);
        Assert.Equal(0ul, immutable.InstanceRevision);
        Assert.Equal(2, buffer.Count);
        Assert.Equal(RenderPass.Color, first.Passes);
        Assert.Equal(1ul, alias.InstanceRevision);
        buffer[0] = At(0);
        Assert.Equal(1ul, first.InstanceRevision);

        // Multiple updates between render submissions must invalidate the same buffer.
        buffer[0] = At(2);
        buffer[0] = At(3);
        Assert.Equal(3ul, first.InstanceRevision);
        Assert.Equal(buffer.Revision, alias.InstanceRevision);
        Assert.Equal(At(3), alias.Instances[0]);
        Assert.Equal(At(0), immutable.Instances[0]);
        Assert.Equal(0ul, immutable.InstanceRevision);
        Assert.Same(first.Instances, buffer.Bind(Geometry.Cube).Instances);
    }

    [Theory]
    [InlineData(128, 254, 128, 128)]
    [InlineData(129, 254, 128, 382)]
    [InlineData(512, 1, 1, 512)]
    [InlineData(513, 1, 1, 576)]
    public void SparseChangesStayLocalAcrossBothLimits(int edits, int stride, int copies, int selected)
    {
        var buffer = new DynamicInstances(512 * 512);
        var batch = buffer.Bind(Geometry.Cube);
        InstanceBlocks.Of(batch);
        ulong revision = buffer.Revision;
        for (int i = 0; i < edits; i++) buffer[i * stride] = At(i);
        var ranges = new InstanceRange[128];
        Assert.Equal(copies, buffer.ChangesSince(revision, ranges));
        Assert.Equal(selected, ranges.Take(copies).Sum(r => r.Count));
        Assert.Equal(stride == 1 ? (edits + 63) / 64 : edits, InstanceBlocks.Of(batch).MeasuredBlocks);
    }

    [Fact]
    public void AlternatingAndSkippedReadersReconstructTheEntireBufferAfterOverflow()
    {
        const int count = 32_771; // A partial last block.
        var buffer = new DynamicInstances(count);
        var current = buffer.Bind(Geometry.Cube).Instances;
        var copies = new[] { new Instance[count], new Instance[count], new Instance[count] };
        ulong[] revisions = [0, 0, 0];
        var ranges = new InstanceRange[128];
        for (int frame = 0; frame < 15; frame++)
        {
            if (frame % 3 == 0)
                for (int i = 0; i < 513; i++) buffer[count - 1] = At(i + frame);
            else
                for (int i = 0; i < 129; i++) buffer[i * 254 + frame] = At(frame);
            Apply(frame % 2);
            if (frame % 7 == 0) Apply(2);
        }

        void Apply(int reader)
        {
            int runs = buffer.ChangesSince(revisions[reader], ranges);
            int end = 0;
            foreach (var (start, length) in ranges.AsSpan(0, runs))
            {
                Assert.True(start >= end && length > 0);
                current.AsSpan(start, length).CopyTo(copies[reader].AsSpan(start));
                end = start + length;
            }
            Assert.True(current.AsSpan().SequenceEqual(copies[reader]));
            revisions[reader] = buffer.Revision;
            Assert.Equal(0, buffer.ChangesSince(revisions[reader], ranges));
        }
    }

    [Fact]
    public void OverflowBridgesTheSmallestGapsEvenWhenTheyComeFirst()
    {
        var buffer = new DynamicInstances(4096);
        ulong revision = buffer.Revision;
        foreach (int index in new[] { 90, 4, 1000, 7, 2 }) buffer[index] = At(index);
        var ranges = new InstanceRange[3];
        Assert.Equal(3, buffer.ChangesSince(revision, ranges));
        Assert.Equal([new InstanceRange(2, 6), new(90, 1), new(1000, 1)], ranges);
    }

    [Fact]
    public void FixedCapacityDoesNotRequireATemporaryArray()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DynamicInstances(0));
        var buffer = new DynamicInstances(2);
        buffer[0] = At(1);
        buffer[1] = At(2);
        Assert.Equal(new[] { At(1), At(2) }, buffer.Bind(Geometry.Cube).Instances);
    }

    [Fact]
    public void CachedBoundsRequireAnImmutableCopy()
    {
        Assert.Throws<ArgumentException>(() => new DynamicInstances([]));
        var buffer = new DynamicInstances([At(0)]);
        var live = buffer.Bind(Geometry.Cube);
        Assert.Throws<ArgumentException>(() => new StaticGeometry([live]));
        Assert.Throws<ArgumentException>(() => new LodGroup(live));
        var copy = live with { Instances = [.. live.Instances] };
        _ = new StaticGeometry([copy]);
        _ = new LodGroup(copy);
        buffer[0] = At(5);
        Assert.Equal(At(0), copy.Instances[0]);
    }
}
