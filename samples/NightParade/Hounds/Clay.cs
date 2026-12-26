using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Hounds;

/// <summary>Up to four bones with their shares.</summary>
internal readonly record struct Hold(int A, float a, int B = 0, float b = 0, int C = 0, float c = 0, int D = 0, float d = 0);

/// <summary>Triangles as they come out of the clay, before they become a mesh.</summary>
internal sealed record Hide(Vector3[] At, Vector3[] Normal, uint[] Faces);

/// <summary>
/// A body out of rods and eggs that flow into each other like clay. Every lump hangs on a bone and says which way its hair lies.
/// Grown from the sculptor of Madness, with thanks: eggs, cuts and sharper creases are new.
/// </summary>
internal sealed class Clay
{
    private readonly record struct Lump(int Bone, bool Egg, bool Cut, Vector3 A, Vector3 B, float Ra, float Rb, float Wide, float Soft, Vector3 Flow);
    private readonly List<Lump> _lumps = [];
    /// <summary>Over how many metres the bones share the skin at a point. Without it, as on the dog.</summary>
    public Func<Vector3, float>? Loose;
    private Vector3 _low = new(1e9f), _high = new(-1e9f);

    /// <param name="wide">How wide it is from side to side against its height.</param>
    /// <param name="soft">Over how many metres it flows into the others.</param>
    public Clay Rod(int bone, Vector3 a, Vector3 b, float ra, float rb, float wide = 1, float soft = .03f, Vector3 flow = default)
    {
        _lumps.Add(new(bone, false, false, a, b, ra, rb, wide, soft, flow));
        return Reach(Vector3.Min(a, b), Vector3.Max(a, b), new(Max(ra, rb)));
    }
    public Clay Egg(int bone, Vector3 at, Vector3 radii, float soft = .03f, Vector3 flow = default)
    {
        _lumps.Add(new(bone, true, false, at, radii, 0, 0, 1, soft, flow));
        return Reach(at, at, radii);
    }
    /// <summary>Take a rod away: a mouth line, a nostril, a furrow.</summary>
    public Clay Cut(Vector3 a, Vector3 b, float ra, float rb, float soft) { _lumps.Add(new(0, false, true, a, b, ra, rb, 1, soft, default)); return this; }

    /// <summary>More air around it, where soft lumps swell beyond their own size.</summary>
    public Clay Air(float by) { _low -= new Vector3(by); _high += new Vector3(by); return this; }
    /// <summary>How large it is, with a little air around it.</summary>
    /// <summary>All of it somewhere else.</summary>
    public Clay Move(Vector3 by) { for (int i = 0; i < _lumps.Count; i++) _lumps[i] = _lumps[i] with { A = _lumps[i].A + by, B = _lumps[i].Egg ? _lumps[i].B : _lumps[i].B + by }; _low += by; _high += by; return this; }
    public Vector3 Size => _high - _low - new Vector3(.04f);
    private Clay Reach(Vector3 low, Vector3 high, Vector3 by)
    {
        by += new Vector3(.02f); _low = Vector3.Min(_low, low - by); _high = Vector3.Max(_high, high + by);
        return this;
    }

    private static float Far(in Lump l, Vector3 p)
    {
        if (l.Egg)
        {
            var q = p - l.A; float a = (q / l.B).Length(), b = (q / (l.B * l.B)).Length();
            return b < 1e-6f ? -Min(l.B.X, Min(l.B.Y, l.B.Z)) : a * (a - 1) / b;
        }
        var way = l.B - l.A; var off = p - l.A;
        float t = Math.Clamp(Vector3.Dot(off, way) / Max(1e-9f, way.LengthSquared()), 0, 1);
        off -= way * t; off.X /= l.Wide;
        return (off.Length() - (l.Ra + (l.Rb - l.Ra) * t)) * Min(1, l.Wide);
    }

    public float Distance(Vector3 p)
    {
        float d = 1e9f;
        foreach (var l in _lumps)
        {
            float e = Far(l, p), k = l.Soft;
            if (l.Cut) { float c = -e, m = Max(0, k - Abs(d - c)) / k; d = Max(d, c) + m * m * k * .25f; continue; }
            float h = Max(0, k - Abs(d - e)) / k; d = Min(d, e) - h * h * k * .25f;
        }
        return d;
    }

    public Vector3 Normal(Vector3 p, float e = .0012f)
    {
        var n = new Vector3(Distance(p + new Vector3(e, 0, 0)) - Distance(p - new Vector3(e, 0, 0)), Distance(p + new Vector3(0, e, 0)) - Distance(p - new Vector3(0, e, 0)), Distance(p + new Vector3(0, 0, e)) - Distance(p - new Vector3(0, 0, e)));
        return n.LengthSquared() < 1e-14f ? Vector3.UnitY : Vector3.Normalize(n);
    }

