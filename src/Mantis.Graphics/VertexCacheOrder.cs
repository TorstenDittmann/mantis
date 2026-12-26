using System.Buffers;

namespace Mantis.Graphics;

/// <summary>
/// Reorders a triangle list so that consecutive triangles share vertices, which lets the GPU reuse vertex
/// shader results from its post-transform cache instead of shading the same vertex again. Each triangle keeps
/// its three indices in their original order, so winding and facing do not change, and no triangle is added
/// or dropped. See docs/render-profiling.md.
/// </summary>
/// <remarks>Tom Forsyth's linear-speed vertex cache optimisation, scored against a 16-entry cache.</remarks>
internal static class VertexCacheOrder
{
    private const int CacheSize = 16;
    private const float LastTriangleScore = .75f, CacheDecayPower = 1.5f, ValenceBoostScale = 2, ValenceBoostPower = -.5f;

    /// <summary>A reordered copy of <paramref name="indices"/>, or the array itself when there is nothing to reorder.</summary>
    public static uint[] Of(uint[] indices, int vertexCount)
    {
        int triangles = indices.Length / 3;
        if (triangles < 2 || indices.Length % 3 != 0) return indices;
        foreach (uint index in indices)
            if (index >= (uint)vertexCount) return indices;

        // A piece of a large mesh shares the vertices of all of it. Only those that the list uses get a number here, so the work
        // follows the length of the list. Workers do this for thousands of pieces, so everything but the result is borrowed.
        var numbers = ArrayPool<int>.Shared;
        int[] corner = numbers.Rent(indices.Length), number = numbers.Rent(vertexCount);
        Array.Clear(number, 0, vertexCount);
        int used = 0;
        for (int i = 0; i < indices.Length; i++)
        {
            ref int n = ref number[indices[i]];
            if (n == 0) n = ++used;
            corner[i] = n - 1;
        }
        numbers.Return(number);
        var output = indices;
        if (!Ordered(corner.AsSpan(0, indices.Length), used)) Sorted(indices, corner, used, output = new uint[indices.Length]);
        numbers.Return(corner);
        return output;
    }

    /// <summary>
    /// The same in steps, for a program with a single thread. Each one orders the next <paramref name="step"/> triangles among
    /// themselves, which costs a few more vertices at the seams. Every step but the last returns null.
    /// </summary>
    public static IEnumerable<uint[]?> Steps(uint[] indices, int vertexCount, int step = 1536)
    {
        if (indices.Length < 6 || indices.Length % 3 != 0)
        {
            yield return indices;
            yield break;
        }
        int[] corner = new int[Math.Min(indices.Length, step * 3)], number = new int[vertexCount];
        var output = indices;
        for (int from = 0; from < indices.Length; from += corner.Length)
        {
            if (from > 0) yield return null;
            if (!Part(from))
            {
                output = indices;
                break;
            }
        }
        yield return output;

        // False when an index is out of range. The host reports that where it draws the mesh.
        bool Part(int from)
        {
            var part = indices.AsSpan(from, Math.Min(corner.Length, indices.Length - from));
            int used = 0;
            for (int i = 0; i < part.Length; i++)
            {
                if (part[i] >= (uint)number.Length) return false;
                ref int n = ref number[part[i]];
                if (n == 0) n = ++used;
                corner[i] = n - 1;
            }
            foreach (uint index in part) number[index] = 0;
            if (Ordered(corner.AsSpan(0, part.Length), used)) return true;
            if (output == indices) output = [.. indices];
            Sorted(part, corner, used, output.AsSpan(from, part.Length));
            return true;
        }
    }

