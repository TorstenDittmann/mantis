using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.ApeClay;
using static MantisProject.Great.Grain;

namespace MantisProject.Great;

/// <summary>
/// The moving things of the face: a long upper lip that can roll up over the eyes, as the old books say of the hihi and as geladas really do,
/// eyes, lids, teeth, tongue and ears, and the shapes that skin and lip take together.
/// </summary>
internal static class ApeFace
{
    /// <summary>brow: anger. lift: surprise. snarl: the nose wrinkles and the teeth show. grin: the corners go up. pout: the lips go forward. out, over: the lip rolls up, first halfway and then over the eyes.</summary>
    public static readonly string[] Shapes = ["brow", "lift", "snarl", "grin", "pout", "out", "over"];

    /// <summary>What a vertex is, in the blue of its color.</summary>
    public const int Skin = 0, Horn = 1, EyeBall = 2, Tooth = 3, Wet = 4, Tongue = 5;

    // ---------------------------------------------------------------- shapes of the skin

    /// <summary>How far a point of the face moves in a shape. Points are measured from the middle of the head.</summary>
    public static Vector3 Move(string shape, Vector3 p)
    {
        float x = Abs(p.X), side = p.X < 0 ? -1 : 1;
        float Near(float ax, float ay, float az, float wide) => Hill((new Vector3(x, p.Y, p.Z) - new Vector3(ax, ay, az)).Length(), wide);
        Vector3 To(float ox, float oy, float oz, float much) => new(ox * side * much, oy * much, oz * much);
        float middle = Smooth(0, .012f, x);
        switch (shape)
        {
            case "brow": return To(-.006f * middle, -.017f, -.006f, Near(.036f, .062f, -.180f, .034f)) + To(0, -.006f, -.002f, Near(.10f, .055f, -.14f, .04f)) + To(-.004f * middle, .007f, -.004f, Near(.070f, -.026f, -.165f, .030f));
            case "lift": return To(0, .016f, .002f, Near(.060f, .066f, -.165f, .045f)) + To(0, .011f, .002f, Near(.03f, .115f, -.14f, .05f));
            case "snarl": return To(.004f * middle, .016f, .006f, Near(.034f, -.060f, -.272f, .036f)) + To(.005f * middle, .013f, -.006f, Near(.072f, -.045f, -.195f, .036f)) + To(0, .010f, .006f, Near(.075f, -.120f, -.215f, .035f));
            case "grin": return To(.016f, .024f, .020f, Near(.104f, -.150f, -.125f, .042f)) + To(.008f, .014f, -.004f, Near(.095f, -.045f, -.140f, .040f)) + To(.010f, .006f, .008f, Near(.092f, -.215f, -.080f, .040f));
            case "pout": return To(-.014f, 0, -.012f, Near(.104f, -.150f, -.125f, .045f)) + new Vector3(0, -.004f, -.014f) * Near(0, -.09f, -.27f, .05f);
            default: return default;
        }
    }

    public static MorphTarget[] Bend(Hide skin, params string[] shapes) => [.. shapes.Select(s => new MorphTarget(s, [.. skin.At.Select(p => { var m = Move(s, p - Head); return m.Length() < .0002f ? default : m; })]))];

    // ---------------------------------------------------------------- the upper lip

    private const int LipColumns = 96, LipRow = 56; private const float LipEdge = .50f, LipTurn = .60f;
    private static Vector3 Round(float a, float r, float y) => new(Sin(a) * r, y, -.07f - Cos(a) * r);

