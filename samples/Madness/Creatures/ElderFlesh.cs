using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Builds the bodies of creatures: sheets of skin from functions, bent by bones that all hang from nothing. Every bone is where the creature's
/// pose puts it, so a limb can stretch, and nobody has to undo the turns of its parents.
/// </summary>
internal sealed class ElderFlesh
{
    private readonly List<Vertex> _vertices = []; private readonly List<uint> _indices = []; private readonly List<SkinWeights> _weights = [];
    private readonly Dictionary<int, int> _palette = []; private readonly List<int> _joints = [];
    public int Count => _vertices.Count;

    /// <summary>Up to four bones with their shares.</summary>
    public readonly record struct Hold(int A, float a, int B = 0, float b = 0, int C = 0, float c = 0, int D = 0, float d = 0);

    /// <summary>A net of points from a function of u and v from 0 to 1. Normals come from the net itself.</summary>
    /// <param name="point">Where the skin is in the bind pose. Outward is the side from which u grows counter-clockwise when v goes up.</param>
    /// <param name="round">The last column meets the first one.</param>
    /// <param name="paint">The vertex color, from u, v and the point.</param>
    /// <param name="metres">How large the sheet is, for texture coordinates in metres.</param>
    /// <param name="outward">The normals, for a sheet that goes on in another one.</param>
    public void Sheet(int columns, int rows, bool round, Func<float, float, Vector3> point, Func<float, float, Hold> hold, Func<float, float, Vector3, Vector4> paint, Vector2 metres, bool flip = false, Func<float, float, Vector3>? outward = null)
    {
        int wide = columns + 1, first = _vertices.Count; var at = new Vector3[wide * (rows + 1)];
        Parallel.For(0, rows + 1, r => { for (int c = 0; c <= columns; c++) at[r * wide + c] = point(round && c == columns ? 0 : c / (float)columns, r / (float)rows); });
        for (int r = 0; r <= rows; r++) for (int c = 0; c <= columns; c++)
        {
            int l = c > 0 ? c - 1 : round ? columns - 1 : 0, m = c < columns ? c + 1 : round ? 1 : columns, d = Max(r - 1, 0), t = Min(r + 1, rows);
            var across = at[r * wide + m] - at[r * wide + l]; var along = at[t * wide + c] - at[d * wide + c];
            // At a pole all columns meet, and the ring next to it tells which way is out.
            if (across.LengthSquared() < 1e-12f) { int near = r == 0 ? 1 : rows - 1; across = at[near * wide + m] - at[near * wide + l]; }
            var normal = Vector3.Cross(across, along); normal = normal.LengthSquared() < 1e-20f ? Vector3.UnitY : Vector3.Normalize(normal); if (flip) normal = -normal;
            if (outward != null) normal = outward(c / (float)columns, r / (float)rows);
            float u = c / (float)columns, v = r / (float)rows; var p = at[r * wide + c]; _vertices.Add(new(p, normal, paint(u, v, p), new(u * metres.X, v * metres.Y))); _weights.Add(Weigh(hold(round && c == columns ? 0 : u, v)));
        }
        if (rows > 1 && round) foreach (int r in (ReadOnlySpan<int>)[0, rows])
        {
            // One normal for a whole pole.
            if ((at[r * wide] - at[r * wide + columns / 2]).LengthSquared() > 1e-10f) continue; var sum = Vector3.Zero; for (int c = 0; c < columns; c++) sum += _vertices[first + r * wide + c].Normal; sum = sum.LengthSquared() < 1e-8f ? Vector3.UnitY : Vector3.Normalize(sum);
            for (int c = 0; c <= columns; c++) _vertices[first + r * wide + c] = _vertices[first + r * wide + c] with { Normal = sum };
        }
        for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++)
        {
            uint a = (uint)(first + r * wide + c), b = a + (uint)wide; if (flip) { Face(a, b, b + 1); Face(a, b + 1, a + 1); } else { Face(a, a + 1, b + 1); Face(a, b + 1, b); }
        }
        void Face(uint a, uint b, uint c) { if (_vertices[(int)a].Position == _vertices[(int)b].Position || _vertices[(int)b].Position == _vertices[(int)c].Position || _vertices[(int)a].Position == _vertices[(int)c].Position) return; _indices.Add(a); _indices.Add(b); _indices.Add(c); }
    }
    private static int Max(int a, int b) => a > b ? a : b; private static int Min(int a, int b) => a < b ? a : b;

    /// <summary>A tube along a chain of bones. In the bind pose the chain goes straight up from the origin.</summary>
    /// <param name="first">Its first bone, each <paramref name="piece"/> metres long.</param>
    /// <param name="radius">Half its width, from the angle and the way along it, both from 0 to 1.</param>
    /// <param name="cap">Close the far end.</param>
    public void Tube(int first, int bones, float piece, int sides, int rings, Func<float, float, float> radius, Func<float, float, Vector4> paint, bool cap = true, float flat = 1, float around = .3f)
    {
        float length = bones * piece; int rows = rings + (cap ? 3 : 0);
        Sheet(sides, rows, true, (u, v) =>
        {
            float r = v * rows, t = Math.Min(1, r / rings), end = cap ? Math.Max(0, r - rings) / 3 : 0; var (s, c) = SinCos(-u * Tau); float wide = radius(u, t);
            // A round tip.
            var (up, side) = SinCos(end * PI / 2); wide *= end >= 1 ? 0 : side; return new(c * wide, t * length + up * radius(u, 1) * .9f * (end > 0 ? 1 : 0), s * wide * flat);
        }, (u, v) => Along(first, bones, Math.Min(1, v * rows / rings)), (u, v, _) => paint(u, Math.Min(1, v * rows / rings)), new(around, length));
    }

    /// <summary>The bones next to a point on a chain. A bend spreads over the two pieces beside it.</summary>
    public static Hold Along(int first, int bones, float t)
    {
        float x = t * bones - .5f; if (x <= 0) return new(first, 1); if (x >= bones - 1) return new(first + bones - 1, 1); int i = (int)x; return new(first + i, 1 - (x - i), first + i + 1, x - i);
    }

    private int Slot(int bone) { if (_palette.TryGetValue(bone, out int slot)) return slot; _palette[bone] = slot = _joints.Count; _joints.Add(bone); return slot; }
    private SkinWeights Weigh(in Hold h) { float sum = h.a + h.b + h.c + h.d; int a = Slot(h.A); return new(a, h.b > 0 ? Slot(h.B) : a, h.c > 0 ? Slot(h.C) : a, h.d > 0 ? Slot(h.D) : a, new Vector4(h.a, h.b, h.c, h.d) / sum); }

    /// <summary>Hairs that hold on to the bones where they grow.</summary>
    public void Hairs(IEnumerable<(Vector3[] Points, float Width, Vector4 Color, Hold Hold)> hairs, int sides = 3)
    {
        foreach (var (points, width, color, hold) in hairs)
        {
            var weight = Weigh(hold); int first = _vertices.Count; var side = Vector3.Zero;
            for (int k = 0; k < points.Length; k++)
            {
                var way = Vector3.Normalize(points[Min(k + 1, points.Length - 1)] - points[Max(k - 1, 0)]); side -= way * Vector3.Dot(side, way); if (side.LengthSquared() < 1e-6f) side = Vector3.Cross(way, Abs(way.Y) < .9f ? Vector3.UnitY : Vector3.UnitX); side = Vector3.Normalize(side); var up = Vector3.Cross(way, side);
                float along = k / (points.Length - 1f), r = width * .5f * (1 - .8f * along * along);
                for (int s = 0; s < sides; s++) { var (sin, cos) = SinCos(Tau * s / sides); var n = side * cos + up * sin; _vertices.Add(new(points[k] + n * r, n, color with { W = along }, new(s / (float)sides, along))); _weights.Add(weight); }
                if (k == 0) continue; for (int s = 0; s < sides; s++) { uint a = (uint)(first + (k - 1) * sides + s), b = (uint)(first + (k - 1) * sides + (s + 1) % sides), c = a + (uint)sides, d = b + (uint)sides; _indices.AddRange([a, b, d, a, d, c]); }
            }
        }
    }

    /// <summary>Flat feathers that lie over each other like tiles: narrow at the root, widest in the middle, with a pointed tip. Three triangles each.</summary>
    public void Leaves(IEnumerable<(Vector3 Root, Vector3 Way, Vector3 Up, float Long, float Wide, Vector4 Color, Hold Hold)> leaves)
    {
        foreach (var (root, way, up, length, wide, color, hold) in leaves)
        {
            var weight = Weigh(hold); uint first = (uint)_vertices.Count; var side = Vector3.Normalize(Vector3.Cross(way, up)); var n = Vector3.Normalize(Vector3.Cross(side, way));
            void Point(float along, float across, float high) { _vertices.Add(new(root + way * (length * along) + side * (wide * .5f * across) + n * high, Vector3.Normalize(n + side * (.35f * across) + way * .12f), color with { W = along }, new(.5f + .5f * across, along))); _weights.Add(weight); }
            Point(0, -.7f, 0); Point(0, .7f, 0); Point(.55f, -1, .02f * length); Point(.55f, 1, .02f * length); Point(1, 0, 0); _indices.AddRange([first, first + 1, first + 3, first, first + 3, first + 2, first + 2, first + 3, first + 4]);
        }
    }

    /// <summary>A skin that <see cref="Sculpt"/> made. <paramref name="wrap"/> says where a point lies on the flat skin, in metres.</summary>
    public void Clay(Sculpt clay, (Vector3[] At, Vector3[] Normal, uint[] Faces) skin, Func<Vector3, Vector3, Vector4> paint, Func<Vector3, Vector2>? wrap = null) { foreach (var _ in Clay(clay, skin, paint, wrap, new())) { } }
    public IEnumerable<bool> Clay(Sculpt clay, (Vector3[] At, Vector3[] Normal, uint[] Faces) skin, Func<Vector3, Vector3, Vector4> paint, Func<Vector3, Vector2>? wrap, Sip sip)
    {
        uint first = (uint)_vertices.Count; for (int i = 0; i < skin.At.Length; i++) { var p = skin.At[i]; _vertices.Add(new(p, skin.Normal[i], paint(p, skin.Normal[i]), wrap?.Invoke(p) ?? new(p.Z, p.Y))); _weights.Add(Weigh(clay.At(p).Hold)); if (i % 64 == 0 && sip.Full) yield return true; } foreach (uint i in skin.Faces) _indices.Add(first + i);
    }

    /// <param name="bind">Where each bone is in the bind pose.</param>
    public SkinPart Part(string name, ShaderMaterial look, Func<int, Matrix4x4> bind)
    {
        var back = _joints.Select(j => { Matrix4x4.Invert(bind(j), out var m); m.M14 = m.M24 = m.M34 = 0; m.M44 = 1; return m; }).ToArray();
        return new(name, new Mesh([.. _vertices], [.. _indices]) { Shading = look }, [.. _joints], back, [.. _weights]);
    }
}

