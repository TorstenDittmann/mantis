using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Folk;

/// <summary>Two who stand somewhere and talk, whether anybody listens or not. When one comes near they have seen you, and have never said anything.</summary>
internal sealed class Gossip(string one, string other, Func<Vector3> first, Func<Vector3> second, Func<Vector3> toward, (bool First, string Text)[] talk)
{
    /// <summary>Where a talk of these two is, in one game.</summary>
    public sealed class Now { public int Said, Hushed, Since; }
    private readonly int[] _ends = MakeEnds(talk);
    private static int[] MakeEnds((bool, string Text)[] talk) { var to = new int[talk.Length]; float all = 0; for (int i = 0; i < to.Length; i++) { all += Mien.Long(talk[i].Text) + .9f; to[i] = (int)(all * 60); } return to; }

    public void Tick(Now n, float near) { if (near < 5.2f) { if (n.Hushed == 0) { n.Since = 0; n.Said = _ends[Line(n)] % _ends[^1]; } n.Hushed = 150; } else if (n.Hushed > 0 && near > 7) n.Hushed--; n.Since++; if (n.Hushed == 0) n.Said = (n.Said + 1) % _ends[^1]; }

    private int Line(Now n) { int i = 0; while (_ends[i] <= n.Said) i++; return i; }
    /// <summary>What is being said now, and by which mouth. Whoever breaks off begins later with the next sentence.</summary>
    public (string Text, Vector3 Mouth)? Says(Now n)
    {
        if (n.Hushed > 0) return null; int i = Line(n); float since = (n.Said - (i == 0 ? 0 : _ends[i - 1])) / 60f - .35f; var (begins, text) = talk[i];
        return since >= 0 && since < Mien.Long(text) ? (text, (begins ? first() : second()) + new Vector3(0, Likeness.High(begins ? one : other) * 1.40f, 0)) : null;
    }

    public void Draw(Canvas canvas, Now n)
    {
        Vector3 a = first(), b = second(); if (!canvas.Sees(a, 3, 90)) return; var across = Unit(Flat(b - a)); var open = Unit(Flat(toward() - Scale(a + b, .5f))); float high = Likeness.High(one) * 1.40f, his = Likeness.High(other) * 1.40f;
        int i = 0; while (_ends[i] <= n.Said) i++; float since = (n.Said + (n.Hushed == 0 ? canvas.Blend : 0) - (i == 0 ? 0 : _ends[i - 1])) / 60 - .35f, hushed = n.Hushed == 0 ? 0 : (n.Since + canvas.Blend) / 60; var (begins, text) = talk[i];
        foreach (bool me in (bool[])[true, false])
        {
            var feet = me ? a : b; var to = me ? across : Scale(across, -1); var face = (me ? b : a) + new Vector3(0, me ? his : high, 0); bool says = begins == me && hushed == 0;
            // One looks at you at once. The other looks first at the first, then at you, and then at something on the ground.
            Vector3? look = hushed == 0 ? face : me ? hushed < .5f ? face : hushed < 4.5f ? canvas.Eye : a + open * 1.2f : hushed < .25f ? face : hushed < 6 ? canvas.Eye : a + new Vector3(0, 2.4f, 0) + open * 6;
            People.Draw(canvas, new((me ? one : other) + "/street", feet, Unit(to + Scale(open, .55f)), look, Says: says ? text : null, Since: says ? since : 0, Lean: hushed == 0 ? me ? .05f : -.05f : 0, Bow: hushed == 0 ? .05f : hushed is > .6f and < 1.5f ? .14f * MathF.Sin((hushed - .6f) / .9f * MathF.PI) : 0, Hears: hushed == 0 && !says));
        }
    }
}

