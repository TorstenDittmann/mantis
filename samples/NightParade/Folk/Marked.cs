using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What Momiji shows of the great ape, seen from the road before one is through the gate. Each autumn he shoots an arrow with white feathers at the village that owes him a bride. While it is stuck in the post there are ropes with paper over the doors,
/// stakes before the fence, and a watchman at a fire who looks at the ground. When it is over the stakes lie in a bundle, two stand before the gate and talk, lamps hang on its posts, and Mei is the hunter and has an ape of straw to do it with.
/// </summary>
internal static class Marked
{
    /// <summary>Whether the village still waits for him.</summary>
    public static bool Fears(ProjectGame w) => Tale.Givers.Fears(w, "momiji") == "ape";
    private static bool Free(ProjectGame w) => Lane.Free(w) && !Tale.Quiet.Here(w);
    public static bool Plays(ProjectGame w) => Answers.How(w, "ape") != "" && !Fears(w) && Free(w) && w.Hour is > 7.6f and < 17.6f;

    private static Vector3 On(Vector2 at) => Momiji.On(at.X, at.Y);
    private static Matrix4x4 Set(Vector2 at, float quarters) => Matrix4x4.CreateRotationY(Momiji.Toward(quarters)) * Matrix4x4.CreateTranslation(On(at));
    private static readonly Vector2 Post = new(Street.Gate, 2.65f), Fire = new(61.0f, 2.95f), Watch = new(61.9f, 2.35f), Ape = new(63.2f, -3.9f), Child = new(63.2f, -2.95f), One = new(61.6f, 2.5f), Other = new(62.6f, 2.95f), Heap = new(60.0f, 4.3f);

    // ---------------------------------------------------------------- what stands there

