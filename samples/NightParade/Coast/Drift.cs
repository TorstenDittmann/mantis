using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Homes.Maker;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>What the sea has left on the beach of Amagaura: ropes of weed along the edges of the tides, shells, driftwood, and the furrows of the boats that are drawn up every evening.</summary>
internal static class Drift
{
    private static readonly Look Weed = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(new(.040f, .046f, .022f, 1), 0, .45f) }, Rust = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(new(.120f, .058f, .024f, 1), 0, .6f) };
    internal static readonly Look Shell = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(new(.70f, .60f, .50f, 1), 0, .6f) }, Damp = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(new(.105f, .090f, .080f, 1), 0, .55f) }, Heaped = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(new(.300f, .255f, .200f, 1), 0, 1) };
    private static readonly Look Grey = new("cedar", new Wear(.7f, .16f, .30f, .5f) { Uneven = 1, Relief = 1.2f, Tint = new(1.15f, 1.12f, 1.08f, 1) });
    private static readonly Vector3 Origin = Amagaura.On(0, 0, -30) with { Y = Isle.Sea };
    private static Vector3 At(float x, float z, float up = 0) { var p = Amagaura.On(x, 0, z); return p with { Y = Ground.Height(p.X, p.Z) + up } - Origin; }
    /// <summary>Where the beach has risen so far above the full sea, going inland from the water.</summary>
    private static float? Edge(float x, float high)
    {
        for (float z = -6; z > -62; z -= .5f) if (At(x, z).Y >= high) { float a = z + .5f, b = z; for (int i = 0; i < 7; i++) { float c = (a + b) / 2; if (At(x, c).Y < high) a = c; else b = c; } return a; } return null;
    }
    private static readonly House Lies = new("coast-drift", (m, _, _) =>
    {
        int n = 0; foreach (float high in (float[])[.42f, .72f, 1.36f]) for (float x = -46; x < 46; x += 1.25f, n++)
        {
            // It lies in heaps with gaps between them, and nothing under the pier, where people walk.
            float on = x + 1.2f * (Dice(n + 900) - .5f); if (Dice(n + 901) > .62f || Abs(on) < 1.6f || Edge(on, high + .05f * (Dice(n + 902) - .5f)) is not { } z) continue; var look = high > 1.2f || Dice(n + 903) < .3f ? Rust : Weed; int strings = 3 + (int)(4 * Dice(n + 904));
            for (int k = 0; k < strings; k++)
            {
                float a = (Dice(n * 7 + k) - .5f) * 1.5f, l = .30f + .75f * Dice(n * 7 + k + 300), wide = .022f + .050f * Dice(n * 7 + k + 600), cx = on + .5f * (Dice(n * 5 + k + 950) - .5f), cz = z + .26f * (Dice(n * 5 + k + 990) - .5f), bow = .22f * (Dice(n + k + 80) - .5f);
                m.Sheet(look, (u, v) => { float t = v - .5f, w = (u - .5f) * wide * 2 * (1 - Pow(Abs(t) * 2, 3)); float s = Sin(v * 9 + k) * .05f + bow * (1 - 4 * t * t); return At(cx + Cos(a) * l * t - Sin(a) * (w + s), cz + Sin(a) * l * t + Cos(a) * (w + s), .024f + .012f * k); }, 1, 5, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(Vector3.One * (.7f + .6f * Dice(n * 3 + k)), 1));
            }
            // Bladders, and now and then a shell.
            for (int k = 0; k < 2; k++) if (Dice(n * 11 + k) < .5f) m.Stone(look, At(on + .4f * (Dice(n + k * 5) - .5f), z + .2f * (Dice(n + k * 5 + 3) - .5f), .02f), new(.05f, .04f, .07f), n, .1f, null, 6);
        }
        for (int i = 0; i < 70; i++)
        {
            float x = 88 * (Dice(i + 1200) - .5f); if (Abs(x) < 1.4f || Edge(x, .34f + 1.05f * Pow(Dice(i + 1240), 1.6f)) is not { } z) continue; float turn = Dice(i + 1260) * Tau, r = .030f + .045f * Dice(i + 1270); var at = At(x, z, .004f); float tone = .75f + .45f * Dice(i + 1280);
            m.Sheet(Shell, (u, v) => { float a = (u - .5f) * 2.6f, d = r * (1 - .10f * Abs(Sin(a * 7))) * v; return at + new Vector3(Sin(a + turn) * d, r * .55f * (1 - v * v) + .002f, Cos(a + turn) * d); }, 6, 2, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(new Vector3(1, .93f, .86f) * tone * (v > .5f ? 1 : .78f), 1));
        }
        // Driftwood: grey, without bark, and as far up as the storm could throw it.
        foreach (var (x, long_, thick) in ((float, float, float)[])[(-31, 2.6f, .13f), (-8.4f, 1.4f, .07f), (13.5f, 3.1f, .15f), (27, 1.7f, .09f), (38, 2.2f, .11f)]) if (Edge(x, 1.40f) is { } z)
        {
            float a = .25f * Sin(x); var p = At(x - Cos(a) * long_ / 2, z - Sin(a) * long_ / 2, thick * .55f); var q = At(x + Cos(a) * long_ / 2, z + Sin(a) * long_ / 2, thick * .45f); m.Log(Grey, p, q, thick, thick * .55f, new(0, thick * .5f, .05f), null, .16f, 9); var fork = Vector3.Lerp(p, q, .62f); m.Log(Grey, fork, fork + new Vector3(.18f, .34f, .22f) * (long_ / 2.6f), thick * .45f, thick * .18f, default, null, .1f, 7);
        }
    }, 52) { Plain = 60, Casts = 0b0011 };

    /// <summary>A boat is pulled up on its keel. It leaves a dark furrow with a pale bank on each side, and beside it the feet of those who pulled.</summary>
    private static readonly House Furrows = new("coast-furrows", (m, _, _) =>
    {
        foreach (var (from, to, own) in ((float, float, int)[])[(-14.2f, -12.0f, 1), (-19.4f, -20.6f, 2), (-24.0f, -26.8f, 3), (9.5f, 12.5f, 4)]) if (Edge(to, .10f) is { } sea && Edge(from, 1.50f) is { } land)
        {
            (float X, float Z) Way(float v) => (float.Lerp(from, to, v) + .22f * Sin(v * 5 + own), float.Lerp(land, sea, v)); float Side(float v) => .21f + .03f * Sin(v * 31 + own * 3);
            Vector3 P(float v, float off, float up) { var (x, z) = Way(v); return At(x + off, z, up); }
            float Fades(float v) => Min(1, Min(v, 1 - v) * 9); m.Sheet(Damp, (u, v) => P(v, (u * 2 - 1) * Side(v) * Fades(v), .040f), 3, 40, Vector3.UnitY, (u, v) => new(u, v * 12), (u, _) => new(Vector3.One * (Abs(u - .5f) < .2f ? .72f : 1), 1));
            foreach (int s in (int[])[-1, 1]) m.Sheet(Heaped, (u, v) => P(v, s * (Side(v) + (-.02f + .15f * u) * Fades(v)), .022f + .055f * Sin(PI * u) * Fades(v) * (.6f + .4f * Sin(v * 47 + s + own))), 4, 44, Vector3.UnitY, (u, v) => new(u, v * 12));
            for (int k = 0; k < 22; k++) { float v = .06f + .88f * k / 22, off = (k % 2 * 2 - 1) * (.62f + .10f * Dice(k + own * 40)) + .06f; var (x, z) = Way(v); float cx = x + off, cz = z; m.Sheet(Damp, (u, w) => { float a = u * Tau, r = w * (.055f + .020f * Cos(a * 2)); return At(cx + Sin(a) * r, cz + Cos(a) * r * 2.1f, .038f); }, 9, 1, Vector3.UnitY, (u, w) => new(u, w)); }
        }
    }, 30) { Plain = 60, Casts = 0 };
    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Lies, Furrows]) yield return () => { while (house.Ahead()) { } }; }
    internal static void Draw(Canvas canvas) { if (Vector3.Distance(canvas.Eye, Origin) > 130) return; foreach (var house in (House[])[Lies, Furrows]) house.Draw(canvas, Matrix4x4.CreateTranslation(Origin)); }
}