    /// <summary>The lip as a sheet that runs down its outside, round the edge and up its wet inside to the gums.</summary>
    public static MorphTarget[] Lip(Flesh flesh)
    {
        var face = HeadClay(true); int first = flesh.Vertices.Count;
        float Reach(float a, float y) { var far = Head + Round(a, .40f, y); return .40f - Vector3.Distance(face.Land(far, new(-Sin(a), 0, Cos(a)), .39f), far); }
        // Reach is asked for often, so it is looked up in a table over angle and height.
        const int Na = 80, Ny = 120; const float Low = -.21f, High = .16f; var table = new float[(Na + 1) * (Ny + 1)];
        Backstage.For(0, Na + 1, i => { for (int j = 0; j <= Ny; j++) table[i * (Ny + 1) + j] = Reach(i / (float)Na * 1.35f, float.Lerp(Low, High, j / (float)Ny)); });
        float R(float a, float y) { float i = Math.Clamp(Abs(a) / 1.35f, 0, .9999f) * Na, j = Math.Clamp((y - Low) / (High - Low), 0, .9999f) * Ny; int m = (int)i, n = (int)j; float T(int p, int q) => table[p * (Ny + 1) + q]; return float.Lerp(float.Lerp(T(m, n), T(m, n + 1), j - n), float.Lerp(T(m + 1, n), T(m + 1, n + 1), j - n), i - m); }

        Vector3 At(string shape, float u, float v)
        {
            float x = u * 2 - 1, wide = Abs(x), a = x * LipWide; var (top, low) = LipRows(wide); low += .0035f * (Grain.At(new(x * 5, 3, 1)) - .5f) * 2; float thick = .0165f * (1 - .55f * wide * wide * wide);
            // The way down the lip, from a little above its root to the edge, and whether this is the wet side.
            float s = v < LipEdge ? v / LipEdge : v < LipTurn ? 1 : 1 - (v - LipTurn) / (1 - LipTurn), turn = Math.Clamp((v - LipEdge) / (LipTurn - LipEdge), 0, 1); s = s * 1.12f - .12f;
            var (outer, inner) = Side(s); float sink = .0110f * Smooth(.10f, -.10f, s) + .0070f * Smooth(.90f, 1, wide); outer.X -= sink; float fold = Smooth(.12f, .45f, s) * (1 - wide * wide); outer.X += fold * (.0016f * Cos(x * 34 + 3.2f * Grain.At(new(x * 6, s * 3, 5))) * Smooth(.03f, .16f, wide) - .0042f * Hill(x, .055f) * Smooth(1.05f, .6f, s) + .0022f * Hill(wide - .115f, .06f) + .0030f * (Grain.At(new(x * 11, s * 4, 9)) - .5f));
            // The edge is round and a little swollen.
            var q = Vector2.Lerp(outer, inner, .5f - .5f * Cos(turn * PI)); if (turn is > 0 and < 1) { var over = Side(1.0f).Outer - Side(.93f).Outer; q += Vector2.Normalize(over) * Sin(turn * PI) * thick * .55f; }
            var p = Round(a * (shape == "pout" ? 1 - .22f * Smooth(0, 1, s) : 1), q.X, q.Y); return p + (shape is "out" or "over" ? default : Move(shape, p));

            (Vector2 Outer, Vector2 Inner) Side(float s)
            {
                float d = Math.Max(0, s), y = float.Lerp(top, low, s); float swell = .0045f * Hill(s - .86f, .16f) * (1 - wide * wide);
                var rest = new Vector2(R(a, y) + swell, y); var within = new Vector2(rest.X - thick, y); var root = new Vector2(R(a, top), top); float side = 1 - Pow(wide, 5);
                if (shape == "snarl") { float lift = Hill(wide - .42f, .30f) * d; rest += new Vector2(.012f * lift, .040f * lift); within += new Vector2(.010f * lift, .040f * lift); }
                else if (shape == "pout") { float go = d * d * (1 - wide * wide); rest += new Vector2(.055f * go, .012f * go); within += new Vector2(.055f * go, .012f * go); }
                else if (shape is "out" or "over")
                {
                    // From the gums the wet side turns down and then out as the lip rolls.
                    float roll = Smooth(0, .24f, d); Vector2 Off(float to) { var (sin, cos) = SinCos(-PI + to * roll); return new Vector2(cos, sin) * thick * (.62f + .3f * (1 - roll)); }
                    Vector2 o, i;
                    if (shape == "out") { o = root + new Vector2(.125f * d, -.018f * Sin(d * PI) + .018f * d * d); i = o + Off(PI * .5f); }
                    else
                    {
                        float t = Math.Clamp((d - .16f) / .84f, 0, 1), end = float.Lerp(.112f, -.030f, Pow(wide, 2.1f)) + .012f * (Grain.At(new(x * 4, 7, 2)) - .5f) * 2, h = float.Lerp(top + .002f, end, t);
                        // It lies on the nose and on the brow and hangs over the hollow between them.
                        float lie = 0, all = 0; for (int k = -5; k <= 5; k++) for (int g = -2; g <= 2; g++) { float r = R(a + g * .07f, h + k * .010f) - Abs(k) * .0024f, w = Exp(r * 190); lie += r * w; all += w; } lie = lie / all + .015f + .006f * Sin(t * PI);
                        var fold = root + new Vector2(.020f * Sin(Min(1, d / .16f) * PI / 2), -.012f * Sin(Min(1, d / .16f) * PI)); o = Vector2.Lerp(fold, new(lie, h), Smooth(.05f, .30f, d)); i = o + Off(PI);
                    }
                    rest = Vector2.Lerp(rest, o, side * Smooth(-.02f, .04f, s)); within = Vector2.Lerp(within, i, side);
                }
                return (rest, within);
            }
        }

        Vector3[] Net(string shape) => Flesh.Net(LipColumns, LipRow, false, (u, v) => Head + At(shape, u, v));
        var still = Net("rest"); var normal = Flesh.Normals(LipColumns, LipRow, false, still, false);
        flesh.Sheet(LipColumns, LipRow, false, (u, v) => Head + At("rest", u, v), (u, v) => new(Skull, 1), (u, v) => new(.55f + .35f * Smooth(1, .2f, Abs(u * 2 - 1)), v < LipEdge ? 1 : .9f, Skin, -Smooth(LipEdge - .045f, LipEdge + .05f, v)), new(.27f, .17f));
        int count = flesh.Vertices.Count, wide_ = (LipColumns + 1) * (LipRow + 1);
        return [.. Shapes.Select(s =>
        {
            var move = new Vector3[count]; var turn = new Vector3[count]; var net = Net(s); var way = Flesh.Normals(LipColumns, LipRow, false, net, false);
            for (int i = 0; i < wide_; i++) { move[first + i] = net[i] - still[i]; turn[first + i] = way[i] - normal[i]; }
            return new MorphTarget(s, move, turn);
        })];
    }

