using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Mountain;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// All the others. Before those whom one knows by now goes a long row that nobody has counted, each with a lantern, down to the first gate and through it. From the first bend one sees it as a string of lights.
/// And beside the road, between the trees, stand some who do not come along: only outlines, with eyes. They are a picture and nothing else, nobody can touch them.
/// </summary>
internal static class Throng
{
    private const int Bearers = 60, Watchers = 46, Round = 38; private const float Apart = 3.2f;
    private static float Dice(int i, uint k) => Maker.Dice(i, 6200 + k);

    // ---------------------------------------------------------------- their outlines

    private static readonly Look Lantern = new("ash", default) { Plain = new(new(.9f, .5f, .2f, 1), 0, 1, new(3.6f, 1.55f, .42f)) }, Eye = new("ash", default) { Plain = new(new(.8f, .7f, .3f, 1), 0, 1, new(1.9f, 1.45f, .40f)) };
    private static readonly Vector3[] Tints = [new(1.7f, 2.0f, 3.2f), new(1.0f, .75f, 1.6f), new(1.5f, 1.2f, 1.0f), new(1.3f, .9f, 1.1f), new(1.1f, 1.7f, 1.6f), new(2.3f, 1.8f, 2.0f)];
    /// <summary>The kinds, each with one thing that one knows again from far away: a hat like a roof, a neck, horns, one leg, a head that is too large, two ears.</summary>
    private static void Shape(Maker m, int kind, bool dark)
    {
        Look cloth = dark ? Looks.Dark : Looks.Indigo, other = dark ? Looks.Dark : kind == 0 ? Looks.Straw : Looks.Rubbed; var tint = Tints[kind];
        void Robe(float high, float foot, float shoulder) => m.Turned(cloth, default, (Vector2[])[new(0, .04f), new(foot, .04f), new(foot * .82f, high * .45f), new(shoulder, high * .86f), new(shoulder * .45f, high), new(0, high)], tint, 9);
        void Head(float y, float z, float r, Vector3 skin) => m.Turned(other, new(0, y, z), (Vector2[])[new(0, -r), new(r * .75f, -r * .6f), new(r, 0), new(r * .75f, r * .65f), new(0, r)], skin, 8);
        void Eyes(float y, float z, float apart, float size) { foreach (int s in (int[])[1, -1]) m.Box(Eye, new(size * 1.7f, size, .012f), new Vector3(s * apart, y, z), null, .003f); }
        var skin = new Vector3(1.3f, 1.0f, .8f);
        switch (kind)
        {
            case 0: Robe(1.45f, .34f, .25f); Head(1.52f, .04f, .12f, skin); m.Turned(other, new(0, 1.50f, .04f), (Vector2[])[new(.02f, .24f), new(.44f, .0f), new(.42f, -.02f), new(0, .10f)], new(1.2f, .85f, .45f), 10); Eyes(1.47f, .17f, .045f, .018f); break;
            case 1: Robe(1.35f, .32f, .21f); m.Tube(other, [new(0, 1.3f, 0), new(.10f, 1.65f, .05f), new(-.10f, 2.05f, .10f), new(.06f, 2.42f, .22f)], _ => .055f, skin, 6); Head(2.50f, .27f, .13f, skin); m.Turned(cloth, new(.06f, 2.60f, .20f), (Vector2[])[new(0, -.02f), new(.13f, 0), new(.10f, .10f), new(0, .15f)], new(.4f, .4f, .6f), 8); Eyes(2.50f, .40f, .05f, .02f); break;
            case 2: Robe(1.85f, .46f, .44f); Head(2.02f, .10f, .22f, new(1.8f, .5f, .4f)); foreach (int s in (int[])[1, -1]) { m.Tube(other, [new(s * .11f, 2.16f, .10f), new(s * .19f, 2.33f, .12f), new(s * .17f, 2.52f, .17f)], u => .05f * (1 - .85f * u), new(1.7f, 1.4f, .8f), 5); m.Tube(cloth, [new(s * .40f, 1.5f, 0), new(s * .58f, 1.1f, .08f), new(s * .50f, .78f, .20f)], _ => .11f, tint, 6); } Eyes(2.04f, .31f, .08f, .03f); break;
            case 3: m.Turned(cloth, new(0, .55f, 0), (Vector2[])[new(.02f, 1.15f), new(.10f, .95f), new(.30f, .12f), new(.27f, 0), new(0, .10f)], new(3.0f, .8f, .7f), 8); m.Tube(other, [new(0, .6f, 0), new(0, .06f, 0), new(0, .03f, .16f)], _ => .045f, skin, 5); m.Box(Eye, new(.12f, .07f, .012f), new Vector3(0, 1.02f, .235f), null, .003f); break;
            case 4: Robe(.72f, .26f, .17f); Head(.92f, .05f, .25f, new(1.1f, 1.5f, .8f)); Eyes(.94f, .28f, .10f, .035f); break;
            default: Robe(1.40f, .36f, .22f); Head(1.50f, .05f, .14f, new(2, 1.9f, 1.8f)); m.Turned(cloth, new(0, 1.36f, 0), (Vector2[])[new(.27f, -.12f), new(.19f, .20f), new(0, .34f)], tint, 8); foreach (int s in (int[])[1, -1]) m.Tube(cloth, [new(s * .10f, 1.62f, .02f), new(s * .13f, 1.86f, .02f)], u => .055f * (1 - .9f * u), tint, 5); Eyes(1.51f, .185f, .055f, .02f); break;
        }
    }
    internal const int Kinds = 6;
    private static House[] Made(bool dark) => [.. Enumerable.Range(0, Kinds).Select(k => new House((dark ? "throng-dark" : "throng") + k, (m, _, _) => Shape(m, k, dark), 1.4f))];
    internal static readonly House[] Lit = Made(false), Dark = Made(true);
    /// <summary>A long pole, and the paper hangs high over all heads: so the whole string shows above those who walk in front.</summary>
    internal static readonly House Light = new("throng-light", (m, _, _) =>
    {
        m.Tube(Looks.Dark, [new(.24f, .85f, .12f), new(.30f, 2.4f, .22f), new(.32f, 3.45f, .36f), new(.33f, 3.52f, .62f)], _ => .020f, null, 4);
        m.Turned(Lantern, new(.33f, 2.78f, .62f), (Vector2[])[new(0, 0), new(.15f, .01f), new(.24f, .18f), new(.24f, .40f), new(.16f, .60f), new(0, .61f)], null, 9); foreach (float y in (float[])[2.75f, 3.37f]) m.Turned(Looks.Dark, new(.33f, y, .62f), (Vector2[])[new(0, 0), new(.17f, 0), new(.17f, .05f), new(0, .05f)], null, 8);
    }, 1);

