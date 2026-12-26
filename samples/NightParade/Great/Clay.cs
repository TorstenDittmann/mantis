using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>
/// Bodies out of round pieces that flow into each other. Every piece hangs on a bone and says which way its hair lies. The skin is found only
/// where it can be, block by block, so a body of a million cells takes a fraction of a second.
/// </summary>
internal sealed class Clay
{
    private readonly record struct Piece(int Bone, Vector3 A, Vector3 B, float Ra, float Rb, Quaternion Turn, Vector3 Size, bool Egg, bool Cut, float Soft, Vector3 Flow, Vector3 Middle, float Reach);
    private readonly List<Piece> _pieces = [];
    private Vector3 _low = new(1e9f), _high = new(-1e9f);
    /// <summary>What lies on top of the pieces: wrinkles and creases. It gets the point and the distance so far.</summary>
    public Func<Vector3, float, float>? Relief;

    private static Vector3 Mirror(Vector3 v) => v with { X = -v.X };

    /// <summary>A limb from a to b.</summary>
    /// <param name="wide">How wide it is along <paramref name="across"/> against its radius.</param>
    /// <param name="soft">Over how many metres it flows into the others.</param>
    /// <param name="flow">The way its hair lies.</param>
    public Clay Rod(int bone, Vector3 a, Vector3 b, float ra, float rb, float soft = .04f, Vector3 flow = default, float wide = 1, Vector3 across = default, bool cut = false)
    {
        across = across == default ? Vector3.UnitX : Vector3.Normalize(across);
        var middle = (a + b) / 2; float reach = Vector3.Distance(a, b) / 2 + Max(ra, rb) * Max(1, wide);
        return Add(new(bone, a, b, ra, rb, default, across * (wide - 1), false, cut, soft, flow == default ? Safe(b - a) : flow, middle, reach));
    }

    /// <summary>An egg with three half widths, turned.</summary>
    public Clay Egg(int bone, Vector3 at, Vector3 size, float soft = .04f, Vector3 flow = default, Quaternion? turn = null, bool cut = false) =>
        Add(new(bone, at, at, 0, 0, Quaternion.Conjugate(turn ?? Quaternion.Identity), size, true, cut, soft, flow, at, Max(size.X, Max(size.Y, size.Z))));

    private Clay Add(Piece p)
    {
        _pieces.Add(p);
        if (!p.Cut) { var r = new Vector3(p.Reach + .02f); _low = Vector3.Min(_low, p.Middle - r); _high = Vector3.Max(_high, p.Middle + r); }
        return this;
    }

    private static Vector3 Safe(Vector3 v) => v.LengthSquared() < 1e-12f ? Vector3.UnitY : Vector3.Normalize(v);

    private static float Far(in Piece l, Vector3 p)
    {
        if (l.Egg)
        {
            var q = Vector3.Transform(p - l.A, l.Turn); float a = (q / l.Size).Length(), b = (q / (l.Size * l.Size)).Length();
            return b < 1e-6f ? -Min(l.Size.X, Min(l.Size.Y, l.Size.Z)) : a * (a - 1) / b;
        }
        var way = l.B - l.A; var off = p - l.A;
        float t = Math.Clamp(Vector3.Dot(off, way) / Max(1e-9f, way.LengthSquared()), 0, 1); off -= way * t;
        // Size holds the wide axis times how much wider it is.
        float more = l.Size.Length(), thin = 1;
        if (more > 1e-4f) { var axis = l.Size / more; float wide = 1 + more, x = Vector3.Dot(off, axis); off -= axis * (x - x / wide); thin = 1; }
        return (off.Length() - float.Lerp(l.Ra, l.Rb, t)) * thin;
    }

    private static float Melt(float a, float b, float k) { float h = Max(k - Abs(a - b), 0) / k; return Min(a, b) - h * h * k * .25f; }

