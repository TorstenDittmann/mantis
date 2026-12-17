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