    /// <summary>The nearest point of the skin.</summary>
    public Vector3 Onto(Vector3 p) { for (int k = 0; k < 6; k++) p -= Normal(p) * Distance(p); return p; }

    /// <summary>The bones that hold a point of the skin, and the way its hair lies there.</summary>
    public (Hold Hold, Vector3 Flow) At(Vector3 p)
    {
        // Over the thighs and the shoulders lies loose skin that many bones pull at.
        float spread = Loose?.Invoke(p) ?? float.Lerp(.018f, .036f, Grain.Smooth(.30f, .39f, p.Y) * Max(Grain.Smooth(.04f, .14f, p.Z), .5f * Grain.Smooth(-.10f, -.18f, p.Z) * Grain.Smooth(.45f, .40f, p.Y)));
        Span<(int Bone, float Much)> best = stackalloc (int, float)[4]; best.Clear();
        float near = 1e9f; var flow = Vector3.Zero;
        foreach (var l in _lumps) if (!l.Cut) near = Min(near, Far(l, p));
        foreach (var l in _lumps)
        {
            if (l.Cut) continue;
            float much = Exp(-(Far(l, p) - near) / spread);
            // The top of the thigh is flesh of the rump: it follows the leg only a little, or the knee would lift a crest on the flank.
            if (Loose == null && l.Bone is DogBody.Leg + 8 or DogBody.Leg + 12) much *= float.Lerp(.12f, 1, Grain.Smooth(.40f, .29f, p.Y));
            if (much < .02f) continue;
            flow += l.Flow * much;
            int at = -1;
            for (int i = 0; i < 4; i++) if (best[i].Much > 0 && best[i].Bone == l.Bone) at = i;
            if (at >= 0) { best[at].Much = Max(best[at].Much, much); continue; }
            at = 0; for (int i = 1; i < 4; i++) if (best[i].Much < best[at].Much) at = i;
            if (much > best[at].Much) best[at] = (l.Bone, much);
        }
        return (new(best[0].Bone, best[0].Much, best[1].Bone, best[1].Much, best[2].Bone, best[2].Much, best[3].Bone, best[3].Much), flow);
    }

    /// <summary>The skin as triangles about <paramref name="cell"/> metres wide. Where <paramref name="keep"/> says no, there is a hole.</summary>
    public Hide Skin(float cell, Func<Vector3, bool>? keep = null)
    {
        var size = (_high - _low) / cell;
        int nx = (int)size.X + 2, ny = (int)size.Y + 2, nz = (int)size.Z + 2;
        // An odd number of cells across puts a row of points on the middle line, so both halves are alike.
        float left = -(nx / 2) * cell; var low = _low with { X = left };
        var far = new float[nx * ny * nz];
        int I(int x, int y, int z) => x + nx * (y + ny * z);
        Parallel.For(0, nz, z => { for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) far[I(x, y, z)] = Distance(low + new Vector3(x, y, z) * cell); });
        var cells = new int[far.Length]; Array.Fill(cells, -1);
        var at = new List<Vector3>(); var faces = new List<uint>();
        for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
        {
            int inside = 0;
            for (int c = 0; c < 8; c++) if (far[I(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2))] < 0) inside++;
            if (inside is 0 or 8) continue;
            cells[I(x, y, z)] = at.Count; at.Add(low + new Vector3(x + .5f, y + .5f, z + .5f) * cell);
        }
        var skin = at.ToArray(); var normal = new Vector3[skin.Length];
        Parallel.For(0, skin.Length, i =>
        {
            var from = skin[i]; var off = Onto(from) - from; float most = cell * .8f;
            if (off.Length() > most) off *= most / off.Length();
            skin[i] = from + off; normal[i] = Normal(skin[i]);
        });
        for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
        {
            bool here = far[I(x, y, z)] < 0;
            if (here != far[I(x + 1, y, z)] < 0) Quad(I(x, y - 1, z - 1), I(x, y, z - 1), I(x, y, z), I(x, y - 1, z), here);
            if (here != far[I(x, y + 1, z)] < 0) Quad(I(x - 1, y, z - 1), I(x - 1, y, z), I(x, y, z), I(x, y, z - 1), here);
            if (here != far[I(x, y, z + 1)] < 0) Quad(I(x - 1, y - 1, z), I(x, y - 1, z), I(x, y, z), I(x - 1, y, z), here);
        }
        return new(skin, normal, [.. faces]);

        void Quad(int a, int b, int c, int d, bool turn)
        {
            uint p = (uint)cells[a], q = (uint)cells[b], r = (uint)cells[c], s = (uint)cells[d];
            if (keep != null && !(keep(skin[p]) && keep(skin[q]) && keep(skin[r]) && keep(skin[s]))) return;
            faces.AddRange(turn ? [p, q, r, p, r, s] : [p, r, q, p, s, r]);
        }
    }
}

