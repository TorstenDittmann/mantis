using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// Large things that people have put up beside the roads, for the ways out of a place where nothing called one on: a scarecrow as high as a house in the fields before Momiji, a red gate across the road
/// between Amagaura and the ferry, carps of cloth between the tea and the silk, a wheel for the wind above Tokowa, a stair of stone lanterns out of Yunomori and a man of snow on its other road.
/// Two of them stand between two places, so that both ways lead to them.
/// </summary>
internal static partial class Landmarks
{
    private const int Crow = 0, Gate = 1, Carps = 2, Wheel = 3, Lamp = 4, Snow = 5;
    private static readonly (Vector2 At, float Clear)[] Spots = [(new(-305, -194), 9), (new(-222.4f, 421.8f), 8), (new(-885, 617), 12), (new(-1504, 441), 11), (new(-1296, -341), 12), (new(-1533, -181), 9)];
    private static readonly (int Spot, Vector2 Eye)[] Eyes = [(Crow, new(-326.3f, -241.5f)), (Gate, new(-265.1f, 529.9f)), (Gate, new(-187.9f, 347.2f)), (Carps, new(-801.8f, 601.2f)), (Carps, new(-980.8f, 607.4f)), (Wheel, new(-1495.3f, 524.8f)), (Lamp, new(-1427.1f, -302.7f)), (Snow, new(-1500.8f, -231.9f))];
    private static readonly Lazy<Vector3[]> Foot = new(() => [.. Spots.Select(s => Ground.On(new(s.At.X, 0, s.At.Y)))]);
    /// <summary>The small lanterns, left and right of the road up to the large one.</summary>
    private static readonly Vector2[] Stair = [new(-1390.3f, -320.3f), new(-1377.0f, -320.5f), new(-1358.9f, -333.1f), new(-1345.3f, -331.2f), new(-1328.0f, -342.1f), new(-1314.2f, -340.1f)];
    private static readonly Lazy<Vector3[]> Small = new(() => [.. Stair.Select(p => Ground.On(new(p.X, 0, p.Y)))]);
    // The gate stands across the road, which goes that way here.
    private static readonly Vector2 Across = new(.906f, .423f); private const float Half = 4.5f, Tall = 1.3f, Large = 3.0f, Mast = 27, Post = 1.2f;

    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 1801 + row);

    // The heights are not needed to say what is free, so this may be asked while the land is still being made.
    public static bool Open(Vector3 p)
    {
        var o = new Vector2(p.X, p.Z); foreach (var (at, clear) in Spots) if (Vector2.DistanceSquared(o, at) < clear * clear) return true; foreach (var at in Stair) if (Vector2.DistanceSquared(o, at) < 9) return true;
        foreach (var (spot, eye) in Eyes) { var (at, clear) = Spots[spot]; var to = eye - at; to /= MathF.Sqrt(to.X * to.X + to.Y * to.Y); var d = o - at; float s = d.X * to.X + d.Y * to.Y, a = MathF.Abs(d.X * to.Y - d.Y * to.X); if (s is > 0 and < 60 && a < clear * (1 - s / 90)) return true; }
        return false;
    }
    public static bool Bare(Vector3 p)
    {
        var o = new Vector2(p.X, p.Z); bool In(int spot, float far) => Vector2.DistanceSquared(o, Spots[spot].At) < far * far;
        if (In(Crow, .7f) || In(Carps, 1.1f) || In(Lamp, 3.2f) || In(Snow, 2.2f) || Vector2.DistanceSquared(o, Second) < 2.3f) return true; foreach (var at in Stair) if (Vector2.DistanceSquared(o, at) < .7f) return true;
        return Vector2.DistanceSquared(o, Spots[Gate].At + Across * (Half * Tall)) < 1.4f || Vector2.DistanceSquared(o, Spots[Gate].At - Across * (Half * Tall)) < 1.4f;
    }
    public static void Solids(Plan plan)
    {
        var foot = Foot.Value; plan.Post(foot[Crow], .35f, 14); plan.Post(foot[Carps], .5f, Mast); plan.Post(foot[Wheel], .2f, 8); plan.Post(foot[Lamp], 2.1f, 6); plan.Post(foot[Snow], 2.75f, 7); plan.Post(Ground.On(new(Second.X, 0, Second.Y)), 1.3f, 2.4f);
        foreach (int s in (int[])[-1, 1]) plan.Post(foot[Gate] + new Vector3(Across.X * Half * Tall * s, 0, Across.Y * Half * Tall * s), .82f, 14); foreach (var at in Small.Value) plan.Post(at, .42f, 2.2f);
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Cloth = new("canvas", new Wear(.05f, 0) { Both = true, Uneven = .3f, Tint = new(.78f, .76f, .72f, .30f), Thin = new(.40f, .38f, .34f) }), Heap = new("ash", default) { Plain = new(new(.74f, .83f, .96f, 1), 0, .9f) };

    /// <summary>He has the face that children write: seven letters, and it looks at you.</summary>
    private static readonly House Straw = new("sign-crow", (m, fine, _) =>
    {
        m.Log(Looks.Cedar, new(0, -1.2f, 0), new(0, 11, 0), .30f, .20f, default, new(.62f, .52f, .42f), .05f, 8); m.Log(Looks.Bamboo, new(-5.2f, 9.15f, 0), new(5.2f, 9.35f, 0), .13f, .11f, default, null, .02f, 7);
        // The coat: a body that falls in folds, and two sleeves that hang from the arms.
        Vector3 Body(float u, float v) { float a = u * MathF.Tau, fold = 1 + .10f * v * MathF.Sin(a * 9 + 1) + .05f * v * MathF.Sin(a * 4), wide = float.Lerp(1.35f, 2.25f, v), deep = float.Lerp(.55f, 1.25f, MathF.Sqrt(v)); return new(MathF.Cos(a) * wide * fold, 9.9f - 5.9f * v - .35f * v * MathF.Sin(a * 5 + 2), MathF.Sin(a) * deep * fold); }
        Vector4 Dye(float u, float v) { float k = .75f + .5f * Dice((int)(u * 24) + 31 * (int)(v * 7), 1); return new(new Vector3(k, k, k * 1.06f) * (1.05f - .25f * v), 1); }
        m.Sheet(Looks.Indigo, Body, 48, 8, Vector3.UnitZ, (u, v) => new(u * 9, v * 6), Dye, (u, _, n) => { var d = new Vector3(MathF.Cos(u * MathF.Tau), 0, MathF.Sin(u * MathF.Tau)); return Vector3.Dot(n, d) < 0 ? -n : n; });
        foreach (int s in (int[])[-1, 1])
        {
            m.Sheet(Looks.Indigo, (u, v) => { float a = v * MathF.Tau, hang = 1.0f + .55f * u + .10f * MathF.Sin(u * 11); return new(s * float.Lerp(.9f, 4.5f, u), 9.55f - hang + hang * MathF.Cos(a), .34f * MathF.Sin(a) * (1 + .3f * MathF.Sin(u * 9 + a))); }, 12, 12, Vector3.UnitZ, (u, v) => new(u * 4, v * 3), Dye, (_, v, n) => MathF.Sin(v * MathF.Tau) * n.Z < 0 ? -n : n);
            for (int i = 0; i < 16; i++) { float a = Dice(i, 2) * MathF.Tau, r = .30f + .35f * Dice(i, 3); (i % 2 == 0 ? m : fine).Stalk(Looks.Straw, new(s * 4.3f, 9.25f, 0), new(s * (5.4f + .6f * Dice(i, 4)), 9.2f + MathF.Cos(a) * r, MathF.Sin(a) * r), .16f, new Vector3(1.35f, 1.15f, .75f) * (.8f + .4f * Dice(i, 5)), new(0, -.12f, 0)); }
        }
        for (int i = 0; i < 46; i++) { float a = i * MathF.Tau / 46, r = .8f + .3f * Dice(i, 6); (i % 2 == 0 ? m : fine).Stalk(Looks.Straw, new(MathF.Cos(a) * 1.5f, 5, MathF.Sin(a) * .8f), new(MathF.Cos(a) * 2.0f * r, 2.4f + 1.1f * Dice(i, 7), MathF.Sin(a) * 1.3f * r), .24f, new Vector3(1.35f, 1.15f, .75f) * (.75f + .45f * Dice(i, 8)), default); }
        Vector3 On(float x, float y) { float a = .25f + x * .1f; return new(x, y, MathF.Sqrt(MathF.Max(0, 1 - x * x / 4.4f)) * 1.16f + a * .1f); }
        foreach (var (x, y, w, h, look) in ((float, float, float, float, Look)[])[(-.75f, 7.6f, .9f, .8f, Looks.Dyed), (.85f, 5.9f, 1.0f, 1.1f, Looks.Hemp), (.2f, 8.4f, .6f, .6f, Looks.Hemp)]) m.Sheet(look, (u, v) => On(x + (u - .5f) * w + .05f * v, y - (v - .5f) * h - .06f * u) + new Vector3(0, 0, .10f), 3, 2, Vector3.UnitZ, (u, v) => new(u * w, v * h));
        m.Sheet(Looks.Rope, (u, v) => { float a = u * MathF.Tau; return new(MathF.Cos(a) * 1.85f, 7.05f + (v - .5f) * .42f, MathF.Sin(a) * 1.12f); }, 24, 1, Vector3.UnitZ, (u, v) => new(u * 9, v * .4f), null, (u, _, _) => new(MathF.Cos(u * MathF.Tau), 0, MathF.Sin(u * MathF.Tau)));
        // The head: a sack full of straw, tied at the neck.
        const float up = 11.35f, r0 = 1.42f; m.Turned(Looks.Hemp, new(0, up, 0), [new(.45f, -1.75f), new(.32f, -1.42f), new(.80f, -1.16f), new(1.22f, -.72f), new(1.42f, 0), new(1.22f, .75f), new(.70f, 1.25f), new(0, 1.42f)], new(1.25f, 1.15f, .95f), 18, null, .03f); m.Lash(Looks.Rope, new(0, up - 1.42f, 0), Vector3.UnitY, .34f, .06f, 3);
        Vector3 Skin(float x, float y) => new(x, up + y, MathF.Sqrt(MathF.Max(.05f, r0 * r0 - x * x - y * y)) + .02f); void Ink(float wide, params (float X, float Y)[] way) => m.Tube(Looks.Dark, [.. way.Select(p => Skin(p.X, p.Y))], t => wide * (1 - .45f * t), null, 5, null, 0, true);
        foreach (int s in (int[])[-1, 1]) { float x = s * .52f; Ink(.075f, (x - .36f, .36f), (x - .10f, .60f), (x + .10f, .50f), (x + .40f, .28f)); Ink(.07f, (x + .06f, .22f), (x - .02f, -.06f), (x - .20f, -.10f), (x - .24f, .06f), (x - .06f, .22f), (x + .16f, .16f), (x + .20f, -.04f), (x + .08f, -.18f)); }
        Ink(.07f, (.02f, .14f), (-.02f, -.30f), (.12f, -.46f), (.28f, -.36f)); Ink(.055f, (-.18f, -.08f), (.20f, -.05f)); Ink(.055f, (-.18f, -.24f), (.20f, -.21f)); Ink(.08f, (-.46f, -.78f), (-.16f, -.60f), (.10f, -.68f), (.48f, -.86f));
        m.Turned(Looks.Thatch, new(0, up + .52f, -.05f), [new(2.85f, -.32f), new(2.75f, -.18f), new(1.55f, .75f), new(.55f, 1.75f), new(0, 2.05f)], new(1.1f, 1.05f, .95f), 22, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .10f), .02f); m.Turned(Looks.Straw, new(0, up + .52f, -.05f), [new(0, .62f), new(1.4f, .42f), new(2.80f, -.34f)], new(.55f, .48f, .36f), 22, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .10f));
    }, 8) { Plain = 90, Casts = 0b0111 };

    private static readonly House Bars = new("sign-gate", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1])
        {
            m.Log(Looks.Bar, new(s * Half, -1.5f, 0), new(s * (Half - .42f), 9.8f, 0), .50f, .40f, default, null, .015f, 14); m.Turned(Looks.Black, new(s * Half, -1.5f, 0), [new(.64f, 0), new(.62f, 2.5f), new(.52f, 2.62f)], null, 14); m.Turned(Looks.Black, new(s * (Half - .42f), 9.62f, 0), [new(.46f, 0), new(.60f, .16f), new(.60f, .34f), new(0, .36f)], null, 14);
            for (int i = 0; i < 2; i++) { int k = i * 2 + s + 1; m.Stone(Looks.Field, new(s * (Half + .75f), .05f, i * 1.3f - .6f), new(.8f + .3f * Dice(k, 9), .5f, .7f), k, .5f, null, 9); }
        }
        m.Timber(Looks.Bar, new(-Half - 1.0f, 8.05f, 0), new(Half + 1.0f, 8.05f, 0), .36f, .66f, Vector3.UnitZ); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Bar, new(s * (Half - .33f) - .55f, 8.42f, 0), new(s * (Half - .33f) + .55f, 8.42f, 0), .20f, .14f, Vector3.UnitZ);
        // The two beams above bend up toward their ends and grow there.
        void Beam(Look look, float low, float high, float deep, float reach, float slope) { float Up(float u) { float x = MathF.Abs(u * 2 - 1); return .62f * x * x * x; } float X(float u, float y) => (u * 2 - 1) * (reach + slope * (y - low)); foreach (int s in (int[])[-1, 1]) { m.Sheet(look, (u, v) => { float y = float.Lerp(low, high, v); return new(X(u, y), y + Up(u) * (.75f + .5f * v), s * deep); }, 15, 1, new(0, 0, s), (u, v) => new(u * reach * 2, v * .5f)); m.Sheet(look, (u, v) => { float y = s > 0 ? high : low; return new(X(u, y), y + Up(u) * (s > 0 ? 1.25f : .75f), (v * 2 - 1) * deep); }, 15, 1, new(0, s, 0), (u, v) => new(u * reach * 2, v * deep * 2)); m.Quad(look, new(X(s > 0 ? 1 : 0, low), low + Up(0) * .75f, -deep), new(X(s > 0 ? 1 : 0, low), low + Up(0) * .75f, deep), new(X(s > 0 ? 1 : 0, high), high + Up(0) * 1.25f, deep), new(X(s > 0 ? 1 : 0, high), high + Up(0) * 1.25f, -deep), new(s, 0, 0), new(.8f, .8f, .8f, 1), default, new(1, 0), new(1, 1), new(0, 1)); } }
        Beam(Looks.Bar, 9.96f, 10.52f, .34f, Half + 1.5f, .35f); Beam(Looks.Black, 10.53f, 10.98f, .46f, Half + 1.9f, .45f);
        m.Box(Looks.Black, new(1.15f, 1.55f, .22f), new Vector3(0, 9.2f, .10f)); m.Box(Looks.Cedar, new(.9f, 1.3f, .30f), new Vector3(0, 9.2f, .10f), new(1.3f, 1.1f, .8f));
        // The paint has faded in broad strokes, most where the sun comes from.
        m.Tone((look, at, _) => look != Looks.Bar ? Vector3.One : new Vector3(.72f, .80f, .80f) * (.72f + .50f * Dice((int)(at.Y * 2.7f + 9) * 7 + (int)(at.X * 1.9f + 40) * 3 + (at.Z > 0 ? 1 : 0), 51)));
    }, 8) { Plain = 90, Casts = 0b0111 };

    /// <summary>What hangs in it until something else does.</summary>
    private static readonly House Blessed = new("sign-gate-rope", (m, _, _) =>
    {
        // A rope as thick as an arm, with white paper: whoever walks below it walks on somebody's ground.
        Vector3 Line(float t) => new((t * 2 - 1) * (Half - .75f), 7.35f - .95f * 4 * t * (1 - t), .30f); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 15).Select(i => Line(i / 14f))], t => .10f + .20f * MathF.Sin(MathF.PI * t), null, 8, (t, a) => 1 + .13f * MathF.Sin(a * 2 + t * 40), 3, true);
        for (int i = 0; i < 4; i++) { var top = Line((i + 1) / 5f) - new Vector3(0, .2f, 0); for (int k = 0; k < 4; k++) { float x = (k % 2 == 0 ? 1 : -1) * .16f; m.Quad(Looks.Paper, top + new Vector3(x - .22f, -.42f * k, .04f * k), top + new Vector3(x + .22f, -.42f * k, .04f * k), top + new Vector3(x + .22f, -.42f * k - .46f, .04f * k + .02f), top + new Vector3(x - .22f, -.42f * k - .46f, .04f * k + .02f), Vector3.UnitZ, new(1.25f, 1.25f, 1.25f, 1), default, new(.3f, 0), new(.3f, .4f), new(0, .4f)); } }
        for (int i = 0; i < 3; i++) { float x = (i - 1) * 1.4f; m.Tube(Looks.Straw, [Line(.5f + (i - 1) * .16f), Line(.5f + (i - 1) * .16f) - new Vector3(0, .8f, 0)], t => .06f + .13f * t, new(1.3f, 1.1f, .8f), 6); }
    }, 6) { Plain = 90, Casts = 0b0111 };

    // ------------------------------ the carps

    private const float Long = 2.5f; private const int Links = 3;
    private static float Thick(float x) => x < .10f ? 1.0f : x < .4f ? 1.0f + .06f * MathF.Sin((x - .1f) * 10) : float.Lerp(1.05f, .34f, Easing.Smooth((x - .4f) / .52f));
    private static Vector3 Fish(float x, float a) { float r = Thick(x) * .92f, tail = MathF.Max(0, (x - .86f) / .14f); return new(0, MathF.Cos(a) * float.Lerp(r, .95f + .25f * MathF.Cos(2 * a), tail), MathF.Sin(a) * float.Lerp(r * .72f, .05f, tail)); }
    /// <summary>A third of a carp. Its rows of scales are laid on as strokes of light and dark.</summary>
    private static House Link(int part) => new("sign-carp" + part, (m, _, _) =>
    {
        const int Round = 14, Rows = 7;
        for (int j = 0; j < Rows; j++) for (int i = 0; i < Round; i++)
        {
            float x0 = (part + j / (float)Rows) / Links, x1 = (part + (j + 1f) / Rows) / Links, a0 = (i + (j % 2) * .5f) * MathF.Tau / Round, a1 = a0 + MathF.Tau / Round; Vector3 P(float x, float a) => Fish(x, a) + new Vector3((x * Links - part) * Long, 0, 0); bool head = x1 < .13f, tail = x0 > .86f; float belly = Easing.Smooth((-MathF.Cos((a0 + a1) / 2) - .1f) * 1.6f), tone = head ? 1.0f : tail ? .75f + .5f * (i % 2) : .62f + .55f * Dice(i * 3 + j * 17 + part * 91, 11);
            var skin = head ? new Vector3(2.6f) : Vector3.Lerp(new(tone), new(tone * 2.1f), belly); m.Quad(Cloth, P(x0, a0), P(x0, a1), P(x1, a1 + MathF.PI / Round * 0), P(x1, a0), new(0, MathF.Cos((a0 + a1) / 2), MathF.Sin((a0 + a1) / 2)), new(skin, 1), new(j * .4f, i * .4f), new(j * .4f, i * .4f + .4f), new(j * .4f + .4f, i * .4f + .4f), new(j * .4f + .4f, i * .4f));
        }
    }, 2.6f) { Throws = false };
    private static readonly House[] Body = [Link(0), Link(1), Link(2)];
    private static readonly House Eye = new("sign-carp-eye", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1]) { var at = new Vector3(1.32f, .30f, s * .70f); foreach (var (r, look, off) in ((float, Look, float)[])[(.42f, Cloth, 0), (.25f, Looks.Dark, .035f)]) for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12, b = a + MathF.Tau / 12; Vector3 P(float t, float q) => at + new Vector3(MathF.Cos(t) * q, MathF.Sin(t) * q, s * (off + .02f - .10f * q * MathF.Max(0, MathF.Sin(t)))); m.Quad(look, P(a, 0), P(a, r), P(b, r), P(b, 0), new(0, 0, s), new(1.5f, 1.5f, 1.5f, 1), default, new(.1f, 0), new(.1f, .1f), new(0, .1f)); } }
        m.Tube(Looks.Black, [.. Enumerable.Range(0, 17).Select(i => Fish(0, i * MathF.Tau / 16) * 1.02f)], _ => .035f, null, 4); m.Tube(Looks.Rope, [new(0, .9f, 0), new(-.7f, .1f, 0), new(0, -.9f, 0)], _ => .022f, null, 3);
    }, 1.4f) { Throws = false };
    private static readonly House Pole = new("sign-mast", (m, _, _) =>
    {
        m.Log(Looks.Cedar, new(0, -1.5f, 0), new(0, Mast, 0), .29f, .11f, default, new(.80f, .66f, .50f), .02f, 9); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(s * .36f, -1, 0), new(s * .36f, 2.6f, 0), .22f, .30f); m.Lash(Looks.Rope, new(0, 1.0f, 0), Vector3.UnitY, .46f, .04f, 5); m.Lash(Looks.Rope, new(0, 2.2f, 0), Vector3.UnitY, .44f, .04f, 5);
        for (int i = 0; i < 6; i++) { float a = i * MathF.Tau / 6; m.Stone(Looks.Field, new(MathF.Cos(a) * .85f, .08f, MathF.Sin(a) * .85f), new(.75f, .55f, .6f), a, .5f, null, 9); }
        // On top a wheel with arrows, as it has to be.
        m.Turned(Looks.Red, new(0, Mast, 0), [new(0, 0), new(.26f, .12f), new(.34f, .36f), new(.26f, .60f), new(0, .72f)], new(1.7f, 1.2f, .3f), 12); for (int i = 0; i < 8; i++) { float a = i * MathF.Tau / 8; var to = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var top = new Vector3(0, Mast - .25f, 0); m.Tube(Looks.Bar, [top, top + to * 1.05f], _ => .035f, null, 4); m.Turned(Looks.Bar, top + to * 1.05f + new Vector3(0, -.10f, 0), [new(0, 0), new(.12f, .06f), new(.12f, .14f), new(0, .2f)], null, 7); }
    }, 11) { Plain = 90, Casts = 0b0011 };

    // ------------------------------ the wheels for the wind

    private const float Stick = 2.5f;
    private static readonly House Blades = Vanes("sign-wheel", []), Torn = Vanes("sign-wheel-torn", [1, 2, 5]), Cane = new("sign-stick", (m, _, _) => { m.Bamboo(Looks.Bamboo, new(0, -.4f, 0), new(0, Stick + .12f, 0), .036f, null, 7); m.Tube(Looks.Bamboo, [new(0, Stick, -.08f), new(0, Stick, .20f)], _ => .018f, null, 5); }, 1.6f);
    private static House Vanes(string name, int[] gone) => new(name, (m, _, _) =>
    {
        for (int k = 0; k < 8; k++) { if (gone.Contains(k)) { float b = k * MathF.Tau / 8; m.Tube(Looks.Bamboo, [new(0, 0, .03f), new(MathF.Cos(b) * .9f, MathF.Sin(b) * .9f, .03f)], _ => .012f, null, 4); continue; } float a = k * MathF.Tau / 8; m.Sheet(Cloth, (u, v) => { float t = a + .80f * u * (1 - .15f * v), r = v * (1 - .22f * u); return new(MathF.Cos(t) * r, MathF.Sin(t) * r, .02f + .34f * u * v * (1 - .35f * v)); }, 3, 3, Vector3.UnitZ, (u, v) => new(u * .8f, v), (u, v) => { float tone = k % 2 == 0 ? 1.05f : .72f; return new(k % 4 == 3 ? new Vector3(2.2f) : new(tone * (1.15f - .45f * u)), 1); }); }
        m.Turned(Looks.Black, new(0, 0, .05f), [new(.10f, 0), new(.09f, .10f), new(0, .15f)], null, 8, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2));
    }, 1.1f) { Throws = false };
    private static readonly Lazy<(Vector3 Foot, float Size, float Turn, int Color)[]> Wheels = new(() => [.. Enumerable.Range(0, 19).Select(i =>
    {
        // The great one, and those that children stuck into the ground around it.
        var mid = Spots[Wheel].At; if (i == 0) return (Foot.Value[Wheel], 3.7f, 0f, 0); float a = i * 2.4f, r = 1.6f + 1.75f * MathF.Sqrt(i); return (Ground.On(new(mid.X + MathF.Cos(a) * r, 0, mid.Y + MathF.Sin(a) * r)), .45f + .55f * Dice(i, 21) * Dice(i, 22) + (i % 6 == 0 ? .55f : 0), .5f * (Dice(i, 23) - .5f), 1 + i % 4);
    })]);
    private static readonly Vector3[] Papers = [new(.62f, .055f, .035f), new(.62f, .055f, .035f), new(.80f, .42f, .06f), new(.08f, .22f, .48f), new(.85f, .80f, .72f)];

    // ------------------------------ the lanterns of stone

    /// <summary>As high as a tall man. The large one is the same, three times.</summary>
    internal static readonly House Toro = new("sign-lamp", (m, _, _) =>
    {
        void Six(Look look, float y, Vector3? tint, params Vector2[] rows) => m.Turned(look, new(0, y, 0), rows, tint, 6, null, .015f); var grey = new Vector3(.95f, .97f, 1.05f);
        Six(Looks.Granite, -.8f, grey, new(.62f, 0), new(.62f, .86f), new(.50f, 1.02f), new(.30f, 1.10f)); m.Turned(Looks.Granite, new(0, .22f, 0), [new(.25f, 0), new(.21f, .10f), new(.20f, .45f), new(.25f, .50f), new(.25f, .58f), new(.20f, .63f), new(.21f, 1.0f), new(.26f, 1.08f)], grey, 12); Six(Looks.Granite, 1.28f, grey, new(.26f, 0), new(.50f, .12f), new(.52f, .22f), new(.40f, .25f));
        for (int i = 0; i < 6; i++) { float a = i * MathF.Tau / 6; Vector3 P(float t, float r, float y) => new(MathF.Cos(t) * r, y, MathF.Sin(t) * r); m.Timber(Looks.Granite, P(a, .33f, 1.5f), P(a, .33f, 1.98f), .09f, .09f, P(a, 1, 0), grey); m.Quad(Looks.Glow, P(a, .29f, 1.52f), P(a + MathF.Tau / 6, .29f, 1.52f), P(a + MathF.Tau / 6, .29f, 1.96f), P(a, .29f, 1.96f), P(a + MathF.Tau / 12, 1, 0), Vector4.One, default, new(.3f, 0), new(.3f, .4f), new(0, .4f)); }
        Six(Looks.Granite, 1.96f, grey, new(.40f, 0), new(.72f, .06f), new(.74f, .15f), new(.40f, .30f), new(.16f, .42f), new(0, .43f)); m.Turned(Looks.Granite, new(0, 2.37f, 0), [new(.10f, 0), new(.15f, .08f), new(.13f, .18f), new(0, .30f)], grey, 9);
    }, 1.5f) { Plain = 60, Casts = 0b0111 };

    // ------------------------------ the man of snow

    private static readonly House Man = new("sign-snow", (m, _, _) =>
    {
        void Ball(Vector3 at, float r, int seed) => m.Sheet(Heap, (u, v) => { float a = u * MathF.Tau, b = (v - .5f) * MathF.PI; var d = new Vector3(MathF.Cos(b) * MathF.Cos(a), MathF.Sin(b), MathF.Cos(b) * MathF.Sin(a)); return at + d * r * new Vector3(1, .90f, 1) * (1 + .055f * Maker.Wave(d.X * 2.3f + d.Y + seed, d.Z * 2.3f - d.Y, 1831) + .02f * Maker.Wave(d.X * 7 + seed, d.Z * 7 + d.Y * 6, 1832)); }, 30, 16, Vector3.UnitY, (u, v) => new(u * 9, v * 5), (u, v) => { float k = .80f + .28f * Dice((int)(u * 30) % 30 * 3 + (int)(v * 16) * 101 + seed, 31) - .20f * (1 - v); return new(k * .94f, k * .98f, k * 1.03f, 1); }, (u, v, n) => { float a = u * MathF.Tau, b = (v - .5f) * MathF.PI; var d = new Vector3(MathF.Cos(b) * MathF.Cos(a), MathF.Sin(b), MathF.Cos(b) * MathF.Sin(a)); return Vector3.Dot(n, d) < 0 ? -n : n; });
        var low = new Vector3(0, 2.15f, 0); var head = new Vector3(.12f, 5.95f, .05f); Ball(low, 2.85f, 1); Ball(head, 1.95f, 2); Vector3 On(Vector3 c, float r, float x, float y) => c + new Vector3(x, y, MathF.Sqrt(MathF.Max(.1f, r * r - x * x - y * y)));
        foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Dark, On(head, 1.95f, s * .62f, .28f), new(.46f, .56f, .30f), .3f * s, .4f, null, 10); for (int i = 0; i < 6; i++) { float x = (i - 2.5f) * .24f; m.Stone(Looks.Dark, On(head, 1.95f, x, -.86f + .55f * x * x), new(.22f, .20f, .16f), i, .5f, null, 7); } for (int i = 0; i < 3; i++) m.Stone(Looks.Dark, On(low, 2.8f, .05f * i, 1.35f - i * .85f), new(.36f, .36f, .24f), i, .5f, null, 8);
        m.Turned(Looks.Fruit, On(head, 1.95f, 0, -.22f) - new Vector3(0, .24f, 0), [new(0, 0), new(.24f, .06f), new(.31f, .24f), new(.22f, .42f), new(0, .46f)], new(1.5f, .75f, .25f), 12);
        // No snow falls on the ground below him, so he stands on a flat heap of it.
        Snowball(m, new(0, -.10f, 0), new(3.35f, .50f, 3.35f), 3, 26);
        // Somebody misses a tub for the bath.
        var tilt = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -.16f); m.Turned(Looks.Cedar, head + new Vector3(.15f, 1.50f, 0), [new(1.32f, 0), new(1.18f, 1.25f), new(0, 1.26f)], new(1.25f, 1.0f, .72f), 18, tilt); foreach (float y in (float[])[.22f, .92f]) m.Turned(Looks.Bamboo, head + new Vector3(.15f, 1.50f, 0) + Vector3.Transform(new(0, y, 0), tilt), [new(1.30f - .11f * y, 0), new(1.36f - .11f * y, .03f), new(1.36f - .11f * y, .13f), new(1.30f - .11f * y, .16f)], null, 18, tilt);
        var neck = new Vector3(.06f, 4.52f, 0); m.Tube(Looks.Dyed, [.. Enumerable.Range(0, 21).Select(i => { float a = i * MathF.Tau / 20; return neck + new Vector3(MathF.Cos(a) * 1.62f, .10f * MathF.Sin(a * 2), MathF.Sin(a) * 1.62f); })], _ => .34f, null, 8, (t, a) => 1 + .12f * MathF.Sin(a * 3 + t * 30)); foreach (int k in (int[])[0, 1]) m.Sheet(Looks.Dyed, (u, v) => neck + new Vector3(.75f + .35f * k + (u - .5f) * .72f + .22f * v * k, -.10f - (2.0f - .5f * k) * v, 1.55f + .75f * v - .22f * v * v + .08f * MathF.Sin(u * 7 + v * 4)), 4, 5, Vector3.UnitZ, (u, v) => new(u * .7f, v * 2), (_, v) => new(Vector3.One * (1.1f - .3f * v), 1));
        void Arm(int s, Vector3 a, Vector3 b) { m.Log(Looks.Cedar, a, b, .11f, .07f, new(0, .2f, 0), new(.45f, .38f, .33f), .1f, 6); var way = Vector3.Normalize(b - a); for (int i = -1; i < 2; i++) m.Log(Looks.Cedar, b - way * .3f, b + way * .55f + new Vector3(0, .35f * i, .25f * i * s), .05f, .025f, default, new(.45f, .38f, .33f), .1f, 5); }
        Arm(1, new(2.0f, 3.4f, .3f), new(4.3f, 5.2f, .9f)); Arm(-1, new(-2.0f, 3.4f, .3f), new(-4.1f, 4.4f, 1.0f));
    }, 5) { Plain = 70, Casts = 0b0111 };

    public static IEnumerable<Action> Parts() { foreach (var house in (House[])[Straw, Bars, .. Body, Eye, Pole, Blades, Cane, Toro, Man, Afar.Lantern, Hide, Likeness, Strings, Streamer, Bib, Torn, Blessed, Umbrellas, Ladles, Cloths, Ropes, Dolls, Began, Wife, Icicles, Girl]) yield return () => { while (house.Ahead()) { } }; }

    // ---------------------------------------------------------------- the picture

    private static float Toward(int spot, int eye) { var to = Eyes[eye].Eye - Spots[spot].At; return MathF.Atan2(to.X, to.Y); }
    private static readonly (Vector3 Color, float Size)[] Fishes = [(new(.10f, .11f, .15f), 1.65f), (new(.62f, .05f, .03f), 1.45f), (new(.05f, .16f, .42f), 1.27f), (new(.74f, .25f, .035f), 1.09f), (new(.08f, .27f, .13f), .92f)];
    private static readonly List<Instance> _lit = [], _wheels = [], _canes = [], _eyes = []; private static readonly List<Instance>[] _links = [[], [], []];

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; float hour = w.Hour, t = canvas.Time, dark = Math.Clamp(MathF.Max(6.6f - hour, hour - 17.4f) * 1.5f, 0, 1); _lit.Clear(); var foot = Foot.Value; var warm = new Vector3(1, .55f, .24f);
        bool Seen(int spot, float high, float reach) => canvas.Sees(foot[spot] + new Vector3(0, high / 2, 0), high * .8f, reach); Matrix4x4 Stands(int spot, float yaw, float size = 1) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(foot[spot]);
        // From afar one sees what a light falls on, not the light, so it grows with the distance.
        void Shine(Vector3 at, float strong, float round) { if (dark <= 0) return; float wide = Math.Clamp((Vector3.Distance(canvas.Eye, at) - 40) / 120, 0, 1); canvas.Lights.Add(LocalLight.Point(at, warm * (strong * dark * (.35f + 1.4f * wide)), round * (1 + .5f * wide), false) with { Falloff = 1.4f, Scatter = .3f + .5f * wide }); }
        void Hang(Vector3 at, float size, int copy) { if (Vector3.Distance(canvas.Eye, at) > 260) return; Afar.Lantern.Draw(canvas, Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationX(.05f * MathF.Sin(t * .8f + copy)) * Matrix4x4.CreateRotationZ(.05f * MathF.Sin(t * .7f + copy * 2)) * Matrix4x4.CreateTranslation(at), RenderPass.Color, false, 100 + copy, .3f + 1.5f * dark); if (dark > 0 && Wayside.Burning(canvas, at - new Vector3(0, .55f * size, 0), .42f * size, .010f, 1.5f * dark, copy) is { } one) _lit.Add(one); }

        if (Seen(Crow, 14, 600)) { var at = Stands(Crow, Toward(Crow, 0)); Straw.Draw(canvas, at); Worn(w)?.Draw(canvas, at); Hang(Vector3.Transform(new(4.7f, 8.3f, .3f), at), 2.2f, 0); Shine(Vector3.Transform(new(3.4f, 8.4f, 3.4f), at), 15, 17); }
        if (Seen(Gate, 15, 700)) { var at = Stands(Gate, MathF.Atan2(-Across.Y, Across.X), Tall); Bars.Draw(canvas, at); Hangs(canvas, w, at); foreach (int s in (int[])[-1, 1]) Hang(Vector3.Transform(new(s * 2.9f, 6.35f, .1f), at), 2.2f, 2 + s); foreach (int s in (int[])[-1, 1]) Shine(Vector3.Transform(new(0, 6.2f, s * 2.6f), at), 13, 17); }
        if (Seen(Carps, 30, 800))
        {
            Pole.Draw(canvas, Stands(Carps, .4f)); foreach (var list in _links) list.Clear(); _eyes.Clear(); int flying = Flying(w); float blows = 2.75f + .20f * MathF.Sin(t * .23f), high = Mast - 1.3f;
            for (int i = 0; i < Fishes.Length; i++)
            {
                if (i >= flying) break;
                var (color, size) = Fishes[i]; high -= 1.45f * size; var joint = foot[Carps] + new Vector3(0, high, 0); high -= 1.35f * size; float rate = 2.1f + .25f * i;
                for (int k = 0; k < Links; k++)
                {
                    float turn = blows + .16f * MathF.Sin(t * .6f + i) + (.10f + .13f * k) * MathF.Sin(t * rate - k * 1.15f + i * 1.7f), hang = -.10f - .05f * MathF.Sin(t * .37f + i) - .07f * k + .09f * MathF.Sin(t * rate * .8f - k * 1.3f + i); var way = new Vector3(MathF.Cos(hang) * MathF.Sin(turn), MathF.Sin(hang), MathF.Cos(hang) * MathF.Cos(turn));
                    if (k == 0) joint += way * (.75f * size); var at = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(hang) * Matrix4x4.CreateRotationY(turn - MathF.PI / 2) * Matrix4x4.CreateTranslation(joint); _links[k].Add(new(at, new Vector4(color, 1))); if (k == 0) _eyes.Add(new(at, Vector4.One)); joint += way * (Long * size * .985f);
                }
            }
            if (flying > Fishes.Length) Streams(canvas, foot[Carps], blows); for (int k = 0; k < Links; k++) Body[k].Many(canvas, [.. _links[k]], "fly"); Eye.Many(canvas, [.. _eyes], "fly"); Hang(foot[Carps] + new Vector3(.5f, 4.4f, -.3f), 1.5f, 5); Shine(foot[Carps] + new Vector3(2.5f, 12, -6), 26, 30); Shine(foot[Carps] + new Vector3(0, 21, -6), 16, 24);
        }
        if (Seen(Wheel, 14, 600))
        {
            _wheels.Clear(); _canes.Clear(); float look = Toward(Wheel, 5); var all = Wheels.Value; bool near = Vector3.Distance(canvas.Eye, foot[Wheel]) < 260;
            string apes = w.Fact("sign.now.wheel"); bool torn = apes == "killed", tied = apes == "bound"; Around(canvas, apes, Stands(Wheel, look));
            for (int i = 0; i < (near ? all.Length : 1); i++) { var (at, size, turn, color) = all[i]; float gust = tied && i == 0 ? .4f + .03f * MathF.Sin(t * 1.9f) : t * 1.3f + .9f * MathF.Sin(t * .31f + i) + .4f * MathF.Sin(t * .83f + i * 2); var stand = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(look + turn) * Matrix4x4.CreateTranslation(at); if (i == 0) Cane.Draw(canvas, stand); else _canes.Add(new(stand, Vector4.One)); if (torn && i % 3 != 0) continue; _wheels.Add(new(Matrix4x4.CreateRotationZ(-gust * (i == 0 ? .7f : 1.6f) / MathF.Sqrt(size) + i) * Matrix4x4.CreateTranslation(0, Stick, .17f) * stand, new Vector4(Papers[color], 1))); }
            if (torn) { Torn.Many(canvas, [_wheels[0]], "turn"); _wheels.RemoveAt(0); } if (_wheels.Count > 0) Blades.Many(canvas, [.. _wheels], "turn"); if (_canes.Count > 0) Cane.Many(canvas, [.. _canes], "stand"); var to = new Vector3(MathF.Sin(look), 0, MathF.Cos(look)); Hang(foot[Wheel] + to * .5f + new Vector3(0, 4.9f, 0), 1.7f, 6); Shine(foot[Wheel] + to * 3.4f + new Vector3(0, 6.2f, 0), 15, 17);
        }
        void Lit(Vector3 at, float size, float yaw, int copy, float reach, bool burns = true)
        {
            if (!canvas.Sees(at + new Vector3(0, size, 0), size * 1.6f, reach)) return; Toro.Draw(canvas, Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at), copy: copy, light: burns ? .3f + 1.7f * dark : .12f); if (burns && copy > 0) Bib.Draw(canvas, Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(Down) * Matrix4x4.CreateTranslation(at), copy: copy); if (dark <= 0 || !burns) return; var flame = at + new Vector3(0, 1.72f * size, 0); if (Wayside.Burning(canvas, flame, .34f * size, .012f, 1.7f * dark, 20 + copy) is { } one) _lit.Add(one);
            if (size > 1.5f) { foreach (int s in (int[])[-1, 1]) Shine(flame + new Vector3(-2.6f, .4f, 2.2f * s), 11, 17); } else if (Vector3.Distance(canvas.Eye, at) < 170) canvas.Lights.Add(LocalLight.Point(flame + new Vector3(0, .25f, 0), warm * (2.6f * dark), 9, false) with { Falloff = 1.4f });
        }
        Lit(foot[Lamp], Large, .3f, 0, 600); for (int i = 0; i < Small.Value.Length; i++) Lit(Small.Value[i], .95f + .15f * Dice(i, 41), Dice(i, 42), 1 + i, 260, i < Burning(w));
        if (Seen(Snow, 9, 600)) { var at = Stands(Snow, Toward(Snow, 7)); Man.Draw(canvas, at); Follows(canvas, w, at, Toward(Snow, 7)); Hang(Vector3.Transform(new(4.35f, 5.0f, .95f), at), 2.1f, 7); Shine(Vector3.Transform(new(3.6f, 5.2f, 3.8f), at), 16, 18); }
        Wayside.Flames(canvas, _lit, "sign-flames");
    }

    // ---------------------------------------------------------------- what one finds there

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) yield break; var from = w.Hunter.Feet; var foot = Foot.Value; if (News(w, from) is { } news) yield return news;
        for (int i = 0; i < foot.Length; i++)
        {
            string id = "sign." + i; if (Far(from, foot[i]) > 7 || w.Fact(id) != "" || Beside(i, from) is not { } at) continue;
            var (text, sound, says) = i switch
            {
                Crow => ("Look up into his face", "cloth", "Someone has written the face with letters. Below the hem hang small wooden tags: the names of all who helped to stuff him."),
                Gate => ("Lay a hand on the post", "wood", "The paint is fresh. Behind it the road looks as it did before, only quieter."),
                Carps => ("Read the board at the mast", "wood", "“One for each night on which nobody was fetched. Ropes are in the box.”"),
                Wheel => ("Blow against a small wheel", "cloth", "It turns, and all the others turn with it, and then the great one."),
                Lamp => ("Warm your hands at the light", "stone", "Every evening somebody climbs up here with oil. The steps in the snow go up, and none come down."),
                _ => ("Set his scarf right", "cloth", "It is warm on the inside."),
            };
            yield return new(id, at, text, g => { g.Facts[id] = "1"; g.Cue(sound, at, .5f); g.Tell(says, 320); }) { Reach = 3.2f };
        }
    }

    /// <summary>The point of a landmark that the hands reach from here, or nothing.</summary>
    private static Vector3? Beside(int i, Vector3 from)
    {
        var at = Foot.Value[i] + (i == Gate ? new Vector3(Across.X * Half * Tall, 0, Across.Y * Half * Tall) : default); float off = i switch { Crow => .4f, Gate => .9f, Carps => .75f, Wheel => .2f, Lamp => 2.0f, _ => 2.7f };
        var to = Flat(from - at); if (to.X * to.X + to.Z * to.Z < .01f) to = new(1, 0, 0); at += Scale(Unit(to), off) + new Vector3(0, 1.25f, 0); return Far(from, at) > 4 ? null : at;
    }

    /// <summary>sign:crow, sign:gate, sign:carps, sign:wheel, sign:lamp and sign:snow, some steps before each of them. With killed, bound or settled behind the crow, the gate, the wheel or the snow, sign:carps:6 and sign:lamp:4 as they are after that.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        Set(w, words); int i = Math.Max(0, Array.IndexOf(["crow", "gate", "carps", "wheel", "lamp", "snow"], words.Length > 1 ? words[1] : "crow")); var eye = Eyes.First(e => e.Spot == i).Eye; var to = eye - Spots[i].At; to /= MathF.Sqrt(to.X * to.X + to.Y * to.Y); float far = i == Carps ? 30 : 19;
        return (Ground.On(Foot.Value[i] + new Vector3(to.X * far, 0, to.Y * far)), Math.Atan2(to.X, to.Y));
    }
}
