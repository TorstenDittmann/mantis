using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>What the muscles of a face do to every place on it. Millimetres. The names are those that the engine's faces know.</summary>
static class Moves
{
    static readonly Vector3 Hinge = new(0, -12, -80);
    static float Near(Vector3 m, float x, float y, float z, float r) => Exp(-Vector3.DistanceSquared(m, new(x, y, z)) / (r * r));

    /// <summary>How much the jaw takes a place along. The lips part along their seam, and the corners go half the way.</summary>
    static float Jaw(Vector3 m)
    {
        float x = Abs(m.X), corner = Smooth(8, 24.5f, x), over = m.Y - Head.Seam(Min(x, 27)), w; float beyond = Smooth(22.5f, 27, x), soft = 1 + 13 * Smooth(23, 44, x);
        float split = over > 0 ? .5f * corner * Smooth(17, 0, over) : Mix(1, .5f + .5f * Smooth(0, -13, over), corner); w = Mix(split, Smooth(soft * 1.1f, -soft * 1.1f, over + .3f) is var s ? Mix(split, s, Smooth(26, 40, x)) : 0, beyond);
        return w * Smooth(-80, -46, m.Z + .25f * Max(0, -66 - m.Y)) * Smooth(-150, -108, m.Y);
    }
    static Vector3 Open(Vector3 m, float degrees) { var d = m - Hinge; float a = degrees * PI / 180; return new(0, d.Y * Cos(a) - d.Z * Sin(a) - d.Y, d.Y * Sin(a) + d.Z * Cos(a) - d.Z); }
    public static Vector3 Whole(Vector3 m) => Open(m, 19);
    /// <summary>1 on her left side and 0 on the right, softly in the middle.</summary>
    static float Half(float x, float s) => Smooth(-5, 5, x * s);
    static float Upper(Vector3 m) => Smooth(-.05f, .05f, m.Y - Head.Seam(Min(Abs(m.X), 27)));
    static float Lips(Vector3 m, float r) => Exp(-(m.X * m.X / (27 * 27) + (m.Y + 66.5f) * (m.Y + 66.5f) / (r * r))) * Smooth(-22, -6, m.Z);

    /// <summary>The lids of one eye turn around its ball. Down is how far the upper one closes, up how far the lower one comes to meet it. What grows on the lid turns with its root.</summary>
    static Vector3 Lid(Vector3 m, float s, float down, float up, Vector3? grown = null)
    {
        var middle = Head.Eye with { X = Head.Eye.X * s }; var flip = new Vector3(s, 1, 1); var e = (m - middle) * flip; if (e.Z < -2 || Abs(e.X) > 18 || Abs(e.Y) > 16) return default;
        float x = Math.Clamp(e.X, -13.2f, 13), u = Head.Upper(x), l = Head.Lower(x), z = Sqrt(Max(9, Head.Ball * Head.Ball - x * x)), au = Atan2(u, z), al = Atan2(l, z), mid = (u + l) / 2, side = Smooth(17.5f, 12.5f, Abs(e.X)); float turn;
        if (e.Y > mid) turn = -(au - al) * down * Smooth(9.5f, .4f, e.Y - u) * side; else turn = (au - al) * up * Smooth(8, .4f, l - e.Y) * side;
        if (grown is { } g) e = (g - middle) * flip; var to = new Vector3(e.X, e.Y * Cos(turn) + e.Z * Sin(turn), e.Z * Cos(turn) - e.Y * Sin(turn));
        // A lid is thin: while it goes down it lies closer to the ball, and the skin under the brow comes after it, or one would see two balls.
        if (grown == null && down > 0 && e.Y > mid) { float shut = Clamp01(-turn / Max(.01f, au - al)), r = to.Length(); to *= Mix(1, Min(1, (Head.Ball + .95f) / r), shut); to.Z += 2.6f * down * down * Exp(-(e.Y - 10.5f) * (e.Y - 10.5f) / 22) * side; }
        return (to - e) * flip;
    }
    static (float Down, float Up) Lids(string name) => name[..^(name.EndsWith("Left") ? 4 : 5)] switch { "eyeBlink" => (.90f, .12f), "eyeWide" => (-.24f, -.05f), "eyeLookDown" => (.40f, -.12f), "eyeSquint" => (.16f, .24f), _ => default };
    public static Vector3 Lash(string name, Vector3 root, Vector3 at, float s) { var (down, up) = Lids(name); return Lid(root, s, down, up, at); }