/// <summary>Vertices with the bones that hold them. It becomes one part of a skinned model.</summary>
internal sealed class Flesh
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];
    private readonly List<SkinWeights> _weights = [];
    private readonly Dictionary<int, int> _slots = [];
    private readonly List<int> _joints = [];
    public int Triangles => _indices.Count / 3;

    private int Slot(int bone)
    {
        if (_slots.TryGetValue(bone, out int slot)) return slot;
        _slots[bone] = slot = _joints.Count; _joints.Add(bone);
        return slot;
    }
    public SkinWeights Weigh(in Hold h)
    {
        int a = Slot(h.A);
        return new(a, h.b > 0 ? Slot(h.B) : a, h.c > 0 ? Slot(h.C) : a, h.d > 0 ? Slot(h.D) : a, new Vector4(h.a, h.b, h.c, h.d) / (h.a + h.b + h.c + h.d));
    }

    public void Add(Vertex v, in Hold hold) { _vertices.Add(v); _weights.Add(Weigh(hold)); }
    public void Clay(Clay clay, Hide hide, Func<Vector3, Vector3, Vector4> paint, Func<Vector3, Vector2>? uv = null)
    {
        uint first = (uint)_vertices.Count;
        for (int i = 0; i < hide.At.Length; i++) { var p = hide.At[i]; Add(new(p, hide.Normal[i], paint(p, hide.Normal[i]), uv?.Invoke(p) ?? new(p.Z, p.Y)), clay.At(p).Hold); }
        foreach (uint i in hide.Faces) _indices.Add(first + i);
    }

    /// <summary>The same for a skin that was pushed away from the clay: painted and held as at the points where it was.</summary>
    public void Hung(Clay clay, Hide hide, Vector3[] was, Func<Vector3, Vector3, Vector4> paint, Func<Vector3, Vector2> uv)
    {
        uint first = (uint)_vertices.Count; for (int i = 0; i < hide.At.Length; i++) Add(new(hide.At[i], hide.Normal[i], paint(was[i], hide.Normal[i]), uv(was[i])), clay.At(was[i]).Hold); foreach (uint i in hide.Faces) _indices.Add(first + i);
    }

    /// <summary>A net of points from a function of u and v from 0 to 1.</summary>
    /// <param name="round">The last column meets the first one.</param>
    public void Sheet(int columns, int rows, bool round, Func<float, float, Vector3> point, Func<float, float, Hold> hold, Func<float, float, Vector3, Vector4> paint, bool flip = false, Func<float, float, Vector2>? uv = null)
    {
        columns = Math.Max(3, (int)(columns / Thin)); rows = Math.Max(1, (int)(rows / Thin)); int wide = columns + 1; uint first = (uint)_vertices.Count;
        var at = new Vector3[wide * (rows + 1)];
        for (int r = 0; r <= rows; r++) for (int c = 0; c <= columns; c++) at[r * wide + c] = point(round && c == columns ? 0 : c / (float)columns, r / (float)rows);
        for (int r = 0; r <= rows; r++) for (int c = 0; c <= columns; c++)
        {
            int l = c > 0 ? c - 1 : round ? columns - 1 : 0, m = c < columns ? c + 1 : round ? 1 : columns, d = Math.Max(r - 1, 0), t = Math.Min(r + 1, rows);
            var across = at[r * wide + m] - at[r * wide + l]; var along = at[t * wide + c] - at[d * wide + c];
            // At a pole all columns meet, and the ring next to it tells which way is out.
            if (across.LengthSquared() < 1e-12f) { int near = r == 0 ? 1 : rows - 1; across = at[near * wide + m] - at[near * wide + l]; }
            var normal = Vector3.Cross(across, along);
            normal = normal.LengthSquared() < 1e-20f ? Vector3.UnitY : Vector3.Normalize(normal);
            float u = c / (float)columns, v = r / (float)rows; var p = at[r * wide + c];
            Add(new(p, flip ? -normal : normal, paint(u, v, p), uv?.Invoke(u, v) ?? new(u, v)), hold(round && c == columns ? 0 : u, v));
        }
        for (int r = 0; r < rows; r++) for (int c = 0; c < columns; c++)
        {
            uint a = first + (uint)(r * wide + c), b = a + (uint)wide;
            if (flip) { Face(a, b, b + 1); Face(a, b + 1, a + 1); } else { Face(a, a + 1, b + 1); Face(a, b + 1, b); }
        }
        void Face(uint a, uint b, uint c)
        {
            Vector3 p = _vertices[(int)a].Position, q = _vertices[(int)b].Position, s = _vertices[(int)c].Position;
            if (p != q && q != s && p != s) _indices.AddRange([a, b, c]);
        }
    }

    public Matrix4x4[] Back() => [.. _joints.Select(j => { Matrix4x4.Invert(At(j), out var m); m.M14 = m.M24 = m.M34 = 0; m.M44 = 1; return m; })];
    public SkinPart Part(string name, ShaderMaterial look) => Part(name, new Mesh([.. _vertices], [.. _indices]) { Shading = look }, [.. _weights]);
    /// <summary>A mesh that somebody else built, held by bones that this knows.</summary>
    public SkinPart Part(string name, Mesh mesh, SkinWeights[] weights) => new(name, Last == null ? mesh : new Mesh([.. mesh.Vertices.Select(v => v with { Position = Last(v.Position) })], mesh.Indices) { Shading = mesh.Shading, Maps = mesh.Maps, Uv1 = mesh.Uv1 }, [.. _joints], Back(), weights);
    /// <summary>Sheets are cut into so many times fewer pieces, for a body that is seen from afar.</summary>
    public float Thin = 1;
    /// <summary>Where the bones lie in the body as it was built.</summary>
    public Func<int, Matrix4x4> At = DogBody.At;
    /// <summary>What is done to every point at the very end.</summary>
    public Func<Vector3, Vector3>? Last;
}

