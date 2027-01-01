using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The field between the two roads into Yunomori. In summer there is rice on it. Now the straw stands there in stacks round their poles, each under a cap of snow, with the oldest persimmon tree of the village,
/// long drifts that all lean the way the wind goes, and the one way that somebody walks each day.
/// </summary>
internal static class Field
{
    /// <summary>Metres from the middle of the village, how high, and to which side it leans. A cow has eaten from the third.</summary>
    private static readonly (float X, float Z, float High, float Lean)[] Stacks = [(10.5f, 19.5f, 3.7f, .6f), (15.8f, 23.6f, 2.3f, 4.1f), (6.6f, 25.6f, 2.9f, 2.2f), (12.6f, 31.5f, 4.0f, 5.2f), (-13.6f, 11.6f, 3.2f, 1.2f), (20.4f, 33.0f, 2.5f, 3.0f)];
    private static readonly Vector2 Tree = new(-.6f, 23.4f);
    /// <summary>From the door of the lonely house to the road, and a smaller one to the nearest stack.</summary>
    private static readonly Vector2[] Way = [new(3.2f, 30.4f), new(3.4f, 27), new(2.2f, 22), new(1.2f, 17), new(2.6f, 12), new(3.4f, 8.6f)], Aside_ = [new(2.4f, 21.2f), new(5, 20.4f), new(8.8f, 20.0f)];
    private static readonly (Vector2 At, float Long, float Wide, float High)[] Drifts = [(new(-6, 30.5f), 11, 3.4f, .62f), (new(17.5f, 27.6f), 9, 3.0f, .50f), (new(7.6f, 15.2f), 7.5f, 2.4f, .42f), (new(-19.5f, 3.5f), 10, 3.2f, .60f), (new(24.5f, 38), 12, 3.8f, .70f)];
    private static readonly Vector2 Wind = Vector2.Normalize(new(-.90f, -.44f));
    private static float Dice(int i, uint s = 78) => Maker.Dice(i, s);
    private static Vector3 At(float x, float z, float up = 0) => BathYard.On(x, z, up) - BathYard.On(0, 0);

    public static void Solids(Plan plan)
    {
        foreach (var s in Stacks) plan.Post(BathYard.On(s.X, s.Z, -.2f), .26f * s.High, s.High + .2f); plan.Post(BathYard.On(Tree.X, Tree.Y, -.2f), .24f, 3); plan.Post(BathYard.On(Left.X, Left.Y, -.2f), .75f, 1.4f);
    }

