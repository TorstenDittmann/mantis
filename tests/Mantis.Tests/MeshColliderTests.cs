using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

[CollectionDefinition(nameof(MeshColliderTests), DisableParallelization = true)]
public sealed class MeshColliderAllocationCollection { }

[Collection(nameof(MeshColliderTests))]
public sealed class MeshColliderTests
{
    private static Vertex VertexAt(Vector3 position) => new(position, default, default, default);

    private static Mesh Layers(params float[] heights)
    {
        var vertices = new Vertex[3 * heights.Length];
        var indices = new uint[vertices.Length];
        for (int i = 0; i < heights.Length; i++)
        {
            vertices[3 * i] = VertexAt(new(0, 0, heights[i]));
            vertices[3 * i + 1] = VertexAt(new(1, 0, heights[i]));
            vertices[3 * i + 2] = VertexAt(new(0, 1, heights[i]));
        }
        for (int i = 0; i < indices.Length; i++) indices[i] = (uint)i;
        return new(vertices, indices);
    }

    private static byte[] Encode(MeshCollider collider)
    {
        using var stream = new MemoryStream();
        collider.Write(stream);
        Assert.Equal(collider.EncodedSize, stream.Position);
        return stream.ToArray();
    }

    [Fact]
    public void NearestFaceUsesSourceIdsAndWindingFromBothSidesEvenAfterVisualEdits()
    {
        var mesh = Layers(8, 6, 4, 9, 3, 0, 1, 2, 7, 5, 0, 4);
        var collider = MeshCollider.Build(mesh);
        Array.Clear(mesh.Vertices);
        mesh.MarkVerticesChanged();
        Vector3 front = new(.25f, .25f, 12), back = new(.25f, .25f, -3);
        Assert.Equal(12, collider.TriangleCount);
        Assert.True(collider.Raycast(front, -10 * Vector3.UnitZ, 3, out var f));
        Assert.Equal(new MeshHit(3, 3, new(.25f, .25f, 9), Vector3.UnitZ), f);
        Assert.True(collider.Raycast(back, .1f * Vector3.UnitZ, 6, out var b));
        Assert.Equal(new MeshHit(5, 3, new(.25f, .25f, 0), Vector3.UnitZ), b);
        Assert.False(collider.Raycast(front, -Vector3.UnitZ, float.BitDecrement(3), out var miss));
        Assert.Equal(default, miss);
        Assert.False(collider.Raycast(new(.8f, .8f, 12), -Vector3.UnitZ, 50, out _));
        Assert.False(collider.Raycast(front, Vector3.UnitZ, 50, out _));
        Assert.False(collider.Raycast(f.Position, Vector3.UnitY, 25, out _));
        Assert.True(collider.Raycast(f.Position, Vector3.UnitZ, 0, out var contact));
        Assert.Equal(0, contact.Distance);
    }

    [Fact]
    public void FlatFaceAtInclusiveEndpointSurvivesBarycentricRounding()
    {
        var mesh = Layers(3);
        mesh.Vertices[1] = VertexAt(new(1.4f, 0, 3));
        mesh.Vertices[2] = VertexAt(new(0, 1.4f, 3));
        var collider = MeshCollider.Build(mesh);
        Vector3 origin = new(.019959224f, .21545583f, 0);
        Assert.True(collider.Raycast(origin, Vector3.UnitZ, 3, out var hit));
        Assert.Equal(3, hit.Distance);
        Assert.False(collider.Raycast(origin, Vector3.UnitZ, float.BitDecrement(3), out _));
    }

    [Fact]
    public void SharedEdgeAndVertexTiesPreferLowerSourceIndexAcrossSubtrees()
    {
        var mesh = Layers(new float[20]);
        mesh.Vertices[0] = VertexAt(new(1, 1, 0));
        var collider = MeshCollider.Build(mesh);
        foreach (var target in new[] { new Vector3(.5f, .5f, 0), Vector3.UnitX, Vector3.UnitY })
        {
            var direction = new Vector3(1, 2, 4);
            Assert.True(collider.Raycast(target - direction, direction, 5, out var hit));
            Assert.Equal(0, hit.Triangle);
            Assert.Equal(target, hit.Position);
            Assert.Equal(direction.Length(), hit.Distance);
            Assert.Equal(-Vector3.UnitZ, hit.Normal);
        }
    }

    [Fact]
    public void DegenerateAndExtremeScaleFacesKeepIndicesAndFiniteResults()
    {
        foreach (float scale in new[] { 1e-30f, 1e30f })
        {
            Vertex[] vertices = [VertexAt(default), VertexAt(new(scale, 0, 0)), VertexAt(new(0, scale, 0))];
            var collider = MeshCollider.Build(new Mesh(vertices, [0, 0, 1, 0, 1, 2]));
            Assert.Equal(2, collider.TriangleCount);
            Vector3 target = new(scale / 4, scale / 4, 0);
            foreach (float speed in new[] { float.MaxValue, float.Epsilon })
            {
                Assert.True(collider.Raycast(target - Vector3.UnitZ, new(0, 0, speed), 2, out var hit));
                Assert.Equal(new MeshHit(1, 1, target, Vector3.UnitZ), hit);
            }
        }
    }

