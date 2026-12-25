using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The red scarf that Gedney's mother has knitted for him. In chapters 1 to 4 Juno wears it. In chapter 10 it lies around his own neck, and nobody says a word
/// about it: whoever packed him has seen that it was made for a man.
/// </summary>
internal static class Knitted
{
    private const float Broad = .115f, Thick = .010f;
    public static readonly string Pack = Matter.Pack("knit");
    private static ShaderMaterial? _wool; private static Mesh? _worn;
    private static ShaderMaterial Wool()
    {
        if (_wool == null) { _wool = Matter.Of("knit", new Wear(Dirt: .35f, Edges: .2f) { Uneven = .5f, Relief = 1.3f, Tint = new(1.25f, .17f, .12f, 1) }, .95f); Stock.Passing(() => (_wool, _worn) = (null, null)); } return _wool;
    }

    /// <summary>A knitted band along a way, with a soft thick edge and a fringe at both ends.</summary>
    /// <param name="off">Which way its upper side looks at each point.</param>
    /// <param name="broad">How much of its breadth it keeps there. A band that is pulled tight gathers.</param>
    private static void Band(List<Vertex> v, List<uint> ids, Vector3[] way, Vector3[] off, Func<float, float> broad, bool first, bool last)
    {
        const int Round = 20; int n = way.Length; uint start = (uint)v.Count; float along = 0; var sides = new Vector3[n]; var ups = new Vector3[n]; var ahead = new Vector3[n];
        for (int k = 0; k < n; k++) { ahead[k] = Vector3.Normalize(way[Math.Min(n - 1, k + 1)] - way[Math.Max(0, k - 1)]); sides[k] = Vector3.Normalize(Vector3.Cross(off[k], ahead[k])); ups[k] = Vector3.Cross(ahead[k], sides[k]); }
        for (int k = 0; k < n; k++)
        {
            if (k > 0) along += Vector3.Distance(way[k], way[k - 1]); float share = broad(k / (n - 1f)), wide = Broad / 2 * share, deep = Thick / 2 * (1 + (1 - share) * 1.6f);
            for (int i = 0; i <= Round; i++)
            {
                var (s, c) = SinCos(i / (float)Round * Tau); float x = Sign(c) * Pow(Abs(c), .55f), y = Sign(s) * Pow(Abs(s), .8f); // Where it is gathered it lies in folds.
                float fold = (1 - share) * .010f * Sin(x * 9 + along * 7); v.Add(new(way[k] + sides[k] * (x * wide) + ups[k] * (y * deep + fold), Vector3.Normalize(sides[k] * (c * deep * 1.5f / wide) + ups[k] * s + sides[k] * (-(1 - share) * .8f * Cos(x * 9 + along * 7) * Sign(s)) * .5f), Vector4.One, new(x * Broad / 2 * (s < 0 ? -1 : 1), along)));
            }
        }
        for (uint k = 0; k + 1 < n; k++) for (uint i = 0; i < Round; i++) { uint a = start + k * (Round + 1) + i, b = a + 1, c = a + Round + 1, d = c + 1; ids.AddRange([a, b, c, b, d, c]); }
        if (first) Fringe(0, -1); if (last) Fringe(n - 1, 1);
        void Fringe(int k, float to)
        {
            for (int j = 0; j < 13; j++)
            {
                float x = (j / 12f * 2 - 1) * .94f, lean = Sheet.Noise(j * 1.7f, k * .3f + 2) - .5f, high = (Sheet.Noise(j * 2.3f, k * .7f + 9) - .5f) * .012f; var from = way[k] + sides[k] * (x * Broad / 2 * broad(k / (n - 1f))); var line = new Vector3[5];
                for (int m = 0; m < 5; m++) { float t = m / 4f; line[m] = from + ahead[k] * (to * .038f * t) + sides[k] * (lean * .016f * t * t) + ups[k] * (high * t); } var yarn = Keepsakes.Wire(null, null, line, t => .0021f + .0009f * t, false, 6); uint at = (uint)v.Count; foreach (var p in yarn.Vertices) v.Add(p); foreach (uint q in yarn.Indices!) ids.Add(at + q);
            }
        }
    }
    private static Mesh Sewn(List<Vertex> v, List<uint> ids) => new([.. v], [.. ids]) { Shading = Wool() };

