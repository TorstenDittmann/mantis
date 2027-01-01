using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Skies;

namespace MantisProject.Blade;

/// <summary>
/// The marsh as one sees it: two armies of fireflies, what the battle has left in the mud, and the armour that gets up. On these islands fireflies shine in time, every two seconds in one half of the country and every four in the other.
/// So one can tell the armies apart without a flag, and when both have gone home they find one time between them.
/// </summary>
internal sealed class Fireflies
{
    private static readonly ConditionalWeakTable<ProjectGame, Fireflies> All = [];
    /// <summary>Two ranks of eighteen on each side, and what a figure is made of.</summary>
    private const int Ranks = 2, Files = 18, Each = 22, Figures = Ranks * Files, Lights = 2 * Figures * Each, Worn = 2 * (Host.Many + 1), Within = 12, Sparks = 18;
    internal static Mesh One => Fly;
    private static readonly Mesh Fly = Solid.Sphere(1, 6, 4).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(.85f, 1.55f, .05f)));
    private readonly RankShape _shape = new();
    private static float Dice(int k, uint s) => SeededNoise.At(k, seed: 2300 + s);
    private static float Ease(float a, float b, float t) => Easing.Smooth(Math.Clamp((t - a) / (b - a), 0, 1));

    /// <summary>One flash, as they do it: quickly up, slowly down.</summary>
    private static float Flash(float beat) { beat -= MathF.Floor(beat); return Ease(0, .16f, beat) * (1 - Ease(.24f, .62f, beat)); }
    private static float Rhythm(int side, float time) => time / (side < 0 ? 2f : 4f);

    /// <summary>Where one of a rank stands. Nobody has moved for a very long time, and still they are not quite in line.</summary>
    private static Vector3 Stands(int side, int figure) { int rank = figure / Files, file = figure % Files, k = figure + (side < 0 ? 0 : 500); float x = Marsh.Middle.X + (file - (Files - 1) / 2f) * 2.5f + (rank % 2) * 1.25f + .30f * (Dice(k, 1) - .5f), z = Marsh.Middle.Z + side * (Marsh.Front + .3f + rank * 3.6f + .3f * (Dice(k, 2) - .5f)); return new(x, MathF.Max(Ground.Height(x, z), Marsh.Level - .1f), z); }
    private static readonly Vector3[][] Places = [[.. Enumerable.Range(0, Figures).Select(i => Stands(-1, i))], [.. Enumerable.Range(0, Figures).Select(i => Stands(1, i))]];
    /// <summary>The body of a figure out of 22 lights: a hat, a breast, hips, feet, and a spear that goes up.</summary>
    private static readonly Vector3[] Body = [new(0, 1.66f, 0), new(-.15f, 1.57f, 0), new(.15f, 1.57f, 0), new(0, 1.47f, .05f), new(-.20f, 1.36f, 0), new(.20f, 1.36f, 0), new(-.08f, 1.24f, .08f), new(.09f, 1.18f, .08f), new(-.17f, 1.05f, 0), new(.16f, 1.02f, 0), new(0, .92f, .06f), new(-.19f, .74f, 0), new(.19f, .72f, 0), new(-.11f, .42f, 0), new(.11f, .38f, 0),
        new(.31f, 1.10f, .16f), new(.31f, 1.48f, .16f), new(.31f, 1.86f, .16f), new(.31f, 2.24f, .16f), new(.31f, 2.62f, .16f), new(.31f, 3.00f, .16f), new(.31f, 3.38f, .16f)];

    private readonly Instance[] _lights = new Instance[Lights], _worn = new Instance[Worn * (Within + Sparks)], _lone = new Instance[2]; private readonly float[] _shine = new float[Lights];

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Marsh.Middle with { Y = Marsh.Level }); if (far > 330 || !canvas.Sees(Marsh.Middle with { Y = Marsh.Level }, 48, 300)) return; Relics.Draw(canvas, w); All.GetValue(w, _ => new()).Show(canvas, w, far);
    }

    private void Show(Canvas canvas, ProjectGame w, float far)
    {
        var truce = Truce.Of(w); bool dark = Air.Dark(w); float dusk = dark ? w.Hour > 12 ? Ease(18, 19.2f, w.Hour) : 1 - Ease(5.2f, 6.1f, w.Hour) : 0; Soldiers_(canvas, w, truce, dusk, far); if (dusk <= .01f) return;
        float time = canvas.Time, large = .0062f; bool both = truce.End(-1) == "called" && truce.End(1) == "called"; int at = 0; var eye = canvas.Eye;
        for (int s = -1; s <= 1; s += 2)
        {
            var host = truce[s]; var places = Places[s < 0 ? 0 : 1]; var front = new Vector3(0, 0, -s); float since = host.Order is Orders.Home or Orders.Broken ? host.Ticks + canvas.Blend : 0; bool home = host.Order == Orders.Home, gone = host.Order == Orders.Broken; float drum = host.Fights ? MathF.Max(0, 1 - (host.Age - host.Beaten.Age + canvas.Blend) / 20f) * host.Beaten.Loud : 0;
            for (int f = 0; f < Figures; f++)
            {
                var foot = places[f]; int k = f + (s < 0 ? 0 : 500); float beat = Rhythm(s, time) + .05f * Dice(k, 3) + .012f * (f % Files); float shine = .24f + .76f * Flash(beat); if (host.Fights) shine = MathF.Max(.18f, drum);
                // Whoever has been called goes when his neighbour goes. After a while they are only fireflies.
                float leaves = home ? Ease(0, 1, (since - 150 - 320 * Dice(k, 4)) / 260) : 0, dies = gone ? 1 - Ease(0, 1, (since - 200 * Dice(k, 4)) / 90) : 1; var look = front;
                for (int i = 0; i < Each; i++, at++)
                {
                    int n = at; float a = Dice(n, 5) * MathF.Tau, own = shine; var p = Body[i]; var stands = foot + new Vector3(p.X * -look.Z, p.Y, p.Z * look.Z) + new Vector3(MathF.Sin(time * (.7f + Dice(n, 6)) + a), MathF.Sin(time * (.6f + Dice(n, 7)) + a * 2), MathF.Cos(time * (.8f + Dice(n, 8)) + a)) * (i > 14 ? .008f : .026f);
                    if (leaves > 0)
                    {
                        // Over the whole marsh, the banks and the road, each on its own way.
                        float r = 6 + 40 * MathF.Sqrt(Dice(n, 9)), t = time * (.018f + .03f * Dice(n, 10)) + a; var free = Marsh.Middle + new Vector3(MathF.Sin(t) * r * 1.15f + 1.6f * MathF.Sin(time * .31f + a * 3), 0, MathF.Cos(t) * r * .85f + 1.4f * MathF.Cos(time * .27f + a * 5));
                        free.Y = MathF.Max(Ground.Height(free.X, free.Z), Marsh.Level) + .35f + 2.6f * Dice(n, 11) * Dice(n, 12) + .3f * MathF.Sin(time * .7f + a); stands = Vector3.Lerp(stands, free, leaves) + new Vector3(0, 1.4f * MathF.Sin(leaves * MathF.PI), 0);
                        float one = both ? Flash(time / 3 + .12f * Dice(n, 13) + .004f * (stands.X - Marsh.Middle.X)) : Flash(Rhythm(s, time) + .30f * Dice(n, 13)); own = float.Lerp(shine, .05f + .95f * one, leaves);
                    }
                    float away = Vector3.Distance(stands, eye), size = (large + .0018f * away) * (.62f + .55f * Dice(n, 14)) * (.42f + .58f * own) * dies * dusk * Ease(.35f, 1.3f, away); _lights[n] = new(Matrix4x4.CreateScale(MathF.Max(size, 1e-5f)) * Matrix4x4.CreateTranslation(stands), Vector4.One); _shine[n] = own * dies;
                }
            }
            // What so many of them throw on the water and the reeds.
            if (far < 90 && Left(host, since) is > 0 and var left) for (int q = -1; q <= 1; q++) { float shine = .12f + .88f * (host.Fights ? MathF.Max(.15f, drum) : Flash(both && since > 600 ? time / 3 : Rhythm(s, time) + .04f + .1f * q)); canvas.Lights.Add(LocalLight.Point(new(Marsh.Middle.X + q * 15, Marsh.Level + 1.5f, Marsh.Middle.Z + s * (Marsh.Front + 2.5f)), new Vector3(.50f, .72f, .08f) * (.24f * shine * left * dusk), 13) with { Scatter = .35f }); }
        }
        // One on each side has left its rank. It does not flash, and it does not go away from the place where the rope floats.
        for (int s = -1; s <= 1; s += 2) { var on = Marsh.Hole(s) with { Y = Marsh.Level + .42f } + new Vector3(.16f * MathF.Sin(time * .9f + s), .07f * MathF.Sin(time * 1.3f), .16f * MathF.Cos(time * .7f + s)); float size = truce.Gong(s) == "" ? (.009f + .0022f * Vector3.Distance(on, eye)) * dusk : 1e-5f; _lone[(s + 1) / 2] = new(Matrix4x4.CreateScale(MathF.Max(1e-5f, size)) * Matrix4x4.CreateTranslation(on), Vector4.One); }
        canvas.Scene.Batches.Add(new(Fly, _lone) { Passes = RenderPass.Color, Id = "marsh-lone" });
        static float Left(Host host, float since) => host.Order == Orders.Broken ? 1 - Ease(0, 200, since) : 1;
        canvas.Scene.Batches.Add(new(Fly, _lights) { Passes = RenderPass.Color, Id = "marsh-lights" });
    }

    /// <summary>The seven of each side that have armour: in the mud by day, and on their feet when somebody wakes them.</summary>
    private void Soldiers_(Canvas canvas, ProjectGame w, Truce truce, float dusk, float far)
    {
        if (far > 120) return; _shape.Clear(); int at = 0; float time = canvas.Time; var none = Matrix4x4.CreateScale(1e-5f); var lamps = new List<(float Far, Vector3 At, float Much)>();
        foreach (var host in truce.Hosts)
        {
            float drum = MathF.Max(0, 1 - (host.Age - host.Beaten.Age + canvas.Blend) / 22f) * host.Beaten.Loud;
            foreach (var m in host.Men)
            {
                var p = RankPose.Between(m.Was, m.Pose, canvas.Blend); float away = Vector3.Distance(canvas.Eye, p.Feet); if (m.Mood == Soldiers.Lies) p = p with { Up = 0, Step = 0 }; float ground = Ground.Height(p.Feet.X, p.Feet.Z); if (away > 55) { for (int i = 0; i < Within + Sparks; i++) _worn[at++] = new(none * Matrix4x4.CreateTranslation(p.Feet), Vector4.One); continue; }
                if (m.Stands) p = p.Gives(Give.Push(canvas, w, m)); var held = _shape.Add(p, host.Side, m.Number + (host.Side < 0 ? 0 : 20), m.Leads && m.Number == Host.Many ? Bears.Fan : m.Leads ? Bears.Fan : m.Short ? Bears.Stump : Bears.Spear, m.Number == Host.Many, ground, RankShape.Seen(away), hatOff: m.CutAt >= 0 ? m.Age - m.CutAt + canvas.Blend : -1); bool under = m.CutAt >= 0 && m.Mood is Soldiers.Lies or Soldiers.Falls;
                float alive = m.Mood == Soldiers.Lies ? 0 : m.Mood == Soldiers.Falls ? 1 - Ease(0, 30, m.Ticks) : Ease(.02f, .4f, p.Up), shine = .35f + .65f * drum, t = m.Mood == Soldiers.Thrusts ? m.Ticks + canvas.Blend : 0; bool stunned = m.Mood is Soldiers.Reels or Soldiers.Bitten;
                for (int i = 0; i < Within; i++)
                {
                    int n = m.Number * 40 + i + (host.Side < 0 ? 0 : 400); float a = Dice(n, 20) * MathF.Tau; var sway = new Vector3(MathF.Sin(time * (1.7f + Dice(n, 21)) + a), MathF.Sin(time * (1.3f + Dice(n, 22)) + 2 * a), MathF.Cos(time * (1.5f + Dice(n, 23)) + a)); Vector3 on;
                    // Two stay where eyes would be, some fill the breast, the rest are in the hand and on the shaft. Before a thrust they run along it to the point.
                    if (i < 2) { var side = Exact.Right(p.Ahead); on = held.Head - new Vector3(0, .055f, 0) + p.Ahead * .10f + side * ((i * 2 - 1) * .036f) + sway * .003f; } else if (i < 7) on = held.Heart + sway * .085f + new Vector3(0, .16f * (i - 4) / 2f, 0); else { float along = t > 0 ? Math.Clamp((t - 4 - (i - 7) * 2.5f) / 22f, 0, 1) * (1 - Ease(Soldier.Arrives + 6, Soldier.Ends, t)) : .06f * (i - 7); on = Vector3.Lerp(held.Hand, held.Tip, along) + sway * (.016f + .03f * (1 - along)); }
                    float bright = i < 2 ? .8f : i >= 7 && t > 0 && t < Soldier.Arrives ? 1.15f : shine; if (stunned) bright = .25f + .75f * Flash(time * 3 + Dice(n, 24)); float size = (.0095f + .0011f * MathF.Max(0, away - 2)) * (.35f + .65f * bright) * (under && i == 0 ? .8f + .2f * MathF.Sin(time * 2.1f + n) : alive) * dusk * Ease(.35f, 1.3f, Vector3.Distance(on, canvas.Eye)); _worn[at++] = new(Matrix4x4.CreateScale(MathF.Max(1e-5f, size)) * Matrix4x4.CreateTranslation(on), Vector4.One);
                }
                // A blow sets some of them free, and the last one all of them.
                float since = m.Age - m.Struck_.Age + canvas.Blend; bool falls = m.Mood is Soldiers.Falls or Soldiers.Lies && m.FellAt > 0 && m.Age - m.FellAt < 200; if (falls) since = m.Age - m.FellAt + canvas.Blend; float life = falls ? 190 : 50;
                for (int i = 0; i < Sparks; i++)
                {
                    int n = m.Number * 40 + i + (host.Side < 0 ? 1000 : 1400); if (since < 0 || since > life || !falls && i > 8) { _worn[at++] = new(none * Matrix4x4.CreateTranslation(p.Feet), Vector4.One); continue; } float s = since / 60, a = Dice(n, 30) * MathF.Tau, out_ = (falls ? .5f : 1.5f) * (.4f + Dice(n, 31)); var from = falls ? held.Heart + new Vector3(0, .2f * (Dice(n, 32) - .5f) + .5f, 0) : m.Struck_.At;
                    var on = from + new Vector3(MathF.Sin(a) * out_, falls ? .9f + .8f * Dice(n, 33) : .8f * (Dice(n, 33) - .3f), MathF.Cos(a) * out_) * ((1 - MathF.Exp(-1.6f * s)) / 1.6f * (falls ? 1.5f : 2)) + new Vector3(MathF.Sin(s * 3 + a), 0, MathF.Cos(s * 2.3f + a)) * .06f * s; _worn[at++] = new(Matrix4x4.CreateScale(MathF.Max(1e-5f, (.0065f + .001f * away) * (1 - s * 60 / life) * MathF.Min(1, dusk + .3f) * Ease(.35f, 1.3f, Vector3.Distance(on, canvas.Eye)))) * Matrix4x4.CreateTranslation(on), Vector4.One);
                }
                if (alive > 0) lamps.Add((away, held.Heart + p.Ahead * .12f, alive * (stunned ? .4f : shine)));
            }
        }
        _shape.Show(canvas, "marsh-men"); if (dusk > .01f) canvas.Scene.Batches.Add(new(Fly, _worn) { Passes = RenderPass.Color, Id = "marsh-worn" });
        foreach (var (_, on, much) in lamps.OrderBy(l => l.Far).Take(5)) canvas.Lights.Add(LocalLight.Point(on, new Vector3(.52f, .74f, .09f) * (.055f * much * dusk), 3.2f) with { Scatter = .2f });
    }
}

