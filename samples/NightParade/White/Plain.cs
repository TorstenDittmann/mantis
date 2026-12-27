using System.Numerics;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.White;

/// <summary>Things that stand in Tokowa many times, made of as little as one can see: only the ends of the logs, one band for a hoop, one skin for a basket.</summary>
internal static class Plain
{
    private static float Dice(int k) => Maker.Dice(k, 1360);

    /// <summary>Split wood along a wall, as wide and high as it says. Its ends look along Z, and behind them it is only dark.</summary>
    public static void Rick(Maker m, float wide, float high, float deep, int seed)
    {
        const float row = .096f, each = .104f; int rows = (int)(high / row), many = (int)(wide / each); float z = deep / 2, back = z - .09f; void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to) => m.Quad(Looks.Dark, a, b, c, d, to, Vector4.One, default, new(0, 1), Vector2.One, new(1, 0));
        float l = .02f, r = many * each - .02f, top = rows * row - .03f; Side(new(l, 0, back), new(r, 0, back), new(r, top, back), new(l, top, back), Vector3.UnitZ); Side(new(l, 0, -z), new(l, 0, back), new(l, top, back), new(l, top, -z), -Vector3.UnitX); Side(new(r, 0, -z), new(r, 0, back), new(r, top, back), new(r, top, -z), Vector3.UnitX);
        for (int y = 0; y < rows; y++) for (int i = 0; i < many; i++)
        {
            int k = seed * 977 + y * 61 + i; bool last = y == rows - 1; if (last && Dice(k + 9) > .8f) continue; float half = each * (.44f + .05f * Dice(k)), h = row * (.45f + .05f * Dice(k + 1)), out_ = z + .035f * (Dice(k + 2) - .5f); var c = new Vector3((i + .5f) * each, (y + .5f) * row, out_); bool turned = Dice(k + 3) > .5f; float up = turned ? 1 : .45f + .4f * Dice(k + 4), low = turned ? .45f + .4f * Dice(k + 5) : 1;
            Vector3 A = c + new Vector3(-half * low, -h, 0), B = c + new Vector3(half * low, -h, 0), C = c + new Vector3(half * up, h, 0), D = c + new Vector3(-half * up, h, 0), in_ = new(0, 0, last || i == 0 || i == many - 1 ? -deep * .96f : -.12f); float u = Dice(k + 6) * 5; var tone = Vector3.Lerp(new(1.08f, .90f, .68f), new(.66f, .58f, .50f), Dice(k + 7)) * (.50f + .34f * Dice(k + 8));
            m.Quad(Looks.Clean, A, B, C, D, Vector3.UnitZ, new(tone, 1), new(u, u), new(u + .03f, u), new(u + .03f, u + .1f), new(u, u + .1f)); var bark = new Vector4(new Vector3(.52f, .44f, .36f) * (.6f + .6f * Dice(k + 10)), 1); float v = -in_.Z;
            m.Quad(Looks.Cedar, D, C, C + in_, D + in_, Vector3.UnitY, bark, new(u, 0), new(u, .1f), new(u + v, .1f), new(u + v, 0)); if (m.Coarse) continue; m.Quad(Looks.Cedar, A, D, D + in_, A + in_, -Vector3.UnitX, bark, new(u, 0), new(u, .1f), new(u + v, .1f), new(u + v, 0)); m.Quad(Looks.Cedar, B, C, C + in_, B + in_, Vector3.UnitX, bark, new(u, 0), new(u, .1f), new(u + v, .1f), new(u + v, 0));
        }
    }

    /// <summary>A tub with staves, two hoops and water in it.</summary>
    public static void Tub(Maker m, float r, float high, float water)
    {
        int n = (int)(r * Tau / .085f); for (int i = 0; i < n; i++)
        {
            float a = i * Tau / n, b = (i + .97f) * Tau / n; bool ear = i == 0 || i == n / 2; float y = ear ? high * 1.42f : high; Vector3 P(float t, float q, float up) => new(Cos(t) * q, up, Sin(t) * q); var o = P((a + b) / 2, 1, 0); var tone = new Vector4(new Vector3(.95f, .9f, .82f) * (.82f + .3f * Dice(i + n)), 1); float u = i * .3f;
            m.Quad(Looks.Hinoki, P(a, r * .95f, 0), P(b, r * .95f, 0), P(b, r, y), P(a, r, y), o, tone, new(0, u), new(0, u + .08f), new(y, u + .08f), new(y, u)); m.Quad(Looks.Hinoki, P(a, r - .017f, y), P(b, r - .017f, y), P(b, r, y), P(a, r, y), Vector3.UnitY, tone * .8f, new(0, u), new(0, u + .08f), new(.02f, u + .08f), new(.02f, u)); float low = high * water; m.Quad(Looks.Hinoki, P(a, r - .017f, low), P(b, r - .017f, low), P(b, r - .017f, y), P(a, r - .017f, y), -o, tone * .7f, new(0, u), new(0, u + .08f), new(y - low, u + .08f), new(y - low, u));
        }
        foreach (float y in (float[])[.18f, .72f]) { float q = r * (.95f + .05f * y); m.Sheet(Looks.Bamboo, (u, v) => { float a = u * Tau, b = (v - .5f) * PI; float rr = q + .004f + .010f * Cos(b); return new(Cos(a) * rr, high * y + .019f * Sin(b), Sin(a) * rr); }, 20, 3, Vector3.UnitY, (u, v) => new(u * Tau * q, v * .05f), null, (u, _, _) => new(Cos(u * Tau), 0, Sin(u * Tau))); }
        m.Sheet(Looks.Water, (u, v) => new(Cos(u * Tau) * v * r * .97f, high * water, Sin(u * Tau) * v * r * .97f), 20, 1, Vector3.UnitY, (u, v) => new(u, v)); m.Timber(Looks.Hinoki, new(-r * 1.05f, high * 1.30f, 0), new(r * 1.05f, high * 1.30f, 0), .03f, .024f, Vector3.UnitY, null, 0);
    }

    /// <summary>A flat basket: one skin with the bands woven into its light and dark, and a rim.</summary>
    public static void Basket(Maker m, float r, float high)
    {
        const int around = 40; int rows = Math.Max(4, (int)(high / .024f)); Vector3 At(float a, float t, float o) { float rr = r * (.72f + .28f * Sin(t * PI / 2)) + o; return new(Cos(a) * rr, .006f + t * high, Sin(a) * rr); }
        foreach (int s in (int[])[1, -1]) m.Sheet(Looks.Bamboo, (u, v) => At(u * Tau, v, s * .003f + .0035f * Cos(u * around * PI + (int)(v * rows + .5f) * PI)), around, rows, Vector3.UnitY, (u, v) => new(v * high, u * Tau * r), (u, v) => new(Vector3.One * (((int)(u * around + .5f) + (int)(v * rows + .5f)) % 2 == 0 ? 1.05f : .62f) * (s > 0 ? 1 : .6f), 1), (u, v, _) => Vector3.Normalize(new Vector3(Cos(u * Tau), .1f, Sin(u * Tau)) * s));
        m.Sheet(Looks.Bamboo, (u, v) => At(u * Tau, 0, 0) with { Y = .010f } * new Vector3(v, 1, v), 20, 2, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(.6f, .58f, .55f, 1)); var rim = new Vector3[25]; for (int i = 0; i <= 24; i++) rim[i] = At(i * Tau / 24, 1, 0); m.Tube(Looks.Bamboo, rim, _ => .011f, null, 5, null, 0, false, .05f);
    }

    /// <summary>A pole of bamboo without its knots, for fences.</summary>
    public static void Pole(Maker m, Vector3 a, Vector3 b, float radius, float tone = 1) => m.Tube(Looks.Bamboo, [a, b], _ => radius, new Vector3(tone), 5, null, 0, true, .125f);
}