/// <summary>A child who belongs to somebody: some steps ahead of them, waits where there is something to see, comes back when it takes too long, and is behind them as soon as a stranger is near.</summary>
internal sealed class Kid
{
    private const float Runs = 2.9f; public Vector3 At, Before, Ahead = Vector3.UnitZ; public bool Hides; public int Waits;
    public void Tick(Vector3 hunter, Vector3 whose, Vector3 goal, int seed, float shy = 3.4f)
    {
        Before = At; bool afraid = Far(hunter, At) < shy || Hides && Far(hunter, whose) < shy + 2.6f; Hides = afraid; if (afraid) goal = whose - Scale(Unit(Flat(hunter - whose)), .50f); goal = Ground.On(goal); float left = Far(goal, At);
        if (Waits > 0 && !afraid) { Waits--; if (left > 7.5f) Waits = 0; } else if (left > (afraid ? .08f : .25f)) { var to = Unit(Flat(goal - At)); float quick = MathF.Min((left > 1.6f ? Runs : 1.2f) / 60, left); At = Ground.On(At + Scale(to, quick)); Ahead = to; if (!afraid && left - quick <= .3f) Waits = 150 + seed * 61 % 170; }
    }
    public void Draw(Canvas canvas, string id, Vector3 whose, float up = 0)
    {
        var child = canvas.Between(Before, At); float goes = Far(Before, At) * 60; bool stays = goes < .05f;
        // Standing still they turn round to see where everybody is, and bounce.
        var faces = Hides && stays ? Unit(Flat(canvas.Eye - child)) : stays ? Unit(Flat(whose - child)) : Ahead; float hop = stays && !Hides && Waits > 40 && MathF.Sin(canvas.Time * .9f) > .2f ? MathF.Max(0, MathF.Sin(canvas.Time * 9)) * .045f : 0;
        People.Draw(canvas, new(id, child + new Vector3(0, hop + up, 0), faces, Hides ? canvas.Eye : whose + new Vector3(0, 1.25f, 0), Speed: goes, Lean: Hides ? .16f : 0, Stance: Hides && stays ? b => b.Arm(true, new(.09f, 1.00f, .24f), new(-.2f, .5f, .85f), new(-.9f, 0, -.1f), .8f) : null));
    }
}

/// <summary>Whoever carries something goes round you, on the side where there is more room, and only stops when there is no other way.</summary>
internal sealed class Dodge
{
    public float Aside, Before;
    public static Vector3 Beside(Vector3 line, Vector3 ahead, float aside) => aside == 0 ? line : Ground.On(line + Scale(Right(ahead), aside));
    /// <summary>Whether the way is free.</summary>
    public bool Tick(Vector3 hunter, Vector3 line, Vector3 ahead, bool walks)
    {
        Before = Aside; var her = Beside(line, ahead, Aside); var there = Flat(hunter - line); float before = Dot(there, ahead), across = Dot(there, Right(ahead)), aside = walks && before is > -.8f and < 3.4f && MathF.Abs(across) < 1.05f ? (across > 0 ? across - 1.10f : across + 1.10f) : 0;
        Aside += Math.Clamp(aside - Aside, -.62f / 60, .62f / 60); return !(Far(hunter, her) < .75f && Dot(Flat(hunter - her), ahead) > 0);
    }
    public Vector3 At(Canvas canvas, Vector3 line, Vector3 ahead) => Beside(line, ahead, float.Lerp(Before, Aside, canvas.Blend));
}

/// <summary>A line of points on the ground, and how far one is along it.</summary>
internal sealed class Track(Func<Vector2, Vector3> on, params Vector2[] points)
{
    private readonly float[] _along = Make(points);
    private static float[] Make(Vector2[] p) { var to = new float[p.Length]; for (int i = 1; i < to.Length; i++) { var d = p[i] - p[i - 1]; to[i] = to[i - 1] + MathF.Sqrt(d.X * d.X + d.Y * d.Y); } return to; }
    public float Long => _along[^1];
    public Vector2 Flat_(float s) { s = Math.Clamp(s, 0, Long); int i = 1; while (i < _along.Length - 1 && _along[i] < s) i++; return points[i - 1] + (points[i] - points[i - 1]) * ((s - _along[i - 1]) / (_along[i] - _along[i - 1])); }
    public Vector3 At(float s) => on(Flat_(s));
    public Vector3 Ahead(float s, bool on_) { var d = At(s + .6f) - At(s - .6f); return Unit(Flat(on_ ? d : Scale(d, -1))); }
}

