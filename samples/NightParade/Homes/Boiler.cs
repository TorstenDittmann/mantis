using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Island;
using MantisProject.Pass;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>
/// The barrel of Yunomori. The spring is too hot for a skin, so it is drawn up into the largest barrel of the island, to cool in the wind before it runs down into the bath. Its steam stands over the roofs by day, its lanterns by
/// night, and on its cloth is written what every frozen traveller wants to read. It stands behind the bath, X to the east and Z to the south, on five legs that are thicker than a man.
/// </summary>
internal static class Boiler
{
    private static readonly Vector2 Spot = new(-1.8f, -35.2f); private const float Turn = .16f, Big = 1.45f, Under = 6.6f, Rim = 11.1f, Wide = 2.75f, Eave = 12.5f, Peak = 15.6f, Over = 3.7f;
    private static readonly Look Staves = new("cedar", new Wear(.35f, .45f, .10f, .3f) { Uneven = 1, Relief = 1.1f, Tint = new(.92f, .72f, .54f, 1) }), Legs = new("smoked", new Wear(.5f, .3f, .05f) { Uneven = .9f, Tint = new(1.10f, .92f, .76f, 1) });
    private static readonly Look Cloth = new("canvas", new Wear(.05f, 0) { Both = true, Uneven = .3f, Tint = new(.78f, .76f, .72f, .30f), Thin = new(.40f, .38f, .34f) }), White = new("ash", default) { Plain = new(new(.74f, .83f, .96f, 1), 0, .9f) };
    private static readonly Lazy<Vector3> At = new(() => BathYard.On(Spot.X, Spot.Y)); private static Matrix4x4 Place => Matrix4x4.CreateScale(Big) * Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(At.Value);
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 5300 + row);
    private static Vector3 Round(float a, float r, float y) => new(Cos(a) * r, y, Sin(a) * r);
    private static float Leg(float y) => float.Lerp(3.05f, 2.05f, Math.Clamp(y / Under, 0, 1));

    private static readonly House Barrel = new("yunomori-barrel", (m, fine, _) =>
    {
        int k = 0; Vector3 Tone(float a = .75f, float b = .45f) => new Vector3(1, .96f, .90f) * (a + b * Dice(++k));
        // Five legs that lean together, each on a boulder, with two rings of beams that hold them.
        Vector3 L(int i, float y) => Round(i * Tau / 5 + .31f, Leg(y), y); for (int i = 0; i < 5; i++) { m.Log(Legs, L(i, .15f), L(i, Under), .30f, .25f, default, Tone(), .05f, 10); m.Stone(Looks.Field, L(i, .05f), new(1.35f, .85f, 1.2f), i * 1.9f, .7f, new Vector3(.72f, .75f, .80f) * (.8f + .3f * Dice(i, 1)), 12); }
        foreach (float y in (float[])[2.35f, 4.9f]) for (int i = 0; i < 5; i++) { var (a, b) = (L(i, y), L((i + 1) % 5, y)); var d = Vector3.Normalize(b - a) * .55f; m.Timber(Legs, a - d, b + d, .15f, .28f, null, Tone(), .008f); m.Lash(Looks.Rope, a, b - a, .24f, .035f, 3, false); }
        for (int i = 0; i < 5; i++) if (i != 1) m.Log(Legs, L(i, 2.4f), L((i + 1) % 5, 4.8f), .10f, .09f, default, Tone(), .05f, 7);
        for (int i = -4; i <= 4; i++) { float half = Sqrt(MathF.Max(.2f, 9.3f - i * i * .52f)); m.Timber(Legs, new(-half, Under + .05f, i * .70f), new(half, Under + .05f, i * .70f), .26f, .30f, Vector3.UnitZ, Tone(), .008f); }
        // The barrel: staves as wide as a door, a belly, and hoops of split bamboo as thick as an arm.
        static float Belly(float t) => Wide * (.93f + .12f * Sin(t * PI) + .02f * t); const int staves = 30;
        m.Sheet(Staves, (u, v) => { float a = u * Tau, edge = Abs(u * staves - MathF.Round(u * staves)); return Round(a, Belly(v) - .035f * Exp(-edge * edge * 180), Under + .2f + (Rim - Under - .2f) * v); }, staves * 6, 10, Vector3.UnitY, (u, v) => new(v * 4.4f, u * 17), (u, v) => { int s = (int)(u * staves); float wet = Exp(-Pow((v - .96f) * 6, 2)) + .7f * Exp(-Pow(v * 5, 2)) + (Dice(s, 3) > .7f ? .5f * (1 - v) : 0); return new(new Vector3(1.05f, .97f, .88f) * ((.72f + .50f * Dice(s, 2)) * (1 - .45f * MathF.Min(1, wet))), 1); }, (u, _, n) => { float a = u * Tau; var o = new Vector3(Cos(a), 0, Sin(a)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        foreach (var (t, r) in ((float, float)[])[(.08f, .085f), (.13f, .07f), (.40f, .075f), (.80f, .075f), (.93f, .10f)]) for (int one = 0; one < 2; one++) { float y = Under + .2f + (Rim - Under - .2f) * t + one * r * 1.5f; m.Tube(Looks.Bamboo, [.. Enumerable.Range(0, 41).Select(i => Round(i * Tau / 40, Belly(t) + r * .6f + .02f * Sin(i * 2.3f + one * 2), y + .03f * Sin(i * 1.7f + one)))], _ => r, new Vector3(1.15f, 1.0f, .72f) * (.9f + .2f * Dice(++k, 4)), 6, null, 0, false, .3f); }
        m.Turned(Looks.Water, new(0, Rim - .35f, 0), [new(Wide * .92f, 0), new(0, .01f)], null, 24); m.Turned(White, new(0, Rim - .02f, 0), [new(Wide * .95f, 0), new(Wide * 1.02f, .10f), new(Wide * .99f, .20f), new(Wide * .90f, .16f), new(Wide * .88f, 0)], new(.95f), 40);
        // A roof on six posts, far wider than the barrel, and as much snow on it as it can carry.
        for (int i = 0; i < 6; i++) { float a = i * Tau / 6 + .2f; m.Timber(Legs, Round(a, Wide * 1.02f, Rim - .9f), Round(a, Wide * 1.02f, Eave + .45f), .20f, .20f, Round(a, 1, 0), Tone()); m.Timber(Legs, Round(a, Wide, Eave - .7f), Round(a, Over - .35f, Eave + .12f), .11f, .13f, null, Tone()); }
        static Vector3 Roof(float u, float v, float up) { float a = u * Tau, r = (Over + (up > 0 ? .10f : 0)) * (1 - v), eight = 1 + .05f * Cos(a * 6 - 1.2f) * (1 - v); return Round(a, r * eight, Eave + (Peak - Eave) * Pow(v, 1.12f) + up); }
        m.Sheet(Looks.Shingle, (u, v) => Roof(u, v * .22f, 0), 48, 2, Vector3.UnitY, (u, v) => new(u * 23, v)); m.Sheet(Legs, (u, v) => Roof(u, v * .9f, -.10f), 36, 5, -Vector3.UnitY, (u, v) => new(u * 20, v * 4), (u, v) => new(new Vector3(.85f, .75f, .65f) * ((int)(u * 36) % 3 == 0 ? .6f : 1), 1)); m.Sheet(Legs, (u, v) => Roof(u, 0, 0) - new Vector3(0, .14f * v, 0), 48, 1, Vector3.UnitY, (u, v) => new(u * 23, v * .14f), null, (u, _, _) => new(Cos(u * Tau), 0, Sin(u * Tau)));
        float Deep(float u, float v) => (.36f + .10f * Sin(u * Tau * 2 + 1) + .07f * Sin(u * Tau * 5)) * (1 - .35f * v); m.Sheet(White, (u, v) => { float w = MathF.Max(0, (v - .12f) / .88f); var p = Roof(u, w, .02f + Deep(u, w) * Pow(MathF.Min(1, v / .12f), .45f)); if (v < .12f) p += Round(u * Tau, .10f * Sin(v / .12f * PI), 0); return p; }, 60, 14, Vector3.UnitY, (u, v) => new(u * 23, v * 4), (u, v) => new(new Vector3(.97f, 1.0f, 1.04f) * (.86f + .12f * Dice((int)(u * 30) + 60 * (int)(v * 7), 5)), 1), (u, v, n) => n.Y < 0 && v > .1f ? -n : n);
        m.Turned(White, new(0, Peak - .05f, 0), [new(.62f, 0), new(.52f, .32f), new(.26f, .52f), new(0, .58f)], null, 14); Snow.Icicles(fine, new(-1.2f, Eave - .10f, Over), new(1.2f, Eave - .10f, Over), 1.2f, 3, .13f); Snow.Icicles(fine, new(Over, Eave - .10f, -1.2f), new(Over, Eave - .10f, 1.2f), 1.2f, 5, .13f);
        // Snow on the beams, and ice where the barrel drips.
        for (int i = 0; i < 5; i++) { var (a, b) = (L(i, 5.10f), L((i + 1) % 5, 5.10f)); m.Tube(White, [a, Vector3.Lerp(a, b, .3f), Vector3.Lerp(a, b, .7f), b], t => .13f + .04f * Sin(t * 9 + i), null, 7, null, 0, true); } for (int i = 0; i < 6; i++) { float a = i * Tau / 6 + .5f; Snow.Icicles(m, Round(a, 2.5f, Under + .15f), Round(a + .7f, 2.5f, Under + .15f), 1.7f, 11 + i, .17f); }
        // The gutter through which it runs down to the bath, on two crossed sticks.
        Vector3 from = new(-1.6f, Under + .55f, 2.3f), to = new(-4.6f, 4.3f, 6.6f); var way = Vector3.Normalize(to - from); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); m.Timber(Staves, from, to, .46f, .07f, side, new(.8f)); foreach (int s in (int[])[-1, 1]) m.Timber(Staves, from + side * s * .23f + new Vector3(0, .14f, 0), to + side * s * .23f + new Vector3(0, .14f, 0), .06f, .32f, side, new(.95f)); Snow.Icicles(m, from - new Vector3(0, .05f, 0), to - new Vector3(0, .05f, 0), 1.1f, 31, .14f);
        // The pipe out of the spring: a trunk with a hole, wound with straw so that it does not freeze.
        m.Log(Looks.Straw, new(0, -.3f, 0), new(0, Under, 0), .46f, .40f, default, new(1.5f, 1.25f, .85f), .07f, 12); for (int i = 0; i < 6; i++) m.Lash(Looks.Rope, new(0, .8f + i * 1.05f, 0), Vector3.UnitY, .45f, .035f, 2, false); m.Turned(White, new(0, .02f, 0), [new(1.0f, 0), new(.7f, .22f), new(.4f, .34f)], null, 16);
        // A ladder for whoever has to stir it.
        Vector3 low = new(-3.4f, 0, -1.7f), high = new(-2.75f, Rim + .5f, -1.0f); var broad = Vector3.Normalize(new Vector3(-.5f, 0, 1)); foreach (int s in (int[])[-1, 1]) m.Log(Looks.Cedar, low + broad * s * .27f, high + broad * s * .25f, .06f, .05f, default, new(.75f), .03f, 7); for (int i = 1; i < 26; i++) { var p = Vector3.Lerp(low, high, i / 26f); m.Log(Looks.Cedar, p - broad * .28f, p + broad * .28f, .032f, .032f, default, new(.85f), .03f, 5); }
        // Two cloths as high as a house, one for each road, and on each the sign for hot water.
        foreach (int face in (int[])[0, 1]) { var turn = Matrix4x4.CreateRotationY(face * PI / 2); m.Sheet(Cloth, (u, v) => Vector3.Transform(Hangs(u, v), turn), 96, 120, Vector3.TransformNormal(Vector3.UnitZ, turn), (u, v) => new(u * 3, v * 3.9f), (u, v) => new(Dye(u, v), 1)); m.Bamboo(Looks.Bamboo, Vector3.Transform(new(-1.75f, Rim + .06f, 2.93f), turn), Vector3.Transform(new(1.75f, Rim + .06f, 2.93f), turn), .075f, null, 8); }
    }, 13) { Plain = 80, Joined = 38 };
    private static Vector3 Hangs(float u, float v) => new((u - .5f) * 3.1f, Rim - v * 4.15f, 2.98f + .10f * Sin(u * 17) * (.3f + v) + .16f * v * Sin(u * 4 + 1) + .10f * v * v);
    private static Vector3 Dye(float u, float v)
    {
        // The sign is a third of the way down, as wide as the cloth, and a little crooked, as a brush as large as a broom leaves it.
        float x = (u - .5f) * 3.1f, y = v * 4.15f; var p = new Vector2(x / 3.0f + .5f, (y - .45f) / 3.1f); Vector3 blue = new Vector3(.055f, .13f, .36f) * (1.1f - .25f * v + .12f * Sin(u * 17)); if (Yunomori.Yu(p.X, p.Y) || Yunomori.Yu(p.X + .022f, p.Y + .015f) || Yunomori.Yu(p.X - .022f, p.Y - .015f)) return new(1.35f, 1.28f, 1.10f);
        return y > 3.78f && y < 3.92f ? new(1.2f, 1.14f, 1.0f) : blue;
    }

    // Where the lanterns hang: under the roof, before the cloths.
    private static readonly Vector3[] Hooks = [new(-1.95f, Eave - .55f, 3.05f), new(1.95f, Eave - .55f, 3.05f), new(3.05f, Eave - .55f, -1.95f), new(3.05f, Eave - .55f, 1.95f)];
    public static void Solids(Plan plan) { var at = Place; for (int i = 0; i < 5; i++) plan.Post(Vector3.Transform(Round(i * Tau / 5 + .31f, Leg(1), -.2f), at), .7f, 9); plan.Post(At.Value, .75f, 9); plan.Post(Vector3.Transform(new(-3.35f, -.2f, -1.65f), at), .45f, 4); }
    public static bool Open(Vector3 p)
    {
        var o = p - Isle.Of("yunomori").At; float x = o.X - Spot.X, z = o.Z - Spot.Y; if (x * x + z * z < 100) return true; foreach (var eye in (Vector2[])[new(69, -29), new(-33, 62)]) { var d = eye - Spot; float l = d.Length(); d /= l; float s = x * d.X + z * d.Y; if (s > 0 && s < l && Abs(x * d.Y - z * d.X) < 3.4f) return true; } return false;
    }
    public static bool Bare(Vector3 p) { var o = p - Isle.Of("yunomori").At; float x = o.X - Spot.X, z = o.Z - Spot.Y; return x * x + z * z < 30; }
    public static IEnumerable<Action> Parts() { yield return () => { while (Barrel.Ahead()) { } }; }

    /// <summary>Where its steam rises.</summary>
    internal static Vector3 Mouth => At.Value + new Vector3(0, (Rim + .3f) * Big, 0);
    private static readonly List<Instance> _lit = [];
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var at = At.Value; if (!canvas.Sees(at + new Vector3(0, 11, 0), 14, 560)) return; Barrel.Draw(canvas, Place); float hour = w.Hour, t = canvas.Time, dark = ColdWater.Dark(w) ? 0 : Math.Clamp(MathF.Max(7.4f - hour, hour - 16.2f) * 1.8f, 0, 1); var warm = new Vector3(1, .55f, .24f); _lit.Clear(); float far = Vector3.Distance(canvas.Eye, at), wide = Math.Clamp((far - 40) / 120, 0, 1);
        for (int i = 0; i < Hooks.Length; i++)
        {
            var hook = Vector3.Transform(Hooks[i], Place); Island.Afar.Lantern.Draw(canvas, Matrix4x4.CreateScale(1.9f) * Matrix4x4.CreateRotationX(.05f * Sin(t * .9f + i)) * Matrix4x4.CreateRotationZ(.05f * Sin(t * .7f + i * 2)) * Matrix4x4.CreateTranslation(hook), RenderPass.Color, false, 200 + i, .3f + 1.4f * dark); if (dark > 0 && Island.Wayside.Burning(canvas, hook - new Vector3(0, 1.05f, 0), .6f, .008f, 1.4f * dark, 90 + i) is { } one) _lit.Add(one);
        }
        if (dark <= 0) return; Island.Wayside.Flames(canvas, _lit, "barrel-flames");
        // One light for each cloth. From afar one sees what it falls on.
        foreach (int face in (int[])[0, 1]) canvas.Lights.Add(LocalLight.Point(Vector3.Transform(Vector3.Transform(new(0, 10.6f, 5.0f), Matrix4x4.CreateRotationY(face * PI / 2)), Place), warm * ((5 + 7 * wide) * dark * (1 + .04f * Sin(t * 5.3f + face))), 18 + 7 * wide, false) with { Falloff = 1.3f, Scatter = .25f + .4f * wide, Specular = .3f });
        canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, (Rim + .9f) * Big, 0), warm * ((3 + 5 * wide) * dark), 13 + 6 * wide, false) with { Falloff = 1.2f, Scatter = .5f + .5f * wide, Specular = 0 });
    }
}
