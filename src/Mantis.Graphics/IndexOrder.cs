using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace Mantis.Graphics;

// Measurement only, behind MANTIS_INDEX_ORDER: the index buffer a static mesh uploads, with exact duplicate
// vertices folded onto their first copy (MANTIS_INDEX_ORDER=weld or both) and the triangles reordered for the
// GPU's post-transform vertex cache (MANTIS_INDEX_ORDER=order or both). The mesh's own arrays never change, and
// the vertex buffer keeps every vertex, so only the order in which the GPU fetches and shades them differs.
internal static class IndexOrder
{
    private static readonly string Mode = Environment.GetEnvironmentVariable("MANTIS_INDEX_ORDER") ?? "";
    public static bool On => Mode is "weld" or "order" or "both";
    private static readonly ConditionalWeakTable<uint[], uint[]> Cache = new();

    public static uint[] For(Mesh mesh)
    {
        if (!On || mesh.Indices.Length < 3 || mesh.Indices.Length % 3 != 0) return mesh.Indices;
        return Cache.GetValue(mesh.Indices, _ =>
        {
            var indices = (uint[])mesh.Indices.Clone();
            // Vertices that move or skin per frame could stop matching later, so they keep their own copies.
            if (Mode is "weld" or "both" && mesh.Skin == null && mesh.VertexRevision == 0) Weld(indices, mesh.Vertices, mesh.Uv1);
            if (Mode is "order" or "both") Reorder(indices, mesh.Vertices.Length);
            return indices;
        });
    }

    private static void Weld(uint[] indices, Vertex[] vertices, Vector2[]? uv1)
    {
        var first = new Dictionary<(Vertex, Vector2), uint>(vertices.Length);
        var remap = new uint[vertices.Length];
        for (uint v = 0; v < vertices.Length; v++)
        {
            var key = (vertices[v], uv1 != null && v < uv1.Length ? uv1[v] : default);
            remap[v] = first.TryGetValue(key, out uint kept) ? kept : first[key] = v;
        }
        for (int i = 0; i < indices.Length; i++) indices[i] = remap[indices[i]];
    }

    // Tom Forsyth's linear-speed vertex cache optimisation, with a 32-entry cache model.
    private const int CacheSize = 32;

    private static float Score(int position, int remaining)
    {
        if (remaining == 0) return -1;
        float score = 0;
        if (position >= 0)
            score = position < 3 ? .75f : MathF.Pow(1 - (position - 3) / (float)(CacheSize - 3), 1.5f);
        return score + 2f * MathF.Pow(remaining, -.5f);
    }

    private static void Reorder(uint[] indices, int vertexCount)
    {
        int triangles = indices.Length / 3;
        var valence = new int[vertexCount];
        foreach (uint v in indices) valence[v]++;
        var start = new int[vertexCount + 1];
        for (int v = 0; v < vertexCount; v++) start[v + 1] = start[v] + valence[v];
        var adjacency = new int[indices.Length];
        var fill = (int[])start.Clone();
        for (int t = 0; t < triangles; t++)
            for (int k = 0; k < 3; k++) adjacency[fill[indices[t * 3 + k]]++] = t;
        var remaining = (int[])valence.Clone();
        var position = new int[vertexCount];
        Array.Fill(position, -1);
        var vertexScore = new float[vertexCount];
        for (int v = 0; v < vertexCount; v++) vertexScore[v] = Score(-1, remaining[v]);
        var triangleScore = new float[triangles];
        var emitted = new bool[triangles];
        for (int t = 0; t < triangles; t++)
            triangleScore[t] = vertexScore[indices[t * 3]] + vertexScore[indices[t * 3 + 1]] + vertexScore[indices[t * 3 + 2]];
        var output = new uint[indices.Length];
        var cache = new List<uint>(CacheSize + 3);
        int next = 0, scan = 0, best = -1;
        for (int written = 0; written < triangles; written++)
        {
            if (best < 0)
            {
                // Nothing in the cache touches an open triangle: take the next one in the original order.
                while (emitted[scan]) scan++;
                best = scan;
            }
            emitted[best] = true;
            for (int k = 0; k < 3; k++)
            {
                uint v = indices[best * 3 + k];
                output[next++] = v;
                remaining[v]--;
                // Drop the triangle from this vertex's open list.
                int end = start[v] + remaining[v];
                for (int a = start[v]; a <= end; a++)
                    if (adjacency[a] == best) { adjacency[a] = adjacency[end]; adjacency[end] = best; break; }
                cache.Remove(v);
                cache.Insert(0, v);
            }
            // Vertices pushed out of the cache lose their cache bonus.
            var touched = new List<uint>(cache);
            if (cache.Count > CacheSize) cache.RemoveRange(CacheSize, cache.Count - CacheSize);
            for (int i = 0; i < cache.Count; i++) position[cache[i]] = i;
            for (int i = cache.Count; i < touched.Count; i++) position[touched[i]] = -1;
            best = -1;
            float bestScore = -1;
            foreach (uint v in touched)
            {
                vertexScore[v] = Score(position[v], remaining[v]);
            }
            foreach (uint v in touched)
                for (int a = start[v]; a < start[v] + remaining[v]; a++)
                {
                    int t = adjacency[a];
                    float s = vertexScore[indices[t * 3]] + vertexScore[indices[t * 3 + 1]] + vertexScore[indices[t * 3 + 2]];
                    triangleScore[t] = s;
                    if (s > bestScore) { bestScore = s; best = t; }
                }
        }
        output.CopyTo(indices, 0);
    }
}
