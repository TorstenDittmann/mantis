using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>Straw sandals for whoever stands: a sole, wound straw across it, and a strap that comes up between the toes.</summary>
internal static class Sandals
{
    /// <summary>How far the foot of the model is turned up so that it stands flat, and how far everybody sinks by that, the sole counted in.</summary>
    public const float Flat = .25f, Sinks = .012f, Thick = .015f;
    private static readonly PbrMaterial Straw = new(Vector4.One, 0, .88f);

    public static IEnumerable<SkinPart> Under(SkinnedModel body, Matrix4x4[] rest, Vector3 strap, bool fine)
    {
        foreach (var (side, s) in new[] { (".L", 1f), (".R", -1f) })
        {
            int foot = body.FindBone("foot" + side); var joint = rest[foot].Translation; var up = Quaternion.CreateFromAxisAngle(Vector3.UnitX, Flat); var at = new List<Vertex>(); var ix = new List<uint>(); Matrix4x4.Invert(rest[foot], out var undo);
            Vector3 Put(Vector3 p) => joint + Vector3.Transform(p, up);
            void Sheet(int a, int b, Func<float, float, Vector3> f, Func<float, float, Vector3> color)
            {
                uint start = (uint)at.Count; for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++) { float u = i / (float)a, v = j / (float)b; const float E = .004f; float w = Math.Clamp(v, E, 1 - E); var n = Vector3.Cross(f(u + E, w) - f(u - E, w), f(u, w + E) - f(u, w - E)); at.Add(new(Put(f(u, v)), Vector3.Transform(Vector3.Normalize(n + new Vector3(0, 1e-9f, 0)), up), new(color(u, v), 1), new(u, v))); }
                for (uint j = 0; j < b; j++) for (uint i = 0; i < a; i++) { uint q = start + j * (uint)(a + 1) + i, r = q + (uint)a + 1; ix.AddRange([q, q + 1, r + 1, q, r + 1, r]); }
            }
            // Slices from heel to toe, each a flat loop. Straw lies across, a finger wide, and is trodden dark under heel and ball.
            const float Top = -.0365f, Long = .118f, Row = Tau / .0095f;
            Vector3 Sole(float u, float v)
            {
                float z = -Cos(PI * v), a = Round_(u), x = Sin(a), y = Cos(a), wide = Pow(Max(0, 1 - Pow(Abs(z), 2.8f)), 1 / 2.8f) * (.040f + .004f * z), along = .058f + z * Long, thick = Thick / 2 * Min(1, wide / .012f);
                return new(wide * MathF.Sign(x) * Pow(Abs(x), .55f), Top - Thick / 2 + thick * MathF.Sign(y) * Pow(Abs(y), .45f) + (fine && y > 0 ? .0012f * Sin(along * Row) * Min(1, wide / .02f) : 0), along);
            }
            // Three of four corners lie above, for nobody sees a sole from below.
            static float Round_(float u) { float t = 2 * (u - .5f), far = Abs(t); return MathF.Sign(t) * PI * (far <= .75f ? far / 1.5f : .5f + (far - .75f) * 2); }
            Sheet(fine ? 16 : 8, fine ? 100 : 10, Sole, (u, v) => { var p = Sole(u, v); float line = fine ? .5f + .5f * Sin(p.Z * Row) : .6f, thread = fine ? .5f + .5f * Sin(p.X * 900 + MathF.Floor(p.Z * Row / Tau - .25f) * PI) : .5f, trodden = Max(Exp(-(p.X * p.X * 1500 + (p.Z - .115f) * (p.Z - .115f) * 900)), Exp(-(p.X * p.X * 1500 + (p.Z + .005f) * (p.Z + .005f) * 1400))); return new Vector3(.34f, .26f, .15f) * (.45f + .55f * line) * (.82f + .18f * thread) * (1 - .4f * trodden); });
            foreach (float t in (float[])[-1, 1])
            {
                Vector3[] way = [new(-s * .010f, -.034f, .138f), new(-s * .010f, .010f, .134f), new(-s * .006f + t * .012f, .0165f, .112f), new(t * .031f, .010f, .078f), new(t * .039f, -.014f, .045f), new(t * .0385f, -.040f, .026f)];
                Vector3 On(float v) { v = Math.Clamp(v, 0, 1) * (way.Length - 1); int k = Math.Min((int)v, way.Length - 2); return Curve(way[Math.Max(0, k - 1)], way[k], way[k + 1], way[Math.Min(way.Length - 1, k + 2)], v - k); }
                Sheet(fine ? 6 : 5, fine ? 16 : 10, (u, v) => { var g = Vector3.Normalize(On(v + .01f) - On(v - .01f)); var x = Vector3.Normalize(Vector3.Cross(g, new(.2f, 1, .1f))); var y = Vector3.Cross(g, x); return On(v) + (x * Cos(Tau * u) + y * Sin(Tau * u)) * (.0050f - .0012f * Sin(PI * v)); }, (_, _) => strap);
            }
            yield return new("sandal", new Mesh([.. at], [.. ix]) { Material = Straw }, [foot], [undo], [.. Enumerable.Repeat(new SkinWeights(0, 0, 0, 0, Vector4.UnitX), at.Count)], []);
        }
    }
    private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
}
