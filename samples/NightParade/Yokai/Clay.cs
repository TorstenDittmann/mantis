using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>
/// A body as a sculptor builds it: round pieces that flow into each other, creases pressed into them, and pieces cut away.
/// The skin is the place where the distance to all of it is nothing. It grew out of the clay of Madness, with thanks.
/// </summary>
internal sealed class Clay
{
    private enum Kind { Add, Cut, Press }
    private readonly record struct Piece(Kind Kind, Func<Vector3, float> Far, Vector3 Middle, float Reach, float Soft, int Bone);
    private readonly List<Piece> _pieces = [];
    private Vector3 _low = new(1e9f), _high = new(-1e9f);

    /// <summary>A piece of any shape. It lies within a ball, so that whoever is far away need not ask it.</summary>
    public Clay Add(int bone, Func<Vector3, float> far, Vector3 middle, float reach, float soft = .02f)
    {
        _pieces.Add(new(Kind.Add, far, middle, reach, soft, bone));
        var r = new Vector3(reach + .012f); _low = Vector3.Min(_low, middle - r); _high = Vector3.Max(_high, middle + r);
        return this;
    }
    /// <summary>A limb that is thicker at one end. <paramref name="flat"/> presses it along an axis: .5 is half as thick that way.</summary>
    public Clay Limb(int bone, Vector3 a, Vector3 b, float ra, float rb, float soft = .02f, float flat = 1, Vector3 along = default)
        => Add(bone, p => Cone(p, a, b, ra, rb, flat, along), (a + b) / 2, Vector3.Distance(a, b) / 2 + Max(ra, rb), soft);
    public Clay Ball(int bone, Vector3 at, Vector3 size, float soft = .02f, Quaternion? turn = null)
    {
        var back = Quaternion.Conjugate(turn ?? Quaternion.Identity);
        return Add(bone, p => Egg(Vector3.Transform(p - at, back), size), at, Max(size.X, Max(size.Y, size.Z)), soft);
    }
    /// <summary>Take a shape away. Soft edges look worn.</summary>
    public Clay Cut(Func<Vector3, float> far, Vector3 middle, float reach, float soft = .004f) { _pieces.Add(new(Kind.Cut, far, middle, reach, soft, 0)); return this; }
    /// <summary>Raise (above 0) or press in (below 0) the skin near a place, in metres.</summary>
    public Clay Press(Func<Vector3, float> high, Vector3 middle, float reach) { _pieces.Add(new(Kind.Press, high, middle, reach, 0, 0)); return this; }

    public static float Cone(Vector3 p, Vector3 a, Vector3 b, float ra, float rb, float flat = 1, Vector3 along = default)
    {
        var way = b - a; var q = p - a; float t = Math.Clamp(Vector3.Dot(q, way) / Max(1e-9f, way.LengthSquared()), 0, 1); var off = q - way * t;
        if (flat != 1) off += along * (Vector3.Dot(off, along) * (1 / flat - 1));
        return (off.Length() - (ra + (rb - ra) * t)) * Math.Min(1, flat);
    }
    public static float Egg(Vector3 p, Vector3 r)
    {
        float k = (p / r).Length(), l = (p / (r * r)).Length(); return l < 1e-6f ? -Math.Min(r.X, Math.Min(r.Y, r.Z)) : k * (k - 1) / l;
    }
    public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>1 on a line and 0 beside it.</summary>
    public static float Ridge(float off, float wide) { off /= wide; return Exp(-off * off); }

