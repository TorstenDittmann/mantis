using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>A flat place in the world that stones are set into: a point on it, its two directions, and the way it faces. The directions may be oblique, as on the wall of a ramp.</summary>
internal readonly record struct Face(Vector3 At, Vector3 Right, Vector3 Up)
{
    public Vector3 Out { get; } = Vector3.Normalize(Vector3.Cross(Right, Up));
    public Vector3 Point(Vector2 p, float out_ = 0) => At + Right * p.X + Up * p.Y + Out * out_;
}

/// <summary>
/// Dresses stones. Every stone is an outline on a <see cref="Face"/> with worn edges and a face that is not quite even. Neighbours meet at the bottom of
/// their joint, so a wall of them is closed. Only for the picture: nothing here steers a body.
/// </summary>
internal sealed class Mason(int seed)
{
    private readonly List<Vertex> _vertices = []; private readonly List<uint> _indices = []; private uint _state = (uint)seed * 2654435761u + 77;
    public int Count => _indices.Count / 3;

    /// <summary>The next number of this mason, from 0 to 1.</summary>
    public float Next() { _state ^= _state << 13; _state ^= _state >> 17; _state ^= _state << 5; return (_state & 0xffffff) / 16777216f; }
    public float Next(float low, float high) => low + (high - low) * Next();

    /// <summary>Set one stone.</summary>
    /// <param name="outline">Its corners, counter-clockwise as one looks at it.</param>
    /// <param name="tone">Its colour, before it varies from stone to stone.</param>
    /// <param name="proud">How far its face stands out.</param>
    /// <param name="wear">How round and chipped the edges are. 1 is a wall inside, 2.5 a floor that much has walked over.</param>
    /// <param name="rough">How uneven its face is, in metres.</param>
    /// <param name="joint">How deep the joint around it is.</param>
    /// <param name="flat">Texture coordinates are metres on the face, for a carving that runs on from stone to stone.</param>
    public void Stone(in Face face, ReadOnlySpan<Vector2> outline, Vector3 tone, float proud = 0, float wear = 1, float rough = .012f, float joint = .035f, bool flat = false, float step = .38f, Vector2 shift = default)
    {
        int corners = outline.Length; if (corners < 3) return; float area = 0; var middle = Vector2.Zero;
        for (int i = 0; i < corners; i++) { var (a, b) = (outline[i], outline[(i + 1) % corners]); float c = a.X * b.Y - a.Y * b.X; area += c; middle += (a + b) * c; }
        if (area < .004f) return; middle /= 3 * area;
        // The way inward at each corner, so long that it moves both edges by one metre.
        Span<Vector2> inward = stackalloc Vector2[corners]; float least = 1e9f;
        for (int i = 0; i < corners; i++)
        {
            var a = Vector2.Normalize(outline[i] - outline[(i + corners - 1) % corners]); var b = Vector2.Normalize(outline[(i + 1) % corners] - outline[i]); var (p, q) = (new Vector2(-a.Y, a.X), new Vector2(-b.Y, b.X)); inward[i] = (p + q) / MathF.Max(.35f, 1 + Vector2.Dot(p, q));
            least = MathF.Min(least, Vector2.Dot(middle - outline[i], q));
        }
        float number = Next() * 90, most = MathF.Max(.004f, least * .7f), shade = Next(.84f, 1.14f); tone *= shade * new Vector3(Next(.97f, 1.03f), 1, Next(.96f, 1.05f)); var tilt = flat ? default : new Vector2(Next(-1, 1), Next(-1, 1)) * rough * .5f; var lay = flat ? shift : new Vector2(Next() * 7, Next() * 7); bool turned = !flat && Next() < .5f;
        uint first = (uint)_vertices.Count; int around = 0; Span<int> parts = stackalloc int[corners]; for (int i = 0; i < corners; i++) around += parts[i] = Math.Clamp((int)MathF.Ceiling(Vector2.Distance(outline[i], outline[(i + 1) % corners]) / step), 1, 24);
        // A stone that is flat needs nothing between its edge and its middle, and one ring there is enough for all others.
        int Rings = flat ? 4 : 5; ReadOnlySpan<float> dark = [.22f, .6f, .88f, 1, 1];
        for (int ring = 0; ring < Rings; ring++)
            for (int i = 0; i < corners; i++)
                for (int k = 0; k < parts[i]; k++)
                {
                    int next = (i + 1) % corners; float t = k / (float)parts[i]; var rim = Vector2.Lerp(outline[i], outline[next], t);
                    // The edge is chipped here and there, most at the corners.
                    float chip = Noise(rim * 3.1f + new Vector2(number)), round = MathF.Min(most, wear * (.010f + .055f * chip * chip * chip * chip + (k == 0 ? .008f : 0))); float inset = round * (ring switch { 0 => 0, 1 => .3f, 2 => .65f, _ => 1 });
                    var at = Vector2.Lerp(outline[i] + inward[i] * inset, outline[next] + inward[next] * inset, t); if (ring > 3) at = Vector2.Lerp(at, middle, .45f);
                    float fall = ring switch { 0 => joint + proud, 1 => .36f * MathF.Min(joint, round), 2 => .09f * MathF.Min(joint, round), _ => 0 }; Add(face, at, ring == 0 ? -joint : proud - fall + Uneven(at), dark[ring]);
                }
        uint last = (uint)_vertices.Count; Add(face, middle, proud + Uneven(middle), 1);
        for (int ring = 0; ring < Rings - 1; ring++) for (int k = 0; k < around; k++) { uint a = first + (uint)(ring * around + k), b = first + (uint)(ring * around + (k + 1) % around), c = a + (uint)around, d = b + (uint)around; _indices.AddRange([a, b, d, a, d, c]); }
        for (int k = 0; k < around; k++) _indices.AddRange([first + (uint)((Rings - 1) * around + k), first + (uint)((Rings - 1) * around + (k + 1) % around), last]);
        Smooth((int)first, _indices.Count - around * (Rings * 2 - 1) * 3);
        float Uneven(Vector2 p) => flat ? 0 : Vector2.Dot(p - middle, tilt) + (Noise(p * 1.3f + new Vector2(number)) - .5f) * rough * 2 + (Noise(p * 4.7f + new Vector2(number)) - .5f) * rough * .7f;
        void Add(in Face f, Vector2 at, float out_, float light) { var uv = turned ? new Vector2(at.Y, -at.X) + lay : at + lay; _vertices.Add(new(f.Point(at, out_), default, new(tone, light), uv)); }
    }