/// <summary>How the coat of a painted beast is made: a skin pushed out to where the hair ends, in a few large planes, and solid tufts where its outline breaks.</summary>
internal static class Painted
{
    /// <summary>The skin pushed out by a share of the length of the hair.</summary>
    public static Hide Wide(Hide on, float share, Func<Vector3, Vector3, float> fur)
    {
        Vector3[] at = [.. on.At.Select((p, i) => p + on.Normal[i] * share * fur(p, on.Normal[i]))]; var normal = new Vector3[at.Length];
        for (int i = 0; i < on.Faces.Length; i += 3) { var (a, b, c) = (on.Faces[i], on.Faces[i + 1], on.Faces[i + 2]); var n = Vector3.Cross(at[b] - at[a], at[c] - at[a]); normal[a] += n; normal[b] += n; normal[c] += n; }
        return new(at, [.. normal.Select((n, i) => n.LengthSquared() < 1e-16f ? on.Normal[i] : Vector3.Normalize(n) * (Vector3.Dot(n, on.Normal[i]) < 0 ? -1 : 1))], on.Faces);
    }
    /// <summary>Metres along the body, for the brush: also a breast and a back get some of both.</summary>
    public static Vector2 Metres(Vector3 p) => new(p.Z + .7f * Abs(p.X), p.Y - .7f * Abs(p.X));

    /// <summary>One solid tuft with a point, as one stroke of a loaded brush would leave it: broad soon after its root, then narrowing, its point turned away from the body.</summary>
    public static void Stroke(Flesh body, Vector3 from, Vector3 lie, Vector3 n, float length, float broad, float lift, float bow, Hold hold, Vector3 color, float dice)
    {
        var side = Vector3.Normalize(Vector3.Cross(lie, n)); var turn = new Vector2(dice * 3, dice * 17 % 5);
        // Also from afar it keeps its middle, where it is broad.
        body.Sheet(6, Math.Max(4, (int)Ceiling(2 * body.Thin)), true, (u, v) =>
        {
            var (sn, cs) = SinCos(u * Tau); float wide = broad * .5f * Pow(Max(.004f, Sin(PI * Pow(.10f + .90f * v, .62f))), .8f), thick = wide * .62f; var core = from + lie * length * v + n * (bow * Sin(v * PI * .75f) + length * lift * v * v); return core + side * cs * wide + n * sn * thick;
        }, (_, _) => hold, (_, _, _) => new(color.X, color.Y, 0, 1), uv: (u, v) => turn + new Vector2(length * v, (u - .5f) * broad));
    }