    public float Distance(Vector3 p)
    {
        float d = 1e3f;
        foreach (ref readonly var s in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_pieces))
        {
            float least = Vector3.Distance(p, s.Middle) - s.Reach;
            switch (s.Kind)
            {
                case Kind.Add: if (least > d + s.Soft + .001f) continue; { float e = s.Far(p), h = Math.Max(0, s.Soft - Abs(d - e)) / s.Soft; d = Math.Min(d, e) - h * h * s.Soft * .25f; } break;
                case Kind.Cut: if (least > s.Soft) continue; { float e = -s.Far(p), h = Math.Max(0, s.Soft - Abs(d - e)) / s.Soft; d = Math.Max(d, e) + h * h * s.Soft * .25f; } break;
                default: if (least < 0 && Abs(d) < .06f) d -= s.Far(p); break;
            }
        }
        return d;
    }
    public Vector3 Normal(Vector3 p, float e = .0012f)
    {
        // Four points of a tetrahedron are enough for a slope.
        Vector3 a = new(1, -1, -1), b = new(-1, -1, 1), c = new(-1, 1, -1), o = new(1, 1, 1);
        var n = a * Distance(p + a * e) + b * Distance(p + b * e) + c * Distance(p + c * e) + o * Distance(p + o * e); return n.LengthSquared() < 1e-14f ? Vector3.UnitY : Vector3.Normalize(n);
    }

    /// <summary>The bones that hold a point: the nearest pieces share it.</summary>
    public Hold Held(Vector3 p, float spread)
    {
        Span<(int Bone, float Much)> best = stackalloc (int, float)[4]; best.Clear(); float near = 1e9f;
        foreach (var s in _pieces) if (s.Kind == Kind.Add && s.Bone >= 0) near = Math.Min(near, s.Far(p));
        foreach (var s in _pieces)
        {
            if (s.Kind != Kind.Add || s.Bone < 0) continue; float much = Exp(-(s.Far(p) - near) / spread); if (much < .02f) continue; int at = -1;
            for (int i = 0; i < 4; i++) if (best[i].Much > 0 && best[i].Bone == s.Bone) at = i;
            if (at >= 0) { best[at].Much = Max(best[at].Much, much); continue; }
            at = 0; for (int i = 1; i < 4; i++) if (best[i].Much < best[at].Much) at = i; if (much > best[at].Much) best[at] = (s.Bone, much);
        }
        return new(best[0].Bone, best[0].Much, best[1].Bone, best[1].Much, best[2].Bone, best[2].Much, best[3].Bone, best[3].Much);
    }

    /// <summary>How open to the sky a point of the skin is, from 0 in a fold to 1.</summary>
    public static float Open(Func<Vector3, float> distance, Vector3 p, Vector3 n)
    {
        float shut = 0, weight = 1, all = 0; for (int i = 1; i <= 5; i++) { float h = .006f * i * i; shut += weight * Math.Max(0, h - distance(p + n * h)) / h; all += weight; weight *= .8f; } return Math.Clamp(1 - 1.25f * shut / all, 0, 1);
    }
    /// <summary>How thin the body is behind a point: 1 for a web, 0 for a trunk.</summary>
    public float Thin(Vector3 p, Vector3 n) { float t = .002f; while (t < .03f && Distance(p - n * t) < 0) t += .003f; return 1 - Smooth(.006f, .028f, t); }

    /// <summary>The skin as triangles about <paramref name="cell"/> metres wide, where <paramref name="here"/> says so.</summary>
    public Skin Cast(float cell, Func<Vector3, bool>? here = null, Vector3? low = null, Vector3? high = null)
    {
        var from = Vector3.Max(_low, low ?? _low); var size = (Vector3.Min(_high, high ?? _high) - from) / cell; const int B = 8;
        int bx = (int)size.X / B + 1, by = (int)size.Y / B + 1, bz = (int)size.Z / B + 1, nx = bx * B + 1, ny = by * B + 1, nz = bz * B + 1;
        var far = new float[nx * ny * nz]; Array.Fill(far, 9f); int I(int x, int y, int z) => x + nx * (y + ny * z); float half = B * cell * .5f * 1.7321f;
        // Whole blocks far from the skin are never looked at closely.
        Backstage.For(0, bz, z =>
        {
            for (int y = 0; y < by; y++) for (int x = 0; x < bx; x++)
            {
                float d = Distance(from + (new Vector3(x, y, z) * B + new Vector3(B * .5f)) * cell); bool near = Abs(d) < half * 1.5f + .01f;
                for (int k = 0; k < B; k++) for (int j = 0; j < B; j++) for (int i = 0; i < B; i++) { int X = x * B + i, Y = y * B + j, Z = z * B + k; far[I(X, Y, Z)] = near ? Distance(from + new Vector3(X, Y, Z) * cell) : d; }
            }
        });
        var cells = new int[far.Length]; Array.Fill(cells, -1); var at = new List<Vector3>(); var faces = new List<uint>(); Span<float> c = stackalloc float[8];
        for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
        {
            int inside = 0; for (int k = 0; k < 8; k++) { c[k] = far[I(x + (k & 1), y + (k >> 1 & 1), z + (k >> 2))]; if (c[k] < 0) inside++; }
            if (inside is 0 or 8) continue; var p = from + new Vector3(x + .5f, y + .5f, z + .5f) * cell; if (here != null && !here(p)) continue;
            // The middle of the places where the edges of the cell pass through the skin.
            var sum = Vector3.Zero; int n = 0; for (int a = 0; a < 8; a++) for (int e = 1; e < 8; e <<= 1) { int b = a | e; if (b == a || c[a] < 0 == c[b] < 0) continue; float t = c[a] / (c[a] - c[b]); sum += Vector3.Lerp(new(a & 1, a >> 1 & 1, a >> 2), new(b & 1, b >> 1 & 1, b >> 2), t); n++; }
            cells[I(x, y, z)] = at.Count; at.Add(from + (new Vector3(x, y, z) + sum / n) * cell);
        }
        var skin = at.ToArray(); var normal = new Vector3[skin.Length];
        Backstage.For(0, skin.Length, i => { var p = skin[i]; for (int k = 0; k < 3; k++) p -= Normal(p) * Distance(p); var off = p - skin[i]; float most = cell * .7f; if (off.Length() > most) off *= most / off.Length(); skin[i] += off; normal[i] = Normal(skin[i]); });
        for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
        {
            bool on = far[I(x, y, z)] < 0;
            if (on != far[I(x + 1, y, z)] < 0) Quad(I(x, y - 1, z - 1), I(x, y, z - 1), I(x, y, z), I(x, y - 1, z), on);
            if (on != far[I(x, y + 1, z)] < 0) Quad(I(x - 1, y, z - 1), I(x - 1, y, z), I(x, y, z), I(x, y, z - 1), on);
            if (on != far[I(x, y, z + 1)] < 0) Quad(I(x - 1, y - 1, z), I(x, y - 1, z), I(x, y, z), I(x - 1, y, z), on);
        }
        return new(skin, normal, [.. faces]);
        void Quad(int a, int b, int d, int e, bool turn)
        {
            if (cells[a] < 0 || cells[b] < 0 || cells[d] < 0 || cells[e] < 0) return; uint p = (uint)cells[a], q = (uint)cells[b], r = (uint)cells[d], s = (uint)cells[e];
            // Along the shorter way across, so that sharp edges stay straight.
            if (Vector3.DistanceSquared(skin[p], skin[r]) > Vector3.DistanceSquared(skin[q], skin[s])) (p, q, r, s) = (q, r, s, p);
            faces.AddRange(turn ? [p, q, r, p, r, s] : [p, r, q, p, s, r]);
        }
    }
}

