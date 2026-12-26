using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// The robe of one of the choir, from how it lies on the boards when whoever wore it has gone, straight down, to how it kneels in the water with nobody in it. Its front looks along +Z, zero is the floor below the
/// one who kneels. The graphics card moves the cloth, see Art/coast/robe.vert.glsl.
/// </summary>
internal static class Robe
{
    public const int Fills = 13; private static readonly Mesh?[] Made = new Mesh?[Fills];
    private static ShaderMaterial Look => field ??= Assets.Load(typeof(Robe).Assembly).Surface("coast_robe").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f), new MaterialState { Blend = MaterialBlend.Opaque });
    public static Mesh At(int k) => Made[k] ??= Make(Easing.Smooth(k / (Fills - 1f)));
    /// <summary>What has to be made while one is still far away.</summary>
    public static IEnumerable<Action> Ahead => Enumerable.Range(0, Fills).Select(k => (Action)(() => At(k)));
    /// <summary>Where the small light is, deep in the hood.</summary>
    public static readonly Vector3 Light = new(0, .800f, -.055f);

    private static float Wave(float x, float y, uint own) => Homes.Maker.Wave(x, y, own);
    private static float Bump(float x, float wide) => Exp(-x * x / (wide * wide));
    // Kneeling: how high, half how wide, half how deep, and how far forward each ring is, from the hem to the tip of the hood.
    private static readonly (float V, float Y, float X, float Z, float Off)[] Rings =
        [(0, .004f, .365f, .47f, .050f), (.07f, .040f, .350f, .440f, .05f), (.17f, .150f, .325f, .385f, .05f), (.27f, .225f, .275f, .290f, .01f), (.36f, .300f, .225f, .190f, -.035f), (.415f, .365f, .205f, .160f, -.045f), (.47f, .425f, .220f, .160f, -.040f), (.56f, .525f, .245f, .160f, -.030f),
         (.63f, .595f, .240f, .140f, -.025f), (.68f, .638f, .185f, .115f, -.020f), (.72f, .668f, .115f, .098f, -.008f), (.76f, .705f, .108f, .115f, .010f), (.82f, .775f, .122f, .145f, .018f), (.89f, .860f, .118f, .145f, .012f), (.95f, .925f, .080f, .108f, -.012f), (1, .960f, .003f, .004f, -.050f)];
    private static (float Y, float X, float Z, float Off) Ring(float v)
    {
        int i = 1; while (i < Rings.Length - 1 && Rings[i].V < v) i++; var (a, b) = (Rings[i - 1], Rings[i]); float t = Math.Clamp((v - a.V) / (b.V - a.V), 0, 1); t = t * .5f + .5f * t * t * (3 - 2 * t); return (float.Lerp(a.Y, b.Y, t), float.Lerp(a.X, b.X, t), float.Lerp(a.Z, b.Z, t), float.Lerp(a.Off, b.Off, t));
    }
    private static Vector3 Full(float a, float v)
    {
        var r = Ring(v); var (s, c) = SinCos(a); float hang = Bump(v - .12f, .22f), chest = Bump(v - .56f, .10f), low = 1 - Easing.Smooth(Math.Clamp((v - .05f) / .3f, 0, 1));
        // Folds hang from the belt and open downward.
        float fold = hang * (.026f * Sin(a * 9 + 5.5f * Wave(c * 1.4f, s * 1.4f, 1401)) + .060f * Wave(c * 4 + 3, s * 4 + v * 2, 1402)) + chest * .035f * Sin(a * 8 + v * 26); float spread = low * .13f * Wave(c * 2.6f, s * 2.6f, 1403);
        float x = c * r.X * (1 + fold + spread), z = s * r.Z * (1 + fold + spread) + r.Off, y = r.Y;
        // Two thighs under the cloth, and a hollow between them.
        y += .030f * Bump(v - .22f, .09f) * (Bump(MathF.Abs(c) - .45f, .3f) - .6f) * Max(0, s);
        // The hood is open. Nobody looks out of it.
        float da = IEEERemainder(a - PI / 2, Tau), face = Bump(da, .62f) * Bump(v - .825f, .062f); face = Min(1, face * 1.5f); z -= face * (r.Z + .085f); x *= 1 - .25f * face; return new(x, y, z);
    }
    /// <summary>The front on top of the back, flat on the boards. All its folds run to the one point through which somebody left.</summary>
    private static Vector3 Gone(float a, float v)
    {
        var (s, c) = SinCos(a); float along = v < .72f ? v / .72f : 1 + (v - .72f) / .28f * .30f, z = .98f - 1.37f * along, wide = v < .415f ? float.Lerp(.35f, .205f, Easing.Smooth(v / .415f)) : v < .64f ? float.Lerp(.215f, .29f, (v - .415f) / .225f) : v < .72f ? float.Lerp(.31f, .115f, Easing.Smooth((v - .64f) / .08f)) : v < .9f ? .115f + .05f * Sin((v - .72f) / .18f * PI / 2) : .165f * Sqrt(Max(0, 1 - Pow((v - .9f) / .1f, 2)));
        float x = Sign(c) * Pow(Abs(c), .75f) * wide * (1 + .10f * Wave(z * 5, c > 0 ? 3 : 9, 1404)); z += .045f * Wave(x * 5, v * 3, 1405); return Lies(x, z, s, v > .72f ? .9f : 1);
    }
    private static Vector3 Lies(float x, float z, float up, float strength)
    {
        const float from = .02f; float dz = z - from, far = Sqrt(x * x + dz * dz), turn = Atan2(x, Abs(dz) + .05f) * (dz < 0 ? -1 : 1); float warp = 1.1f * Wave(x * 4, z * 4, 1406), ridge = Pow(.5f + .5f * Sin(turn * 11 + warp * 2 + (dz < 0 ? 2 : 0)), 2.6f), small = Pow(.5f + .5f * Sin(turn * 27 + warp * 5), 2);
        float high = (.006f + .070f * ridge * (.35f + .65f * Wave(x * 2.5f + 4, z * 2.5f, 1407) + .3f) + .010f * small) * Easing.Smooth(Math.Clamp(far / .16f, 0, 1)); high = Max(.004f, high * strength); return new(x, .003f + Max(0, .35f + .65f * up) * high * (up > -.4f ? 1 : 0) + (up > 0 ? .004f : 0), z);
    }
    private static Vector3 Sleeve(float side, float u, float v, float k)
    {
        // v from the shoulder to the opening, u round it, beginning below.
        var (s, c) = SinCos(u * Tau); Vector3 A = new(.185f, .600f, -.035f), B = new(.300f, .430f, .015f), C = new(.205f, .315f, .185f), D = new(.075f, .325f, .275f); float w = 1 - v; var p = w * w * w * A + 3 * w * w * v * B + 3 * w * v * v * C + v * v * v * D; var way = Vector3.Normalize(3 * w * w * (B - A) + 6 * w * v * (C - B) + 3 * v * v * (D - C)); var out_ = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way));
        float thick = float.Lerp(.075f, .040f, v), high = float.Lerp(.075f, .155f, v * v * (3 - 2 * v)); float folds = 1 + .10f * v * Sin(u * Tau * 4 + v * 9); var full = p + out_ * (s * thick * folds) + new Vector3(0, -c * high - (high - .075f) * .80f + .02f * v * Sin(v * 11 + s * 2), 0);
        float reach = float.Lerp(.20f, .47f, v), half = float.Lerp(.115f, .165f, v), z = -.215f + .56f * v - c * half * -1; var flat = Lies(reach + .03f * Wave(v * 4, side * 3, 1408), z + .03f * Wave(v * 5, side * 7 + c, 1409), s, .8f); flat.Y += .006f; var both = Vector3.Lerp(flat, full, k); return both with { X = both.X * side };
    }

    private static Mesh Make(float k)
    {
        var points = new List<Vertex>(); var faces = new List<uint>();
        void Net(int wide, int high, Func<float, float, Vector3> at, Func<float, float, Vector3, Vector4> dye, bool turned)
        {
            uint from = (uint)points.Count; for (int r = 0; r <= high; r++) for (int c = 0; c <= wide; c++)
            {
                float u = c / (float)wide, v = r / (float)high; const float e = .006f; var x = at(u + e, v) - at(u - e, v); var y = at(u, Min(1, v + e)) - at(u, Max(0, v - e)); var n = Vector3.Cross(y, x); if (turned) n = -n; n = n.LengthSquared() > 1e-16f ? Vector3.Normalize(n) : Vector3.UnitY; if (k < .2f && at(u, v).Y > .01f && n.Y < 0) n = -n;
                points.Add(new(at(u, v), n, dye(u, v, n), new(u, v))); if (r < high && c < wide) { uint a = from + (uint)(r * (wide + 1) + c), b = a + (uint)wide + 1; faces.AddRange(turned ? [a, b + 1, b, a, a + 1, b + 1] : [a, b, b + 1, a, b + 1, a + 1]); }
            }
        }
        // How open: what looks up, and what stands out of the folds.
        float Open(Vector3 p, Vector3 n) => Math.Clamp(.55f + .35f * n.Y + (1 - k) * (p.Y - .012f) * 14, .15f, 1);
        Net(72, 48, (u, v) => Vector3.Lerp(Gone(u * Tau, v), Full(u * Tau, v), k), (u, v, n) => { float face = Min(1, Bump(IEEERemainder(u * Tau - PI / 2, Tau), .50f) * Bump(v - .825f, .052f) * 1.7f); return new(0, Open(Vector3.Lerp(Gone(u * Tau, v), Full(u * Tau, v), k), n), face, k * (v < .4f ? .5f + .5f * (1 - v / .4f) * Math.Clamp(v / .05f, 0, 1) : v < .7f ? .35f : .55f)); }, false);
        foreach (int s in (int[])[-1, 1]) Net(20, 16, (u, v) => Sleeve(s, u, v, k), (u, v, n) => new(1, Open(Sleeve(s, u, v, k), n), 0, k * v), s > 0);
        // The sleeve's own numbers: x along it, y round it.
        for (int i = 73 * 49; i < points.Count; i++) points[i] = points[i] with { UV = new(points[i].UV.Y, points[i].UV.X) };
        return new([.. points], [.. faces]) { Shading = Look };
    }

    public static void Draw(Canvas canvas, List<Instance>?[] at, RenderPass passes) { for (int k = 0; k < at.Length; k++) if (at[k] is { Count: > 0 } list) canvas.Scene.Batches.Add(new(At(k), [.. list]) { Id = "choir-robe-" + k, Passes = passes, ShadowCascades = 1 }); }
}