/// <summary>
/// The beach of Amagaura by day. Two who drum at night stand under the roof of the boats, because it rains there more often than not, and talk about anything else. The third carries the catch from the pier up to the shed, two baskets on a pole: he puts them down with bent knees, has a hand in his back,
/// steps over to the empty ones that stand beside them, and goes down again for the next.
/// </summary>
internal static class Beach
{
    private const float Full = .98f, Empty = 1.25f, Slot = .60f, Drop = .27f, Off = .128f, Out = .34f;
    private static Vector3 On(Vector2 p) => Ground.On(Coast.Amagaura.On(p.X, 0, p.Y));
    private static readonly Track Way = new(On, new(2.9f, -27.0f), new(1.2f, -31.0f), new(-3.5f, -31.4f), new(-9.5f, -30.6f), new(-15.0f, -30.4f));
    private static readonly Vector2 One = new(-16.7f, -35.1f), Other = new(-15.8f, -34.4f);
    private static readonly Gossip Talk = new("tome", "haru", () => On(One), () => On(Other), () => On(new(-14.6f, -29.5f)),
    [
        (true, "“My hands hurt. Yours too?”"), (false, "“Which hands? I slept all night.”"), (true, "“Everybody has slept all night. The whole village has rings under the eyes from so much sleep.”"), (false, "“Not so loud. The sea is quite near.”"),
        (true, "“She still puts out a bowl for him. Every evening one more than there are people.”"), (false, "“Let her. A bowl costs nothing.”"), (true, "“Two nets are torn, and the third one is his. Nobody wants to use it.”"), (false, "“Then we fish with two.”")
    ]);