    // ---------------------------------------------------------------- where they are

    /// <summary>Three hundred steps before the gate no branch hangs over the road, or one would walk the last piece of the way through needles and see no light at all.</summary>
    internal static bool Tended(Vector3 p)
    {
        if (Followers.Clear(p)) return true; var gate = Gate.On(0, 0, 0); if (MathF.Abs(p.X - gate.X) > 280 || MathF.Abs(p.Z - gate.Z) > 280) return false; var (s, side) = Parade.Find(p); if (s < Ends.Value - 280 || s > Ends.Value - 3) return false;
        return MathF.Abs(side) < 5.6f && Far(p, Parade.On(s, 0)) < 5.8f;
    }
    private static readonly Lazy<float> Ends = new(() => Parade.Find(Gate.On(0, 0, 0)).S);
    /// <summary>One in the row, while the first of those one knows is so far along the road. Whoever has gone through the gate stands behind it on both sides, before the light.</summary>
    private static (Vector3 Feet, Vector3 Ahead, bool Stands) Place(int i, float file, float gone)
    {
        float s = file + 12 + i * Apart + 1.2f * (Dice(i, 1) - .5f), end = Ends.Value; int side = i % 2 == 0 ? 1 : -1; if (s < end - 1) return (Parade.On(s, side * (1.0f + .6f * Dice(i, 2))), Parade.Along(s).Ahead, false);
        // Those at the end of the row went through first, and so they stand furthest away. When it is over they are the first who go.
        float deep = 2.6f + 8.5f * (1 - i / (float)Bearers) * Math.Clamp((s - end + 1) / 14, 0, 1), wide = 1.0f + 3.6f * Dice(i, 3) * Math.Clamp((s - end + 1) / 14, .1f, 1); deep += MathF.Max(0, gone - 4 * Dice(i, 4)) * Parade.Pace; if (gone > 0) wide = float.Lerp(wide, 1.2f, Math.Clamp(gone / 7, 0, 1));
        var at = Ground.On(Gate.On(side * wide, 0, deep)); var to = Flat(Gate.On(0, 0, gone > 0 ? 60 : -4) - at); return (at, Unit(to), gone <= 0 && s > end + 14);
    }
    private static readonly Lazy<(Vector3 At, int Kind, float Size)[]> Trees = new(() =>
    {
        // Some along the way and more of them close to the gate, always a few steps behind the first trees.
        var all = new List<(Vector3, int, float)>(); for (int i = 0; i < Watchers; i++) { float t = Dice(i, 5), s = Ends.Value - 6 - 235 * MathF.Pow(t, 1.4f); float off = (i % 2 == 0 ? 1 : -1) * (6.5f + 8 * Dice(i, 6)); var at = Parade.On(s, off); if (Ground.Slope(at.X, at.Z) < .9f) all.Add((at, (int)(Dice(i, 7) * Kinds), 1 + .7f * Dice(i, 8))); }
        // And round the gate they stand close together, in two loose rows, so that nowhere there is only dark.
        for (int i = 0; i < Round; i++) { int side = i % 2 == 0 ? 1 : -1; float along = i / 2 / (Round / 2f - 1); var at = Ground.On(Gate.On(side * (5.6f + 5.5f * along + 2.6f * Dice(i, 13)), 0, 2.5f - 19 * along + 3 * (Dice(i, 14) - .5f))); if (Ground.Slope(at.X, at.Z) < 1.1f) all.Add((at, (i / 2 * 5 + side + 1) % Kinds, 1 + .45f * Dice(i, 15))); } return [.. all];
    });

