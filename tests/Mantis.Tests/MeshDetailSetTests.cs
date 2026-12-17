using System.Buffers.Binary;
using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class MeshDetailSetTests
{
    private static MeshLevel Level(int faces)
    {
        var (mesh, tangents) = MeshTangents.Generate(new Mesh(Geometry.Cube.Vertices.ToArray(),
            Geometry.Cube.Indices[..(3 * faces)]));
        return new(mesh, tangents);
    }

    private static MeshDetailSet Details()
    {
        var full = Level(12);
        return new([full, Level(6), Level(2)], MeshCollider.Build(full.Mesh));
    }

    private static byte[] Encode(MeshDetailSet details)
    {
        using var stream = new MemoryStream();
        details.Write(stream);
        Assert.Equal(details.EncodedSize, stream.Position);
        return stream.ToArray();
    }

    [Fact]
    public void ChainRoundTripsAndChecksTheCallerBudget()
    {
        var bytes = Encode(Details());
        using var stream = new MemoryStream(bytes);
        var copy = MeshDetailSet.Read(stream, bytes.Length);
        Assert.Equal(stream.Length, stream.Position);
        Assert.Equal(bytes, Encode(copy));
        Assert.Equal(12, copy.Collider!.TriangleCount);
        Assert.Throws<InvalidDataException>(() => MeshDetailSet.Read(new MemoryStream(bytes), bytes.Length - 1));
        Assert.Throws<InvalidDataException>(() => MeshDetailSet.Read(new MemoryStream(bytes[..^1])));
        Assert.Throws<InvalidDataException>(() => MeshDetailSet.Read(new MemoryStream([.. bytes, 0])));
        var single = new MeshDetailSet([Level(1)]);
        Assert.Null(MeshDetailSet.Read(new MemoryStream(Encode(single))).Collider);
    }

    [Fact]
    public void InvalidDataCannotReachRendering()
    {
        var details = Details();
        var bytes = Encode(details);
        int count = details.Levels[0].Mesh.Vertices.Length;
        const int start = 24;
        int tangents = start + count * 48, indices = tangents + count * 16;
        Corrupt(0, 0);
        Corrupt(4, 2);
        Corrupt(8, 6);
        Corrupt(12, -1);
        Corrupt(16, int.MaxValue);
        Corrupt(20, 0);
        Corrupt(start, BitConverter.SingleToInt32Bits(float.NaN));
        Corrupt(tangents + 12, 0);
        Corrupt(indices, count);
        Corrupt(indices + 12 * 12 + 4, 12); // equal triangle counts
        Corrupt(bytes.Length - details.Collider!.EncodedSize + 8, 250000);
        void Corrupt(int offset, int value)
        {
            byte[] copy = bytes.ToArray();
            BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(offset), value);
            Assert.Throws<InvalidDataException>(() => MeshDetailSet.Read(new MemoryStream(copy)));
        }
    }

    [Fact]
    public void RecheckMutableArraysBeforePublishing()
    {
        var level = Level(1);
        Assert.Throws<InvalidDataException>(() => new MeshDetailSet([]));
        Assert.Throws<InvalidDataException>(() => new MeshDetailSet([level, level]));
        Assert.Throws<InvalidDataException>(() => new MeshDetailSet([level with { Tangents = default }]));
        Assert.Throws<InvalidDataException>(() => new MeshDetailSet([level], MeshCollider.Build(Geometry.Cube)));
        var set = new MeshDetailSet([level]);
        level.Mesh.Indices[0] = uint.MaxValue;
        Assert.Throws<InvalidDataException>(() => set.Write(Stream.Null));
    }

    [Fact]
    public void DistanceChangesCameraDetailWhileShadowsAndRayHitsStayAtFullResolution()
    {
        var set = Details();
        Instance[] objects = [new(Matrix4x4.Identity, Vector4.One)];
        float[] distances = [2, 4];
        var group = set.CreateGroup(objects, distances);
        distances[0] = 100; // caller cannot change the group's copy
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.Identity,
            Lighting = new(Matrix4x4.Identity, default, default, default, default)
        };
        Assert.True(set.Collider!.Raycast(new(0, 0, 3), -Vector3.UnitZ, 10, out var reference));
        foreach (var (distance, expected) in new[] { (1.99f, 0), (2, 1), (3.99f, 1), (4, 2), (7, 2), (0, 0) })
        {
            scene.Batches.Clear();
            var decision = group.AppendVisible(scene, new(0, 0, group.Max.Z + distance));
            Assert.Equal(expected, decision.Level);
            Assert.Equal(expected > 0, decision.Distant);
            Assert.Same(set.Levels[expected].Mesh, scene.Batches[0].Mesh);
            Assert.Same(set.Levels[0].Mesh, scene.Batches[^1].Mesh);
            Assert.Equal(expected > 0 ? RenderPass.Shadow : RenderPass.Both, scene.Batches[^1].Passes);
            Assert.True(set.Collider.Raycast(new(0, 0, 3), -Vector3.UnitZ, 10, out var hit));
            Assert.Equal(reference, hit);
        }
        set.Levels[1].Mesh.MarkVerticesChanged();
        Assert.Throws<InvalidOperationException>(() => group.AppendVisible(scene, Vector3.Zero));
    }

    [Fact]
    public void UnattainableReductionsNeedNoGameCodeChange()
    {
        var set = Details();
        Instance[] objects = [new(Matrix4x4.Identity, Vector4.One)];
        Assert.Throws<ArgumentException>(() => set.CreateGroup(objects, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => set.CreateGroup(objects, 2, float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => set.CreateGroup(objects, 2, 2));
        var single = new MeshDetailSet([set.Levels[0]]).CreateGroup(objects, 2, 4);
        var scene = new Scene { ViewProjection = Matrix4x4.Identity };
        Assert.False(single.AppendVisible(scene, new(0, 0, 20)).Distant);
        Assert.Same(set.Levels[0].Mesh, Assert.Single(scene.Batches).Mesh);
    }
}
