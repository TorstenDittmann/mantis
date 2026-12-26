using System.Diagnostics;
using Mantis.Graphics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class VertexCacheOrderTests
{
    // A grid of n by n quads whose triangles run in a shuffled order, as a mesh exporter can leave them.
    private static uint[] ShuffledGrid(int n, int seed)
    {
        var triangles = new List<uint[]>();
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                uint a = (uint)(y * (n + 1) + x), b = a + 1, c = a + (uint)n + 1, d = c + 1;
                triangles.Add([a, b, c]);
                triangles.Add([b, d, c]);
            }
        var random = new Random(seed);
        return [.. triangles.OrderBy(_ => random.Next()).SelectMany(t => t)];
    }

    private static IEnumerable<string> Faces(uint[] indices)
    {
        // A triangle may start at any corner, but its winding must hold.
        for (int i = 0; i < indices.Length; i += 3)
        {
            uint a = indices[i], b = indices[i + 1], c = indices[i + 2];
            yield return a < b && a < c ? $"{a},{b},{c}" : b < c ? $"{b},{c},{a}" : $"{c},{a},{b}";
        }
    }

    [Fact]
    public void KeepsEveryTriangleAndItsWinding()
    {
        var indices = ShuffledGrid(40, 1);
        var ordered = VertexCacheOrder.Of(indices, 41 * 41);
        Assert.Equal(indices.Length, ordered.Length);
        Assert.Equal(Faces(indices).Order(), Faces(ordered).Order());
        // The corners keep their order inside each triangle, not just the cyclic winding.
        var source = new HashSet<string>(Enumerable.Range(0, indices.Length / 3).Select(t => $"{indices[t * 3]},{indices[t * 3 + 1]},{indices[t * 3 + 2]}"));
        for (int t = 0; t < ordered.Length / 3; t++) Assert.Contains($"{ordered[t * 3]},{ordered[t * 3 + 1]},{ordered[t * 3 + 2]}", source);
    }

    [Fact]
    public void ShadesFewerVerticesPerTriangle()
    {
        var indices = ShuffledGrid(60, 2);
        double before = VertexCacheOrder.MissRatio(indices), after = VertexCacheOrder.MissRatio(VertexCacheOrder.Of(indices, 61 * 61));
        Assert.True(before > 2.5, $"before {before}");
        // A regular grid allows about 0.5; a 32-entry cache gets within reach of that.
        Assert.True(after < .8, $"after {after}");
    }

    [Fact]
    public void APieceOfALargeMeshIsOrderedLikeASmallOne()
    {
        // Pieces of a net keep its vertices, so their indices lie anywhere among them.
        var indices = ShuffledGrid(40, 4);
        const uint offset = 250_000;
        uint[] piece = [.. indices.Select(i => i * 3 + offset)];
        uint[] alone = VertexCacheOrder.Of(indices, 41 * 41), inside = VertexCacheOrder.Of(piece, 300_000);
        Assert.Equal(alone.Select(i => i * 3 + offset), inside);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 20; i++) VertexCacheOrder.Of(piece, 300_000);
        long each = (GC.GetAllocatedBytesForCurrentThread() - before) / 20;
        Assert.True(each < piece.Length * sizeof(uint) * 2, $"{each} bytes for {piece.Length} indices");
    }

    [Fact]
    public void OrderingInStepsKeepsEveryTriangleAndCostsLittleMore()
    {
        // Row after row, as a cloth or a floe is built. A row is wider than the cache.
        const int n = 120;
        var indices = new List<uint>();
        for (uint y = 0; y < n; y++)
            for (uint x = 0; x < n; x++)
            {
                uint a = y * (n + 1) + x, b = a + 1, c = a + n + 1, d = c + 1;
                indices.AddRange([a, b, c, b, d, c]);
            }
        uint[] source = [.. indices];
        var steps = VertexCacheOrder.Steps(source, (n + 1) * (n + 1)).ToList();
        Assert.True(steps.Count > 10, $"{steps.Count} steps");
        Assert.All(steps[..^1], Assert.Null);
        var ordered = steps[^1]!;
        Assert.Equal(Faces(source).Order(), Faces(ordered).Order());
        double before = VertexCacheOrder.MissRatio(source), whole = VertexCacheOrder.MissRatio(VertexCacheOrder.Of(source, (n + 1) * (n + 1))), after = VertexCacheOrder.MissRatio(ordered);
        Assert.True(after < before * .85 && after < whole * 1.15, $"before {before:0.00}, whole {whole:0.00}, in steps {after:0.00}");
        // What cannot be ordered comes back as it is.
        uint[] wrong = [0, 1, 2, 2, 1, 9];
        Assert.Same(wrong, VertexCacheOrder.Steps(wrong, 3).Last());
    }

    [Fact]
    public void AMeshPreparedInStepsIsOrderedForTheHost()
    {
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(GpuHost).TypeHandle);
        var mesh = new Mesh(new Vertex[41 * 41], ShuffledGrid(40, 6));
        Assert.True(mesh.PrepareSteps().Count() > 1);
        // The second time there is nothing left to order.
        Assert.True(mesh.PrepareSteps().Count() == 0);
    }

    [Fact]
    public void GridsInBandsAreLeftAlone()
    {
        // Seven columns at a time share nearly all vertices, also in the smallest cache. Sorting them would only make them worse.
        var bands = new List<uint>();
        const int across = 100, up = 40;
        for (int from = 0; from < across; from += 7)
            for (int y = 0; y < up; y++)
                for (int x = from; x < Math.Min(across, from + 7); x++)
                {
                    uint a = (uint)(y * (across + 1) + x), b = a + 1, c = b + across + 1, d = c - 1;
                    bands.AddRange([a, b, c, a, c, d]);
                }
        uint[] indices = [.. bands];
        Assert.Same(indices, VertexCacheOrder.Of(indices, (across + 1) * (up + 1)));
        Assert.True(VertexCacheOrder.MissRatio(indices, 16) < .62, $"{VertexCacheOrder.MissRatio(indices, 16)}");
    }

    [Fact]
    public void AMeshThatIsBuiltAgainTakesTheGeometryOfTheFirst()
    {
        static Mesh Grid() => new(new Vertex[41 * 41], ShuffledGrid(40, 5));
        Mesh first = Grid(), second = new(Grid().Vertices, Grid().Indices) { Material = new(System.Numerics.Vector4.One, 0, .5f) };
        var same = second.WithGeometry(first);
        Assert.Same(first.VertexIdentity, same.VertexIdentity);
        Assert.Same(first.IndexIdentity, same.IndexIdentity);
        Assert.Equal(second.Material, same.Material);
        // It needs no arrays, so it also works once the first one is only on the graphics card.
        first.DropCpuCopy();
        Assert.Same(first.VertexIdentity, second.WithGeometry(first).VertexIdentity);
        Assert.Throws<ArgumentException>(() => second.WithGeometry(new Mesh(new Vertex[3], [0, 1, 2])));
    }

    [Fact]
    public void MeshesThatChangeInPlaceAreNotSorted()
    {
        static Mesh Grid() => new(new Vertex[41 * 41], ShuffledGrid(40, 3));
        var still = Grid();
        Assert.True(GpuHost.WorthSorting(still));

        // A path that grows comes with new indices every time.
        var grown = Grid();
        grown.MarkVerticesChanged();
        Assert.False(GpuHost.WorthSorting(grown));

        // Cloth and posed meshes move their vertices and keep one index array for good.
        var posed = Grid().KeepsIndices();
        posed.MarkVerticesChanged();
        Assert.True(GpuHost.WorthSorting(posed));
    }

    [Fact]
    public void LeavesUnusableInputAlone()
    {
        uint[] one = [0, 1, 2], ragged = [0, 1, 2, 3], outOfRange = [0, 1, 2, 0, 2, 9];
        Assert.Same(one, VertexCacheOrder.Of(one, 3));
        Assert.Same(ragged, VertexCacheOrder.Of(ragged, 4));
        Assert.Same(outOfRange, VertexCacheOrder.Of(outOfRange, 3));
    }

    [Fact]
    public void OrdersHalfAMillionTrianglesQuickly()
    {
        var indices = ShuffledGrid(500, 3);
        var clock = Stopwatch.StartNew();
        var ordered = VertexCacheOrder.Of(indices, 501 * 501);
        clock.Stop();
        Assert.Equal(indices.Length, ordered.Length);
        Assert.True(clock.Elapsed.TotalSeconds < 5, $"{clock.Elapsed.TotalMilliseconds} ms");
    }
}
