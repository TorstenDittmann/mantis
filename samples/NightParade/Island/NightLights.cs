using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Hounds;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// What shines by itself beside the two darkest roads. In the grove that listens one stem of bamboo is gold inside, as in the oldest of all tales: somebody very small sleeps in it. On the dark mountain the
/// trunks that have died stand full of moon-night mushrooms, and whoever walks there by night goes from one to the next. By day one sees a thick stem and brown shelves.
/// </summary>
internal static class NightLights
{
    private static float Dice(int i, uint of) => Maker.Dice(i, 7300 + of);
    private static float Late(ProjectGame w) => MathF.Max(Easing.Smooth((w.Hour - 17.8f) / 1.5f), Easing.Smooth((6.5f - w.Hour) / 1.4f));

    // ---------------------------------------------------------------- the stem

    private static readonly Lazy<Vector3> Foot = new(() => Ground.On(new(-1107.4f, 0, 585.1f))); private const float Thick = .082f, Joint = .40f; private const int Gold = 3;
    /// <summary>It stands alone, and toward the road there is a gap between the others.</summary>
    public static bool Clear(Vector3 p) => Far(p, Foot.Value) < 1.25f || Ground.SegmentFar(p, Foot.Value, Foot.Value + new Vector3(6, 0, 5)) < .62f;
    private static readonly Look Green = new("bamboo", new Wear(.35f, .2f, .15f) { Uneven = 1, Tint = new(.46f, .58f, .24f, .6f) });
    private static Look Warm(float much) => new("bamboo", default) { Plain = new(new(.17f, .19f, .035f, 1), 0, .6f, new Vector3(.085f, .038f, .005f) * much) };
    private static readonly Look Bright = Warm(1), Near = Warm(.22f), Faint = Warm(.05f);
    private static readonly House Stem = new("night-stem", (m, _, _) =>
    {
        for (int i = 0; i < 24; i++)
        {
            // Every piece begins narrow above its knot and grows wide again below the next. The light is strongest in one and comes through the walls of the knots into its neighbours.
            float low = i * Joint - .1f, r = Thick * MathF.Pow(1 - i / 26f, .5f); int off = Math.Abs(i - Gold); var look = off == 0 ? Bright : off == 1 ? Near : off == 2 ? Faint : Green;
            Vector3 At(float y) => new(.10f * MathF.Pow(y / 5, 3), y, .03f * MathF.Sin(y)); float Wide(float v) => r * (v < .04f ? 1.07f : .965f + .035f * MathF.Pow(MathF.Abs(v * 2 - 1), 6));
            m.Sheet(look, (u, v) => { float a = u * MathF.Tau, q = Wide(v); return At(low + Joint * v) + new Vector3(MathF.Cos(a) * q, 0, MathF.Sin(a) * q); }, i < 8 ? 14 : 8, i < 8 ? 6 : 2, Vector3.UnitY, (u, v) => new(v * Joint, u * .5f), (_, v) => new(Vector3.One * (v > .93f ? 1.25f : 1), 1), (u, _, _) => { float a = u * MathF.Tau; return new(MathF.Cos(a), 0, MathF.Sin(a)); });
            if (i < 12) m.Turned(Green, At(low), [new(r * .96f, -.012f), new(r * 1.10f, -.004f), new(r * 1.10f, .006f), new(r * .96f, .014f)], new(.55f, .52f, .40f), 14);
        }
    }, 5) { Casts = 0b0001 };

    // ---------------------------------------------------------------- the trunks

    private const int Road = 10;
    private static readonly Lazy<(Vector3 At, float Turn, float Size, int Kind)[]> Trunks = new(() => (((float S, float Side)[])[(52, 3.6f), (103, -3.5f), (181, 3.7f), (192, -4.6f), (246, 3.4f), (298, -3.8f), (352, 3.6f), (399, -3.7f), (411, 4.4f), (462, 3.5f), (513, -3.6f), (588, 3.8f), (651, -3.5f)])
        .Select((t, i) => { var at = Ground.On(Roadside.On(Road, t.S, t.Side)); var to = Roadside.On(Road, t.S) - at; return (at, MathF.Atan2(to.X, to.Z), .85f + .4f * Dice(i, 1), i % 2); }).ToArray());
    public static Vector3 Middle => Roadside.On(Road, 380);
    public static bool Stands(Vector3 p, float more) { if (p.X is > -700 or < -840 || p.Z is > 620 or < 130) return false; foreach (var t in Trunks.Value) if (Far(p, t.At) < .62f * t.Size + more) return true; return false; }
    public static void Solids(Plan plan) { plan.Post(Foot.Value, Thick, 9); foreach (var t in Trunks.Value) plan.Post(t.At, .44f * t.Size, 2 * t.Size); }