    // The same list with the best triangle next each time. Corner holds the number of each index, from 0 up to used.
    private static void Sorted(ReadOnlySpan<uint> indices, int[] corner, int used, Span<uint> output)
    {
        int triangles = indices.Length / 3;
        var numbers = ArrayPool<int>.Shared;
        int[] remaining = numbers.Rent(used), start = numbers.Rent(used + 1), fill = numbers.Rent(used), adjacency = numbers.Rent(indices.Length);
        var score = ArrayPool<float>.Shared.Rent(used);
        // Each vertex's open triangles sit in one slice of adjacency, from start[v] for remaining[v] entries.
        Array.Clear(remaining, 0, used);
        for (int i = 0; i < indices.Length; i++) remaining[corner[i]]++;
        start[0] = 0;
        for (int v = 0; v < used; v++) start[v + 1] = (fill[v] = start[v]) + remaining[v];
        for (int t = 0; t < triangles; t++)
            for (int k = 0; k < 3; k++) adjacency[fill[corner[t * 3 + k]]++] = t;
        for (int v = 0; v < used; v++) score[v] = Score(-1, remaining[v]);

        var emitted = new bool[triangles];
        Span<int> cache = stackalloc int[CacheSize + 3], next = stackalloc int[CacheSize + 3];
        int cached = 0, written = 0, scan = 0, best = -1;
        while (written < indices.Length)
        {
            if (best < 0)
            {
                // No open triangle touches the cache: continue from the first one not yet written.
                while (emitted[scan]) scan++;
                best = scan;
            }
            emitted[best] = true;
            int corners = 0;
            for (int k = 0; k < 3; k++)
            {
                int v = corner[best * 3 + k];
                output[written++] = indices[best * 3 + k];
                next[corners++] = v;
                int last = start[v] + --remaining[v];
                for (int a = start[v]; a <= last; a++)
                    if (adjacency[a] == best)
                    {
                        (adjacency[a], adjacency[last]) = (adjacency[last], adjacency[a]);
                        break;
                    }
            }
            // The new cache: this triangle's vertices first, then the old entries they did not repeat.
            int count = corners;
            for (int i = 0; i < cached; i++)
            {
                int v = cache[i];
                if (v != next[0] && v != next[1] && v != next[2]) next[count++] = v;
            }
            for (int i = 0; i < count; i++)
            {
                int v = next[i];
                score[v] = Score(i < CacheSize ? i : -1, remaining[v]);
            }
            cached = Math.Min(count, CacheSize);
            next[..cached].CopyTo(cache);

            best = -1;
            float bestScore = float.MinValue;
            for (int i = 0; i < cached; i++)
            {
                int v = cache[i];
                for (int a = start[v], end = start[v] + remaining[v]; a < end; a++)
                {
                    int t = adjacency[a];
                    float s = score[corner[t * 3]] + score[corner[t * 3 + 1]] + score[corner[t * 3 + 2]];
                    if (s > bestScore) (bestScore, best) = (s, t);
                }
            }
        }
        foreach (var borrowed in (int[][])[remaining, start, fill, adjacency]) numbers.Return(borrowed);
        ArrayPool<float>.Shared.Return(score);
    }

    // Whether the list shades hardly any vertex twice as it is, so that sorting could not save much. Separate quads, as
    // buildings have, are the usual case, and so are grids whose faces run in bands of a few columns. Only one pass finds out.
    private static bool Ordered(ReadOnlySpan<int> corners, int used)
    {
        // The miss that last loaded each vertex, from 1. A first-in first-out cache holds the last CacheSize of them.
        var loaded = ArrayPool<int>.Shared.Rent(used);
        Array.Clear(loaded, 0, used);
        int misses = 0;
        foreach (int v in corners)
        {
            ref int at = ref loaded[v];
            if (at == 0 || misses - at >= CacheSize) at = ++misses;
        }
        ArrayPool<int>.Shared.Return(loaded);
        return misses <= used * 1.15f;
    }

    // Scores by cache position and by open triangle count, precomputed so the inner loop only adds.
    private const int ValenceTable = 64;
    private static readonly float[] PositionScore = BuildPositionScore(), ValenceScore = BuildValenceScore();

    private static float[] BuildPositionScore()
    {
        var table = new float[CacheSize];
        for (int i = 0; i < CacheSize; i++)
            table[i] = i < 3 ? LastTriangleScore : MathF.Pow(1 - (i - 3) / (float)(CacheSize - 3), CacheDecayPower);
        return table;
    }

    private static float[] BuildValenceScore()
    {
        var table = new float[ValenceTable];
        for (int i = 1; i < ValenceTable; i++) table[i] = ValenceBoostScale * MathF.Pow(i, ValenceBoostPower);
        return table;
    }

    private static float Score(int position, int remaining) => remaining == 0 ? -1
        : (position >= 0 ? PositionScore[position] : 0)
            + (remaining < ValenceTable ? ValenceScore[remaining] : ValenceBoostScale * MathF.Pow(remaining, ValenceBoostPower));

    /// <summary>
    /// Average vertex shader runs per triangle with a first-in first-out cache of <paramref name="cacheSize"/>
    /// entries: 3 means no reuse, and about 0.6 is the best a closed mesh allows.
    /// </summary>
    public static double MissRatio(uint[] indices, int cacheSize = 32)
    {
        if (indices.Length < 3) return 0;
        var fifo = new Queue<uint>(cacheSize + 1);
        var held = new HashSet<uint>();
        long misses = 0;
        foreach (uint v in indices)
        {
            if (held.Contains(v)) continue;
            misses++;
            fifo.Enqueue(v);
            held.Add(v);
            if (fifo.Count > cacheSize) held.Remove(fifo.Dequeue());
        }
        return misses / (indices.Length / 3.0);
    }
}