    private float Near(Vector3 p, ReadOnlySpan<int> which)
    {
        float d = 1e3f;
        foreach (int i in which) { ref readonly var l = ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_pieces)[i]; float e = Far(l, p); d = l.Cut ? -Melt(-d, e, l.Soft) : Melt(d, e, l.Soft); }
        return d;
    }

    private int[] _all = [];
    private int[] All => _all.Length == _pieces.Count ? _all : _all = [.. Enumerable.Range(0, _pieces.Count)];
    public float Distance(Vector3 p) { float d = Near(p, All); return Relief?.Invoke(p, d) ?? d; }

    private Vector3 Slope(Vector3 p, ReadOnlySpan<int> which, float e)
    {
        float F(Vector3 q, ReadOnlySpan<int> w) { float d = Near(q, w); return Relief?.Invoke(q, d) ?? d; }
        var n = new Vector3(F(p + new Vector3(e, 0, 0), which) - F(p - new Vector3(e, 0, 0), which), F(p + new Vector3(0, e, 0), which) - F(p - new Vector3(0, e, 0), which), F(p + new Vector3(0, 0, e), which) - F(p - new Vector3(0, 0, e), which)) / (2 * e);
        return n;
    }
    public Vector3 Normal(Vector3 p, float e = .0008f) => Safe(Slope(p, All, e));

    /// <summary>Where a line leaves the body, from far away toward it.</summary>
    public Vector3 Land(Vector3 from, Vector3 way, float most)
    {
        float t = 0; for (int i = 0; i < 160 && t < most; i++) { float d = Distance(from + way * t); if (d < .0002f) break; t += Max(.0004f, d * .7f); }
        return from + way * t;
    }

    /// <summary>The bones that hold a point of the skin, and the way its hair lies.</summary>
    public (Hold Hold, Vector3 Flow) At(Vector3 p, float spread = .03f)
    {
        Span<(int Bone, float Much)> best = stackalloc (int, float)[4]; best.Fill((-1, 0));
        float near = 1e9f; foreach (var l in _pieces) if (!l.Cut) near = Min(near, Far(l, p));
        var flow = Vector3.Zero;
        foreach (var l in _pieces)
        {
            if (l.Cut) continue;
            float much = Exp(-(Far(l, p) - near) / spread); if (much < .02f) continue;
            flow += l.Flow * much; int at = -1;
            for (int i = 0; i < 4; i++) if (best[i].Bone == l.Bone) at = i;
            if (at >= 0) { best[at].Much = Max(best[at].Much, much); continue; }
            at = 0; for (int i = 1; i < 4; i++) if (best[i].Much < best[at].Much) at = i;
            if (much > best[at].Much) best[at] = (l.Bone, much);
        }
        return (new(best[0].Bone, best[0].Much, best[1].Bone, best[1].Much, best[2].Bone, best[2].Much, best[3].Bone, best[3].Much), flow);
    }

    /// <summary>The skin as a net of cells about <paramref name="cell"/> metres wide. <paramref name="keep"/> leaves out what nobody sees.</summary>
    public Hide Skin(float cell, Func<Vector3, bool>? keep = null)
    {
        const int Block = 8;
        var size = (_high - _low) / cell; int nx = ((int)size.X / Block + 2) * Block + 1, ny = ((int)size.Y / Block + 2) * Block + 1, nz = ((int)size.Z / Block + 2) * Block + 1;
        var far = new float[nx * ny * nz]; int I(int x, int y, int z) => x + nx * (y + ny * z);
        float half = Block * cell * .5f * 1.7321f; var pieces = _pieces.ToArray();
        int[] Close(Vector3 at, float r) { var list = new List<int>(); for (int i = 0; i < pieces.Length; i++) if (Vector3.Distance(at, pieces[i].Middle) - pieces[i].Reach < r + pieces[i].Soft + .02f) list.Add(i); return [.. list]; }
        Backstage.For(0, (nz - 1) / Block, bz =>
        {
            for (int by = 0; by < (ny - 1) / Block; by++) for (int bx = 0; bx < (nx - 1) / Block; bx++)
            {
                var middle = _low + new Vector3(bx + .5f, by + .5f, bz + .5f) * Block * cell; var which = Close(middle, half); float at = which.Length == 0 ? 1 : Near(middle, which);
                bool crossing = Abs(at) < half * 1.8f + .03f;
                for (int z = 0; z < Block; z++) for (int y = 0; y < Block; y++) for (int x = 0; x < Block; x++)
                {
                    int gx = bx * Block + x, gy = by * Block + y, gz = bz * Block + z;
                    if (!crossing) { far[I(gx, gy, gz)] = at; continue; }
                    var p = _low + new Vector3(gx, gy, gz) * cell; float d = Near(p, which); far[I(gx, gy, gz)] = Relief?.Invoke(p, d) ?? d;
                }
            }
        });
        for (int z = 0; z < nz; z++) for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) if (x == nx - 1 || y == ny - 1 || z == nz - 1) far[I(x, y, z)] = 1;
        var cells = new Dictionary<int, int>(); var at_ = new List<Vector3>(); var faces = new List<uint>();
        for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
        {
            int i = I(x, y, z); bool first = far[i] < 0, mixed = false;
            for (int c = 1; c < 8 && !mixed; c++) mixed = far[i + (c & 1) + nx * ((c >> 1 & 1) + ny * (c >> 2))] < 0 != first;
            if (!mixed) continue;
            // The middle of the points where the skin crosses an edge.
            var sum = Vector3.Zero; int n = 0;
            for (int a = 0; a < 8; a++) for (int k = 0; k < 3; k++)
            {
                int b = a | 1 << k; if (b == a) continue;
                float u = far[i + (a & 1) + nx * ((a >> 1 & 1) + ny * (a >> 2))], v = far[i + (b & 1) + nx * ((b >> 1 & 1) + ny * (b >> 2))]; if (u < 0 == v < 0) continue;
                sum += Vector3.Lerp(new(a & 1, a >> 1 & 1, a >> 2), new(b & 1, b >> 1 & 1, b >> 2), u / (u - v)); n++;
            }
            cells[i] = at_.Count; at_.Add(_low + (new Vector3(x, y, z) + sum / n) * cell);
        }
        for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
        {
            bool here = far[I(x, y, z)] < 0;
            if (here != far[I(x + 1, y, z)] < 0) Quad(I(x, y - 1, z - 1), I(x, y, z - 1), I(x, y, z), I(x, y - 1, z), here);
            if (here != far[I(x, y + 1, z)] < 0) Quad(I(x - 1, y, z - 1), I(x - 1, y, z), I(x, y, z), I(x, y, z - 1), here);
            if (here != far[I(x, y, z + 1)] < 0) Quad(I(x - 1, y - 1, z), I(x, y - 1, z), I(x, y, z), I(x - 1, y, z), here);
        }
        var skin = at_.ToArray(); var normal = new Vector3[skin.Length];
        Backstage.For(0, skin.Length, i =>
        {
            var which = Close(skin[i], cell * 2); var p = skin[i];
            for (int k = 0; k < 3; k++) { var g = Slope(p, which, cell * .2f); float d = Near(p, which); d = Relief?.Invoke(p, d) ?? d; p -= g * Math.Clamp(d / Max(.2f, g.LengthSquared()), -cell * .4f, cell * .4f); }
            var off = p - skin[i]; float most = cell * .6f; if (off.Length() > most) off *= most / off.Length();
            skin[i] += off; normal[i] = Safe(Slope(skin[i], which, cell * .35f));
        });
        if (keep != null)
        {
            var stays = new bool[skin.Length]; Backstage.For(0, skin.Length, i => stays[i] = keep(skin[i]));
            var place = new int[skin.Length]; var a = new List<Vector3>(); var b = new List<Vector3>(); var f = new List<uint>(); Array.Fill(place, -1);
            for (int i = 0; i < faces.Count; i += 3) { if (!stays[faces[i]] || !stays[faces[i + 1]] || !stays[faces[i + 2]]) continue; for (int k = 0; k < 3; k++) { int v = (int)faces[i + k]; if (place[v] < 0) { place[v] = a.Count; a.Add(skin[v]); b.Add(normal[v]); } f.Add((uint)place[v]); } }
            return new([.. a], [.. b], [.. f]);
        }
        return new(skin, normal, [.. faces]);
        void Quad(int a, int b, int c, int d, bool turn)
        {
            if (!cells.TryGetValue(a, out int p) || !cells.TryGetValue(b, out int q) || !cells.TryGetValue(c, out int r) || !cells.TryGetValue(d, out int s)) return;
            // Cut along the shorter way.
            bool other = Vector3.DistanceSquared(at_[p], at_[r]) > Vector3.DistanceSquared(at_[q], at_[s]);
            Span<int> f = other ? turn ? [p, q, s, q, r, s] : [p, s, q, q, s, r] : turn ? [p, q, r, p, r, s] : [p, r, q, p, s, r];
            foreach (int i in f) faces.Add((uint)i);
        }
    }
}