    [Fact]
    public void SerializedTreeMatchesAnalyticCubeFromAllAxesAndDoesNotAllocatePerQuery()
    {
        var collider = MeshCollider.Read(new MemoryStream(Encode(MeshCollider.Build(Geometry.Cube))));
        foreach (var axis in new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ })
        foreach (int sign in new[] { -1, 1 })
        {
            Vector3 normal = axis * sign;
            Assert.True(collider.Raycast(2 * normal, -normal, 2, out var hit));
            Assert.Equal(1.5f, hit.Distance);
            Assert.Equal(normal * .5f, hit.Position);
            Assert.Equal(normal, hit.Normal);
            Assert.True(collider.Raycast(Vector3.Zero, normal, .5f, out var inside));
            Assert.Equal(hit.Position, inside.Position);
            Assert.Equal(normal, inside.Normal);
        }
        // Warm the diagonal traversal itself, including both children and shared-edge ties.
        for (int i = 0; i < 4; i++) Assert.Equal(1000, CastBatch(collider));
        // The runtime can allocate once on this thread while it tiers up the hot loop (macOS CI saw
        // 4144 bytes in one batch). A per-query allocation shows up in every batch, so one clean
        // batch out of three is enough.
        long bytes = long.MaxValue;
        for (int attempt = 0; attempt < 3 && bytes != 0; attempt++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            int hits = CastBatch(collider);
            bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(1000, hits);
        }
        Assert.Equal(0, bytes);

        static int CastBatch(MeshCollider shape)
        {
            int hits = 0;
            for (int i = 0; i < 1_000; i++)
                if (shape.Raycast(Vector3.One, -Vector3.One, 10, out _)) hits++;
            return hits;
        }
    }

    [Fact]
    public void OddSizedTreePreservesOrderAcrossBuildsAndConsumesExactlyOneRecord()
    {
        float[] heights = Enumerable.Range(0, 4093).Select(i => (float)(i * 257 % 4093)).ToArray();
        var mesh = Layers(heights);
        var collider = MeshCollider.Build(mesh);
        byte[] encoded = Encode(collider);
        Assert.Equal(encoded, Encode(MeshCollider.Build(mesh)));
        using var stream = new MemoryStream();
        stream.WriteByte(1);
        collider.Write(stream);
        stream.WriteByte(123);
        stream.Position = 1;
        var loaded = MeshCollider.Read(stream);
        Assert.Equal(123, stream.ReadByte());
        Assert.Equal(encoded, Encode(loaded));
        for (int i = 0; i < heights.Length; i += 29)
        {
            var origin = new Vector3(.2f, .3f, heights[i] + .25f);
            Assert.True(loaded.Raycast(origin, -Vector3.UnitZ, 1000, out var hit));
            Assert.Equal(i, hit.Triangle);
            Assert.Equal(.25f, hit.Distance);
        }
    }

    [Fact]
    public void RejectsInvalidMeshesRaysAndCancelledBuilds()
    {
        Assert.Throws<OperationCanceledException>(() => MeshCollider.Build(Geometry.Cube, new(true)));
        Assert.Throws<ArgumentException>(() => MeshCollider.Build(new Mesh([], [])));
        Assert.Throws<ArgumentException>(() => MeshCollider.Build(new Mesh([default], [0, 0])));
        Assert.Throws<ArgumentException>(() => MeshCollider.Build(new Mesh([default], [0, 0, uint.MaxValue])));
        Assert.Throws<ArgumentException>(() => MeshCollider.Build(new Mesh([default], new uint[750_003])));
        Assert.Throws<ArgumentException>(() => MeshCollider.Build(Layers(float.NegativeInfinity)));
        var collider = MeshCollider.Build(Geometry.Cube);
        Assert.Throws<ArgumentOutOfRangeException>(() => collider.Raycast(default, default, 5, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => collider.Raycast(new(float.NaN), Vector3.One, 5, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => collider.Raycast(default, new(float.PositiveInfinity), 5, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => collider.Raycast(default, Vector3.One, -1, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => collider.Raycast(default, Vector3.One, float.NaN, out _));
    }

    [Fact]
    public void RejectsBadHeaderLengthsAndChecksumBeforeTrustingData()
    {
        byte[] encoded = Encode(MeshCollider.Build(Layers(0, 1)));
        foreach (int length in new[] { 0, 11, 12, encoded.Length - 33, encoded.Length - 1 })
            Assert.Throws<InvalidDataException>(() => MeshCollider.Read(new MemoryStream(encoded, 0, length)));
        foreach (int offset in new[] { 0, 4, 12, encoded.Length - 1 })
        {
            var copy = encoded.ToArray();
            copy[offset] ^= 1;
            Assert.Throws<InvalidDataException>(() => MeshCollider.Read(new MemoryStream(copy)));
        }
        foreach (int count in new[] { -1, 0, 250_000, 250_001, int.MaxValue })
        {
            BinaryPrimitives.WriteInt32LittleEndian(encoded.AsSpan(8), count);
            Assert.Throws<InvalidDataException>(() => MeshCollider.Read(new MemoryStream(encoded)));
        }
    }

    [Fact]
    public void RejectsInvalidTreeGeometryAndDuplicateIdsEvenWithMatchingChecksum()
    {
        byte[] encoded = Encode(MeshCollider.Build(Layers(0, 1)));
        // Header, one root box, then two (3 positions, source ID) records.
        const int root = 12, first = root + 24;
        foreach ((int offset, int value) in new[]
        {
            (root, BitConverter.SingleToInt32Bits(-1f)),
            (first, BitConverter.SingleToInt32Bits(float.NaN)),
            (first + 36, -1), (first + 36, 2), (first + 40 + 36, 0)
        })
        {
            var copy = encoded.ToArray();
            BinaryPrimitives.WriteInt32LittleEndian(copy.AsSpan(offset), value);
            SHA256.HashData(copy.AsSpan()[root..^32], copy.AsSpan()[^32..]);
            Assert.Throws<InvalidDataException>(() => MeshCollider.Read(new MemoryStream(copy)));
        }
    }
}