    /// <summary>Triangles of any other shape, such as broken rock.</summary>
    public void Add(ReadOnlySpan<Vertex> vertices, ReadOnlySpan<uint> indices) { uint first = (uint)_vertices.Count; _vertices.AddRange(vertices); foreach (uint i in indices) _indices.Add(first + i); }

    // Normals from the triangles around each point.
    private void Smooth(int vertex, int index)
    {
        var all = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_vertices);
        for (int i = index; i < _indices.Count; i += 3) { int a = (int)_indices[i], b = (int)_indices[i + 1], c = (int)_indices[i + 2]; var n = Vector3.Cross(all[b].Position - all[a].Position, all[c].Position - all[a].Position); foreach (int v in (ReadOnlySpan<int>)[a, b, c]) all[v] = all[v] with { Normal = all[v].Normal + n }; }
        for (int i = vertex; i < all.Length; i++) all[i] = all[i] with { Normal = all[i].Normal.LengthSquared() > 1e-16f ? Vector3.Normalize(all[i].Normal) : Vector3.UnitY };
    }

    public Mesh? Mesh(ShaderMaterial shading) => _indices.Count == 0 ? null : new Mesh([.. _vertices], [.. _indices]) { Shading = shading };
    /// <summary>What was set since the last part, as a net of its own, once it is large. A net asks for several times its size while it is made ready, and a page has no such room for a whole tower.</summary>
    public Mesh? Part(ShaderMaterial shading) { if (_vertices.Count < 100_000) return null; var part = Mesh(shading); _vertices.Clear(); _indices.Clear(); return part; }

    /// <summary>Smooth noise from 0 to 1.</summary>
    public static float Noise(Vector2 p)
    {
        float x = MathF.Floor(p.X), y = MathF.Floor(p.Y), u = p.X - x, v = p.Y - y; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
        static float H(float a, float b) { uint h = (uint)(int)a * 374761393u + (uint)(int)b * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        return (H(x, y) * (1 - u) + H(x + 1, y) * u) * (1 - v) + (H(x, y + 1) * (1 - u) + H(x + 1, y + 1) * u) * v;
    }

    /// <summary>The part of an outline inside another one, which must not have a corner that points inward.</summary>
    public static List<Vector2> Clip(IReadOnlyList<Vector2> outline, IReadOnlyList<Vector2> by)
    {
        var now = new List<Vector2>(outline);
        for (int i = 0; i < by.Count && now.Count > 0; i++)
        {
            var (a, b) = (by[i], by[(i + 1) % by.Count]); var side = new Vector2(a.Y - b.Y, b.X - a.X); var next = new List<Vector2>();
            for (int k = 0; k < now.Count; k++) { var (p, q) = (now[k], now[(k + 1) % now.Count]); float dp = Vector2.Dot(p - a, side), dq = Vector2.Dot(q - a, side); if (dp >= 0) next.Add(p); if (dp >= 0 != dq >= 0) next.Add(Vector2.Lerp(p, q, dp / (dp - dq))); }
            now = next;
        }
        for (int i = now.Count - 1; i >= 0 && now.Count > 2; i--) if (Vector2.DistanceSquared(now[i], now[(i + 1) % now.Count]) < 1e-5f) now.RemoveAt(i);
        return now;
    }

    /// <summary>Fill an outline with stones of five sides, as somebody lays them who counts in fives.</summary>
    /// <param name="sunk">How deep the stone at a point has settled. One metre and more leaves it out.</param>
    public void Pave(in Face face, IReadOnlyList<Vector2> outline, float size, Vector3 tone, float wear, float rough, float turn = 0, Func<Vector2, float>? sunk = null, int part = 0, int parts = 1)
    {
        var (s, c) = MathF.SinCos(turn); var low = new Vector2(1e9f); var high = -low; foreach (var p in outline) { var q = new Vector2(p.X * c + p.Y * s, -p.X * s + p.Y * c); low = Vector2.Min(low, q); high = Vector2.Max(high, q); }
        // Every square cell is cut in two, one lying and the next standing. The ends of each cut are drawn in, and so all halves have five corners.
        const float E = .21f; Span<Vector2> stone = stackalloc Vector2[5];
        // A large floor is laid in several parts, each some rows.
        int first = (int)MathF.Floor(low.Y / size) - 1, rows = (int)MathF.Floor(high.Y / size + 1) - first + 1;
        for (int y = first + rows * part / parts; y < first + rows * (part + 1) / parts; y++)
            for (int x = (int)MathF.Floor(low.X / size) - 1; x <= high.X / size + 1; x++)
                for (int half = 0; half < 2; half++)
                {
                    ReadOnlySpan<Vector2> cell = ((x + y) & 1, half) switch
                    {
                        (0, 0) => [new(0, 0), new(.5f, -E), new(1, 0), new(1 - E, .5f), new(E, .5f)], (0, 1) => [new(E, .5f), new(1 - E, .5f), new(1, 1), new(.5f, 1 + E), new(0, 1)],
                        (_, 0) => [new(0, 0), new(.5f, E), new(.5f, 1 - E), new(0, 1), new(-E, .5f)], _ => [new(1, 0), new(1 + E, .5f), new(1, 1), new(.5f, 1 - E), new(.5f, E)],
                    };
                    for (int i = 0; i < 5; i++) { var q = (cell[i] + new Vector2(x, y)) * size; stone[i] = new(q.X * c - q.Y * s, q.X * s + q.Y * c); }
                    var cut = Clip(outline, stone.ToArray()); if (cut.Count < 3) continue; var m = Vector2.Zero; foreach (var p in cut) m += p; float down = sunk?.Invoke(m / cut.Count) ?? 0; if (down < 1) Stone(face, [.. cut], tone, -down, wear, rough, .04f);
                }
    }
}