internal sealed record Skin(Vector3[] At, Vector3[] Normal, uint[] Faces);
/// <summary>Up to four bones with their shares.</summary>
internal readonly record struct Hold(int A, float a, int B = 0, float b = 0, int C = 0, float c = 0, int D = 0, float d = 0);

/// <summary>
/// Collects skins and sheets into one mesh that hangs on bones. Every bone stands in the world by itself, so a limb can stretch.
/// The vertex color holds where a point was when the body was built, and w what it is made of. UV holds how open it is and how thin.
/// </summary>
internal sealed class Flesh
{
    private readonly List<Vertex> _vertices = []; private readonly List<uint> _indices = []; private readonly List<SkinWeights> _weights = [];
    private readonly Dictionary<int, int> _slots = []; private readonly List<int> _joints = [];
    public int Triangles => _indices.Count / 3;

    private int Slot(int bone) { if (_slots.TryGetValue(bone, out int slot)) return slot; _slots[bone] = slot = _joints.Count; _joints.Add(bone); return slot; }
    private SkinWeights Weigh(in Hold h) { float sum = h.a + h.b + h.c + h.d; int a = Slot(h.A); return new(a, h.b > 0 ? Slot(h.B) : a, h.c > 0 ? Slot(h.C) : a, h.d > 0 ? Slot(h.D) : a, new Vector4(h.a, h.b, h.c, h.d) / sum); }

