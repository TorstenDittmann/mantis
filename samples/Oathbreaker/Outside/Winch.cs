using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>The dark room above the gate, where the winch of the portcullis stands: its three windows toward the ward, and how the last guard left it.</summary>
internal static class Winch
{
    /// <summary>Half the width of a window, its height to the spring of the arch, the rise above that, and the height of its sill.</summary>
    public const float Half = .62f, Jamb = 2, Rise = 1.27f, Sill = 7.6f;
    /// <summary>The middle of each window. The guard climbed out of the first one.</summary>
    public static readonly float[] Middles = [-4.6f, 0, 4.6f];
    private const float Glazing = .34f, Room = .95f; public static readonly Vector3 Helmet = new(-5.35f, 0, GateNorth - 1.75f), Boot = new(-4.35f, 0, GateNorth - 1.05f);
    private static readonly ShaderMaterial Dark = StoneLook.Glass.With("lead", new Vector4(.30f, .36f, .5f, .010f)).With("span", new Vector4(0, Half, 60, .44f));
    private static readonly ShaderMaterial Linen = StoneLook.Banner.With("tone", new Vector4(.52f, .49f, .42f, .92f)).With("other", new Vector4(.36f, .31f, .24f, .6f)).With("coat", new Vector4(.45f, .5f, .5f, .35f));

    /// <summary>The filling of the wall around the windows. In front of it stand only the facing stones.</summary>
    public static void Core(Masonry st, float wide, float roof)
    {
        const float low = Sill - .22f, high = Sill + Jamb + Rise + .06f; float near = GateNorth + .13f, far = GateNorth + Room;
        st.Core(new(-wide, GateTall + .55f, near), new(wide, low, far)); st.Core(new(-wide, high, near), new(wide, roof, far));
        float from = -wide; foreach (float x in Middles) { st.Core(new(from, low, near), new(x - Half - .06f, high, far)); from = x + Half + .06f; } st.Core(new(from, low, near), new(wide, high, far));
    }

    public static void Build(Masonry st, Func<float, float, float> ground)
    {
        float radius = (Half * Half + Rise * Rise) / (2 * Half); float Wide(float y) => y <= Jamb ? Half : Max(0, Sqrt(Max(0, radius * radius - (y - Jamb) * (y - Jamb))) - (radius - Half));
        foreach (float x in Middles)
        {
            var o = new Vector3(x, Sill, GateNorth + Glazing);
            // Leaded panes, almost half of them gone. The number moves the pattern on, so that no window is like the next.
            st.Work(o + new Vector3(0, 1.5f, 0), (s, level) =>
            {
                const int rows = 14; int first = s.Vertices.Count;
                for (int k = 0; k <= rows; k++) { float y = k < 4 ? Jamb * k / 4 : Jamb + Rise * (k - 4) / (rows - 4) * .999f; foreach (int e in (int[])[-1, 0, 1]) { float a = e * (Wide(y) + .02f); s.Add(o + new Vector3(-a, y, 0), -Vector3.UnitZ, new Skin(.8f, .5f, .2f + .13f * (x + 5)).Color, new(a, y + 1)); } }
                for (int k = 0; k < rows; k++) for (int j = 0; j < 2; j++) { uint a = (uint)(first + k * 3 + j); s.Quad(a, a + 1, a + 4, a + 3); }
            }, Dark);
            // Bars stand before the glass. The guard has bent two of his apart.
            bool bent = x == Middles[0]; var bars = o - new Vector3(0, 0, .13f);
            st.Work(o + new Vector3(0, 1.5f, 0), (s, level) =>
            {
                for (int k = 0; k < 4; k++) { float y = .35f + k * .66f; Timber.Beam(s, level, bars + new Vector3(-Wide(y) - .05f, y, 0), bars + new Vector3(Wide(y) + .05f, y, 0), .012f, .042f, 1700 + (uint)k, round: .3f, rough: .001f); }
                for (int k = -2; k <= 2; k++)
                {
                    float a = k * .235f, top = Jamb + Rise * Sqrt(Max(0, 1 - Abs(a) / Half)) * .92f; float push = bent && k is 0 or 1 && bent ? (k == 0 ? -.15f : .13f) : 0; if (bent && k == 1) top = .98f;
                    Timber.Round(s, level, [.. Enumerable.Range(0, 7).Select(i => { float y = top * i / 6; return bars + new Vector3(a + push * Exp(-Pow((y - .62f) / .34f, 2)), y - .03f, -.012f); })], .012f, .012f, 1710 + (uint)(k + 2), cell: .14f, rough: .001f);
                }
            }, StoneLook.Iron);
        }
        Sheets(st, ground); Left(st, ground); Stakes.Raven((look, _, build) => st.Work(new(Middles[2], Sill + .2f, GateNorth), build, look), new(Middles[2] + .2f, Sill + .015f, GateNorth - .10f), 2.6f, 1790);
    }