    private enum Does { Walks, Lowers, Rests, Over, Raises }
    private sealed class Now { public bool Known, Here; public Gossip.Now Talk = new(); public float S, Before; public bool Up = true; public Does His; public int Ticks, Turns; public Dodge Round = new(); }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);
    internal static (string Text, Vector3 Mouth)? Says(ProjectGame w) => Of(w) is { Here: true } n && Far(w.Hunter.Feet, On(One)) < 60 ? Talk.Says(n.Talk) : null;
    private static int Lasts(Does d) => d switch { Does.Lowers => 78, Does.Rests => 170, Does.Over => 84, Does.Raises => 90, _ => 0 };
    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); float far = Far(w.Hunter.Feet, On(One)); if (!n.Known || far > 110 || Lane.Staged && w.Tick < 5) { n.Known = true; bool was = n.Here; n.Here = Lane.Free(w) && w.Hour is > 7.4f and < 16.2f; if (n.Here && !was) { n.S = n.Before = Way.Long * .38f; n.Up = true; n.His = Does.Walks; } }
        if (!n.Here || far > 125) return; Talk.Tick(n.Talk, far); n.Before = n.S; n.Ticks++; bool free = n.Round.Tick(w.Hunter.Feet, Way.At(n.S), Way.Ahead(n.S, n.Up), n.His == Does.Walks);
        if (n.His == Does.Walks) { if (!free) return; n.S = Math.Clamp(n.S + (n.Up ? Full : -Empty) / 60, 0, Way.Long); if (n.S >= Way.Long || n.S <= 0) Go(Does.Lowers); }
        else if (n.Ticks >= Lasts(n.His)) { if (n.His == Does.Raises) { n.Up = !n.Up; n.Turns++; } Go(n.His == Does.Raises ? Does.Walks : n.His + 1); }
        void Go(Does what) { n.His = what; n.Ticks = 0; }
    }

    // ---------------------------------------------------------------- the pole and the baskets, built round a body of a metre and a half

    private const float Half = .80f, Hangs = .86f;
    private static Vector3 Bent(float z, float loaded) => new(0, 1.262f - .06f * z - loaded * .075f * z * z / (Half * Half), z);
    private static House Pole(string id, float loaded) => new(id, (m, _, _) => { var line = Enumerable.Range(0, 13).Select(i => Bent((i / 6f - 1) * (Half + .04f), loaded)).ToArray(); m.Tube(Looks.Bamboo, line, t => .0165f - .004f * MathF.Abs(2 * t - 1), new(.92f, .84f, .66f), 10, null, 0, true); }, 1);
    private static readonly House Heavy = Pole("beach-pole", 1), Light = Pole("beach-pole-light", .25f);
    // Two hoops of split bamboo go from the rim to the pole. They are stiff, so that a basket that stands on the ground still holds the pole up.
    private static void Hung(Maker m) { Things.Basket(m, .205f, .19f); foreach (int k in (int[])[0, 1]) { var (sin, cos) = MathF.SinCos(k * MathF.PI / 2 + .5f); Vector3 P(float r, float y) => new(cos * r, y, sin * r); m.Tube(Looks.Bamboo, [P(-.196f, .05f), P(-.212f, .20f), P(-.200f, .40f), P(-.150f, .62f), P(-.070f, .80f), P(0, Hangs + .012f * k), P(.070f, .80f), P(.150f, .62f), P(.200f, .40f), P(.212f, .20f), P(.196f, .05f)], _ => .0062f, new(.86f, .76f, .56f), 6); } }
    private static readonly House Bare = new("beach-basket", (m, _, _) => Hung(m), .5f), Catch = new("beach-catch", (m, _, _) =>
    {
        Hung(m); for (int i = 0; i < 34; i++) { float a = i * 2.399f, r = .165f * MathF.Sqrt((i + .5f) / 34), high = .145f + .055f * (1 - r / .17f) + .012f * (i % 3), t = i * 1.7f; var mid = new Vector3(MathF.Cos(a) * r, high, MathF.Sin(a) * r); var way = new Vector3(MathF.Cos(t), .10f * MathF.Sin(i * 3.1f), MathF.Sin(t)) * .068f; m.Tube(Looks.Celadon, [mid - way, mid - way * .55f, mid, mid + way * .62f, mid + way * .74f, mid + way], f => .0155f * (f < .7f ? MathF.Sin(MathF.PI * (.10f + f * 1.05f)) : .28f + (f - .7f) * 1.6f), i % 4 == 0 ? new(.52f, .60f, .66f) : new(.74f, .78f, .80f), 7, null, i, true); }
    }, .5f);

    /// <summary>The pole and both baskets. Middle is on the ground below the middle of the pole.</summary>
    private static void Set(Canvas canvas, Vector3 middle, Vector3 ahead, bool full, float tall, float down, float swings = 0, float bounce = 0)
    {
        float turn = MathF.Atan2(ahead.X, ahead.Z); var place = Matrix4x4.CreateScale(tall) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(middle - new Vector3(0, down, 0)); (full ? Heavy : Light).Draw(canvas, place, moves: true);
        foreach (int s in (int[])[-1, 1]) { var at = Vector3.Transform(Bent(s * Half, full ? 1 : .25f) - new Vector3(0, .012f - bounce * .4f, 0), place); at.Y = MathF.Max(at.Y, Ground.On(at).Y + Hangs * tall); (full ? Catch : Bare).Draw(canvas, Matrix4x4.CreateTranslation(0, -Hangs, 0) * Matrix4x4.CreateScale(tall) * Matrix4x4.CreateRotationX(swings * (1 + .2f * s)) * Matrix4x4.CreateRotationZ(swings * .35f * s) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), moves: true); }
    }

    public static IEnumerable<Action> Parts() => People.Ahead(("tome", default, false), ("haru", default, false), ("heita", default, false));

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var n = Of(w); if (!n.Here) return; Talk.Draw(canvas, n.Talk); float s = float.Lerp(n.Before, n.S, canvas.Blend), t = (n.Ticks + canvas.Blend) / 60, tall = Likeness.High("heita"), part = Lasts(n.His) == 0 ? 0 : Math.Clamp((n.Ticks + canvas.Blend) / Lasts(n.His), 0, 1);
        // At both ends are two places beside each other: he puts his down on the one and takes from the other, always to his left. Whoever works there has emptied or filled it and set it over by the time he is back.
        float sign = n.Up ? 1 : -1, to = Way.Long, ends = n.Up ? to - s : s, began = to - ends, puts = sign * (Slot - Off), takes = sign * (Off - Slot), out_ = puts - sign * Out;
        float over = n.His switch { Does.Walks => puts * (Smooth(1 - ends / 2.6f) + Smooth(1 - began / 2.6f)), Does.Lowers => puts, Does.Rests => float.Lerp(puts, out_, Smooth(t / 1.1f)), Does.Over => float.Lerp(out_, takes, Smooth(part / .85f)), _ => takes };
        Vector3 along = Way.Ahead(s, true), ahead = Scale(along, sign); var feet = n.Round.At(canvas, Dodge.Beside(Way.At(s), along, over), ahead); bool there = n.His != Does.Walks;
        foreach (bool top in (bool[])[true, false])
        {
            float at = top ? to : 0, side = top ? 1 : -1; var stands = Way.At(at); if (!canvas.Sees(stands, 3, 90)) continue; var line = Way.Ahead(at, true); bool mine = top == n.Up, fresh = !mine && began < 12;
            // The one he takes next, or the one he has just left there.
            if (fresh) Set(canvas, Dodge.Beside(stands, line, side * Slot), line, top, tall, Drop * tall); else if (!(mine && n.His == Does.Raises)) Set(canvas, Dodge.Beside(stands, line, -side * Slot), line, !top, tall, Drop * tall);
            if (mine && n.His is Does.Rests or Does.Over or Does.Raises && mine) Set(canvas, Dodge.Beside(stands, line, side * Slot), line, top, tall, Drop * tall);
        }
        // Since the pier is mended Heita kneels on it with a mallet, and his baskets wait. He cannot be in two places.
        if (Coast.Neighbours.Of(w)["heita"] is { Here: true }) return;
        if (!canvas.Sees(feet, 3, 120)) return; bool walks = !there && n.S != n.Before, holds = n.His is Does.Walks or Does.Lowers or Does.Raises, full = n.His == Does.Raises ? !n.Up : n.Up; float breath = n.His == Does.Rests ? Smooth((t - .9f) / .6f) * Smooth((2.8f - t) / .4f) : 0;
        float low = n.His switch { Does.Lowers => Smooth(part), Does.Rests => 1 - Smooth(t / .8f), Does.Over => Smooth((part - .78f) / .22f), Does.Raises => 1 - Smooth((part - .3f) / .7f), _ => 0 }, beat = canvas.Time * MathF.Tau * (n.Up ? 1.72f : 1.85f), bounce = walks ? .022f * MathF.Sin(beat) * (full ? 1 : .6f) : 0;
        var faces = n.His == Does.Over && part < .75f ? Unit(Scale(Right(along), -sign)) : n.His is Does.Over or Does.Raises ? Scale(ahead, -1) : ahead; bool near = Vector3.Distance(canvas.Eye, feet) < 4.5f && Dot(Flat(canvas.Eye - feet), faces) > 0;
        People.Draw(canvas, new("heita/street", feet, faces, near ? canvas.Eye : null, Speed: walks ? n.Up ? Full : Empty : n.His == Does.Over && part is > .05f and < .8f ? .8f : 0, Does: holds ? Work.Shoulders : Work.None, Holds: true, Treads: full ? .80f : 1, Stance: b => Bends(b, low, breath, full && holds ? 1 : holds ? .3f : 0, bounce, canvas.Time)));
        if (holds) Set(canvas, feet + Scale(Right(faces), Off * tall), faces, full, tall, Drop * tall * low, walks ? .045f * MathF.Sin(beat * .5f) : 0, bounce);
    }

    /// <summary>Straight down with the knees as long as the pole is on the shoulder. The free arm keeps the balance, and in the rest a hand goes to the small of the back.</summary>
    private static void Bends(Stance s, float low, float rest, float weighs, float bounce, float time)
    {
        Vector3 left = s.At("foot.L"), right = s.At("foot.R"); if (low > .01f || rest > 0) s.Hips(new(0, -Drop * low, -.05f * low)).Leg(true, left, new(.40f, 0, 1), new(.25f, 0, 1)).Leg(false, right, new(-.40f, 0, 1), new(-.25f, 0, 1)); else s.Hips(new(0, bounce * .35f, 0));
        s.Bend("spine", 0, .05f * weighs - .10f * rest, .05f * weighs).Bend("chest", 0, .03f * weighs + .03f * rest * MathF.Sin(time * 3.4f), .04f * weighs).Bend("neck", 0, -.05f * weighs, .05f * weighs);
        if (rest > 0) s.Part(rest, b => b.Arm(false, new(-.075f, .915f, -.120f), new(.55f, -.60f, -.10f), new(0, 0, 1), .15f, new(-1, -.2f, -.6f)).Arm(true, new(.05f, 1.33f, .175f), new(-.75f, .55f, .10f), new(-.1f, -.2f, -1), .30f, new(1, -.6f, .3f)));
        else if (weighs > 0) s.Arm(true, new(.27f, .86f + bounce, .05f), new(.40f, -.85f, .20f), new(-.4f, -.3f, -.6f), .25f);
    }

    /// <summary>beach:chat, beach:pole, and beach:shed, where he puts it down.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        string what = words.Length > 1 ? words[1] : "chat"; var at = what == "shed" ? On(new(-11.7f, -27.0f)) : what == "chat" ? On(new(-13.6f, -28.6f)) : On(new(-1.0f, -27.4f)); var to = (what == "shed" ? On(new(-14.6f, -30.6f)) : what == "pole" ? Way.At(9) : On(One)) - at; if (what == "shed") { var n = Of(w); n.Known = true; n.Here = true; n.S = n.Before = Way.Long - 3.2f; } return (at, Math.Atan2(-to.X, -to.Z));
    }
}

