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