    private static readonly House Arrow = new("marked-arrow", (m, _, _) =>
    {
        // As long as a man. The head is in the wood, and nobody has dared to pull it out.
        var tip = new Vector3(0, 2.20f, .12f); var way = Vector3.Normalize(new Vector3(.30f, .34f, 1)); var end = tip + way * 1.30f; m.Log(Looks.Bamboo, tip, end, .017f, .017f, default, new(1.1f, .95f, .72f), .02f, 7); m.Tube(Looks.Red, [end - way * .50f, end - way * .44f], _ => .024f, null, 7);
        for (int i = 0; i < 3; i++) { var side = Vector3.Transform(Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)), Quaternion.CreateFromAxisAngle(way, i * Tau / 3)); m.Sheet(Looks.Sheet, (u, v) => end - way * (.02f + .40f * u) + side * (.012f + v * .085f * Sin(PI * Min(1, .18f + u * .95f))) + way * (.05f * v), 10, 3, Vector3.UnitY, (u, v) => new(u * .4f, v * .1f), (u, _) => new(1.5f, 1.5f, 1.48f, 1)); }
    }, 2),
        Rope = new("marked-rope", (m, _, _) =>
        {
            // Straw twisted to the left, and paper in lightnings: whatever is out there may not come in.
            const float high = 2.36f, sag = .20f; Vector3 At(float t) => new(-1.0f + 2 * t, high - sag * 4 * t * (1 - t), .10f); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 15).Select(i => At(i / 14f))], t => .022f + .024f * Sin(t * PI), new(1.35f, 1.18f, .86f), 8);
            for (int i = 0; i < 4; i++) { float t = (i + .5f) / 4; var p = At(t) - new Vector3(0, .03f, 0); for (int k = 0; k < 3; k++) m.Flat(Looks.Sheet, p + new Vector3((k % 2 == 0 ? -.02f : -.075f), -k * .115f, .012f * k), new(.095f, 0, 0), new(0, -.125f, .012f), Vector3.UnitZ, new(1.5f, 1.5f, 1.48f)); }
        }, 1.5f),
        Stakes = new("marked-stakes", (m, _, _) =>
        {
            // Bamboo cut to a point, crossed and tied to a rail. It looks up the road.
            m.Log(Looks.Bamboo, new(-1.35f, .72f, 0), new(1.35f, .72f, 0), .036f, .034f, default, new(.72f, .78f, .46f), .02f, 8);
            for (int i = 0; i < 9; i++) { float x = -1.2f + i * .30f, a = i % 2 == 0 ? 1 : -1; Vector3 foot = new(x + .05f * Maker.Dice(i, 6200), -.12f, -.62f * a), top = new(x, 1.42f + .16f * Maker.Dice(i, 6201), .56f * a); m.Log(Looks.Bamboo, foot, top, .031f, .029f, default, new Vector3(.74f, .80f, .48f) * (.85f + .3f * Maker.Dice(i, 6202)), .02f, 8); m.Log(Looks.Hinoki, top, top + Vector3.Normalize(top - foot) * .20f, .028f, .004f, default, new(1.5f, 1.35f, .98f), .02f, 7); }
        }, 2),
        Bundle = new("marked-bundle", (m, _, _) =>
        {
            for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = i == 0 ? 0 : .10f + .012f * i; var o = new Vector3(0, .17f + r * Sin(a), r * Cos(a)); m.Log(Looks.Bamboo, o + new Vector3(-.95f - .06f * Maker.Dice(i, 6203), 0, 0), o + new Vector3(.80f, 0, 0), .031f, .029f, default, new Vector3(.74f, .80f, .48f) * (.85f + .3f * Maker.Dice(i, 6204)), .02f, 8); m.Log(Looks.Hinoki, o + new Vector3(.80f, 0, 0), o + new Vector3(1.02f, 0, 0), .028f, .004f, default, new(1.5f, 1.35f, .98f), .02f, 7); }
            foreach (float x in (float[])[-.5f, .45f]) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 13).Select(i => new Vector3(x, .17f + .245f * Sin(i * Tau / 12), .245f * Cos(i * Tau / 12)))], _ => .016f, new(1.2f, 1.05f, .8f), 6);
        }, 1.5f),
        Basket = new("marked-basket", (m, _, _) =>
        {
            for (int i = 0; i < 3; i++) { float a = i * Tau / 3; m.Log(Looks.Iron, new(Cos(a) * .36f, 0, Sin(a) * .36f), new(Cos(a) * .10f, .86f, Sin(a) * .10f), .016f, .016f, default, null, .01f, 6); }
            for (int i = 0; i < 10; i++) { float a = i * Tau / 10; m.Tube(Looks.Iron, [new(Cos(a) * .10f, .80f, Sin(a) * .10f), new(Cos(a) * .22f, .90f, Sin(a) * .22f), new(Cos(a) * .27f, 1.14f, Sin(a) * .27f)], _ => .011f, null, 5); }
            foreach (var (y, r) in ((float, float)[])[(.90f, .225f), (1.13f, .272f)]) m.Tube(Looks.Iron, [.. Enumerable.Range(0, 17).Select(i => new Vector3(Cos(i * Tau / 16) * r, y, Sin(i * Tau / 16) * r))], _ => .012f, null, 5);
            for (int i = 0; i < 7; i++) { float a = i * 1.9f; m.Log(Looks.Coal, new(Cos(a) * .17f, .90f + .03f * i, Sin(a) * .17f), new(-Cos(a) * .15f, 1.00f + .03f * i, -Sin(a) * .13f), .036f, .030f, default, new(.55f), .12f, 7); }
        }, 1),
        // An ape of straw on a pole, with arms that want to grab somebody, and a face that a child has painted.
        Dummy = new("marked-ape", (m, _, _) =>
        {
            var straw = new Vector3(1.25f, 1.02f, .66f); m.Log(Looks.Hinoki, new(0, -.2f, 0), new(0, 1.3f, 0), .032f, .030f, default, new(.8f, .64f, .46f), .03f, 8); m.Turned(Looks.Straw, new(0, .34f, 0), [new(.17f, -.06f), new(.23f, .05f), new(.25f, .22f), new(.20f, .36f), new(.235f, .50f), new(.18f, .62f), new(.10f, .66f), new(.18f, .74f), new(.205f, .86f), new(.15f, .98f), new(0, 1.03f)], straw, 14, null, .03f);
            foreach (int s in (int[])[-1, 1]) { m.Tube(Looks.Straw, [new(s * .16f, .86f, 0), new(s * .42f, .98f, .08f), new(s * .52f, 1.26f, .16f), new(s * .46f, 1.40f, .22f)], t => .072f - .018f * t, straw * .92f, 9); for (int i = 0; i < 4; i++) m.Tube(Looks.Straw, [new(s * .46f, 1.38f, .22f), new(s * (.40f + .05f * i), 1.52f, .28f + .02f * i)], t => .020f - .014f * t, straw * 1.1f, 5); }
            foreach (float y in (float[])[.70f, .985f]) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 13).Select(i => new Vector3(Cos(i * Tau / 12) * (y > .9f ? .125f : .215f), y, Sin(i * Tau / 12) * (y > .9f ? .125f : .215f)))], _ => .017f, null, 6);
            Vector3 Face(float a, float r, float out_) => new(Cos(a) * r * 1.05f, 1.185f + Sin(a) * r, .200f - r * r * 2.2f + out_); m.Sheet(Looks.Red, (u, v) => Face(u * Tau, v * .150f, 0), 18, 4, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(1.5f, .62f, .48f, 1));
            foreach (int s in (int[])[-1, 1]) { m.Sheet(Looks.Sheet, (u, v) => new Vector3(s * .058f, 1.225f, .200f) + new Vector3(Cos(u * Tau) * .036f, Sin(u * Tau) * .036f, 0) * v, 12, 2, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(1.6f, 1.55f, 1.4f, 1)); m.Sheet(Looks.Black, (u, v) => new Vector3(s * .052f, 1.222f, .207f) + new Vector3(Cos(u * Tau) * .014f, Sin(u * Tau) * .014f, 0) * v, 8, 2, Vector3.UnitZ, (u, v) => new(u, v)); }
            m.Box(Looks.Black, new(.15f, .040f, .010f), Matrix4x4.CreateTranslation(0, 1.120f, .195f), null, .004f); for (int i = 0; i < 4; i++) m.Box(Looks.Sheet, new(.020f, .026f, .008f), Matrix4x4.CreateTranslation(-.051f + .034f * i, 1.126f, .203f), new(1.6f, 1.55f, 1.4f), .002f);
        }, 1.6f),
        Lit = new("marked-lamp", (m, _, _) => Dress.Lantern(m, default, .21f, Looks.Lit, .20f), 1), Dull = new("marked-lamp-out", (m, _, _) => Dress.Lantern(m, default, .21f, Looks.Pane, .20f), 1);
    private static ParticleEmitter[]? _fire;

    public static IEnumerable<Action> Parts()
    {
        foreach (var thing in (House[])[Arrow, Rope, Stakes, Bundle, Basket, Dummy, Lit, Dull]) yield return () => { while (thing.Ahead()) { } };
        foreach (var part in People.Ahead(("carter", default, false), ("aunt", default, false), ("mei", default, false))) yield return part;
    }

    // ---------------------------------------------------------------- the picture

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Fact("parade.end") != "" || !canvas.Sees(On(new(40, 0)), 60, 200)) return; float t = canvas.Time; bool lit = w.Hour is > 16.6f or < 6.6f; if (Fears(w)) Before(canvas, w, t, lit); else if (Answers.How(w, "ape") != "") After(canvas, w, t, lit);
    }

    private static void Before(Canvas canvas, ProjectGame w, float t, bool lit)
    {
        foreach (var (_, at, out_) in Momiji.Doors) if (canvas.Sees(at, 3, 70)) Rope.Draw(canvas, Matrix4x4.CreateRotationY(Atan2(out_.X, out_.Z)) * Matrix4x4.CreateTranslation(at - out_ * .32f), RenderPass.Color);
        Arrow.Draw(canvas, Set(Post, 0)); foreach (int s in (int[])[-1, 1]) Stakes.Draw(canvas, Set(new(60.3f, s * 4.1f), 0), copy: s + 1);
        Basket.Draw(canvas, Set(Fire, 0)); var fire = On(Fire) + new Vector3(0, 1.05f, 0); if (lit) Burns(canvas, fire, t);
        if (!Free(w) || w.Hour is < 5.5f or > 20.5f) return; var feet = On(Watch); var up = Vector3.Normalize(On(new(70, 0)) - On(new(60, 0))); float far = Vector3.Distance(canvas.Eye, feet);
        // He watches the road. As soon as he sees that it is only you he looks at the ground.
        People.Draw(canvas, new("carter/watch", feet, up, far < 14 ? feet + up * .9f : feet + up * 30 + new Vector3(0, 1.4f, 0), Bow: far < 14 ? .14f : 0, Does: Work.Leans, Idles: false));
    }
    private static void Burns(Canvas canvas, Vector3 fire, float t)
    {
        float far = Vector3.Distance(canvas.Eye, fire); if (far > 90) return; canvas.Lights.Add(LocalLight.Point(fire + new Vector3(.02f * Sin(t * 7), .35f, 0), new Vector3(1, .46f, .16f) * .55f * (1 + .10f * Sin(t * 8.3f) + .08f * Sin(t * 21.7f)), 11, false) with { Scatter = .3f, Falloff = 1.3f });
        if (far < 60) foreach (var one in _fire ??= [new(EffectLibrary.Flames(.24f), 611, fire, 0), new(EffectLibrary.Embers(.22f), 613, fire, 0)]) { one.Advance(t); one.Draw(canvas.Scene); }
    }

    private static void After(Canvas canvas, ProjectGame w, float t, bool lit)
    {
        Bundle.Draw(canvas, Set(Heap, .1f)); float glow = Homestead.Glow(canvas);
        foreach (int s in (int[])[-1, 1])
        {
            var hangs = On(new(Street.Gate + .34f, s * 1.75f)) + new Vector3(0, 3.02f, 0); (lit ? Lit : Dull).Draw(canvas, Matrix4x4.CreateTranslation(0, -.45f, 0) * Matrix4x4.CreateRotationZ(.045f * Sin(t * 1.1f + s)) * Matrix4x4.CreateTranslation(0, .45f, 0) * Matrix4x4.CreateRotationY(Momiji.Toward(0)) * Matrix4x4.CreateTranslation(hangs), RenderPass.Color, true, s + 1, lit ? glow * .85f : .8f);
            if (lit && canvas.Sees(hangs, 6, 80)) canvas.Lights.Add(LocalLight.Point(hangs - new Vector3(0, .1f, 0), new Vector3(1, .56f, .24f) * .55f * Math.Clamp(glow * 1.6f, .3f, 1), 9, false) with { Scatter = .12f, Falloff = 1.3f });
        }
        float hit = 0; if (Plays(w)) { var feet = On(Child); hit = Relief.Hunts(canvas, "mei", feet, Vector3.Normalize((On(Ape) - feet) with { Y = 0 }), 4, Answers.How(w, "ape") != "killed"); }
        Dummy.Draw(canvas, Matrix4x4.CreateRotationX(-.16f * hit * Cos(hit * 9)) * Set(Ape, 1), moves: hit > .01f); if (!Free(w) || w.Hour is < 7.2f or > 20.6f) return;
        Vector3 a = On(One), b = On(Other), road = Vector3.Normalize(On(new(70, -1.5f)) - On(new(61, 2.5f))); var across = Vector3.Normalize((b - a) with { Y = 0 });
        People.Draw(canvas, new("carter/gate", a, Vector3.Normalize(across + road * .5f), b + new Vector3(0, 1.38f, 0), Hears: true, Idles: false)); People.Draw(canvas, new("aunt/gate", b, Vector3.Normalize(road * .4f - across), a + new Vector3(0, 1.45f, 0), Lean: .05f, Idles: false, Stance: s => Relief.Tells(s, t + 3)));
    }

    /// <summary>marked, marked:killed, marked:bound and marked:settled: from the road, some steps before the gate.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words) { if (words.Length > 1 && words[1] is "killed" or "bound" or "settled") { w.Facts["hunt.ape"] = words[1]; w.Facts["hunt.wake"] = "none"; w.Facts["hunt.home"] = ""; } var at = On(new(74, -.4f)); var to = On(new(58, 0)) - at; return (at, Math.Atan2(-to.X, -to.Z)); }
}
