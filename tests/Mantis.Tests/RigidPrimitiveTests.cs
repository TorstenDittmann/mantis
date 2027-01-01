using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public class RigidPrimitiveTests
{
    [Fact]
    public void CutIgnoresATangentTipButKeepsSharedEdges()
    {
        const float scale = .00025f;
        Vector3 tip = new(scale, 0, 0), rim = new(0, -.75f * scale, 0), bottom = new(-scale, -scale, 0);
        var hull = ConvexHull.FromPoints([tip, rim, bottom, new(0, scale, -scale), new(0, scale, scale)]);
        var piece = hull.Cut(Vector3.UnitY, -.375f * scale);
        Assert.NotNull(piece);
        Assert.Equal(4, piece.Points.Length);
        Assert.Equal(4, piece.FaceCount);
        Assert.Equal(6, piece.EdgeCount);
        Assert.True(piece.Volume > 0);
        Assert.False(piece.Points.Contains(tip));
        Assert.True(piece.Points.Contains(rim));
        Assert.True(piece.Points.Contains(bottom));
        for (int f = 0; f < piece.FaceCount; f++)
            foreach (int index in piece.Face(f, out _)) Assert.InRange(index, 0, 3);

        var half = ConvexHull.Box(Vector3.One).Cut(Vector3.Normalize(new(1, 1, 0)), 0);
        Assert.NotNull(half);
        Assert.Equal(6, half.Points.Length);
        Assert.Equal(4, half.Volume, 5);
    }

    [Fact]
    public void LayerLookupsCheckBothIndices()
    {
        var world = new RigidWorld();
        world.SetLayersMeet(0, 31, false);
        Assert.False(world.LayersMeet(31, 0));
        Assert.True(world.LayersMeet(31, 31));
        foreach (int layer in new[] { -1, 32, int.MaxValue, int.MinValue })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => world.LayersMeet(0, layer));
            Assert.Throws<ArgumentOutOfRangeException>(() => world.LayersMeet(layer, 0));
        }
    }

    [Fact]
    public void FiniteRotationsCanExceedTheSquareRootOfFloatMax()
    {
        var world = new RigidWorld();
        var q = new Quaternion(0, float.MaxValue, 0, float.MaxValue);
        var box = RigidShape.Box(new(3, 1, 1), rotation: q);
        Assert.Equal(1, box.Rotation.Length(), 6);
        int id = world.Add(RigidMotion.Dynamic, [box], default, q);
        Assert.Equal(1, world[id].Orientation.Length(), 6);
        Assert.True(world.TestRay(new(2, 4, 0), new(2, -4, 0)));
        world.SetPose(id, default, Quaternion.Identity);
        Assert.False(world.TestRay(new(2, 4, 0), new(2, -4, 0)));
    }

    [Fact]
    public void InvalidMotionAndEmptyShapesCannotEnterTheWorld()
    {
        var world = new RigidWorld();
        Assert.Throws<ArgumentOutOfRangeException>(() => world.Add((RigidMotion)123, [RigidShape.Sphere(1)], default));
        Assert.Throws<ArgumentException>(() => world.Add(RigidMotion.Dynamic, [default], default));
        Assert.Throws<ArgumentException>(() => world.Add(RigidMotion.Dynamic, [RigidShape.Box(Vector3.One), default], default));
        Assert.Equal(0, world.Count);
    }

    [Fact]
    public void PrimitiveDimensionsRemainIndependent()
    {
        foreach (var build in new Func<float, ConvexHull>[] {
            r => ConvexHull.Box(new(r)), r => ConvexHull.Cylinder(r, r), r => ConvexHull.Ellipsoid(new(r)) })
        {
            var small = build(.5f);
            var vertices = small.Points.ToArray();
            var big = build(2);
            Assert.Equal(vertices, small.Points.ToArray());
            Assert.Equal(64 * small.Volume, big.Volume);
            Assert.Equal(small.EdgeCount, big.EdgeCount);
            Assert.Equal(small.FaceCount, big.FaceCount);
            for (int f = 0; f < small.FaceCount; f++)
            {
                Assert.True(small.Face(f, out var a).SequenceEqual(big.Face(f, out var b)));
                Assert.Equal(a, b);
            }
        }
    }

    [Fact]
    public void RayTiesRespectBodyAndShapeOrderAcrossBothTrees()
    {
        var world = new RigidWorld();
        var box = RigidShape.Box(Vector3.One);
        world.Add(RigidMotion.Static, [box, box], default);
        world.Add(RigidMotion.Kinematic, [box], default);
        for (int i = 0; i < 64; i++) world.Add(RigidMotion.Static, [box], new(0, 0, -3 * (i + 1)));
        var hits = new List<RigidRayHit>();
        foreach (var from in new[] { new Vector3(0, 0, 5), new(.5f, 0, 5), new(1, 0, 5) })
        {
            var to = new Vector3(from.X, 0, -210);
            Assert.True(world.CastRay(from, to, out var first));
            Assert.Equal(0, first.Body);
            Assert.Equal(0, first.Shape);
            Assert.Equal(66, world.CastRayAll(from, to, hits));
            Assert.Equal(first, hits[0]);
            Assert.Equal(1, hits[1].Body);
        }
    }
}