/// <summary>Up to four bones with their shares.</summary>
internal readonly record struct Hold(int A, float a, int B = -1, float b = 0, int C = -1, float c = 0, int D = -1, float d = 0)
{
    public float Of(int bone) => (A == bone ? a : 0) + (B == bone ? b : 0) + (C == bone ? c : 0) + (D == bone ? d : 0);
}

/// <summary>A skin as triangles.</summary>
internal sealed record Hide(Vector3[] At, Vector3[] Normal, uint[] Faces)
{
    /// <summary>Points spread evenly over the skin, the same ones every time, with a number from 0 to 1.</summary>
    public IEnumerable<(Vector3 At, Vector3 Normal, float Dice)> Scatter(int count, uint seed = 77)
    {
        var sums = new double[Faces.Length / 3]; double sum = 0;
        for (int i = 0; i < sums.Length; i++) { var a = At[Faces[i * 3]]; sum += Vector3.Cross(At[Faces[i * 3 + 1]] - a, At[Faces[i * 3 + 2]] - a).Length(); sums[i] = sum; }
        float Next() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return seed / 4294967296f; }
        // Every share of the points covers the whole skin, so a far body can take the first tenth of them.
        double step = .6180339887498949, at = .5;
        for (int n = 0; n < count; n++)
        {
            at = (at + step) % 1; int f = Array.BinarySearch(sums, at * sum); if (f < 0) f = Math.Min(~f, sums.Length - 1);
            float u = Sqrt(Next()), v = Next(), a = 1 - u, b = u * (1 - v), c = u * v; uint i = Faces[f * 3], j = Faces[f * 3 + 1], k = Faces[f * 3 + 2];
            yield return (At[i] * a + At[j] * b + At[k] * c, Vector3.Normalize(Normal[i] * a + Normal[j] * b + Normal[k] * c), Next());
        }
    }
}