/// <summary>
/// The street of Yunomori before noon. Isaku sweeps what fell in the night off the way, a few strokes and then a hand's breadth further, stands up in between because his back wants it, and leans on the broom when somebody comes.
/// Koyuki runs to the man of snow and back to him.
/// </summary>
internal static class Shovelled
{
    private static Vector3 On(Vector2 p) => Pass.BathYard.Stand(p.X, p.Y);
    private static readonly Track Way = new(On, new(6.6f, -3.9f), new(8, -4.4f), new(15, -8.6f), new(19.5f, -11.0f)); private static readonly Vector2 Man = new(11.5f, -5.6f);
    private sealed class Now { public bool Known, Here, On_ = true; public float S = 4.5f, Before = 4.5f, Beat, BeatBefore, Stops, StopsBefore; public Kid Child = new(); public int Ticks, Near; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);

    /// <summary>When Koyuki plays he keeps off her battlefield.</summary>
    private static float Begins(ProjectGame w) => Relief.Of(w) is Relief.Mood.Freed or Relief.Mood.Killed ? 10.4f : 0;
    public static void Tick(ProjectGame w)
    {
        var n = Of(w); var his = Way.At(n.S); float far = Far(w.Hunter.Feet, his); if (!n.Known || far > 100 || Lane.Staged && w.Tick < 5) { n.Known = true; bool was = n.Here; n.Here = Lane.Free(w) && w.Hour is > 7.8f and < 13.6f; if (n.Here && !was) { n.Child.At = n.Child.Before = On(Man); n.S = n.Before = MathF.Max(n.S, Begins(w) + .6f); } }
        if (!n.Here || far > 125) return; n.Ticks++; (n.Before, n.BeatBefore, n.StopsBefore) = (n.S, n.Beat, n.Stops); n.Near = far < 4.2f ? 90 : Math.Max(0, n.Near - 1);
        // He finishes the stroke, and only then stands and looks.
        float part = n.Beat - MathF.Floor(n.Beat); if (n.Near == 0 || part > .02f) { n.Beat += .42f / 60; if (n.Near > 0 && n.Beat - MathF.Floor(n.Beat) < part) n.Beat = MathF.Floor(n.Beat); else { float now = n.Beat - MathF.Floor(n.Beat); if (now > .56f) { n.S += (n.On_ ? 1 : -1) * .34f * .42f / 60; if (n.S > Way.Long) n.On_ = false; else if (n.S < Begins(w)) n.On_ = true; } } }
        n.Stops += Math.Clamp((n.Near > 0 && part <= .02f ? 1 : 0) - n.Stops, -.03f, .03f);
        // To the man of snow, to him, a round further up the street, and back.
        int round = n.Ticks / 420 % 3; bool fears = Relief.Fears(w); var goal = fears ? his - Scale(Way.Ahead(n.S, n.On_), .75f) : round switch { 0 => On(Man), 1 => his + Scale(Way.Ahead(n.S, n.On_), 1.5f) + Scale(Right(Way.Ahead(n.S, n.On_)), .8f), _ => Way.At(n.S + 6) }; n.Child.Tick(w.Hunter.Feet, his, goal, n.Ticks / 420 * 37, fears ? 7 : 2.8f);
    }