/// <summary>Noise for shapes. It never reaches the rules.</summary>
internal static class Grain
{
    // The slope at a corner of the grid: one of twelve ways, so that no fold follows the grid.
    private static float Corner(int x, int y, int z, float u, float v, float w)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683); h = (h ^ h >> 13) * 1274126177; h = (h ^ h >> 16) & 15; float a = h < 8 ? u : v, b = h < 4 ? v : h is 12 or 14 ? u : w; return ((h & 1) == 0 ? a : -a) + ((h & 2) == 0 ? b : -b);
    }
    /// <summary>Smooth noise from 0 to 1 with a period of about one unit.</summary>
    public static float At(Vector3 p)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z); float u = p.X - x, v = p.Y - y, w = p.Z - z, i = u * u * u * (u * (u * 6 - 15) + 10), j = v * v * v * (v * (v * 6 - 15) + 10), k = w * w * w * (w * (w * 6 - 15) + 10);
        float L(float a, float b, float t) => a + (b - a) * t;
        return .5f + .62f * L(L(L(Corner(x, y, z, u, v, w), Corner(x + 1, y, z, u - 1, v, w), i), L(Corner(x, y + 1, z, u, v - 1, w), Corner(x + 1, y + 1, z, u - 1, v - 1, w), i), j), L(L(Corner(x, y, z + 1, u, v, w - 1), Corner(x + 1, y, z + 1, u - 1, v, w - 1), i), L(Corner(x, y + 1, z + 1, u, v - 1, w - 1), Corner(x + 1, y + 1, z + 1, u - 1, v - 1, w - 1), i), j), k);
    }
    public static float Cloud(Vector3 p, int octaves = 4) { float sum = 0, much = .5f, all = 0; for (int i = 0; i < octaves; i++) { sum += much * At(p); all += much; much *= .5f; p = p * 2.03f + new Vector3(7.1f, 3.3f, 5.7f); } return sum / all; }
    /// <summary>Sharp creases between soft folds: 0 in a crease and 1 on a fold.</summary>
    public static float Folds(Vector3 p, int octaves = 3) { float sum = 0, much = .6f, all = 0; for (int i = 0; i < octaves; i++) { sum += much * Math.Min(1, Abs(2 * At(p) - 1) * 2.6f); all += much; much *= .55f; p = p * 2.1f + new Vector3(3.7f, 9.1f, 1.3f); } return sum / all; }
    public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
}