    /// <summary>A few whiskers, each a thin hard line that one sees from two steps.</summary>
    public static void Whiskers(Flesh body, int bone, Func<int, (Vector3 From, Vector3 Way)> each, int many, float length, float thick)
    {
        if (body.Thin > 1.5f) return; for (int i = 0; i < many; i++) { var (from, way) = each(i); way = Vector3.Normalize(way); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(side, way); body.Sheet(3, 3, true, (u, v) => { var (sn, cs) = SinCos(u * Tau); return from + way * length * v + new Vector3(0, -length * .18f * v * v, 0) + (side * cs + up * sn) * thick * (1 - .9f * v); }, (_, _) => new(bone, 1), (_, _, _) => new(0, 0, 4, 1)); }
    }

    /// <summary>Tufts scattered over a skin, none closer to another than its own width.</summary>
    /// <param name="Wear">How long a tuft is here, how broad, and how far its point stands away. Most of a body has none and stays calm.</param>
    /// <param name="Fur">The length of the hair.</param>
    /// <param name="Lie">The way it lies, from the way the clay flows.</param>
    /// <param name="Coat">Its color.</param>
    public sealed record Tufts(Func<Vector3, Vector3, (float Long, float Broad, float Lift)> Wear, Func<Vector3, Vector3, float> Fur, Func<Vector3, Vector3, Vector3, Vector3> Lie, Func<Vector3, Vector3> Coat)
    {
        /// <param name="taken">Where tufts are already. One list for the whole beast.</param>
        /// <param name="share">How deep in the hair they begin.</param>
        public void Grow(Flesh body, Clay clay, Hide on, int tries, float share, List<(Vector3 At, float Room)> taken)
        {
            float few = Sqrt(body.Thin), large = 1 + .16f * (body.Thin - 1);
            foreach (var root in HairStrands.Scatter(new Mesh([.. on.At.Select((p, i) => new Vertex(p, on.Normal[i], Vector4.One, default))], on.Faces), tries))
            {
                var p = root.Position; var n = Vector3.Normalize(root.Normal); float dice = root.Random; var (length, broad, lift) = Wear(p, n); if (length < .01f) continue; float room = broad * 1.02f * few; if (taken.Any(t => Vector3.DistanceSquared(t.At, p) < (t.Room + room) * (t.Room + room) * .25f)) continue; taken.Add((p, room));
                var (hold, flow) = clay.At(p); var lie = Lie(p, n, flow); if (lie.LengthSquared() < .04f) continue; lie = Vector3.Normalize(lie + Vector3.Cross(n, lie) * (dice - .5f) * .5f + new Vector3(0, -.12f, 0)); lie = Vector3.Normalize(lie - n * Vector3.Dot(lie, n)); length *= (.8f + .45f * (dice * 13.7f % 1)) * large; broad *= (.85f + .3f * (dice * 7.3f % 1)) * large;
                float fur = Fur(p, n); Stroke(body, p + n * fur * share - lie * length * .22f, lie, n, length, broad, lift, fur * .45f, hold, Coat(p + lie * length * .25f), dice);
            }
        }
    }
}

/// <summary>Noise for shapes. It never reaches the rules.</summary>
internal static class Grain
{
    private static float Corner(int x, int y, int z, float u, float v, float w)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683);
        h = (h ^ h >> 13) * 1274126177; h = (h ^ h >> 16) & 15;
        float a = h < 8 ? u : v, b = h < 4 ? v : h is 12 or 14 ? u : w;
        return ((h & 1) == 0 ? a : -a) + ((h & 2) == 0 ? b : -b);
    }
    /// <summary>Smooth noise from 0 to 1 with a period of about one unit.</summary>
    public static float At(Vector3 p)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z);
        float u = p.X - x, v = p.Y - y, w = p.Z - z, i = Fade(u), j = Fade(v), k = Fade(w);
        static float Fade(float t) => t * t * t * (t * (t * 6 - 15) + 10);
        float Row(int b, int c) => float.Lerp(Corner(x, y + b, z + c, u, v - b, w - c), Corner(x + 1, y + b, z + c, u - 1, v - b, w - c), i);
        return .5f + .62f * float.Lerp(float.Lerp(Row(0, 0), Row(1, 0), j), float.Lerp(Row(0, 1), Row(1, 1), j), k);
    }
    public static float Cloud(Vector3 p, int octaves = 3)
    {
        float sum = 0, much = .5f, all = 0;
        for (int i = 0; i < octaves; i++) { sum += much * At(p); all += much; much *= .5f; p = p * 2.03f + new Vector3(7.1f, 3.3f, 5.7f); }
        return sum / all;
    }
    public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
}