/// <summary>What stands there for good: two frames without a gong, poles of torn flags, spears that nobody picked up, and the stone that the widows have put up.</summary>
internal static class Relics
{
    private static float Dice(int k, uint s = 0) => Maker.Dice(k, 2400 + s);
    private static readonly Look Wood = new("cedar", new Wear(.6f, .5f, .35f, .2f) { Uneven = 1, Tint = new(.34f, .32f, .29f, 1) }), Bronze = new("castiron", new Wear(.5f, .35f) { Uneven = 1, Relief = .5f, Tint = new(.95f, .72f, .36f, .8f) }), Old = new("granite", new Wear(.5f, .4f, .5f) { Uneven = .9f, Tint = new(.74f, .75f, .72f, .8f) }, .5f, true), Cut = new("granite", new Wear(.6f, 0) { Tint = new(.12f, .12f, .10f, .5f) }, .5f);
    private static readonly Look[] Cloths = [new("canvas", new Wear(.6f, 0) { Uneven = 1, Both = true, Tint = new(.085f, .105f, .165f, .4f), Thin = new(.03f, .04f, .06f) }), new("canvas", new Wear(.6f, 0) { Uneven = 1, Both = true, Tint = new(.20f, .060f, .045f, .4f), Thin = new(.07f, .018f, .012f) })];
    private static Vector3 O => Marsh.Middle with { Y = Marsh.Level };
    private static Vector3 On(float x, float z, float up = 0) => Ground.On(new(Marsh.Middle.X + x, 0, Marsh.Middle.Z + z), up) - O;

