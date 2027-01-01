using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// The island of birds, straight out from the pier: three leaning rocks, white from a hundred years of gulls, with a low shore before them on which a boat can land. By day a ring of gulls turns over it,
/// and whoever lands has all of them in the air. An egg has rolled out of its nest. Who puts it back sees them come down again, and from then on they stay. The nest is lined with hair. Facts: "birds" is "egg" after that.
/// </summary>
internal static class Birds
{
    internal static readonly Vector3 Middle = new(-208, Isle.Sea, 714); private const int Sits = 84, Turns = 34; private const float WideX = 13.5f, WideZ = 12;
    private static float Round(float x, float z) { float a = Atan2(z - Middle.Z, x - Middle.X); return Sqrt((x - Middle.X) * (x - Middle.X) / (WideX * WideX) + (z - Middle.Z) * (z - Middle.Z) / (WideZ * WideZ)) + .07f * Maker.Wave(Cos(a) * 2.2f, Sin(a) * 2.2f, 4901); }
    /// <summary>It rises out of the bay so gently that a boat runs up on it.</summary>
    internal static float Dig(float x, float z, float land) { if (Abs(x - Middle.X) > 26 || Abs(z - Middle.Z) > 24) return land; float up = Easing.Smooth(Math.Clamp((1.5f - Round(x, z)) / 1.2f, 0, 1)); return MathF.Max(land, Isle.Sea - 5.6f + 8.2f * up + .22f * up * Maker.Wave(x * .42f, z * .42f, 4902)); }
    private static float Off(Vector3 p) => Vector2.Distance(new(p.X, p.Z), new(Middle.X, Middle.Z)); internal static bool Open(Vector3 p) => Off(p) < 26; internal static bool Bare(Vector3 p) => Off(p) < 24;

    // ---------------------------------------------------------------- the rocks