    // Three bed sheets, twisted and knotted. They end where the guard fell.
    private static void Sheets(Masonry st, Func<float, float, float> ground)
    {
        float x = Middles[0] - .06f; Vector3[] way = [new(x + .10f, 8.02f, GateNorth + .20f), new(x + .02f, 7.78f, GateNorth + .12f), new(x, 7.665f, GateNorth - .02f), new(x - .01f, 7.655f, GateNorth - .17f), new(x - .02f, 7.52f, GateNorth - .265f), new(x - .02f, 7.1f, GateNorth - .285f), new(x - .01f, 6.5f, GateNorth - .29f), new(x + .02f, 5.6f, GateNorth - .24f), new(x + .01f, 4.7f, GateNorth - .20f), new(x - .02f, 3.9f, GateNorth - .17f), new(x, 3.35f, GateNorth - .16f)];
        var run = new float[way.Length]; for (int i = 1; i < way.Length; i++) run[i] = run[i - 1] + Vector3.Distance(way[i], way[i - 1]); float length = run[^1];
        Vector3 Line(float t)
        {
            float d = t * length; int i = 0; while (i < way.Length - 2 && run[i + 1] < d) i++; float f = Math.Clamp((d - run[i]) / (run[i + 1] - run[i]), 0, 1); Vector3 a = way[Math.Max(0, i - 1)], b = way[i], c = way[i + 1], e = way[Math.Min(way.Length - 1, i + 2)];
            return .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - e) * f * f + (3 * b - a - 3 * c + e) * f * f * f);
        }
        float[] knots = [.16f, 1.72f, 3.24f]; float Thick(float d) { float r = .050f + .016f * Relief.Noise(new(d * 2.1f, 3, 1), 4); foreach (float k in knots) r += .050f * Exp(-Pow((d - k) / .060f, 2)) - .018f * Exp(-Pow((d - k) / .17f, 2)); return r * (d > length - .5f ? 1 + .5f * (d - length + .5f) : 1); }
        st.Work(new(x, 5.6f, GateNorth - .2f), (s, level) =>
        {
            // The section is a flat fold that turns as it hangs, which draws the twist of the cloth.
            Timber.Sweep(s, level, 1760, length, Line, t => { float a = t * length * 5.2f; return new Vector3(Cos(a), .02f, Sin(a)); }, t => { float r = Thick(t * length) * 2; return new(r, r * .62f); }, .55f, new Skin(1, .5f, .3f, .7f), .035f, .009f, jagB: .05f);
        }, Linen);
        // The ends of the knots and the torn end hang loose.
        for (int k = 0; k < 7; k++)
        {
            int n = k; float d = k < 6 ? knots[k / 2] + .02f : length - .12f, wide = k < 6 ? .16f : .34f, tall = k < 6 ? .22f + .07f * (k % 3) : .70f, a = 2.4f * k + .6f; var at = Line(d / length); var side = new Vector3(Cos(a), 0, Sin(a)); if (side.Z > 0 || k == 6) side.Z = -Abs(side.Z) * .4f;
            st.Work(new(x, 5.6f, GateNorth - .2f), (s, level) => Tatters.Sheet(s, level, 8, 14, (u, v) => at + side * (.03f + .07f * Sin(v * 1.8f) + .02f * Sin(u * 9 + n)) + new Vector3((u - .5f) * wide * (.35f + v), -tall * v + .02f, -.02f * Sin(u * 8 + v * 3)), (u, v) => v > .75f + .3f * Relief.Cloud(new(u * 5, n, 0), 2, 5), new(wide, tall), 1770 + n, free: .2f), Linen);
        }
    }

    // His helmet and one boot lie where he fell. The blood in the snow leads back to the wall and up it, see Traces.
    private static void Left(Masonry st, Func<float, float, float> ground)
    {
        void Part(ShaderMaterial look, Vector3 at, float yaw, Action<Shape, int> build) => st.Work(at, (all, level) => { if (level == 2) return; var s = new Shape(); build(s, level); all.Append(s, Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at with { Y = ground(at.X, at.Z) })); }, look);
        Part(StoneLook.Iron, Helmet, .9f, (all, level) =>
        {
            var s = new Shape(); int sides = level == 0 ? 26 : 12; Kit.Turned(s, default, [new(.110f, -.05f), new(.128f, -.04f), new(.136f, .06f), new(.134f, .17f), new(.118f, .245f), new(.080f, .285f), new(0, .298f)], sides, new Skin(1, .5f, .4f)); Kit.Turned(s, default, [new(0, .27f), new(.074f, .262f), new(.110f, .235f), new(.126f, .16f), new(.127f, .05f), new(.118f, -.04f), new(.110f, -.05f)], sides, new Skin(.35f, .5f, .4f));
            all.Append(s, Matrix4x4.CreateFromYawPitchRoll(0, 1.72f, .35f) * Matrix4x4.CreateTranslation(0, .115f, 0));
        });
        Part(StoneLook.Leather, Boot, 2.2f, (s, level) =>
        {
            var skin = new Skin(1, .5f, .4f, .8f); Vector3 heel = new(0, .052f, 0); Timber.Sweep(s, level, 1784, .36f, t => heel + new Vector3(.012f * Sin(t * 3), .010f * (1 - t), -.35f * (1 - t)), _ => Vector3.UnitY, t => new Vector2(.150f - .050f * Relief.Smooth(0, .8f, t), .098f - .008f * t), 1, skin, .035f, .008f);
            Timber.Sweep(s, level, 1785, .26f, t => heel + new Vector3(-.055f + .265f * t, -.002f - .008f * t, .010f + .022f * t * t), _ => Vector3.UnitY, t => new Vector2(.104f - .030f * t, .094f - .018f * t) * Sqrt(Max(.12f, 1 - Pow(Abs(2 * t - 1), 5))), 1, skin, .03f, .003f);
        });
    }
}