    /// <summary>A disc with a rim that is bent back, as large as a tray. It hangs along Z.</summary>
    private static void Disc(Maker m)
    {
        var lying = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2); m.Turned(Bronze, default, [new(0, .020f), new(.055f, .019f), new(.075f, .010f), new(.15f, .008f), new(.195f, .004f), new(.212f, -.010f), new(.214f, -.052f), new(.204f, -.052f), new(.200f, -.012f), new(.14f, -.004f), new(0, .004f)], null, 40, lying, .002f);
    }
    private static readonly Lazy<Mesh[]> Gong = new(() => { var m = new Maker(); Disc(m); foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Rope, .007f, new Vector3(s * .10f, .185f, -.03f), new Vector3(s * .12f, .30f, -.01f), new Vector3(s * .13f, .46f, 0)); return m.Done(); }), Sunk = new(() => { var m = new Maker(); Disc(m); m.Tone(_ => new(.42f, .62f, .50f)); for (int k = 0; k < 7; k++) { float a = k * .9f; m.Stalk(Looks.Leafy, new(MathF.Sin(a) * .18f, MathF.Cos(a) * .18f, .02f), new(MathF.Sin(a) * .28f, MathF.Cos(a) * .28f, .09f), .012f, new(.6f, .8f, .5f), default); } return m.Done(); });

    /// <summary>What is left of the rope that it hung from. It floats, and the other end goes down into the dark.</summary>
    private static readonly Lazy<Mesh[]> Rope = new(() =>
    {
        var m = new Maker(); Vector3[] way = [new(.02f, -.42f, 0), new(.05f, -.22f, .03f), new(.10f, -.05f, .02f), new(.20f, .006f, .05f), new(.34f, .008f, -.02f), new(.47f, .006f, .06f), new(.60f, .008f, .16f), new(.66f, .006f, .32f), new(.55f, .006f, .42f)]; for (int k = 0; k < 3; k++) way = [way[0], .. Enumerable.Range(0, way.Length - 1).SelectMany(i => (Vector3[])[Vector3.Lerp(way[i], way[i + 1], .25f), Vector3.Lerp(way[i], way[i + 1], .75f)]), way[^1]];
        m.Tube(Looks.Rope, way, _ => .010f, new(.62f, .56f, .46f), 8); m.Log(Wood, new(.50f, .010f, .36f), new(.62f, .012f, .49f), .024f, .022f, default, new(1.6f, 1.5f, 1.4f), .03f, 9); return m.Done();
    });
    private static void Frame(Maker m, Maker fine, int side)
    {
        var foot = On(-6 * side, side * Marsh.Behind); Things.Put(m, foot, 0, q =>
        {
            foreach (int s in (int[])[-1, 1]) { q.Log(Wood, new(s * .54f, -.4f, 0), new(s * .50f, 1.72f, 0), .052f, .045f, new(.01f * s, 0, .01f), null, .05f, 12); q.Timber(Wood, new(s * .52f, .04f, -.34f), new(s * .52f, .04f, .34f), .09f, .08f, Vector3.UnitY); q.Lash(Looks.Rope, new(s * .505f, 1.56f, 0), Vector3.UnitY, .050f, .009f, 4); }
            q.Log(Wood, new(-.72f, 1.60f, 0), new(.74f, 1.62f, 0), .042f, .038f, new(0, -.02f, 0), null, .05f, 12);
            // The ends of the rope, cut clean, and the hammer that nobody needed any more.
            foreach (int s in (int[])[-1, 1]) { fine.Lash(Looks.Rope, foot + new Vector3(s * .13f, 1.605f, 0), Vector3.UnitX, .042f, .007f, 3); fine.Cord(Looks.Rope, .007f, foot + new Vector3(s * .13f, 1.57f, .04f), foot + new Vector3(s * .135f, 1.50f, .045f), foot + new Vector3(s * .13f, 1.43f, .04f)); }
            fine.Cord(Looks.Rope, .004f, foot + new Vector3(.51f, 1.50f, .05f), foot + new Vector3(.53f, 1.35f, .07f), foot + new Vector3(.52f, 1.22f, .06f)); fine.Log(Wood, foot + new Vector3(.52f, 1.23f, .06f), foot + new Vector3(.52f, .92f, .065f), .013f, .012f, default, null, .03f, 8); fine.Tube(Looks.Rope, [foot + new Vector3(.455f, .915f, .065f), foot + new Vector3(.52f, .91f, .065f), foot + new Vector3(.585f, .915f, .065f)], _ => .034f, new(.7f, .6f, .5f), 10, null, 0, true);
        });
    }
    /// <summary>A tall flag on bamboo. The cloth went long ago except for what is sewn to the pole.</summary>
    private static void Flag(Maker m, int k, float x, float z, int side)
    {
        var foot = On(x, z); float lean = .22f * (Dice(k) - .5f), turn = Dice(k, 1) * 6, high = 3.6f + 1.0f * Dice(k, 2); Things.Put(m, foot, turn, q =>
        {
            q.Log(Looks.Cane, new(0, -.5f, 0), new(0, high, 0), .021f, .013f, new(.05f, 0, .03f), new(.9f, .85f, .8f), .02f, 8); q.Log(Looks.Cane, new(-.03f, high - .05f, 0), new(.52f, high - .03f, 0), .010f, .008f, default, null, .02f, 6);
            q.Sheet(Cloths[side < 0 ? 0 : 1], (u, v) => new(.02f + .46f * u + .04f * MathF.Sin(v * 9 + k) * v, high - .06f - 2.2f * v * (1 - .2f * Dice((int)(u * 9.9f), 3 + (uint)k)), (.08f * MathF.Sin(v * 6 + u * 3 + k) + .10f * v * u)), 18, 40, Vector3.UnitZ, (u, v) => new(u * .46f, v * 2.2f), (u, v) => new(Vector3.One * (1.1f - .5f * v), 1), null, (u, v) => u > .12f && Maker.Wave(u * 4 + k * 3, v * 9, 2410) > .75f - .95f * v - .25f * u);
        }, lean, .16f * (Dice(k, 4) - .5f));
    }
    private static void Build(Maker m, Maker fine)
    {
        for (int s = -1; s <= 1; s += 2) { Frame(m, fine, s); for (int k = 0; k < 6; k++) Flag(m, k + (s < 0 ? 0 : 10), -27 + k * 10.6f + 3 * Dice(k + 30 + s), s * (Marsh.Front + 7.6f + 1.6f * Dice(k + 50 + s)), s); }
        // Spears and arrows that stand where they came down, most of them near the dike.
        for (int k = 0; k < 26; k++) { float x = -26 + 54 * Dice(k, 20), z = 13 * (Dice(k, 21) - .5f); var foot = On(x, z, -.1f); if (MathF.Abs(z) < 1.2f) continue; float a = Dice(k, 22) * 6.28f, t = .15f + .55f * Dice(k, 23), l = .7f + 1.6f * Dice(k, 24); var way = Vector3.Normalize(new(MathF.Sin(a) * t, 1, MathF.Cos(a) * t)); fine.Log(Wood, foot, foot + way * l, .015f, .013f, new(.01f, 0, .01f), new(.7f, .6f, .5f), .03f, 7); }
        for (int k = 0; k < 60; k++) { float x = -28 + 58 * Dice(k, 30), z = 26 * (Dice(k, 31) - .5f); var foot = On(x, z, -.06f); float a = k % 2 == 0 ? 1.57f : 4.71f; a += 1.2f * (Dice(k, 32) - .5f); var way = Vector3.Normalize(new(MathF.Cos(a) * .5f, 1, MathF.Sin(a) * .5f)); var end = foot + way * (.42f + .2f * Dice(k, 33)); fine.Tube(Looks.Cane, [foot, end], _ => .0045f, null, 5); if (Dice(k, 34) > .4f) for (int q = 0; q < 3; q++) { float b = q * 2.09f; fine.Stalk(Looks.Grey, end - way * .14f + new Vector3(MathF.Sin(b), 0, MathF.Cos(b)) * .014f, end - way * .02f + new Vector3(MathF.Sin(b), 0, MathF.Cos(b)) * .017f, .016f, new(.8f, .8f, .8f), default); } }
        Stone(m, fine);
    }
    /// <summary>The stone on the mound: what is written, who has brought something this year, and how many no longer come.</summary>
    private static void Stone(Maker m, Maker fine)
    {
        var foot = Marsh.Mound - Marsh.Middle; var at = On(foot.X, foot.Z); Things.Put(m, at, MathF.PI / 2, q => { q.Slab(Old, new(0, .10f, 0), new(1.15f, .34f, .85f), 0, new(.8f), 6, null, 40); q.Slab(Old, new(0, .86f, 0), new(.62f, 1.42f, .30f), .04f, null, 5, p => p.Y > .5f ? .02f : 0, 44); });
        var was = fine.At; fine.At = Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(at) * was;
        Brushed.Write(fine, "鼓は進め", new(.125f, 1.36f, .158f), new(.13f, 0, 0), new(0, -.175f, 0), .125f, Cut); Brushed.Write(fine, "鉦は帰れ", new(-.125f, 1.36f, .158f), new(.13f, 0, 0), new(0, -.175f, 0), .125f, Cut);
        // A small lantern for each man who still has somebody. On the left side five burn down each year, on the right one three.
        for (int k = 0; k < 8; k++) { var (x, z) = Lantern(k); Things.Put(fine, new(x, .02f, z), Dice(k, 41) * 3, q => { q.Box(Looks.Hinoki, new(.12f, .018f, .12f), new Vector3(0, .009f, 0), new(.6f, .5f, .4f)); foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) q.Box(Looks.Hinoki, new(.009f, .17f, .009f), new Vector3(a * .05f, .10f, b * .05f), new(.55f, .45f, .36f)); for (int f = 0; f < 4; f++) { var turn = Matrix4x4.CreateRotationY(f * MathF.PI / 2); var c = Vector3.Transform(new(-.05f, .03f, .05f), turn); q.Flat(Looks.Sheet, c, Vector3.TransformNormal(new(.10f, 0, 0), turn), new(0, .14f, 0), Vector3.TransformNormal(Vector3.UnitZ, turn), new Vector3(.95f, .90f, .78f) * (k == 7 ? .55f : 1), 3, 3, .003f); } }, k == 7 ? .5f : 0); }
        Things.Put(fine, new(0, .275f, .33f), 0, q => { Things.Bowl(q, Looks.Bowl, .070f, .060f); q.Turned(Looks.Water, default, [new(0, .054f), new(.064f, .054f), new(.058f, .050f), new(0, .050f)], null, 24); }); fine.At = was;
    }
    private static (float X, float Z) Lantern(int k) => (k < 5 ? -.95f - .27f * k : .95f + .30f * (k - 5), .42f + .10f * Dice(k, 40));
    /// <summary>The paper of a lantern that burns. Seven of the eight do, from dusk until they have burnt down.</summary>
    private static readonly Mesh Burns = Solid.RoundedBox(new(.103f, .128f, .103f), .004f, 1).With(new PbrMaterial(new(.30f, .20f, .10f, 1), 0, .9f, new(.80f, .36f, .09f)));
    private static void Lit(Canvas canvas, ProjectGame w)
    {
        if (!Skies.Air.Dark(w) || w.Hour is > 1 and < 6.2f) return; var here = Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(Ground.On(Marsh.Mound)); var all = new Instance[7];
        for (int k = 0; k < 7; k++) { var (x, z) = Lantern(k); float glow = .86f + .14f * MathF.Sin(canvas.Time * (5 + k) + k * 2) * MathF.Sin(canvas.Time * 3.1f + k); all[k] = new(Matrix4x4.CreateRotationY(Dice(k, 41) * 3) * Matrix4x4.CreateTranslation(x, .02f + .10f, z) * here, new(glow, glow, glow, 1)); }
        canvas.Scene.Batches.Add(new(Burns, all) { Passes = RenderPass.Color, Id = "marsh-lanterns" }); foreach (float x in (float[])[-1.5f, 1.25f]) canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new(x, .32f, .62f), here), new Vector3(1, .47f, .14f) * (x < 0 ? .30f : .20f) * (.95f + .05f * MathF.Sin(canvas.Time * 6.3f)), 6) with { Scatter = .3f });
    }
    private static readonly House Made = new("marsh", (m, fine, _) => Build(m, fine), 40) { Plain = 44, FineLayer = Shades.Fine };
    public static IEnumerable<Mesh> Few => Gong.Value.Concat(Sunk.Value).Concat(Rope.Value).Append(Burns);
    public static void Make() { while (Made.Ahead()) { } _ = Gong.Value; _ = Sunk.Value; _ = Rope.Value; }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Show.Stage != null) while (Made.Ahead()) { } else if (Made.Beside()) return; Made.Draw(canvas, Matrix4x4.CreateTranslation(O)); Lit(canvas, w); var truce = Truce.Of(w);
        for (int s = -1; s <= 1; s += 2)
        {
            if (w.Fact("marsh.gong." + Truce.Name(s)) == "") { var at = Matrix4x4.CreateRotationX(-1.25f) * Matrix4x4.CreateRotationY(s) * Matrix4x4.CreateTranslation(Ground.On(Marsh.Hole(s), .05f)); foreach (var part in Sunk.Value) canvas.Scene.Batches.Add(new(part, [new(at, Vector4.One)]) { Id = "marsh-sunk" + s, StaticTransforms = true }); var floats = Matrix4x4.CreateRotationY(s + .12f * MathF.Sin(canvas.Time * .23f + s)) * Matrix4x4.CreateTranslation(Marsh.Hole(s) with { Y = Marsh.Level + .006f * MathF.Sin(canvas.Time * 1.1f + s) }); foreach (var part in Rope.Value) canvas.Scene.Batches.Add(new(part, [new(floats, Vector4.One)]) { Id = "marsh-rope" + s }); }
            if (w.Fact("marsh.frame." + Truce.Name(s)) == "") continue; float since = (w.Tick - truce.Rung[s < 0 ? 0 : 1] + canvas.Turns) / 60, swing = since > 12 ? 0 : .30f * MathF.Exp(-since * .45f) * MathF.Sin(since * 4.2f); var hangs = Matrix4x4.CreateTranslation(0, -.48f, 0) * Matrix4x4.CreateRotationX(swing) * Matrix4x4.CreateTranslation(Truce.Bell(s) + new Vector3(0, .48f, 0)); foreach (var part in Gong.Value) canvas.Scene.Batches.Add(new(part, [new(hangs, Vector4.One)]) { Id = "marsh-gong" + s });
        }
    }
}