    /// <summary>As the dog wears it, built around her as she stands: twice around the neck, and both ends hang down before the chest.</summary>
    private static Mesh Worn()
    {
        var v = new List<Vertex>(); var ids = new List<uint>(); Vector3 from = HoundBody.Withers, to = HoundBody.Nape, axis = Vector3.Normalize(to - from), right = Vector3.UnitX, up = Vector3.Cross(right, axis); if (up.Y < 0) up = -up; var middle = Vector3.Lerp(from, to, .42f) - up * .030f;
        var way = new List<Vector3>(); var off = new List<Vector3>(); const int N = 76; for (int k = 0; k <= N; k++) { float t = k / (float)N, a = PI + t * 2 * Tau; var (s, c) = SinCos(a); var o = right * s + up * c; way.Add(middle + axis * (-.026f + .052f * t + .012f * Sin(a * .5f + 1)) + right * (s * (.128f + .006f * t)) + up * (c * (.136f + .006f * t))); off.Add(o); }
        Band(v, ids, [.. way], [.. off], t => .60f + .08f * Sin(t * 23), false, false);
        // The ends come out from below the turns at the throat and hang.
        var throat = middle - up * .150f; foreach (var (side, far) in ((float, float)[])[(-1, .20f), (1, .155f)])
        {
            var hang = new Vector3[16]; var outward = new Vector3[16]; for (int k = 0; k < 16; k++) { float t = k / 15f; hang[k] = throat + new Vector3(side * (.012f + .030f * t), -far * t, -.010f - .012f * Sin(t * PI) + .062f * t * t); outward[k] = Vector3.Normalize(new Vector3(side * .35f, .15f, -1)); }
            Band(v, ids, hang, outward, t => .55f + .35f * Min(1, t * 1.6f), false, true);
        }
        // The knot.
        uint at = (uint)v.Count; const int Around = 18, Down = 12; for (int j = 0; j <= Down; j++) for (int i = 0; i <= Around; i++) { var (s, c) = SinCos(i / (float)Around * Tau); var (r, y) = SinCos(j / (float)Down * PI); var n = new Vector3(s * r, y, c * r); v.Add(new(throat + new Vector3(n.X * .040f, n.Y * .030f, n.Z * .028f - .006f), n, Vector4.One, new(i / (float)Around * .16f, j / (float)Down * .10f))); }
        for (uint j = 0; j < Down; j++) for (uint i = 0; i < Around; i++) { uint a = at + j * (Around + 1) + i, b = a + 1, c = a + Around + 1, d = c + 1; ids.AddRange([a, c, b, b, c, d]); }
        return Sewn(v, ids);
    }
    /// <summary>Draw it on a dog. It goes with the bone of her neck.</summary>
    public static void On(Scene scene, HoundMotion dog, float blend, in Matrix4x4 place)
    {
        if (!Stock.Core.Groups.Contains(Pack)) return; _worn ??= Worn(); var bind = HoundBody.Bind[HoundBody.Neck]; Bone a = dog.Before[HoundBody.Neck], b = dog.Bones[HoundBody.Neck]; var turn = Quaternion.Slerp(a.Rotation, b.Rotation, blend); var at = Vector3.Lerp(a.Translation, b.Translation, blend);
        scene.Batches.Add(new(_worn, [new(Matrix4x4.CreateTranslation(-bind.At) * Matrix4x4.CreateFromQuaternion(Quaternion.Conjugate(bind.Turn)) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at) * place, Vector4.One)]) { Id = "scarf" });
    }

    /// <summary>As it lies on him: around the back of his neck, and both ends straight down his chest, one exactly as long as the other.</summary>
    /// <param name="neck">The foot of his neck.</param>
    /// <param name="head">From there to his head.</param>
    /// <param name="chest">How high his chest is above the foot of the neck, and how far down the ends reach.</param>
    public static Mesh Laid(Vector3 neck, Vector3 head, Vector3 up, float chest, float reach)
    {
        var v = new List<Vertex>(); var ids = new List<uint>(); var side = Vector3.Cross(up, head); var way = new List<Vector3>(); var off = new List<Vector3>(); const float round = .105f;
        void Side(float s, bool back)
        {
            var points = new List<(Vector3, Vector3)>(); for (int k = 0; k < 22; k++) { float t = 1 - k / 21f; points.Add((neck - head * (.035f + reach * t) + side * (s * (.066f + .012f * t)) + up * (chest + .082f * Sin(t * PI * .5f) + .0025f * Sin(t * 19 + s * 2)) + side * (s * .010f * Sin(t * 5.5f + s)), Vector3.Normalize(up + side * s * .18f))); }
            if (back) points.Reverse(); foreach (var (p, o) in points) { way.Add(p); off.Add(o); }
        }
        Side(1, false); for (int k = 1; k < 24; k++) { float a = k / 24f * PI; var (s, c) = SinCos(a); var o = side * c - up * s; way.Add(neck + head * (.030f * s - .035f * (1 - s)) + side * (c * .066f + c * (round - .066f) * s) + up * (chest * (1 - Min(1, s * 1.5f)) - .085f * s)); off.Add(Vector3.Normalize(o + up * (1 - s) * 1.2f)); } Side(-1, true);
        Band(v, ids, [.. way], [.. off], t => 1 - .38f * Exp(-Pow((t - .5f) / .16f, 4)), true, true); return Sewn(v, ids);
    }
}