    /// <summary>Where a slab stands, its size, and how it leans. The high ones are behind, as seen from the pier.</summary>
    private static readonly (float X, float Z, Vector3 Size, float Aside, float On)[] Slabs =
    [
        (3.4f, 4.6f, new(6.6f, 12.5f, 5.0f), .16f, -.06f), (-2.6f, 6.0f, new(5.4f, 8.4f, 4.6f), .22f, .05f), (7.4f, 1.8f, new(4.4f, 6.2f, 4.8f), .19f, -.10f), (-6.8f, 3.2f, new(4.2f, 4.0f, 3.6f), .14f, .10f), (10.2f, -4.0f, new(3.2f, 1.3f, 2.6f), .12f, .08f), (-10.6f, -2.2f, new(3.0f, .9f, 2.6f), .16f, -.08f), (1.8f, 9.2f, new(6.0f, 2.6f, 3.2f), .10f, .10f),
    ];
    private static Quaternion Leans(int i) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, Slabs[i].Aside) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, Slabs[i].On);
    private static readonly Look Plain = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(Vector4.One, 0, .85f) };
    /// <summary>White above and white where it ran down, and dark where the sea reaches.</summary>
    private static readonly House Rocks = new("birds-rocks", (m, _, _) =>
    {
        for (int i = 0; i < Slabs.Length; i++)
        {
            var (x, z, size, _, _) = Slabs[i]; int own = i; float tone = .9f + .2f * Maker.Dice(i, 4903); Crag.Cut(m, Plain, Crag.Slab(new Vector3(x, 0, z) - Vector3.Transform(new(0, 3, 0), Leans(i)), size with { Y = size.Y + 3 }, Leans(i), 940 + i), .16f + .02f * size.Y, (p, n, rim) =>
            {
                var bare = Ledges.Dyed(p, Ledges.Lit(n, rim) * tone) * new Vector4(.25f, .245f, .25f, 1); float white = n.Y > .55f ? 1 : rim ? .85f : Easing.Smooth((p.Y - size.Y * (.30f + .30f * Maker.Dice((int)(n.X * 40) + own, 4904))) / 1.2f) * .9f; return Vector4.Lerp(bare, new(.84f, .83f, .77f, 1), p.Y < 1.1f ? 0 : white);
            }, [.. Ledges.Lines(i), .. size.Y > 3 ? new[] { size.Y * .45f, size.Y * .62f, size.Y * .8f } : []]);
        }
    }, 13) { Plain = 120 };
    private static readonly Lazy<Vector3> EggLies = new(() => Ground.On(new(Middle.X - 1.3f, 0, Middle.Z - 2.4f))), NestLies = new(() => Ground.On(new(Middle.X - .1f, 0, Middle.Z - 1.4f)));
    internal static void Solids(Plan plan) { for (int i = 0; i < Slabs.Length; i++) { var s = Slabs[i]; plan.Post(Middle + new Vector3(s.X, -3, s.Z), .48f * MathF.Min(s.Size.X, s.Size.Z), 3 + s.Size.Y * .9f); } }
    internal static readonly (Vector3 At, int Kind, float Size, float Turn)[] Foams = [(Middle + new Vector3(10.2f, 0, -4.6f), -1, .8f, 2.4f), (Middle + new Vector3(-10.8f, 0, -2.6f), -1, .7f, -2)];

    // ---------------------------------------------------------------- the birds

    private static float Dice(int i, int k) => Maker.Dice(i * 7 + k, 4905);
    /// <summary>Where each of them sits, and which way it looks: most on the ground with their heads into the wind, the others on the rocks.</summary>
    private static readonly Lazy<(Vector3 At, float Turn)[]> Places = new(() =>
    {
        var all = new List<(Vector3, float)>(); for (int i = 0, k = 0; all.Count < Sits && k < 900; k++)
        {
            float turn = -.6f + 1.2f * (Dice(k, 1) - .5f); Vector3 at; if (k % 3 == 0) { var (x, z, size, _, _) = Slabs[k / 3 % 4]; at = Middle + new Vector3(x, 0, z) + Vector3.Transform(new((Dice(k, 2) - .5f) * size.X * .62f, size.Y, (Dice(k, 3) - .5f) * size.Z * .5f), Leans(k / 3 % 4)); at.Y = Top(at); if (at.Y < Isle.Sea + 2) continue; }
            else { float a = Dice(k, 2) * Tau, r = Sqrt(Dice(k, 3)) * 8.6f; at = Ground.On(Middle + new Vector3(r * Cos(a), 0, r * Sin(a) * .9f - 1)); if (at.Y < Isle.Sea + .35f || !Ground.Free(at, .2f) || Vector3.Distance(at, EggLies.Value) < .8f || Vector3.Distance(at, NestLies.Value) < .9f) continue; }
            bool near = false; foreach (var (o, _) in all) near |= Vector3.DistanceSquared(o, at) < .55f; if (near) continue; all.Add((at, turn)); i++;
        }
        return [.. all];
    });
    /// <summary>The height of the highest rock above a place.</summary>
    private static float Top(Vector3 p)
    {
        float most = Isle.Sea - 9; for (int i = 0; i < 4; i++)
        {
            float low = -2, high = 30; bool inside = true; foreach (var (at, n) in Crag.Slab(new Vector3(Slabs[i].X, 0, Slabs[i].Z) - Vector3.Transform(new(0, 3, 0), Leans(i)), Slabs[i].Size with { Y = Slabs[i].Size.Y + 3 }, Leans(i), 940 + i))
            {
                // Each plane cuts the line above the place from one side.
                var on = new Vector3(p.X - Middle.X, 0, p.Z - Middle.Z); float way = n.Y, left = Vector3.Dot(at - on, n); if (Abs(way) < 1e-4f) { if (left < 0) inside = false; } else if (way > 0) high = MathF.Min(high, left / way); else low = MathF.Max(low, left / way);
            }
            if (inside && high > low && high < 29) most = MathF.Max(most, Isle.Sea + high);
        }
        return most;
    }
    private sealed class Now { public float Air, Was; public int Put = 1 << 20, Cries; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static bool Tame(ProjectGame w) => w.Fact("birds") != "";
    internal static float Air(ProjectGame w) => Of(w).Air;
    internal static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var n = Of(w); n.Was = n.Air; float off = Off(w.Hunter.Feet); if (n.Put < 1 << 20) n.Put++; if (off > 190) return; bool fears = off < 14.5f && !Tame(w) && w.Hour is > 5 and < 20.5f;
        if (fears && n.Air == 0) { w.Cue("wings", Middle + new Vector3(0, 3, 0), 1); w.Cue("gull", Middle + new Vector3(0, 5, 0), 1); } n.Air = Math.Clamp(n.Air + (fears ? 1 / 170f : -1 / 420f), 0, 1);
        if (n.Air > .05f && --n.Cries <= 0) { n.Cries = 26 + (int)(70 * Dice((int)(w.Tick % 997), 9)); float a = w.Tick * .7f; w.Cue(n.Cries % 3 == 0 ? "wings" : "gull", Middle + new Vector3(12 * Cos(a), 9, 12 * Sin(a)), .5f + .4f * n.Air); } else if (off < 120 && w.Hour is > 5.2f and < 18.6f && w.Tick % 430 == 0) w.Cue("gull", Middle + new Vector3(0, 12, 0), .7f);
        if (n.Put == 260) w.Tell("The nest is lined with hair, black and very long.", 300);
    }
    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || Tame(w) || Off(w.Hunter.Feet) > 14) yield break; var at = EggLies.Value + new Vector3(0, .12f, 0);
        yield return new("birds.egg", at, "Put the egg back into the nest", g => { g.Facts["birds"] = "egg"; Of(g).Put = 0; g.Cue("cloth", at, .3f); }) { Reach = 2.4f };
    }
    /// <summary>"birds" from the pier, "birds:land" on its shore with all of them in the air, "birds:egg" before the egg, "birds:tame" when they have come down again.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string how = words.Length > 1 ? words[1] : ""; if (how is "land" or "egg") Of(w).Air = Of(w).Was = 1; if (how == "tame") w.Facts["birds"] = "egg"; var at = how switch { "land" => Ground.On(Middle + new Vector3(-3, 0, -8.6f)), "egg" or "tame" => Ground.On(EggLies.Value + new Vector3(-.9f, 0, -1.3f)), _ => Amagaura.On(0, 0, -.6f) }; var to = (how is "egg" or "tame" ? NestLies.Value : Middle) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Vector3 White = new(.86f, .87f, .86f), Slate = new(.14f, .155f, .185f), Ink = new(.016f, .016f, .020f), Bill = new(.95f, .55f, .07f);
    /// <summary>Few corners and clear colors, because there are a hundred of them. The beak looks along Z.</summary>
    private static void Torso(Maker m, float pitch)
    {
        var tilt = Matrix4x4.CreateRotationX(pitch); Vector3 P(float x, float y, float z) => Vector3.Transform(new(x, y, z), tilt); m.Tube(Plain, [P(0, 0, -.24f), P(0, 0, -.10f), P(0, .01f, .06f), P(0, .04f, .15f), P(0, .07f, .22f), P(0, .07f, .28f)], t => t < .05f ? .022f : t < .3f ? .062f : t < .5f ? .078f : t < .7f ? .062f : t < .9f ? .046f : .020f, White, 7, null, 0, true);
        m.Tube(Plain, [P(0, .068f, .27f), P(0, .055f, .345f)], t => .016f * (1.15f - t), Bill, 4, null, 0, true); m.Sheet(Plain, (u, v) => P((u - .5f) * (.05f + .11f * v), .002f, -.21f - .17f * v), 1, 3, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(v is > .3f and < .9f ? Ink : White, 1)); foreach (int s in (int[])[-1, 1]) m.Box(Plain, new(.008f, .016f, .016f), P(s * .040f, .085f, .235f), Ink);
    }
    private static readonly House Rests = new("birds-rests", (m, _, _) =>
    {
        Torso(m, -.30f); foreach (int s in (int[])[-1, 1]) { m.Sheet(Plain, (u, v) => { float z = .12f - .48f * u, tall = .085f * (1 - .75f * u); return Vector3.Transform(new(s * (.082f - .055f * u), .045f - .03f * u + tall * (.5f - v), z), Matrix4x4.CreateRotationX(-.30f)); }, 4, 1, new(s, 0, 0), (u, v) => new(u, v), (u, _) => new(u > .72f ? Ink : Slate, 1)); m.Tube(Plain, [new(s * .03f, -.06f, 0), new(s * .03f, -.17f, .01f)], _ => .008f, Bill, 3); }
    }, .4f) { Casts = 1 };
    private static readonly House[] Flies = [.. new[] { -.42f, .12f, .62f }.Select((lift, i) => new House($"birds-flies-{i}", (m, _, _) =>
    {
        Torso(m, 0); foreach (int s in (int[])[-1, 1]) { float hand = lift - .30f * (i == 2 ? .2f : 1) - (i == 0 ? .2f : 0); Vector3 wrist = new(s * (.05f + .30f * Cos(lift)), .03f + .30f * Sin(lift), .07f), tip = wrist + new Vector3(s * .40f * Cos(hand), .40f * Sin(hand), -.13f); m.Sheet(Plain, (u, v) => Vector3.Lerp(new(s * .05f, .03f, .07f), wrist, u) + new Vector3(0, .012f * Sin(v * PI), -.15f * v), 1, 2, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(v > .8f ? White : Slate, 1)); m.Sheet(Plain, (u, v) => Vector3.Lerp(wrist, tip, u) + new Vector3(0, 0, -.15f * v * (1 - .85f * u)), 3, 1, Vector3.UnitY, (u, v) => new(u, v), (u, _) => new(u > .5f ? Ink : Slate, 1)); }
    }, .7f) { Casts = 1 })];
    /// <summary>The same from further than a stone's throw: a white drop with a dark back, in fifty triangles.</summary>
    private static void Speck(Maker m, float pitch, float lift, bool flies)
    {
        var tilt = Matrix4x4.CreateRotationX(pitch); Vector3 P(Vector3 p) => Vector3.Transform(p, tilt); m.Sheet(Plain, (u, v) => { float r = v is < .01f or > .99f ? .006f : .074f * Sin(PI * v); return P(new(r * Cos(u * Tau), .07f * v * v + r * Sin(u * Tau), -.38f + .68f * v)); }, 4, 3, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(v < .2f ? Ink : White, 1));
        foreach (int s in (int[])[-1, 1]) if (flies) { Vector3 wrist = new(s * (.05f + .30f * Cos(lift)), .03f + .30f * Sin(lift), .07f), tip = wrist + new Vector3(s * .40f * Cos(lift * .6f), .40f * Sin(lift * .6f), -.15f); m.Sheet(Plain, (u, v) => Vector3.Lerp(u < .5f ? new(s * .05f, .03f, .07f) : wrist, u < .5f ? wrist : tip, u < .5f ? u * 2 : u * 2 - 1) + new Vector3(0, 0, -.15f * v), 2, 1, Vector3.UnitY, (u, v) => new(u, v), (u, _) => new(u > .7f ? Ink : Slate, 1)); } else m.Sheet(Plain, (u, v) => P(new(s * .078f, .10f - .09f * v, .10f - .46f * u)), 1, 1, new(s, 0, 0), (u, v) => new(u, v), (_, _) => new(Slate, 1));
    }
    private static readonly House Dots = new("birds-dots", (m, _, _) => Speck(m, -.30f, 0, false), .4f) { Casts = 0 }; private static readonly House[] Dashes = [.. new[] { -.42f, .12f, .62f }.Select((lift, i) => new House($"birds-dashes-{i}", (m, _, _) => Speck(m, 0, lift, true), .7f) { Casts = 0 })];
    private static readonly House Nest = new("birds-nest", (m, _, _) =>
    {
        for (int ring = 0; ring < 5; ring++) for (int i = 0; i < 9; i++) { float a = i * Tau / 9 + ring * .37f, r = .30f - .025f * ring; Vector3 P(float b) => new(r * Cos(a + b), .03f + .035f * ring + .02f * Sin(a * 3 + b * 5), r * Sin(a + b)); m.Tube(Plain, [P(0), P(.45f), P(.95f)], _ => .020f, ring == 2 || (i + ring) % 4 == 0 ? new(.48f, .36f, .18f) : new(.27f, .24f, .12f), 4); }
        for (int i = 0; i < 11; i++) { float a = i * 2.4f, r = .19f - .008f * i; Vector3 P(float b) => new(r * Cos(a + b), .055f + .006f * i, r * Sin(a + b)); m.Tube(Plain, [P(0), P(.8f), P(1.6f), P(2.4f)], _ => .011f, Ink, 4); } for (int i = 0; i < 4; i++) m.Tube(Plain, [new(.16f, .16f, .05f * i), new(.33f, .17f - .01f * i, .08f * i), new(.52f + .07f * i, .015f, .10f * i - .05f), new(.80f + .10f * i, .012f, .16f * i - .10f)], t => .009f * (1.1f - t), Ink, 4); Egg_(m, new(-.05f, .12f, .03f), .4f);
    }, .8f) { Casts = 1 }, Egg = new("birds-egg", (m, _, _) => Egg_(m, default, 0), .15f) { Casts = 1 };
    private static void Egg_(Maker m, Vector3 at, float turn) { var q = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); m.Sheet(Plain, (u, v) => { float a = u * Tau, s = v * PI, r = .060f * Sin(s) * (1 + .14f * Cos(s)); return Vector3.Transform(new(r * Cos(a), r * Sin(a), .082f * Cos(s)), q); }, 14, 10, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Maker.Dice((int)(u * 14) * 11 + (int)(v * 10), 4906) < .26f ? new(.10f, .075f, .04f) : new(.50f, .54f, .36f), 1), (u, v, n) => { var o = Vector3.TransformNormal(new(Cos(u * Tau) * Sin(v * PI), Sin(u * Tau) * Sin(v * PI), Cos(v * PI)), q); return Vector3.Dot(n, o) < 0 ? -n : n; }); }
    private static House[] All => [Rocks, Rests, .. Flies, Dots, .. Dashes, Nest, Egg]; internal static IEnumerable<Action> Parts() { foreach (var one in All) yield return () => { while (one.Ahead()) { } }; }

    // ---------------------------------------------------------------- the picture

    /// <summary>The ring of each: all turn the same way, the low ones narrow and quick, the high ones wide.</summary>
    private static Vector3 Ring(int i, float t) { float high = 5 + 19 * Dice(i, 4) * Dice(i, 4), wide = 7 + .62f * high + 5 * Dice(i, 5), a = t * 7.5f / wide + Dice(i, 6) * Tau; return Middle + new Vector3(wide * Cos(a), high + 1.3f * Sin(t * .5f + i), wide * .85f * Sin(a)); }
    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Middle + new Vector3(0, 10, 0), 30, 420)) return; var at = Matrix4x4.CreateTranslation(Middle); Rocks.Draw(canvas, at); if (w.Chapter != Chapter.Free) return; float t = canvas.Time, far = Vector3.Distance(canvas.Eye, Middle); var n = Of(w); float air = float.Lerp(n.Was, n.Air, canvas.Blend), day = Easing.Smooth((w.Hour - 5) / .6f) * Easing.Smooth((18.9f - w.Hour) / .7f);
        List<Instance> rests = []; List<Instance>[] flies = [[], [], []]; var places = Places.Value; float size = 1.5f + 1.3f * Math.Clamp((far - 40) / 60, 0, 1);
        for (int i = 0; i < places.Length + Turns; i++)
        {
            // Each has its own moment to leave. The ring in the air is there all day, and sleeps among the others.
            bool turns = i >= places.Length; var (sits, looks) = turns ? (Middle + new Vector3(0, 3, 0), 0f) : places[i]; if (turns && day < .02f) continue; float up = turns ? 1 : Easing.Smooth(Math.Clamp(air * 1.7f - .7f * Dice(i, 7), 0, 1)); float s = turns ? size * day : size;
            if (up <= 0) { float nods = .10f * Sin(t * .7f + i * 2) * (Sin(t * .23f + i) > .4f ? 1 : 0); rests.Add(new(Matrix4x4.CreateScale(s) * Matrix4x4.CreateRotationX(nods) * Matrix4x4.CreateRotationY(looks + .5f * Sin(Floor(t * .2f + i * .37f) * 2.1f)) * Matrix4x4.CreateTranslation(sits + new Vector3(0, .17f * s, 0)), Vector4.One)); continue; }
            Vector3 On(float q) { var ring = Ring(i, q); return Vector3.Lerp(sits + new Vector3(0, .17f * s + 2.5f * up, 0), ring, up); } var here = On(t); var way = On(t + .05f) - here; way.Y = 0; float yaw = way.LengthSquared() > 1e-6f ? Atan2(way.X, way.Z) : looks; if (up < .25f) yaw = looks + Atan2(Sin(yaw - looks), Cos(yaw - looks)) * up * 4;
            // In the ring they mostly sail. While they climb, and for a moment now and then, they beat.
            bool beats = up < .97f || Sin(t * .45f + i * 1.3f) > .55f; float beat = Sin(t * (11 + 2 * Dice(i, 8)) + i * 1.9f); int pose = !beats ? 1 : beat < -.35f ? 0 : beat < .35f ? 1 : 2; flies[pose].Add(new(Matrix4x4.CreateScale(s) * Matrix4x4.CreateRotationZ(.38f * up) * Matrix4x4.CreateRotationX(-.35f * (1 - up)) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(here), Vector4.One));
        }
        var passes = far < 45 ? RenderPass.Both : RenderPass.Color; bool near = far < 45; (near ? Rests : Dots).Many(canvas, [.. rests], "all", passes); for (int k = 0; k < 3; k++) (near ? Flies : Dashes)[k].Many(canvas, [.. flies[k]], "all", passes); if (far > 60) return;
        Nest.Draw(canvas, Matrix4x4.CreateScale(1.35f) * Matrix4x4.CreateTranslation(NestLies.Value)); float put = Tame(w) ? Easing.Smooth(MathF.Min(1, (n.Put + canvas.Blend) / 50f)) : 0; var egg = Vector3.Lerp(EggLies.Value + new Vector3(0, .075f, 0), NestLies.Value + new Vector3(.07f, .17f, -.06f), put) + new Vector3(0, .5f * Sin(PI * put), 0); Egg.Draw(canvas, Matrix4x4.CreateScale(1.35f) * Matrix4x4.CreateRotationY(1.1f + put) * Matrix4x4.CreateTranslation(egg), moves: true);
        // The one to whom it belongs comes down last, and sits beside it.
        if (!Tame(w) || day < .5f) return; float comes = Easing.Smooth(Math.Clamp((n.Put + canvas.Blend - 120) / 260f, 0, 1)); var beside = NestLies.Value + new Vector3(.15f, 0, -.72f); var from = Ring(3, t); var there = Vector3.Lerp(from, beside + new Vector3(0, .17f * 1.5f, 0), comes); if (comes >= 1) Rests.Draw(canvas, Matrix4x4.CreateScale(1.6f) * Matrix4x4.CreateRotationX(.25f + .15f * Sin(t * .9f)) * Matrix4x4.CreateRotationY(-.15f) * Matrix4x4.CreateTranslation(there), moves: true); else if (comes > 0) Flies[(int)(t * 9) % 3].Draw(canvas, Matrix4x4.CreateScale(1.6f) * Matrix4x4.CreateRotationY(Atan2(beside.X - from.X, beside.Z - from.Z)) * Matrix4x4.CreateTranslation(there), moves: true);
    }
}
