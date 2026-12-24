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

        if (Ordered(indices, vertexCount)) return indices;

        // Each vertex's open triangles sit in one slice of adjacency, from start[v] for remaining[v] entries.
        var remaining = new int[vertexCount];
        foreach (uint index in indices) remaining[index]++;
        var start = new int[vertexCount + 1];
        for (int v = 0; v < vertexCount; v++) start[v + 1] = start[v] + remaining[v];
        var adjacency = new int[indices.Length];
        var fill = start[..vertexCount];
        for (int t = 0; t < triangles; t++)
            for (int k = 0; k < 3; k++) adjacency[fill[indices[t * 3 + k]]++] = t;

        var position = new int[vertexCount];
        Array.Fill(position, -1);
        var score = new float[vertexCount];
        for (int v = 0; v < vertexCount; v++) score[v] = Score(-1, remaining[v]);
        var emitted = new bool[triangles];
        var output = new uint[indices.Length];
        Span<uint> cache = stackalloc uint[CacheSize + 3], next = stackalloc uint[CacheSize + 3];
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
                uint v = indices[best * 3 + k];
                output[written++] = v;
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
                uint v = cache[i];
                if (v != next[0] && v != next[1] && v != next[2]) next[count++] = v;
            }
            for (int i = 0; i < count; i++)
            {
                uint v = next[i];
                position[v] = i < CacheSize ? i : -1;
                score[v] = Score(position[v], remaining[v]);
            }
            cached = Math.Min(count, CacheSize);
            next[..cached].CopyTo(cache);

            best = -1;
            float bestScore = float.MinValue;
            for (int i = 0; i < cached; i++)
            {
                uint v = cache[i];
                for (int a = start[v], end = start[v] + remaining[v]; a < end; a++)
                {
                    int t = adjacency[a];
                    float s = score[indices[t * 3]] + score[indices[t * 3 + 1]] + score[indices[t * 3 + 2]];
                    if (s > bestScore) (bestScore, best) = (s, t);
                }
            }
        }
        return output;
    }

    // Whether the list shades hardly any vertex twice as it is. Separate quads, as buildings have, are the usual case, and
    // only one pass finds out.
    private static bool Ordered(uint[] indices, int vertexCount)
    {
        // The miss that last loaded each vertex, from 1. A first-in first-out cache holds the last CacheSize of them.
        var loaded = new int[vertexCount];
        int misses = 0, used = 0;
        foreach (uint v in indices)
        {
            int at = loaded[v];
            if (at != 0 && misses - at < CacheSize) continue;
            if (at == 0) used++;
            loaded[v] = ++misses;
        }
        return misses <= used * 1.05f;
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