    /// <param name="kind">What a point is made of.</param>
    /// <param name="all">The distance to the whole body, for the light that reaches a fold.</param>
    public void Add(Clay clay, Skin skin, Func<Vector3, Vector3, float> kind, Func<Vector3, float> all, Func<Vector3, Hold> hold)
    {
        uint first = (uint)_vertices.Count; var v = new Vertex[skin.At.Length]; var held = new Hold[v.Length];
        Backstage.For(0, v.Length, i => { Vector3 p = skin.At[i], n = skin.Normal[i]; v[i] = new(p, n, new(p, kind(p, n)), new(Clay.Open(all, p, n), clay.Thin(p, n))); held[i] = hold(p); });
        _vertices.AddRange(v); foreach (var h in held) _weights.Add(Weigh(h)); foreach (uint i in skin.Faces) _indices.Add(first + i);
    }

    /// <summary>A net of points over u and v from 0 to 1, seen from both sides.</summary>
    public void Sheet(int columns, int rows, Func<float, float, Vector3> point, Func<float, float, Hold> hold, Func<float, float, Vector3, Vector4> paint, Func<float, float, Vector2> facts, bool flip = false, Func<Vector3, bool>? gone = null)
    {
        int wide = columns + 1, first = _vertices.Count; var at = new Vector3[wide * (rows + 1)];
        for (int r = 0; r <= rows; r++) for (int c = 0; c <= columns; c++) at[r * wide + c] = point(c / (float)columns, r / (float)rows);
        for (int r = 0; r <= rows; r++) for (int c = 0; c <= columns; c++)
        {
            var across = at[r * wide + Math.Min(c + 1, columns)] - at[r * wide + Math.Max(c - 1, 0)]; var along = at[Math.Min(r + 1, rows) * wide + c] - at[Math.Max(r - 1, 0) * wide + c];
            var n = Vector3.Cross(across, along); n = n.LengthSquared() < 1e-20f ? Vector3.UnitY : Vector3.Normalize(n); if (flip) n = -n; float u = c / (float)columns, v = r / (float)rows; var p = at[r * wide + c];
            _vertices.Add(new(p, n, paint(u, v, p), facts(u, v))); _weights.Add(Weigh(hold(u, v)));
        }
        for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++) { if (gone?.Invoke((at[r * wide + c] + at[(r + 1) * wide + c + 1]) / 2) == true) continue; uint a = (uint)(first + r * wide + c), b = a + (uint)wide; _indices.AddRange(flip ? [a, b, b + 1, a, b + 1, a + 1] : [a, a + 1, b + 1, a, b + 1, b]); }
    }

    public SkinPart Part(string name, ShaderMaterial? look, (Vector3 At, Quaternion Turn)[] bind) => Part(name, look, bind, new Mesh([.. _vertices], [.. _indices]), [.. _joints], [.. _weights]);
    /// <summary>The same as one stiff thing.</summary>
    public Mesh Net(ShaderMaterial look) => new([.. _vertices], [.. _indices]) { Shading = look };
    /// <summary>A finished net on bones that stand as in <paramref name="bind"/>.</summary>
    public static SkinPart Part(string name, ShaderMaterial? look, (Vector3 At, Quaternion Turn)[] bind, Mesh mesh, int[] joints, SkinWeights[] weights)
    {
        var back = joints.Select(j => { Matrix4x4.Invert(Matrix4x4.CreateFromQuaternion(bind[j].Turn) * Matrix4x4.CreateTranslation(bind[j].At), out var m); m.M14 = m.M24 = m.M34 = 0; m.M44 = 1; return m; }).ToArray();
        return new(name, look == null ? mesh : new Mesh(mesh.Vertices, mesh.Indices) { Shading = look }, joints, back, weights);
    }
}
