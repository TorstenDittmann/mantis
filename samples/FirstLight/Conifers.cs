// The two conifer lofts in Art/forge.cs have horizontal rings. Preserve every tier and
// simplify its outline by removing the least prominent corners first.
partial class Film
{
    // Opaque conifers have no vertex animation or alpha cutout. Normals split the
    // color vertices at sharp edges, but every copy projects to the same shadow texel.
    readonly Dictionary<Mesh, Mesh> coniferCasters = [];
    void PrepareCaster(Mesh mesh)
    {
        Dictionary<Vector3, uint> positions = [];
        uint[] indices = new uint[mesh.Indices.Length];
        for (int i = 0; i < indices.Length; i++)
        {
            var index = mesh.Indices[i];
            var p = mesh.Vertices[index].Position;
            positions.TryAdd(p, index);
            indices[i] = positions[p];
        }
        var caster = new Mesh(mesh.Vertices, indices) { Shading = mesh.Shading };
        kinds[caster] = 15;
        coniferCasters.Add(mesh, caster);
    }

    Mesh DistantConifer(Mesh mesh)
    {
        const float tolerance = .08f; // Maximum deviation from the new chord for one removal, in model units.
        var vertices = mesh.Vertices;
        var map = new Dictionary<Vector3, uint>();
        var rings = Enumerable.Range(0, vertices.Length).Select(i => (uint)i)
            .DistinctBy(i => vertices[i].Position).GroupBy(i => vertices[i].Position.Y).OrderBy(g => g.Key).ToArray();
        foreach (var ring in rings)
        {
            // Leave the cap triangulation intact.
            if (ring == rings[0] || ring == rings[^1]) continue;
            var center = ring.Aggregate(Vector3.Zero, (sum, i) => sum + vertices[i].Position) / ring.Count();
            float Angle(uint i)
            {
                var p = vertices[i].Position - center;
                return Atan2(p.Z, p.X);
            }
            var outline = ring.OrderBy(Angle).ToList();
            while (outline.Count > 3)
            {
                float best = float.MaxValue;
                int remove = 0;
                uint replace = 0;
                for (int i = 0; i < outline.Count; i++)
                {
                    uint left = outline[(i + outline.Count - 1) % outline.Count], right = outline[(i + 1) % outline.Count];
                    var a = vertices[left].Position;
                    var b = vertices[right].Position;
                    var p = vertices[outline[i]].Position;
                    float t = Math.Clamp(Vector3.Dot(p - a, b - a) / (b - a).LengthSquared(), 0, 1);
                    float error = Vector3.DistanceSquared(p, Vector3.Lerp(a, b, t));
                    if (error >= best) continue;
                    best = error;
                    remove = i;
                    replace = t < .5f ? left : right;
                }
                if (best > tolerance * tolerance) break;
                map[vertices[outline[remove]].Position] = replace;
                outline.RemoveAt(remove);
            }
        }
        // Remap every split normal at the same position together so no cracks open.
        uint Corner(int i)
        {
            uint index = mesh.Indices[i];
            while (map.TryGetValue(vertices[index].Position, out uint next)) index = next;
            return index;
        }
        List<uint> indices = [];
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            uint a = Corner(i), b = Corner(i + 1), c = Corner(i + 2);
            if (vertices[a].Position == vertices[b].Position || vertices[b].Position == vertices[c].Position ||
                vertices[c].Position == vertices[a].Position) continue;
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }
        var distant = new Mesh(vertices, indices.ToArray()) { Shading = mesh.Shading };
        kinds[distant] = 15;
        PrepareCaster(mesh);
        PrepareCaster(distant);
        return distant;
    }
}
