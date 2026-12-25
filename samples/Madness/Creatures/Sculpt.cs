using System.Numerics;
using Mantis.Rendering;
using System.Runtime.CompilerServices;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A body out of round limbs that flow into each other like clay, and the fur on it. Each limb hangs on a bone and says which way its hair lies.
/// Use it for animals, as <see cref="ElderFlesh"/> is for things that are folded out of sheets.
/// </summary>
internal sealed class Sculpt
{
    private readonly record struct Limb(int Bone, Vector3 A, Vector3 B, float Ra, float Rb, float Wide, float Soft, Vector3 Flow);
    private readonly List<Limb> _limbs = []; private Vector3 _low = new(1e9f), _high = new(-1e9f);

    /// <param name="wide">How wide it is from side to side against its height.</param>
    /// <param name="soft">Over how many metres it flows into the others.</param>
    /// <param name="flow">The way its hair lies.</param>
    public Sculpt Add(int bone, Vector3 a, Vector3 b, float ra, float rb, float wide = 1, float soft = .03f, Vector3 flow = default)
    {
        _limbs.Add(new(bone, a, b, ra, rb, wide, soft, flow)); var r = new Vector3(Max(ra, rb)) * new Vector3(Max(1, wide), 1, 1) + new Vector3(.03f + soft * .25f); _low = Vector3.Min(_low, Vector3.Min(a, b) - r); _high = Vector3.Max(_high, Vector3.Max(a, b) + r); return this;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Far(in Limb l, Vector3 p)
    {
        var way = l.B - l.A; var q = p - l.A; float t = Math.Clamp(Vector3.Dot(q, way) / Max(1e-9f, way.LengthSquared()), 0, 1); var off = q - way * t; off.X /= l.Wide; float r = l.Ra + (l.Rb - l.Ra) * t, d = off.Length(); return (d - r) * Math.Min(1, l.Wide);
    }
    public float Distance(Vector3 p) => Distance(p, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_limbs));
    // It runs a million times before anybody has seen a picture, so it is compiled well from the start.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static float Distance(Vector3 p, ReadOnlySpan<Limb> limbs) { float d = 1e9f; foreach (ref readonly var l in limbs) { float e = Far(l, p), k = l.Soft, h = Max(0, k - Abs(d - e)) / k; d = Math.Min(d, e) - h * h * k * .25f; } return d; }
    public Vector3 Normal(Vector3 p) => Normal(p, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_limbs));
    private static Vector3 Normal(Vector3 p, ReadOnlySpan<Limb> l) { const float e = .0015f; var n = new Vector3(Distance(p + new Vector3(e, 0, 0), l) - Distance(p - new Vector3(e, 0, 0), l), Distance(p + new Vector3(0, e, 0), l) - Distance(p - new Vector3(0, e, 0), l), Distance(p + new Vector3(0, 0, e), l) - Distance(p - new Vector3(0, 0, e), l)); return n.LengthSquared() < 1e-14f ? Vector3.UnitY : Vector3.Normalize(n); }

    /// <summary>The bones that hold a point of the skin, and the way its hair lies.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public (ElderFlesh.Hold Hold, Vector3 Flow) At(Vector3 p, float spread = .022f)
    {
        Span<(int Bone, float Much)> best = stackalloc (int, float)[4]; best.Fill((0, 0)); float near = 1e9f; foreach (var l in _limbs) near = Math.Min(near, Far(l, p)); var flow = Vector3.Zero;
        foreach (var l in _limbs)
        {
            float much = Exp(-(Far(l, p) - near) / spread); if (much < .02f) continue; flow += l.Flow * much; int at = -1; for (int i = 0; i < 4; i++) if (best[i].Much > 0 && best[i].Bone == l.Bone) at = i;
            if (at >= 0) { best[at].Much = Max(best[at].Much, much); continue; } at = 0; for (int i = 1; i < 4; i++) if (best[i].Much < best[at].Much) at = i; if (much > best[at].Much) best[at] = (l.Bone, much);
        }
        return (new(best[0].Bone, best[0].Much, best[1].Bone, best[1].Much, best[2].Bone, best[2].Much, best[3].Bone, best[3].Much), flow);
    }

    /// <summary>The skin as triangles about <paramref name="cell"/> metres wide.</summary>
    public (Vector3[] At, Vector3[] Normal, uint[] Faces) Skin(float cell) { (Vector3[], Vector3[], uint[]) made = default; foreach (var _ in Skin(cell, new(), s => made = s)) { } return made; }

    /// <summary>The same in small steps, for a page that must not stutter.</summary>
    public IEnumerable<bool> Skin(float cell, Sip sip, Action<(Vector3[] At, Vector3[] Normal, uint[] Faces)> done)
    {
        var size = (_high - _low) / cell; int nx = (int)size.X + 2, ny = (int)size.Y + 2, nz = (int)size.Z + 2; var far = new float[nx * ny * nz]; int I(int x, int y, int z) => x + nx * (y + ny * z);
        // Most of the room is far from the skin, and elsewhere only a few limbs reach a point. So the room is cut into blocks: one that is far away needs one
        // question instead of 216, and the others know their limbs. What comes out is the same to the last bit.
        const int Block = 6; int bx = (nx + Block - 1) / Block, by = (ny + Block - 1) / Block, bz = (nz + Block - 1) / Block; var near = new Limb[bx * by * bz][]; int Of(int x, int y, int z) => x / Block + bx * (y / Block + by * (z / Block));
        float steep = 1, soft = 0; foreach (var l in _limbs) { float s = (l.Rb - l.Ra) / Max(1e-4f, (l.B - l.A).Length()); steep = Max(steep, Sqrt(1 + s * s)); soft = Max(soft, l.Soft); } float reach = ((Block - 1) * .5f * 1.7321f + 3) * cell * steep;
        for (int b = 0; b < bz; b++)
        {
            int layer = b; Parallel.For(0, by, j =>
            {
                var few = new List<Limb>(); for (int i = 0; i < bx; i++)
                {
                    var middle = _low + (new Vector3(i, j, layer) * Block + new Vector3((Block - 1) * .5f)) * cell; float d = Distance(middle); int x1 = Math.Min(nx, (i + 1) * Block), y1 = Math.Min(ny, (j + 1) * Block), z1 = Math.Min(nz, (layer + 1) * Block); bool empty = Abs(d) > reach;
                    if (!empty) { few.Clear(); foreach (var l in _limbs) if (Far(l, middle) <= d + 2 * reach + soft) few.Add(l); near[i + bx * (j + by * layer)] = [.. few]; }
                    for (int z = layer * Block; z < z1; z++) for (int y = j * Block; y < y1; y++) for (int x = i * Block; x < x1; x++) far[I(x, y, z)] = empty ? d : Distance(_low + new Vector3(x, y, z) * cell, near[i + bx * (j + by * layer)]);
                }
            }); if (sip.Full) yield return true;
        }
        var cells = new int[far.Length]; Array.Fill(cells, -1); var at = new List<Vector3>(); var homes = new List<int>(); var faces = new List<uint>();
        for (int z = 0; z < nz - 1; z++) { if (sip.Full) yield return true; for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
        {
            int inside = 0; for (int c = 0; c < 8; c++) if (far[I(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2))] < 0) inside++; if (inside is 0 or 8) continue; cells[I(x, y, z)] = at.Count; homes.Add(Of(x, y, z)); at.Add(_low + new Vector3(x + .5f, y + .5f, z + .5f) * cell);
        } }
        var skin = at.ToArray(); var normal = new Vector3[skin.Length];
        // Each point falls onto the skin along the steepest way.
        for (int start = 0; start < skin.Length; start += 1500) { Parallel.For(start, Math.Min(skin.Length, start + 1500), i => { var p = skin[i]; var limbs = near[homes[i]] ?? [.. _limbs]; for (int k = 0; k < 4; k++) p -= Normal(p, limbs) * Distance(p, limbs); var from = skin[i]; var off = p - from; float most = cell * .75f; if (off.Length() > most) off *= most / off.Length(); skin[i] = from + off; normal[i] = Normal(skin[i], limbs); }); if (sip.Full) yield return true; }
        for (int z = 1; z < nz - 1; z++) { if (sip.Full) yield return true; for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
        {
            bool here = far[I(x, y, z)] < 0;
            if (here != far[I(x + 1, y, z)] < 0) Quad(I(x, y - 1, z - 1), I(x, y, z - 1), I(x, y, z), I(x, y - 1, z), here);
            if (here != far[I(x, y + 1, z)] < 0) Quad(I(x - 1, y, z - 1), I(x - 1, y, z), I(x, y, z), I(x, y, z - 1), here);
            if (here != far[I(x, y, z + 1)] < 0) Quad(I(x - 1, y - 1, z), I(x, y - 1, z), I(x, y, z), I(x - 1, y, z), here);
        } }
        done((skin, normal, [.. faces]));
        void Quad(int a, int b, int c, int d, bool turn) { uint p = (uint)cells[a], q = (uint)cells[b], r = (uint)cells[c], s = (uint)cells[d]; faces.AddRange(turn ? [p, q, r, p, r, s] : [p, r, q, p, s, r]); }
    }

    /// <summary>Points spread over the skin, the same ones every time. The number is random and between 0 and 1.</summary>
    public static IEnumerable<(Vector3 At, Vector3 Normal, float Dice)> Scatter((Vector3[] At, Vector3[] Normal, uint[] Faces) skin, int count)
    {
        var sums = new double[skin.Faces.Length / 3]; double sum = 0; for (int i = 0; i < sums.Length; i++) { var a = skin.At[skin.Faces[i * 3]]; sum += Vector3.Cross(skin.At[skin.Faces[i * 3 + 1]] - a, skin.At[skin.Faces[i * 3 + 2]] - a).Length(); sums[i] = sum; }
        uint seed = 77; float Next() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return seed / 4294967296f; }
        for (int n = 0; n < count; n++)
        {
            int f = Array.BinarySearch(sums, (n + Next()) / count * sum); if (f < 0) f = Math.Min(~f, sums.Length - 1); float u = Sqrt(Next()), v = Next(); float a = 1 - u, b = u * (1 - v), c = u * v; uint i = skin.Faces[f * 3], j = skin.Faces[f * 3 + 1], k = skin.Faces[f * 3 + 2];
            yield return (skin.At[i] * a + skin.At[j] * b + skin.At[k] * c, Vector3.Normalize(skin.Normal[i] * a + skin.Normal[j] * b + skin.Normal[k] * c), Next());
        }
    }
}

/// <summary>Says when a piece of work has taken long enough, so that the page behind which it runs can draw a picture.</summary>
internal sealed class Sip(float milliseconds = 14)
{
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    public bool Full { get { if (_clock.Elapsed.TotalMilliseconds < milliseconds) return false; _clock.Restart(); return true; } }
    /// <summary>All of it at once.</summary>
    public static T Whole<T>(IEnumerable<T?> steps) where T : class { T? last = null; foreach (var step in steps) last = step ?? last; return last!; }
}