    private static readonly Look Wood = new("cedar", new Wear(.7f, .5f, .35f) { Uneven = 1, Tint = new(.40f, .36f, .33f, .9f) });
    /// <summary>A trunk that broke long ago as high as a man, with its roots, and mushrooms up the side toward the road, where the light of day comes from.</summary>
    private static House Trunk(int kind) => new("night-trunk" + kind, (m, _, _) =>
    {
        uint seed = 7340 + (uint)kind * 11; float tall = kind == 0 ? 2.7f : 1.7f;
        float Bark(float a, float y) => .40f - .05f * y + .045f * Maker.Wave(MathF.Cos(a) * 2 + y * .6f, MathF.Sin(a) * 2, seed) + .032f * MathF.Cos(a * 11 + y) + .30f * MathF.Exp(-y * 4.8f) * MathF.Pow(MathF.Abs(MathF.Cos(a * 2.5f + kind)), 3);
        // It broke toward one side: there it is low, and on the other side splinters stand.
        float Rim(float a) => tall * (.72f + .28f * MathF.Cos(a - 2.6f)) + .16f * MathF.Abs(MathF.IEEERemainder(a * 2.3f, 1)) * (1 + Maker.Wave(a * 3, 0, seed + 1));
        Vector3 Skin(float a, float y, float more = 0) { float r = Bark(a, MathF.Max(0, y)) + more; return new(MathF.Sin(a) * r, y, MathF.Cos(a) * r); } static float Round(float u) => u >= 1 ? 0 : u * MathF.Tau; static Vector3 Aside(float u, Vector3 n, float way) { float a = u * MathF.Tau; return (n.X * MathF.Sin(a) + n.Z * MathF.Cos(a)) * way < 0 ? -n : n; }
        m.Sheet(Wood, (u, v) => { float a = Round(u); return Skin(a, -.35f + (Rim(a) + .35f) * v); }, 44, 9, Vector3.UnitY, (u, v) => new(v * tall * .5f, u * 1.2f), (u, v) => new(Vector3.One * (.55f + .45f * v), 1), (u, _, n) => Aside(u, n, 1));
        m.Sheet(Wood, (u, v) => { float a = Round(u), y = Rim(a) - .35f * v; return Skin(a, y, -.07f - (Bark(a, y) - .07f) * v * v); }, 44, 3, Vector3.UnitY, (u, v) => new(v * .2f, u * 1.2f), (_, v) => new(new Vector3(1.2f, 1.0f, .8f) * (1 - .8f * v), 1), (u, _, n) => Aside(u, n, -1));
        for (int i = 0; i < 24; i++) { float a = -2.3f + 4.6f * Dice(i, seed), y = .30f + (Rim(a) - .50f) * Dice(i, seed + 1), size = .13f + .18f * Dice(i, seed + 2) * Dice(i, seed + 3) + (i < 4 ? .07f : 0); var out_ = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); Loot.Shelf(m, Skin(a, y, -.04f), out_, size, i); }
    }, 1.5f) { Casts = 0b0001 };
    private static readonly House[] Kinds = [Trunk(0), Trunk(1)];

    public static IEnumerable<Action> Parts() { foreach (var h in Kinds) yield return () => { while (h.Ahead()) { } }; }
    public static IEnumerable<Action> StemParts() { yield return () => { while (Stem.Ahead()) { } }; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float late = Late(w); foreach (var t in Trunks.Value)
        {
            if (!canvas.Sees(t.At + new Vector3(0, 1, 0), 4, 110)) continue; Kinds[t.Kind].Draw(canvas, Matrix4x4.CreateScale(t.Size) * Matrix4x4.CreateRotationY(t.Turn) * Matrix4x4.CreateTranslation(t.At));
            float near = Math.Clamp((90 - Vector3.Distance(canvas.Eye, t.At)) / 30, 0, 1) * late; if (near > .02f) canvas.Lights.Add(LocalLight.Point(t.At + new Vector3(MathF.Sin(t.Turn) * 1.1f, 1.3f * t.Size, MathF.Cos(t.Turn) * 1.1f), new Vector3(.22f, 1, .70f) * (.62f * near), 9, false) with { Scatter = .30f, Falloff = 1.1f });
        }
    }
    public static void DrawStem(Canvas canvas, ProjectGame w)
    {
        var at = Foot.Value; if (!canvas.Sees(at + new Vector3(0, 3, 0), 9, 90)) return; Stem.Draw(canvas, Matrix4x4.CreateTranslation(at)); float late = Late(w); if (late < .02f) return;
        // It breathes, as slowly as somebody who sleeps.
        float breath = .88f + .12f * MathF.Sin(canvas.Time * .9f); canvas.Lights.Add(LocalLight.Point(at + new Vector3(.45f, Joint * (Gold + .5f) - .1f, .45f), new Vector3(1, .60f, .18f) * (1.1f * late * breath), 11, false) with { Scatter = .40f, Falloff = 1.1f });
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var at = Foot.Value + new Vector3(0, Joint * (Gold + .5f) - .1f, 0); if (Late(w) < .9f || Far(w.Hunter.Feet, at) > 3) yield break;
        yield return new("hush.gold", at, "Lay a hand on the bright stem", g => { g.Cue("rub", at, .3f); g.Tell("It is warm. Inside, somebody no larger than a thumb turns over and sleeps on.", 360); }) { Reach = 2.6f };
    }
}