    // ---------------------------------------------------------------- eyes, teeth, tongue and ears

    public const float EyeSize = .0305f;

    public static void Parts(Flesh flesh)
    {
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 S(Vector3 v) => Head + Side(v, side);
            // The color says where on the ball a point is, and the shader paints iris and pupil there.
            flesh.Sheet(40, 28, true, (u, v) => { var (a, b) = SinCos(-u * Tau); var (r, z) = SinCos(PI * v * (.35f + .65f * v)); float bulge = 1 + .05f * Smooth(.55f, .15f, v * (.35f + .65f * v) * PI); return S(EyeAt) + new Vector3(b * r, a * r, -z) * EyeSize * bulge; }, (_, _) => new(Eye + side, 1),
                (u, v) => { var (a, b) = SinCos(-u * Tau); var (r, z) = SinCos(PI * v * (.35f + .65f * v)); return new(b * r * .5f + .5f, a * r * .5f + .5f, EyeBall, z); }, new(.09f, .09f), true);
            // A lid is half a shell around the eye. It turns down to shut it, and the one below turns up.
            for (int l = 0; l < 2; l++)
            {
                int low = l; flesh.Sheet(24, 12, false, (u, v) =>
                {
                    var (sin, cos) = SinCos(PI * (u * 1.02f - .01f)); float over = v * PI * .62f; var (up, front) = SinCos(over); float thick = 1.035f + .075f * Smooth(0, .20f, v) - .03f * Smooth(.4f, 1, v);
                    // The edge itself is thick and rolls in.
                    return S(EyeAt) + new Vector3(cos, sin * up * (low == 0 ? 1 : -1), -sin * front) * EyeSize * thick;
                }, (_, _) => new(Lid + side * 2 + low, 1), (u, v) => new(.75f, .35f + .65f * Smooth(0, .25f, v), Skin, 0), new(.08f, .05f), low == 0);
            }
            // The ear is a cup with a rolled rim.
            for (int f = 0; f < 2; f++)
            {
                int face = f; Vector3 Cup(float r, float a) { var (n, c) = SinCos(a); float lobe = 1 + .10f * n - .12f * Smooth(.3f, 1, -n); var p = new Vector3(.046f * r * c * lobe, .060f * r * n * lobe, -.018f * r * r + .008f * Smooth(.82f, 1, r) - .006f * Hill(r - .55f, .11f) * Smooth(-.4f, .6f, n) + (face == 0 ? -.0016f : .0016f) * (1 - r * r * r * r)); p = Vector3.Transform(p, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -1.05f)); return S(EarAt + p + new Vector3(.028f, .012f, 0)); }
                flesh.Sheet(30, 12, true, (u, v) => Cup(Max(v, .002f), u * Tau), (_, _) => new(Ear + side, 1), (u, v) => new(.30f, .35f + .65f * v, Skin, 0), new(.20f, .05f), (side == 1) == (face == 1));
            }
            // Teeth stand in the arch of the gums. The dagger behind the front ones is what one remembers.
            float[] along = [.12f, .36f, .66f, .90f, 1.08f, 1.24f, 1.38f], upper = [.027f, .026f, .066f, .020f, .018f, .016f, .015f], lower = [.021f, .022f, .054f, .018f, .016f, .015f, .014f], wide = [.0125f, .0112f, .0165f, .0105f, .0115f, .0120f, .0115f];
            for (int t = 0; t < along.Length; t++)
            {
                float a = along[t], b = a - (t == 2 ? .13f : .02f); int k = t;
                Peg(new Vector3(Sin(a) * .076f, -.134f + .006f * a * a, -.150f - .116f * Cos(a)), a, -upper[k], wide[k], Skull, t == 2 ? .20f : 0);
                Peg(new Vector3(Sin(b) * .069f, -.183f + .008f * b * b, -.148f - .106f * Cos(b)), b, lower[k], wide[k] * .92f, Jaw, t == 2 ? -.16f : 0);
            }
            void Peg(Vector3 at, float a, float high, float w, int bone, float lean) => flesh.Sheet(12, 8, true, (u, v) =>
            {
                var (n, c) = SinCos(-u * Tau); bool dagger = Abs(high) > .04f; float r = w * (dagger ? Pow(1 - v, .62f) : Sqrt(Max(0, 1 - Pow(v, 5)))) * (1 - .12f * Hill(v - .05f, .1f)); if (v >= 1) r = 0; float deep = dagger ? 1.15f : k(a), back = dagger ? -.32f * v * v * high : 0; float y = (v * 1.18f - .18f) * high;
                // Front, side and up of this tooth.
                var front = new Vector3(Sin(a), 0, -Cos(a)); var right = new Vector3(Cos(a), 0, Sin(a)); var p = at + right * c * r + front * (n * r * deep + lean * y * Sign(high) - back * Sign(high) * -1) + new Vector3(0, y, 0); return S(bone == Jaw ? Dropped(p) : p);
                static float k(float a) => a > .8f ? 1.05f : .62f;
            }, (_, _) => new(bone, 1), (u, v) => new(v, a > .8f ? 1 : 0, Tooth, .5f + .5f * Sin(a * 37 + high * 90)), new(.03f, .04f), high < 0 == (side == 1));
        }
        // The tongue fills the lower jaw and rises at its tip.
        flesh.Sheet(20, 24, true, (u, v) =>
        {
            var (n, c) = SinCos(u * Tau); float w = Pow(Sin(Min(1, v * .96f + .04f) * PI * .94f), .45f), x = c * .046f * w * (1 - .25f * v), y = n * .016f * w; if (n > 0) y -= .006f * Hill(x, .008f) * w; return Head + Dropped(new(x, -.166f + y + .012f * Smooth(.45f, .9f, v), -.02f - v * .212f));
        }, (_, _) => new(Jaw, 1), (u, v) => new(v, Smooth(-.6f, .8f, Sin(u * Tau)), Tongue, 0), new(.12f, .22f), true);
    }

    /// <summary>How red the skin of the face is, from 0 to 1. The red lies like a mask over eyes, nose and muzzle.</summary>
    public static float Red(Vector3 p)
    {
        float x = Abs(p.X), n = .5f * (At(p * 21) - .5f) + .3f * (At(p * 60) - .5f); float eyes = Hill((new Vector2(x, p.Y) - new Vector2(.064f, .010f)).Length(), .052f), nose = Hill(x, .062f) * Smooth(.085f, .03f, p.Y), chin = Smooth(-.13f, -.19f, p.Y) * .35f;
        return Math.Clamp((Max(eyes * 1.15f, nose) + chin * Hill(x, .07f)) * Smooth(-.06f, -.13f, p.Z) * 1.15f + n * .55f, 0, 1);
    }

    /// <summary>Where the bare face ends and hair begins: 0 bare, 1 all hair.</summary>
    /// <summary>How thick the down stands: 1 at the edge of the coat and 0 where the skin is bare and red.</summary>
    public static float Down(Vector3 p)
    {
        float x = Abs(p.X), n = .5f * (At(p * 22) - .5f); float brow = Smooth(.066f, .128f, p.Y + .16f * x + n * .05f), cheek = Smooth(.080f, .132f, x + .22f * Max(0, p.Z + .12f) + n * .03f) * Smooth(.075f, .03f, p.Y - .4f * (x - .1f)), chin = Smooth(-.205f, -.262f, p.Y + n * .05f), eye = Smooth(.030f, .052f, new Vector2(x - .064f, p.Y - .013f).Length());
        return Math.Clamp(Max(brow, Max(cheek, chin)) * eye * (1 - .75f * Smooth(.45f, .9f, Red(p))), 0, 1);
    }

    public static float Hairy(Vector3 p)
    {
        float x = Abs(p.X), n = .16f * (At(p * 26) - .5f); if (p.Z > .02f) return 1;
        // A heart: the hair comes down in a peak on the brow and grows back along the cheeks to a beard under the chin.
        float top = Smooth(.108f, .140f, p.Y + .30f * x * (x < .05f ? 0 : 1) - .10f * Max(0, x - .05f) - .020f * Hill(x, .018f) + n * .1f), cheek = Smooth(-.095f, -.050f, p.Z + .42f * Max(0, .02f - p.Y) * 0 + n * .15f), beard = Smooth(-.232f, -.262f, p.Y + n * .1f) * Smooth(-.235f, -.20f, p.Z); return Math.Clamp(Max(top, Max(cheek, beard)), 0, 1);
    }
}
