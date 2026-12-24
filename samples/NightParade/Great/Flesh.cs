using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>
/// Collects skins, sheets and hairs into one skinned mesh. Every bone hangs from nothing and is where the pose puts it, so a limb can stretch and
/// nobody has to undo the turns of its parents.
/// </summary>
internal sealed class Flesh
{
    public readonly List<Vertex> Vertices = []; public readonly List<uint> Indices = []; private readonly List<SkinWeights> _weights = []; private readonly List<Hold> _holds = [];
    private readonly Dictionary<int, int> _palette = []; private readonly List<int> _joints = [];
    public IReadOnlyList<Hold> Holds => _holds;

    private int Slot(int bone) { if (_palette.TryGetValue(bone, out int slot)) return slot; _palette[bone] = slot = _joints.Count; _joints.Add(bone); return slot; }
    public int Put(Vertex v, in Hold h)
    {
        float sum = h.a + h.b + h.c + h.d; int a = Slot(h.A); Vertices.Add(v); _holds.Add(h);
        _weights.Add(new(a, h.b > 0 ? Slot(h.B) : a, h.c > 0 ? Slot(h.C) : a, h.d > 0 ? Slot(h.D) : a, new Vector4(h.a, h.b, h.c, h.d) / sum)); return Vertices.Count - 1;
    }

    public void Add(Hide skin, Func<Vector3, Hold> hold, Func<Vector3, Vector3, Vector4> paint, Func<Vector3, Vector3, Vector2> wrap)
    {
        var made = new (Vertex, Hold)[skin.At.Length];
        Parallel.For(0, made.Length, i => { var (p, n) = (skin.At[i], skin.Normal[i]); made[i] = (new(p, n, paint(p, n), wrap(p, n)), hold(p)); });
        uint first = (uint)Vertices.Count; foreach (var (v, h) in made) Put(v, h); foreach (uint i in skin.Faces) Indices.Add(first + i);
    }

    /// <summary>A net of points from a function of u and v from 0 to 1. Normals come from the net. Outward is the side from which u grows counter-clockwise when v goes up.</summary>
    public int Sheet(int columns, int rows, bool round, Func<float, float, Vector3> point, Func<float, float, Hold> hold, Func<float, float, Vector4> paint, Vector2 metres, bool flip = false)
    {
        int wide = columns + 1, first = Vertices.Count; var at = Net(columns, rows, round, point); var normal = Normals(columns, rows, round, at, flip);
        for (int r = 0; r <= rows; r++) for (int c = 0; c <= columns; c++) { float u = c / (float)columns, v = r / (float)rows; Put(new(at[r * wide + c], normal[r * wide + c], paint(u, v), new(u * metres.X, v * metres.Y)), hold(round && c == columns ? 0 : u, v)); }
        for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++)
        {
            uint a = (uint)(first + r * wide + c), b = a + (uint)wide; if (flip) { Face(a, b, b + 1); Face(a, b + 1, a + 1); } else { Face(a, a + 1, b + 1); Face(a, b + 1, b); }
        }
        return first;
        void Face(uint a, uint b, uint c) { var (p, q, s) = (Vertices[(int)a].Position, Vertices[(int)b].Position, Vertices[(int)c].Position); if (p == q || q == s || p == s) return; Indices.Add(a); Indices.Add(b); Indices.Add(c); }
    }
    public static Vector3[] Net(int columns, int rows, bool round, Func<float, float, Vector3> point)
    {
        int wide = columns + 1; var at = new Vector3[wide * (rows + 1)];
        Parallel.For(0, rows + 1, r => { for (int c = 0; c <= columns; c++) at[r * wide + c] = point(round && c == columns ? 0 : c / (float)columns, r / (float)rows); }); return at;
    }
    public static Vector3[] Normals(int columns, int rows, bool round, Vector3[] at, bool flip)
    {
        int wide = columns + 1; var normal = new Vector3[at.Length];
        for (int r = 0; r <= rows; r++) for (int c = 0; c <= columns; c++)
        {
            int l = c > 0 ? c - 1 : round ? columns - 1 : 0, m = c < columns ? c + 1 : round ? 1 : columns, d = Math.Max(r - 1, 0), t = Math.Min(r + 1, rows);
            var across = at[r * wide + m] - at[r * wide + l]; var along = at[t * wide + c] - at[d * wide + c];
            if (across.LengthSquared() < 1e-12f) { int near = r == 0 ? 1 : r == rows ? rows - 1 : r; across = at[near * wide + m] - at[near * wide + l]; }
            var n = Vector3.Cross(across, along); n = n.LengthSquared() < 1e-20f ? Vector3.UnitY : Vector3.Normalize(n); normal[r * wide + c] = flip ? -n : n;
        }
        return normal;
    }

    /// <param name="bind">Where each bone is in the bind pose.</param>
    /// <param name="shapes">How far each vertex moves in a named shape.</param>
    public SkinPart Part(string name, ShaderMaterial look, Func<int, Matrix4x4> bind, SurfaceMaps? maps = null, params MorphTarget[] shapes)
    {
        var back = _joints.Select(j => { Matrix4x4.Invert(bind(j), out var m); m.M14 = m.M24 = m.M34 = 0; m.M44 = 1; return m; }).ToArray(); var all = Vertices.ToArray();
        var mesh = new Mesh(all, [.. Indices]) { Shading = look, Maps = maps, Uv1 = maps == null ? null : [.. all.Select(v => v.UV)] };
        return new(name, mesh, [.. _joints], back, [.. _weights], shapes);
    }
}

/// <summary>Noise for shapes. It never reaches the rules.</summary>
internal static class Grain
{
    private static float Corner(int x, int y, int z, float u, float v, float w)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683); h = (h ^ h >> 13) * 1274126177; h = (h ^ h >> 16) & 15; float a = h < 8 ? u : v, b = h < 4 ? v : h is 12 or 14 ? u : w; return ((h & 1) == 0 ? a : -a) + ((h & 2) == 0 ? b : -b);
    }
    /// <summary>Smooth noise from 0 to 1 with a period of about one unit.</summary>
    public static float At(Vector3 p)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z); float u = p.X - x, v = p.Y - y, w = p.Z - z, i = u * u * u * (u * (u * 6 - 15) + 10), j = v * v * v * (v * (v * 6 - 15) + 10), k = w * w * w * (w * (w * 6 - 15) + 10);
        return .5f + .62f * float.Lerp(float.Lerp(float.Lerp(Corner(x, y, z, u, v, w), Corner(x + 1, y, z, u - 1, v, w), i), float.Lerp(Corner(x, y + 1, z, u, v - 1, w), Corner(x + 1, y + 1, z, u - 1, v - 1, w), i), j), float.Lerp(float.Lerp(Corner(x, y, z + 1, u, v, w - 1), Corner(x + 1, y, z + 1, u - 1, v, w - 1), i), float.Lerp(Corner(x, y + 1, z + 1, u, v - 1, w - 1), Corner(x + 1, y + 1, z + 1, u - 1, v - 1, w - 1), i), j), k);
    }
    public static float Cloud(Vector3 p, int octaves = 3) { float sum = 0, much = .5f, all = 0; for (int i = 0; i < octaves; i++) { sum += much * At(p); all += much; much *= .5f; p = p * 2.03f + new Vector3(7.1f, 3.3f, 5.7f); } return sum / all; }
    public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>A soft hill: 1 at the middle and near 0 from about twice the width.</summary>
    public static float Hill(float x, float width) => Exp(-x * x / (width * width));
}
