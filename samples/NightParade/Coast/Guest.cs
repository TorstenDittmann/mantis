using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Coast;

/// <summary>
/// By day the bowl before the fourth seat lies upside down. The first time one lifts it a crab sits under it, holds up its claws, and runs out of the door into the sea. After that there is only a ring of water, every day.
/// </summary>
internal static partial class Isa
{
    private sealed class Now { public int Since = -1; public bool Done, Sits, Still; public float From; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static bool Day(float hour) => hour is >= 6.2f and < 16.8f;
    // In ticks: how long the bowl takes up and down, when the crab runs, and how long the bowl is held.
    private const int Lifts = 26, Runs = 80, Held = 190; private const float Fast = 1.15f, Rim = .105f, Tall = .066f;
    private static Vector3 Under => Spare + Bowled + new Vector3(0, .016f, 0);
    /// <summary>From the tray round the sandals to the edge of the porch, and over it.</summary>
    private static Vector3[] Flight => _flight ??= [Under, new(Under.X - .24f, F + .004f, Under.Z + .42f), new(.62f, F + .004f, Z - .10f), new(.58f, F - .026f, Z + Out + .06f), new(.56f, .02f, Z + Out + .34f)]; private static Vector3[]? _flight;

    internal static void Tick(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n)) return; if (!Day(w.Hour)) (n.Done, n.Since) = (false, -1); if (n.Since < 0 || n.Still) return; n.Since++;
        var at = Home.On(Under.X, Under.Y, Under.Z); if (n.Sits && n.Since == Runs - 34) w.Cue("rub", at, .35f);
        if (n.Sits && n.Since >= Runs && (n.Since - Runs) % 9 == 0 && Crawls(n.Since - Runs) is { } on && on.Y > F - .1f) w.Cue("step", Home.On(on.X, on.Y, on.Z), .12f);
        if (n.Since == Held + Lifts) { w.Cue("cup", at, .5f); w.Tell("The wood under it is wet.", 200); n.Since = -1; }
    }
    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Running != null || w.Rival != null || !Day(w.Hour) || Games.TryGetValue(w, out var is_) && (is_.Done || is_.Since >= 0)) yield break;
        var at = Home.On(Under.X, Under.Y + .05f, Under.Z); if (Vector3.Distance(at, w.Hunter.Feet) > 3.5f) yield break;
        yield return new("isa.bowl", at, "Lift the bowl", g => { var n = Games.GetValue(g, _ => new()); (n.Since, n.Done, n.Sits) = (0, true, g.Fact("isa.bowl") == ""); n.From = From(g.Hunter.Feet); g.Facts["isa.bowl"] = "1"; g.Cue("cup", at, .6f); }) { Reach = 2.4f };
    }

    /// <summary>Which way one looks at the bowl. It is tipped away from whoever lifts it, and the crab turns its claws to them.</summary>
    private static float From(Vector3 feet) { Matrix4x4.Invert(Home.Place, out var back); var to = Vector3.Transform(feet, back) - Under; return Atan2(to.X, to.Z); }
    /// <summary>For pictures: "bowl" shows it on its tray, and "bowl:70" so many ticks after somebody lifted it.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Length > 1) { var n = Games.GetValue(w, _ => new()); (n.Since, n.Done, n.Sits, n.Still) = (int.Parse(words[1]), true, true, true); n.From = From(Home.On(1.1f, F, .15f)); }
        var at = Home.On(1.1f, F, .15f); var to = Home.On(Under.X, F, Under.Z) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }

    /// <summary>Where the crab is, so many ticks after it began to run. Null when it is in the sea.</summary>
    private static Vector3? Crawls(float ticks)
    {
        // It stops once on the way, as crabs do.
        float s = ticks / 60, stops = .50f; s = (s < stops ? s : Max(stops, s - .30f)) * Fast; for (int i = 1; i < Flight.Length; i++) { float one = Vector3.Distance(Flight[i - 1], Flight[i]); if (s <= one) { float t = s / one; return i == Flight.Length - 1 ? Vector3.Lerp(Flight[i - 1], Flight[i], t) with { Y = float.Lerp(Flight[i - 1].Y, Flight[i].Y, t * t) } : Vector3.Lerp(Flight[i - 1], Flight[i], t); } s -= one; }
        return null;
    }

    // ---------------------------------------------------------------- how it looks

    private static readonly Look Back = new("glaze", new Wear(.3f, .3f) { Uneven = .7f, Relief = .6f, Tint = new(.80f, .36f, .12f, .6f) }), Pale = new("ash", default) { Plain = new(new(.80f, .56f, .30f, 1), 0, .7f) }, Eye = new("ash", default) { Plain = new(new(.02f, .02f, .03f, 1), 0, .1f) };
    private static readonly Mesh Leg = Solid.Box(Vector3.One).With(new PbrMaterial(new(1, 1, 1, 1), 0, .7f));

    /// <summary>What the bowl leaves on its tray.</summary>
    private static void Ring(Maker m)
    {
        m.Sheet(Drop, (u, v) => { float a = u * Tau, r = Rim * .95f + .015f * (v - .5f) * (1.1f + .6f * Sin(a * 2 + 1) + .4f * Sin(a * 5)); return new(r * Cos(a), .0162f + .0016f * (1 - (2 * v - 1) * (2 * v - 1)), r * Sin(a)); }, 40, 4, Vector3.UnitY, (u, v) => new(u, v));
        for (int i = 0; i < 6; i++) { float s = i == 0 ? .034f : .006f + .010f * Dice(i + 700), a = i * 2.4f, d = i == 0 ? .02f : .03f + .045f * Dice(i + 710); var at = new Vector3(d * Cos(a), .0162f, d * Sin(a)); m.Sheet(Drop, (u, v) => { float q = u * Tau, r = s * v * (1 + .16f * Sin(q * 2 + i)); return at + new Vector3(r * Cos(q), .0018f * (1 - v * v), r * .8f * Sin(q)); }, 16, 4, Vector3.UnitY, (u, v) => new(u, v)); }
    }
    private static readonly House Upturned = Made("bowl", m => Put(m, new(0, Tall, 0), 0, q => Bowl(q, Looks.Bowl, Rim, Tall, new(1.5f, 1.46f, 1.38f)), PI));
    /// <summary>A shore crab as wide as a palm: a broad shell with a scalloped edge, two eyes on stalks, and claws too large for it. X is its width, for it runs sideways.</summary>
    private static readonly House Crab = Made("crab", m =>
    {
        const float wide = .054f, deep = .038f; float Edge(float a) => 1 + .05f * Cos(a * 9) * Max(0, Sin(a)) - .12f * Max(0, -Sin(a));
        m.Sheet(Back, (u, v) => { float a = u * Tau, r = v * Edge(a); return new(wide * r * Cos(a), .026f + .017f * Sqrt(Max(0, 1 - v * v)) + .0018f * Maker.Wave(Cos(a) * v * 4, Sin(a) * v * 4, 990), deep * r * Sin(a)); }, 40, 10, Vector3.UnitY, (u, v) => new(u * 2, v));
        m.Sheet(Pale, (u, v) => { float a = u * Tau, r = v * Edge(a); return new(wide * r * Cos(a), .026f - .011f * Sqrt(Max(0, 1 - v * v)), deep * r * Sin(a)); }, 32, 6, -Vector3.UnitY, (u, v) => new(u, v));
        foreach (int s in (int[])[-1, 1])
        {
            m.Tube(Back, [new(s * .014f, .032f, .032f), new(s * .017f, .046f, .040f)], _ => .0030f); m.Tube(Eye, [new(s * .0165f, .045f, .040f), new(s * .0175f, .052f, .041f)], t => .0052f * Sqrt(Max(.05f, 1 - (2 * t - 1) * (2 * t - 1))));
            m.Tube(Back, [new(s * .042f, .028f, .022f), new(s * .066f, .036f, .036f), new(s * .058f, .046f, .056f)], _ => .0075f);
            m.Tube(Back, [new(s * .058f, .046f, .054f), new(s * .050f, .054f, .070f), new(s * .034f, .056f, .086f)], t => .0045f + .0110f * Sin(PI * Min(1, .25f + t * .8f))); m.Tube(Pale, [new(s * .044f, .047f, .070f), new(s * .032f, .045f, .084f), new(s * .026f, .050f, .092f)], t => .0058f * (1 - .75f * t));
        }
    });

    private static void Lifted(Canvas canvas, ProjectGame w)
    {
        Games.TryGetValue(w, out var n); float since = n is { Since: >= 0 } ? n.Since + canvas.Blend : -1, up = since < 0 ? 0 : Easing.Smooth(Math.Clamp(since / Lifts, 0, 1)) * (1 - Easing.Smooth(Math.Clamp((since - Held) / Lifts, 0, 1)));
        // It goes up on its far edge, as a hand tips it.
        Upturned.Draw(canvas, Matrix4x4.CreateTranslation(0, 0, Rim) * Matrix4x4.CreateRotationX(-1.15f * up) * Matrix4x4.CreateTranslation(0, .050f * up, -Rim - .035f * up) * Matrix4x4.CreateRotationY(n?.From ?? 0) * Matrix4x4.CreateTranslation(Under) * Home.Place, moves: up > 0);
        if (n is not { Sits: true } || since < 0) return; float runs = since - Runs; if (runs > 0 && Crawls(runs) is null) return; var at = runs > 0 ? Crawls(runs)!.Value : Under; var next = runs > 0 ? Crawls(runs + 2) ?? at : Under; bool goes = Vector3.Distance(at, next) > .004f;
        // Under the bowl it is flat and small. Then it stands up on its legs and holds up both claws.
        float stands = Easing.Smooth(Math.Clamp((since - 34) / 16, 0, 1)), wags = runs < 0 ? stands * Sin(since * .33f) : 0; var on = goes ? next - at : Flight[1] - Flight[0]; float turn = runs < 0 ? n.From + (float)Math.IEEERemainder(Atan2(-on.Z, on.X) - n.From, Tau) * Easing.Smooth(Math.Clamp((since - 62) / 18, 0, 1)) : Atan2(-(Flight[2] - Flight[0]).Z, (Flight[2] - Flight[0]).X);
        var set = Matrix4x4.CreateScale(1.25f) * Matrix4x4.CreateRotationX(-.17f * stands * (runs < 0 ? 1 : .35f)) * Matrix4x4.CreateRotationZ(.10f * wags) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at + new Vector3(0, -.008f + .010f * stands + (goes ? .004f * Abs(Sin(runs * .9f)) : 0), 0)) * Home.Place; Crab.Draw(canvas, set, moves: true);
        var legs = new List<Instance>(); void Bar(Vector3 a, Vector3 b, float thick) { a = Vector3.Transform(a, set); b = Vector3.Transform(b, set); var way = b - a; float l = way.Length(); way /= l; var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)); var top = Vector3.Cross(way, side); legs.Add(new(new Matrix4x4(side.X * thick, side.Y * thick, side.Z * thick, 0, top.X * thick, top.Y * thick, top.Z * thick, 0, way.X * l, way.Y * l, way.Z * l, 0, (a.X + b.X) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2, 1), new(.62f, .27f, .09f, 1))); }
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 4; i++) { float step = goes ? Sin(runs * .9f + i * 1.9f + s) : 0, z = .020f - i * .015f, lift = Max(0, step) * .012f; var knee = new Vector3(s * (.072f + .006f * step), .044f + lift, z * 1.7f); Bar(new(s * .042f, .026f, z), knee, .0085f); Bar(knee, new(s * (.094f + .012f * step), .004f + lift, z * 2.3f), .0055f); }
        canvas.Scene.Batches.Add(new(Leg, [.. legs]) { Id = "coast-crab-legs", Passes = RenderPass.Color });
    }
}