    /// <summary>How thick a stack is at a height: narrow at its foot, broadest at a third, and drawn in where the rope goes round.</summary>
    private static float Thick(float t) => .20f + .095f * Sin(Min(1, t / .30f) * PI / 2) - .245f * Pow(Max(0, t - .24f) / .76f, 1.15f) - .035f * Exp(-Pow((t - .70f) * 14, 2));
    private static void Stack(Maker m, int k)
    {
        var (_, _, high, lean) = Stacks[k]; var off = new Vector3(Cos(lean), 0, Sin(lean)) * .10f; Vector3 Heart(float t) => off * (t * t * high) + new Vector3(0, t * high, 0); bool eaten = k == 2;
        float R(float a, float t) => high * Thick(t) * (1 + .06f * Sin(a * 3 + k)) * (eaten ? 1 - .42f * Exp(-Pow((t - .24f) * 5, 2)) * Smooth(.2f, .9f, Cos(a - 2.0f)) : 1); int around = m.Coarse ? 10 : 15, rows = m.Coarse ? 1 : 3;
        // The heart is old and dark, and the bundles hang over it in three rings, the upper ones over the lower ones.
        m.Sheet(Looks.Straw, (u, v) => { float a = u * Tau; return Heart(v) + new Vector3(Cos(a), 0, Sin(a)) * (R(a, v) * .93f * (v > .98f ? 0 : 1)); }, m.Coarse ? 7 : 12, m.Coarse ? 4 : 8, Vector3.UnitY, (u, v) => new(v * high * .5f, u * 2), (_, v) => new(new Vector3(.60f, .50f, .36f) * (.7f + .5f * v), 1), (u, _, _) => new Vector3(Cos(u * Tau), .1f, Sin(u * Tau)));
        for (int ring = 0; ring < 3; ring++) for (int i = 0; i < around - ring * (m.Coarse ? 1 : 2); i++)
        {
            int many = around - ring * (m.Coarse ? 1 : 2), id = k * 100 + ring * 30 + i; float mid = (i + .5f + .35f * (Dice(id) - .5f)) * Tau / many + ring, half = Tau / many * (.52f + .20f * Dice(id, 79)), top = ring switch { 0 => .50f, 1 => .76f, _ => .97f }, end = top - (ring == 0 ? .44f : .36f) - .07f * Dice(id, 80); var tone = Vector3.Lerp(new(.95f, .82f, .58f), new(1.65f, 1.40f, .92f), Dice(id, 81)) * (.84f + .10f * ring);
            m.Sheet(Looks.Straw, (u, v) => { float q = u * 2 - 1, a = mid + q * half * (1 - .25f * v * v), t = float.Lerp(top, end, v) + .02f * q * q; return Heart(t) + new Vector3(Cos(a), 0, Sin(a)) * (R(a, t) + high * (.010f + .022f * v * v + .012f * (1 - q * q))); }, m.Coarse ? 1 : 2, rows, Vector3.UnitY, (u, v) => new(v * .8f, u * .2f), (_, v) => new(tone * (1.10f - .34f * v), 1), (_, _, _) => Vector3.Normalize(new Vector3(Cos(mid), .25f, Sin(mid))));
        }
        m.Log(Looks.Bamboo, Heart(.80f), Heart(1.24f + .10f * Dice(k)), .050f, .036f, default, null, .02f, 6); if (!m.Coarse) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 13).Select(j => Heart(.70f) + new Vector3(Cos(j * Tau / 12), .03f * Sin(j * 2), Sin(j * Tau / 12)) * (R(j * Tau / 12, .70f) + .06f))], _ => .030f, null, 5);
    }

    /// <summary>The branches of the tree: from, to, thick and thin. It has been cut low for a hundred years, so it goes out to the sides and not up.</summary>
    private static readonly (Vector3 A, Vector3 B, float Thick, float Thin, Vector3 Bow)[] Limbs = Grow();
    private static (Vector3, Vector3, float, float, Vector3)[] Grow()
    {
        var all = new List<(Vector3, Vector3, float, float, Vector3)> { (new(0, -.15f, 0), new(.28f, 1.55f, .10f), .30f, .20f, new(-.16f, 0, .08f)) };
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.26f + .5f * Dice(i, 82), far = 1.35f + .9f * Dice(i, 83); var from = new Vector3(.28f, 1.45f + .10f * (i % 2), .10f); var to = from + new Vector3(Cos(a) * far, .55f + .75f * Dice(i, 84), Sin(a) * far); all.Add((from, to, .135f, .060f, new(0, -.24f, 0)));
            for (int j = 0; j < 3; j++) { float b = a + (j - 1) * .85f + .3f * (Dice(i * 3 + j, 85) - .5f), l = .65f + .6f * Dice(i * 3 + j, 86); all.Add((Vector3.Lerp(from, to, .70f + .28f * (j % 2)) + new Vector3(0, -.03f, 0), to + new Vector3(Cos(b) * l, .15f + .55f * Dice(i * 3 + j, 87), Sin(b) * l), .050f, .014f, new(0, -.12f, 0))); }
        }
        return [.. all];
    }
    private static Vector3 Along((Vector3 A, Vector3 B, float Thick, float Thin, Vector3 Bow) l, float t) => Vector3.Lerp(l.A, l.B, t) + l.Bow * (4 * t * (1 - t));
    private static void Wood(Maker m)
    {
        for (int i = 0; i < Limbs.Length; i++) { var l = Limbs[i]; if (m.Coarse && i > 0 && l.Thick < .1f && i % 2 == 0) continue; m.Tube(Looks.Pillar, [.. Enumerable.Range(0, m.Coarse ? 3 : 5).Select(j => Along(l, j / (m.Coarse ? 2f : 4f)))], t => float.Lerp(l.Thick, l.Thin, t) * (i == 0 ? 1 + .45f * Pow(1 - t, 4) : 1), new(.50f, .43f, .42f), m.Coarse ? 4 : i == 0 ? 8 : 5); }
        // What the birds have left. A tree is never picked empty: the last ones are for the guard of the field.
        for (int i = 0; i < 17; i++) { var l = Limbs[1 + (i * 7 + 2) % (Limbs.Length - 1)]; if (l.Thick > .1f) continue; m.Stone(Looks.Fruit, Along(l, .35f + .6f * Dice(i, 88)) - new Vector3(0, .13f, 0), new(.16f, .14f, .16f), i, .15f, new Vector3(.92f, .30f, .03f) * (.8f + .4f * Dice(i, 89)), m.Coarse ? 4 : 7); }
    }

    /// <summary>A sledge that somebody has loaded with straw and left where the way turns off to the stacks: three bundles, two on top, one that has slid down.</summary>
    private static readonly Vector2 Left = new(4.6f, 18.2f);
    private static readonly House Load = new("yunomori-load", (m, _, _) =>
    {
        void Bundle(Vector3 a, Vector3 b, float thick, int k) { m.Tube(Looks.Grey, [a, Vector3.Lerp(a, b, .22f), Vector3.Lerp(a, b, .45f), Vector3.Lerp(a, b, .8f), b], t => thick * (.95f + .55f * Pow(Abs(t - .42f), 1.3f)), new Vector3(1.10f, .92f, .68f) * (.72f + .42f * Dice(k, 92)), m.Coarse ? 6 : 9, (t, a) => 1 + .10f * Sin(a * 4 + k), k, true); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 9).Select(i => { var side = Vector3.Normalize(Vector3.Cross(b - a, Vector3.UnitY)); var up = Vector3.Normalize(Vector3.Cross(side, b - a)); return Vector3.Lerp(a, b, .42f) + (side * Cos(i * Tau / 8) + up * Sin(i * Tau / 8)) * (thick * 1.0f); })], _ => .022f, null, 4); }
        for (int i = 0; i < 3; i++) Bundle(new(-.40f + .40f * i, .70f, -1.15f + .08f * i), new(-.42f + .42f * i, .66f, 1.0f - .06f * i), .22f, i);
        Bundle(new(-.22f, 1.03f, 1.02f), new(-.18f, 1.06f, -1.0f), .22f, 3); Bundle(new(.24f, 1.02f, -1.2f), new(.17f, 1.04f, .85f), .21f, 4); Bundle(new(1.05f, .20f, -.9f), new(1.35f, .22f, .95f), .23f, 5);
    }, 2) { Plain = 24, Casts = 0b0011 };

    private static readonly Lazy<(House Straw, House Tree, Mesh Snow)> Made = new(() =>
    {
        var snow = new Snow(); float Rim(float t) => Smooth(0, .12f, Min(t, 1 - t));
        for (int k = 0; k < Stacks.Length; k++)
        {
            var (x, z, high, lean) = Stacks[k]; var foot = At(x, z); var off = new Vector3(Cos(lean), 0, Sin(lean)) * .10f; int id = k;
            // A cap that leans over on the side away from the wind, thick, with an edge in lobes.
            snow.Sheet(18, 6, (u, v) => { float a = u * Tau, lee = .5f + .5f * (Cos(a) * Wind.X + Sin(a) * Wind.Y), t = float.Lerp(1.0f, .60f + .10f * Maker.Wave(Cos(a) * 1.6f + id, Sin(a) * 1.6f, 1560) - .10f * lee, v), r = high * Thick(t) * v + .10f * high * Sin(v * PI * .75f) * (.7f + .5f * lee) - .05f * high * Pow(v, 8); return foot + off * (t * t * high) + new Vector3(Cos(a) * r, high * (t + .10f * (1 - v * v)), Sin(a) * r); }, null, null, p => foot + off * high * .5f + new Vector3(0, high * .5f, 0));
            // And a skirt round its foot, with a long tail in the lee.
            snow.Sheet(20, 5, (u, v) => { float a = u * Tau, lee = Pow(.5f + .5f * (Cos(a) * Wind.X + Sin(a) * Wind.Y), 3), r = high * (.24f + v * (.30f + .75f * lee)), px = x + Cos(a) * r, pz = z + Sin(a) * r; return At(px, pz, high * .20f * Pow(Max(0, 1 - v), 1.6f) * (1 + .25f * Maker.Wave(Cos(a) * 2 + id, Sin(a) * 2, 1561)) + .03f - .10f * Smooth(.86f, 1, v)); });
        }
        // The drifts: a slow back towards the wind, a sharp edge, and a hollow side.
        for (int k = 0; k < Drifts.Length; k++)
        {
            var (at, long_, wide, high) = Drifts[k]; var to = new Vector2(-Wind.Y, Wind.X); int id = k;
            snow.Sheet(26, 9, (u, v) =>
            {
                float t = u * 2 - 1, s = v * 2 - 1, big = Pow(Max(0, 1 - t * t), .8f), crest = .30f + .12f * Maker.Wave(u * 4 + id, 0, 1562), bow = .9f * t * t + .35f * Maker.Wave(u * 3 + id * 5, 1, 1563), up = s < crest ? Pow((s + 1) / (crest + 1), 1.7f) : Pow(Max(0, 1 - (s - crest) / (1 - crest)), 1.25f);
                var p = at + to * (t * long_ / 2) + Wind * ((s * .5f) * wide * (.35f + .65f * big) + bow); return At(p.X, p.Y, high * big * up + .025f - .10f * Smooth(.86f, 1, Max(Abs(t), Abs(s))));
            });
        }
        // The way: trodden in the middle, with a low bank on both sides.
        foreach (var (line, wide, deep) in ((Vector2[], float, float)[])[(Way, 1.05f, 1f), (Aside_, .75f, .7f), .. SnowHouse.Ways])
        {
            var path = line; Vector2 On(float t) { float q = Math.Clamp(t, 0, .9999f) * (path.Length - 1); int i = (int)q; float f = q - i; Vector2 P(int j) => path[Math.Clamp(j, 0, path.Length - 1)]; Vector2 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2); return .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f); }
            snow.Sheet(line.Length * 7, 8, (u, v) => { var c = On(u); var n = Vector2.Normalize(On(u + .01f) - On(u - .01f)); n = new(-n.Y, n.X); float s = v * 2 - 1, w = wide * (1.08f + .34f * Maker.Wave(u * 7, s > 0 ? 3 : 8, 1564)); var p = c + n * (s * w); float bank = Exp(-Pow((Abs(s) - .68f) * 5.5f, 2)); return At(p.X, p.Y, .025f + .19f * deep * bank * Max(.12f, .85f + .95f * Maker.Wave(u * 11, s > 0 ? 1 : 6, 1565)) - .09f * Smooth(.88f, 1, Abs(s)) - .06f * (1 - Rim(u))); }, (_, v) => new(0, Smooth(.62f, .30f, Abs(v * 2 - 1)) * .75f, 0, 1));
        }
        // On every branch lies as much as it can carry.
        for (int i = 1; i < Limbs.Length; i++)
        {
            var l = Limbs[i]; var foot = At(Tree.X, Tree.Y); var d = l.B - l.A; var side = Vector3.Normalize(new Vector3(-d.Z, 0, d.X)); int id = i;
            snow.Sheet(6, 4, (u, v) => { float t = .06f + .90f * u, s = v * 2 - 1, r = float.Lerp(l.Thick, l.Thin, t), w = (r + .030f) * (.45f + .55f * Rim(u)); return foot + Along(l, t) + side * (s * w) + new Vector3(0, r * .55f + (.085f + .05f * Dice(id, 90)) * (1 - s * s) * (.4f + .6f * Rim(u)) * (1 + .4f * Maker.Wave(u * 5 + id, 0, 1566)) - .05f * s * s, 0); });
        }
        var straw = new House("yunomori-stacks", (m, _, _) => { for (int i = 0; i < Stacks.Length; i++) { int k = i; Put(m, At(Stacks[k].X, Stacks[k].Z, -.05f), 0, q => Stack(q, k)); } }, 40) { Plain = 32 };
        var tree = new House("yunomori-persimmon", (m, _, _) => Wood(m), 3) { Plain = 26 }; return (straw, tree, snow.Done());
    });
    private static float Smooth(float a, float b, float x) => Snow.Smooth(a, b, x);

    public static IEnumerable<Action> Parts() { yield return () => _ = Made.Value; yield return () => { while (Made.Value.Straw.Ahead() || Made.Value.Tree.Ahead() || Load.Ahead()) { } }; }
    public static void Draw(Canvas canvas)
    {
        var here = Matrix4x4.CreateTranslation(BathYard.On(0, 0)); var (straw, tree, snow) = Made.Value; straw.Draw(canvas, here); tree.Draw(canvas, Matrix4x4.CreateTranslation(BathYard.On(Tree.X, Tree.Y)));
        var sled = Matrix4x4.CreateRotationY(.95f) * Matrix4x4.CreateTranslation(BathYard.On(Left.X, Left.Y, .02f)); Load.Draw(canvas, sled); Watch.Sledge.Draw(canvas, Matrix4x4.CreateScale(1.30f, 1.15f, 1.25f) * sled, copy: 1);
        canvas.Scene.Batches.Add(new(snow, [new(here, Vector4.One)]) { StaticTransforms = true, Id = "yunomori-field", Layers = Shades.Fine, Passes = RenderPass.Color });
    }
}