    /// <param name="file">How far the known ones are along the road, or beyond the gate when they stand there.</param>
    /// <param name="gone">Seconds since everybody leaves.</param>
    internal static void Draw(Canvas canvas, float file, float gone)
    {
        if (file <= 0) file = Ends.Value + 30; var some = new List<Instance>[Kinds]; var dark = new List<Instance>[Kinds]; for (int k = 0; k < Kinds; k++) (some[k], dark[k]) = ([], []); var lamps = new List<Instance>(); float time = canvas.Time;
        for (int i = 0; i < Bearers; i++)
        {
            var (feet, ahead, stands) = Place(i, file, gone); if (!canvas.Sees(feet + new Vector3(0, 1.3f, 0), 3, 260)) continue; float far = Vector3.Distance(canvas.Eye, feet), step = stands ? .5f * MathF.Sin(time * .7f + i) : MathF.Sin(time * 5.2f + i * 1.9f); int kind = i * 5 % Kinds; float size = .92f + .28f * Dice(i, 9);
            var place = Matrix4x4.CreateScale(size, size * (.85f + .35f * Dice(i, 12)), size) * Matrix4x4.CreateRotationZ(.045f * step) * Matrix4x4.CreateRotationY(MathF.Atan2(ahead.X, ahead.Z)) * Matrix4x4.CreateTranslation(feet + new Vector3(0, stands ? 0 : (kind == 3 ? .28f : .05f) * MathF.Abs(step), 0));
            // Before the light behind the gate one sees nothing of them but the edge.
            (far > 60 || gone >= 0 && stands ? dark : some)[kind].Add(new(place, Vector4.One));
            // Behind the gate they have put their lanterns out, all but a few: there the light is blue.
            if (stands && i % 7 != 0) continue;
            var fire = Vector3.Transform(new Vector3(.33f, 3.08f, .62f), place);
            // Far away the paper grows a little, so that the last one is still a point of light.
            float grow = MathF.Max(1, far / 75); lamps.Add(new(place * Matrix4x4.CreateTranslation(-fire) * Matrix4x4.CreateScale(grow) * Matrix4x4.CreateTranslation(fire), Vector4.One)); if (stands || far > 120 || lamps.Count > 44) continue;
            // The nearest ones paint a warm pool round the feet of whoever carries them: their light hangs lower than the paper, so that it stays together.
            bool near = lamps.Count <= 12; canvas.Lights.Add(LocalLight.Point(near ? fire - new Vector3(0, .9f, 0) : fire, new Vector3(1, .43f, .13f) * ((near ? 34 : 12) * Skies.Candle.Flicker(time + i * 2.3f)), near ? 8 : 10) with { Scatter = near ? .22f : .10f });
        }
        // Blue mist hangs behind those who stand beside the gate, or one would see only their eyes.
        if (gone <= 0) foreach (int side in (int[])[1, -1]) { var mist = Gate.On(side * 17, -3.4f, -4); if (canvas.Sees(mist, 18, 70)) canvas.Lights.Add(LocalLight.Point(mist, new Vector3(.18f, .36f, 1) * (side > 0 ? 230 : 100), 19) with { Scatter = .85f }); }
        for (int i = 0; i < Trees.Value.Length; i++)
        {
            var (at, kind, size) = Trees.Value[i]; float far = Vector3.Distance(canvas.Eye, at); if (gone > 3 + 3 * Dice(i, 10) || far < 5.5f || !canvas.Sees(at + new Vector3(0, 1.4f, 0), 3, 75)) continue;
            // A few of them carry a small light in the hand.
            bool lit = (i < Trees.Value.Length - Round ? i % 5 == 1 : i % 3 == 0) && gone <= 0;
            // They turn after whoever passes. Now and then one shuts its eyes, and for that moment it is not there.
            if (!lit && (time + 9 * Dice(i, 11)) % 7 < .22f) continue; var to = canvas.Eye - at; var stood = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(.03f * MathF.Sin(time * .8f + i)) * Matrix4x4.CreateRotationY(MathF.Atan2(to.X, to.Z)) * Matrix4x4.CreateTranslation(at); dark[kind].Add(new(stood, Vector4.One));
            if (lit) { var hand = Vector3.Transform(new Vector3(.24f, .78f, .42f), stood); canvas.Glow(Matrix4x4.CreateScale(.045f, .075f, .045f) * Matrix4x4.CreateTranslation(hand)); canvas.Lights.Add(LocalLight.Point(hand + new Vector3(0, .1f, 0), new Vector3(1, .47f, .16f) * (1.6f * Skies.Candle.Flicker(time + i * 1.7f)), 4.5f) with { Scatter = .15f }); }
        }
        for (int k = 0; k < Kinds; k++) { if (some[k].Count > 0) Lit[k].Many(canvas, [.. some[k]], "row"); if (dark[k].Count > 0) Dark[k].Many(canvas, [.. dark[k]], "edge"); } if (lamps.Count > 0) Light.Many(canvas, [.. lamps], "row");
    }
}