    public static IEnumerable<Action> Parts() => People.Ahead(("isaku", default, false), ("koyuki", default, false)).Concat(Relief.Parts());

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        Relief.Draw(canvas, w); var n = Of(w); if (!n.Here) return; bool fears = Relief.Fears(w); float s = float.Lerp(n.Before, n.S, canvas.Blend), stops = float.Lerp(n.StopsBefore, n.Stops, canvas.Blend); var feet = Way.At(s); if (!canvas.Sees(feet, 9, 120)) return; var ahead = Way.Ahead(s, n.On_);
        People.Draw(canvas, new("isaku/street", feet, stops > .5f ? fears ? Scale(Unit(Flat(canvas.Eye - feet)), -1) : Unit(Flat(canvas.Eye - feet)) : ahead, fears ? feet + ahead * .8f : stops > .3f ? canvas.Eye : null, Does: Work.Broom, Beat: float.Lerp(n.BeatBefore, n.Beat, canvas.Blend), Bow: (fears ? .20f : 0) + stops * .06f * (1 + MathF.Sin(MathF.Min(1, stops) * MathF.PI))));
        if (Relief.Of(w) is Relief.Mood.Freed or Relief.Mood.Killed) return; // She has something else to do then.
        var flat = canvas.Between(n.Child.Before, n.Child.At); float up = MathF.Max(0, Pass.BathYard.Stand(flat.X - Pass.BathYard.On(0, 0).X, flat.Z - Pass.BathYard.On(0, 0).Z).Y - flat.Y); n.Child.Draw(canvas, "koyuki/street", feet, up);
    }

    /// <summary>snowed:sweeps, and snowed:stops, where he has seen you.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words) { bool near = words.Length > 1 && words[1] == "stops"; var at = On(near ? new(13.2f, -9.0f) : new(15.6f, -10.4f)); var to = Way.At(4.5f) - at; return (at, Math.Atan2(-to.X, -to.Z)); }
}
