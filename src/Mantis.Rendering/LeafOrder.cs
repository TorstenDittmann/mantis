using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Decides which leaves of a mesh fall first. See docs/seasons.md.</summary>
public static class LeafOrder
{
    /// <summary>
    /// A number from 0 to 1 for each vertex, equal for all vertices of one leaf and mixed over the crown. Store it where
    /// the vertex function finds it, for example in a channel of the vertex color, and pass it to seasonLeaf. Triangles
    /// that share a vertex or a position belong to one leaf. The result depends only on the mesh.
    /// </summary>
    public static float[] Of(ReadOnlySpan<Vertex> vertices, ReadOnlySpan<uint> indices)
    {
        var parent = new int[vertices.Length];
        var places = new Dictionary<Vector3, int>(vertices.Length);
        for (int i = 0; i < parent.Length; i++)
        {
            parent[i] = i;
            if (!places.TryAdd(vertices[i].Position, i)) parent[i] = Root(places[vertices[i].Position]);
        }
        for (int i = 0; i + 2 < indices.Length; i += 3)
        {
            Join((int)indices[i], (int)indices[i + 1]);
            Join((int)indices[i], (int)indices[i + 2]);
        }
        // Spread the leaves evenly from 0 to 1 in an order that looks random, so that every share of the year takes as many.
        var leaves = Enumerable.Range(0, parent.Length).Where(i => parent[i] == i).ToArray();
        Array.Sort(Array.ConvertAll(leaves, static i => Mix((uint)i)), leaves);
        var orders = new float[parent.Length];
        for (int i = 0; i < leaves.Length; i++) orders[leaves[i]] = (i + .5f) / leaves.Length;
        for (int i = 0; i < orders.Length; i++) orders[i] = orders[Root(i)];
        return orders;

        int Root(int i)
        {
            while (parent[i] != i) i = parent[i] = parent[parent[i]];
            return i;
        }
        // The lowest vertex names the leaf.
        void Join(int a, int b)
        {
            (a, b) = (Root(a), Root(b));
            if (a < b) parent[b] = a;
            else parent[a] = b;
        }
        static uint Mix(uint h)
        {
            h = (h ^ h >> 16) * 0x7FEB352Du;
            h = (h ^ h >> 15) * 0x846CA68Bu;
            return h ^ h >> 16;
        }
    }
}