    public static IEnumerable<(string Name, Func<Vector3, Vector3> By)> All()
    {
        yield return ("jawOpen", m => Open(m, 19) * Jaw(m));
        yield return ("mouthFunnel", m => { float l = Lips(m, 15); return new Vector3(-m.X * .16f, Upper(m) * 5.2f - (1 - Upper(m)) * 3.6f, 3.6f) * l; });
        yield return ("mouthPucker", m => { float l = Lips(m, 14); return new Vector3(-m.X * .36f, (m.Y + 66.5f) * -.06f, 5.5f - Abs(m.X) * .05f) * l; });
        yield return ("mouthRollLower", m => { float l = Lips(m, 9) * (1 - Upper(m)); return new Vector3(0, 1.9f, -3.0f) * l; });
        yield return ("mouthRollUpper", m => { float l = Lips(m, 9) * Upper(m); return new Vector3(0, -1.6f, -2.4f) * l; });
        yield return ("mouthShrugLower", m => new Vector3(0, 3.2f, 1.2f) * Near(m, 0, -82, 6, 19) * (1 - Upper(m)));
        yield return ("cheekPuff", m => new Vector3(Math.Sign(m.X) * 4.5f, 0, 3) * Near(m with { X = Abs(m.X) }, 40, -62, -8, 21));
        yield return ("browInnerUp", m => new Vector3(-Math.Clamp(m.X, -6, 6) * .12f, 6.2f, .3f) * Exp(-(m.X * m.X / 420 + (m.Y - 25) * (m.Y - 25) / 300)) * Smooth(-30, 0, m.Z) * Smooth(6, 16, m.Y));
        yield return ("mouthLeft", m => new Vector3(5.5f, 0, -1.2f * Math.Sign(m.X)) * Lips(m, 18)); yield return ("mouthRight", m => new Vector3(-5.5f, 0, 1.2f * Math.Sign(m.X)) * Lips(m, 18));
        foreach (var (side, s) in new[] { ("Left", 1f), ("Right", -1f) })
        {
            yield return ("eyeBlink" + side, m => Lid(m, s, .90f, .12f) + new Vector3(0, -1.0f, 0) * Near(m, s * 32, 10, 0, 9) * Smooth(4, 9, m.Y));
            yield return ("eyeWide" + side, m => Lid(m, s, -.24f, -.05f)); yield return ("eyeLookDown" + side, m => Lid(m, s, .40f, -.12f));
            yield return ("eyeSquint" + side, m => Lid(m, s, .16f, .24f) + new Vector3(0, 1.8f, .8f) * Near(m, s * 34, -15, -2, 10) * Smooth(-6, -10, m.Y));
            yield return ("cheekSquint" + side, m => new Vector3(s * .8f, 4.2f, 1.6f) * Near(m, s * 38, -31, 0, 17) * Smooth(-5, -13, m.Y));
            yield return ("browDown" + side, m => new Vector3(-s * 2.4f, -4.6f, .8f) * (Near(m, s * 16, 20, 7, 14) + .5f * Near(m, s * 36, 22, 3, 12)) * Smooth(6, 14, m.Y) * Half(m.X, s));
            yield return ("browOuterUp" + side, m => new Vector3(0, 5.6f, -.4f) * Near(m, s * 38, 24, 0, 18) * Smooth(6, 14, m.Y));
            yield return ("noseSneer" + side, m => new Vector3(0, 3.0f, .4f) * Near(m, s * 14, -33, 8, 10));
            yield return ("mouthSmile" + side, m => { float k = Near(m, s * 26, -68, -1, 17) + .45f * Near(m, s * 38, -52, -6, 17) * Smooth(-68, -58, m.Y); return new Vector3(s * 5.6f, 6.4f, -3.4f) * k * Half(m.X, s) + new Vector3(0, 0, -.8f) * Lips(m, 10) * Half(m.X, s); });
            yield return ("mouthFrown" + side, m => new Vector3(s * 1.2f, -5.2f, -.6f) * Near(m, s * 26, -69, -1, 14) * Half(m.X, s));
            yield return ("mouthStretch" + side, m => new Vector3(s * 6.2f, -1.2f, -3.2f) * Near(m, s * 26, -69, -1, 17) * Half(m.X, s));
            yield return ("mouthDimple" + side, m => new Vector3(s * 2.6f, .6f, -2.6f) * Near(m, s * 29, -67, -3, 10));
            yield return ("mouthPress" + side, m => { float o = m.Y - Head.Seam(Min(Abs(m.X), 27)); return new Vector3(0, -Math.Clamp(o, -3, 3) * .32f, -.9f) * Lips(m, 9) * Half(m.X, s); });
            yield return ("mouthUpperUp" + side, m => new Vector3(s * .6f, 4.6f, .5f) * Near(m, s * 10, -61, 11, 13) * Upper(m) * Half(m.X, s) * (1 - Smooth(14, 25, Abs(m.X))));
            yield return ("mouthLowerDown" + side, m => new Vector3(s * .6f, -4.6f, .3f) * Near(m, s * 10, -71, 10, 13) * (1 - Upper(m)) * Half(m.X, s) * (1 - Smooth(14, 25, Abs(m.X))));
        }
    }
}
