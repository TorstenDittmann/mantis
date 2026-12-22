using System.Numerics;
using static System.MathF;
using static Shape;

/// <summary>
/// The openings of a window's stone tracery on its plane, as the distance to the nearest one, negative inside. Tabulated once, because the
/// flames and swirls are made of many circles. The glass is painted from the same table, so every pane fits its hole.
/// </summary>
sealed class Tracery
{
    readonly float[] _far; readonly byte[] _pane; readonly int _wide, _tall; readonly Vector2 _low; const float Cell = .0125f;
    Tracery(Vector2 low, Vector2 high, Func<Vector2, (float Far, int Pane)> shape)
    {
        _low = low; _wide = (int)((high.X - low.X) / Cell) + 2; _tall = (int)((high.Y - low.Y) / Cell) + 2; _far = new float[_wide * _tall]; _pane = new byte[_wide * _tall];
        Parallel.For(0, _tall, y => { for (int x = 0; x < _wide; x++) { var (far, pane) = shape(low + new Vector2(x, y) * Cell); (_far[y * _wide + x], _pane[y * _wide + x]) = (far, (byte)pane); } });
    }
    public float At(Vector2 p)
    {
        var q = (p - _low) / Cell; int x = Math.Clamp((int)q.X, 0, _wide - 2), y = Math.Clamp((int)q.Y, 0, _tall - 2), i = y * _wide + x; float u = Math.Clamp(q.X - x, 0, 1), v = Math.Clamp(q.Y - y, 0, 1);
        return float.Lerp(float.Lerp(_far[i], _far[i + 1], u), float.Lerp(_far[i + _wide], _far[i + _wide + 1], u), v);
    }
    public int Pane(Vector2 p) { var q = (p - _low) / Cell; return _pane[Math.Clamp((int)(q.Y + .5f), 0, _tall - 1) * _wide + Math.Clamp((int)(q.X + .5f), 0, _wide - 1)]; }

    /// <summary>A pointed arch: upright jambs up to the spring, then two arcs. Offsets of it are pointed arches again.</summary>
    public static float Pointed(Vector2 p, float half, float spring, float radius)
    {
        float x = Abs(p.X), y = p.Y - spring; return y <= 0 ? x - half : new Vector2(x + radius - half, y).Length() - radius;
    }
    /// <summary>A flame between two points: a thin tail, a round belly and a tip, bent sideways.</summary>
    static float Flame(Vector2 p, Vector2 tail, Vector2 tip, float wide, float bend)
    {
        var along = tip - tail; var side = new Vector2(-along.Y, along.X); float d = 9; const int n = 44;
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n, belly = t < .62f ? Pow(t / .62f, .85f) : Sqrt(Max(0, 1 - Pow((t - .62f) / .38f, 1.7f))); var c = tail + along * t + side * (bend * Sin(PI * t) + bend * .5f * Sin(Tau * t));
            d = Min(d, Vector2.Distance(p, c) - wide * belly);
        }
        return d;
    }

    // ---- the side windows: two lights with cusped heads, two flames that lean together and a wheel of three in the point
    public const float Half = 1.45f, Sill = 5.0f, Spring = 12.06f, Bend = 3.5f;
    public static readonly float Apex = Spring + Sqrt(Bend * Bend - (Bend - Half) * (Bend - Half));
    static readonly Lazy<Tracery> LancetTable = new(() => new(new(-1.7f, 4.4f), new(1.7f, 15.3f), p =>
    {
        float d = 9; int pane = 0; void Hole(float far, int id) { if (far < d) (d, pane) = (far, id); }
        int side = p.X < 0 ? 0 : 1; var a = new Vector2(Abs(p.X), p.Y);
        // A light: straight below, and above five foils that a pointed arch holds together.
        var l = a - new Vector2(.725f, 11.15f); float light = l.Y < 0 ? Abs(l.X) - .61f : 9;
        float foils = Min(Min(Circle(l, new(0, .66f), .27f), Circle(new(Abs(l.X), l.Y), new(.29f, .36f), .27f)), Min(Circle(new(Abs(l.X), l.Y), new(.345f, .0f), .265f), Box(l - new Vector2(0, .22f), new(.26f, .36f))));
        Hole(Min(light, Max(foils, -l.Y - .02f)), 1 + side);
        Hole(Flame(a, new(.085f, 12.10f), new(1.10f, 12.86f), .205f, .20f), 3 + side);
        Hole(Flame(a, new(.90f, 13.02f), new(.80f, 13.78f), .115f, .02f), 8 + side); Hole(Flame(p, new(0, 14.24f), new(0, 14.72f), .115f, 0), 10);
        // The wheel.
        var c = p - new Vector2(0, 13.50f); float ring = c.Length() - .63f; for (int k = 0; k < 3; k++) { var q = Turn(c, k * Tau / 3 + .5f); Hole(Max(Flame(q, new(.055f, -.12f), new(.47f, .30f), .225f, .36f), ring), 5 + k); }
        return (Max(d, Pointed(p, Half - .07f, Spring, Bend)), pane);
    }));
    public static Tracery Lancet => LancetTable.Value;

    // ---- the rose: a wheel of six flames that turns one way, inside twelve that turn the other way
    public const float Rose = 4.5f;
    static readonly Lazy<Tracery> RoseTable = new(() => new(new(-4.8f), new(4.8f), p =>
    {
        float d = 9; int pane = 0; void Hole(float far, int id) { if (far < d) (d, pane) = (far, id); }
        Vector2 Ray(float r, float a) => new(r * Cos(a), r * Sin(a)); float r = p.Length(), at = Atan2(p.Y, p.X);
        Hole(Min(Circle(Fold(p, 5, out _, PI / 2), new(.23f, 0), .185f), r - .22f), 1);
        int n = (int)Round(at / (Tau / 6)); for (int k = n - 2; k <= n + 1; k++) { float a = k * Tau / 6 + .1f; Hole(Flame(p, Ray(.60f, a), Ray(2.20f, a + .92f), .63f, .17f), 2 + (k % 6 + 6) % 6); }
        for (int k = n - 1; k <= n + 1; k++) { float a = k * Tau / 6 + .47f; Hole(Flame(p, Ray(1.45f, a), Ray(2.30f, a + .06f), .15f, .10f), 8 + (k % 6 + 6) % 6); }
        n = (int)Round(at / (Tau / 12)); for (int k = n - 1; k <= n + 2; k++) { float a = k * Tau / 12 + .05f; Hole(Flame(p, Ray(2.42f, a), Ray(4.28f, a - .36f), .69f, -.13f), 14 + (k % 12 + 12) % 12); }
        for (int k = n - 1; k <= n + 1; k++) { float a = k * Tau / 12 - .013f; var c = Fold(p - Ray(4.07f, a), 3, out _, a); Hole(Min(Circle(c, new(.105f, 0), .105f), (p - Ray(4.07f, a)).Length() - .10f), 26 + (k % 12 + 12) % 12); }
        return (Max(d, r - Rose + .10f), pane);
    }));
    public static Tracery Wheel => RoseTable.Value;

    /// <summary>The stone between the openings: a flat fillet, a hollow and a roll on top, the same on both sides.</summary>
    public static float Bars(float hole, float z, float thick)
    {
        float o = Math.Clamp(hole, 0, .14f), half = thick * (o < .010f ? .34f : o < .055f ? .34f + .36f * Sqrt((o - .010f) / .045f) : o < .064f ? .72f : .72f + .28f * Sqrt(Max(0, 1 - Pow((Min(o, .095f) - .095f) / .031f, 2))));
        return Meet(-hole, (Abs(z) - half) * .72f, .008f);
    }
}
