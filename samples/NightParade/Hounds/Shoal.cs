using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The trout in the stream of the first valley. Each stands behind its own stone with the nose against the current, and what goes through the water drives it under the bank.
/// So a fish that stands quietly says that nobody has walked there. It sees nearly all around, only not straight behind its tail. Whoever knows that can take it with bare hands.
/// Nothing of this is ever said.
/// </summary>
internal sealed class Shoal
{
    private static readonly ConditionalWeakTable<ProjectGame, Shoal> Games = [];
    public static Shoal Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    internal enum Does { Stands, Darts, Hides, Taken }
    internal sealed class Trout(int own, float x, float side, float size)
    {
        public readonly int Own = own; public readonly float X = x, Side = side, Size = size;
        public Vector3 At, Before, Ahead = new(1, 0, 0), AheadBefore = new(1, 0, 0), Speed, Hole, Home; public float Beat, BeatBefore, Force = .3f, Bend, Fear, Roll, RollBefore; public Does Now; public int Since, Rises = -1; public bool Placed;
        public void Do(Does now) => (Now, Since) = (now, 0);
    }

    /// <summary>Where they stand: metres along the stream, across it, and how big each is. The old one lives under the fall.</summary>
    public readonly Trout[] All = [.. ((ValueTuple<float, float, float>[])
        [(44.6f, 1.2f, 1.75f), (43.2f, -1.3f, 1.05f), (42.4f, .3f, 1.2f), (37.5f, -.5f, 1), (33.6f, .7f, 1.15f), (29.3f, -.7f, .95f), (25.2f, .6f, 1.1f), (21.5f, -.3f, .85f),
         (13.4f, .4f, 1), (9.2f, -.6f, 1.1f), (6.1f, .9f, .9f), (-3.4f, .5f, 1.05f), (-7.6f, -.5f, 1.2f), (-11.2f, .4f, .9f), (-15.8f, -.3f, 1.1f), (-20.6f, .6f, 1), (-23.4f, -.5f, .85f), (-31.4f, .8f, 1.25f), (-34.8f, -.9f, 1), (-39, .2f, 1.1f), (-46.5f, -.4f, .95f)]
        ).Select((s, i) => new Trout(i, s.Item1, s.Item2, s.Item3))];

    /// <summary>The last thing that happened here, for tests.</summary>
    public string News = "";
    private bool _begun; private int _lifted = -1; private Trout? _held;
    /// <summary>The beast went up the stream between these two. No fish stands there in that night.</summary>
    private const float In = 2, Out = 19;
    private const float Tail = .82f, Forgets = 60 * 70;
    public static bool Mine(ProjectGame w) => w.Fact("trout") == "mine";

    // ---------------------------------------------------------------- the rules

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; var p = h.Feet; if (MathF.Abs(p.X) > 110 || MathF.Abs(p.Z - Valley.StreamZ) > 60) { _begun = Hushed = false; return; }
        _tick = w.Tick; if (!_begun) { _begun = true; foreach (var f in All) Begin(f, w); }
        if (_lifted >= 0 && ++_lifted > 70) _lifted = -1;
        float pace = Far(p, h.FeetBefore) * 60, dark = w.Hour is < 6 or > 18.2f ? .55f : 1; bool wades = Valley.Water(p.X, p.Z) <= .1f;
        var dog = w.Dog; bool swims = dog.Mood != Dogs.Away && Valley.Water(dog.Feet.X, dog.Feet.Z) <= .1f; float runs = Far(dog.Feet, dog.Before) * 60;
        Hushed = h.Crouched && w.Rival == null && w.Chapter == Chapter.Free && Valley.Water(p.X, p.Z) < 4 && All.Any(f => f.Now == Does.Stands && Far(f.At, p) < 8.5f);
        foreach (var f in All)
        {
            (f.Before, f.AheadBefore, f.BeatBefore, f.RollBefore) = (f.At, f.Ahead, f.Beat, f.Roll); f.Since++;
            if (f.Now == Does.Taken) { Taken(f, h); continue; }
            Feels(f, h, pace, wades, dark); if (swims && Far(dog.Feet, f.At) < 2.4f && runs > .3f) f.Fear += .12f;
            switch (f.Now)
            {
                case Does.Stands: Stands(w, f); break;
                case Does.Darts: Darts(f); break;
                case Does.Hides:
                    // It comes out again when nothing has moved for a while.
                    f.Speed = default; f.Force = Mix(f.Force, .12f, .05f); f.Beat += .7f / 60; if (f.Fear > .3f) f.Since = Math.Min(f.Since, 60 * 8);
                    if (f.Since > Forgets * (.6f + .5f * SeededNoise.At(f.Own, 3, 611))) { f.Do(Does.Stands); f.Fear = 0; } break;
            }
        }
    }

    /// <summary>A hunting dog knows what it means when its master bends down beside the water. It stays where it is.</summary>
    public bool Hushed { get; private set; }

    private void Begin(Trout f, ProjectGame w)
    {
        // Not inside a stone, but behind it.
        float x = f.X, side = f.Side * MathF.Min(1, (1.35f + Valley.Wide(x)) / 1.7f); foreach (var (at, r) in Valley.Rocks()) if (MathF.Abs(at.X - x) < r + .2f && MathF.Abs(at.Z - Valley.Stream(x) - side) < r + .15f) x = at.X - r - .28f;
        f.Home = Rest(x, side); float wide = 1.35f + Valley.Wide(x - 1.6f); f.Hole = Rest(x - 1.6f, side < 0 ? -wide : wide); f.Hole.Y = Ground.Height(f.Hole.X, f.Hole.Z) + .06f * f.Size;
        f.At = f.Before = f.Home; f.Ahead = f.AheadBefore = Up(x); f.Speed = default; f.Fear = 0; f.Roll = f.RollBefore = 0; f.Do(Does.Stands);
        bool night = w.Chapter != Chapter.Free, went = night && x is > In and < Out; if (went || f.Own == _held?.Own && Mine(w)) { f.At = f.Before = f.Hole; f.Do(Does.Hides); if (went) f.Since = -60 * 60 * 30; }
    }
    /// <summary>A hand under the skin of the water. Deeper down the ripples break it into pieces, and nobody would see it.</summary>
    private static Vector3 Rest(float x, float side) { float z = Valley.Stream(x) + side; return new(x, MathF.Max(Ground.Height(x, z) + .06f, Valley.Level(x) - .11f), z); }
    private static Vector3 Up(float x) => Unit(new(1, 0, Valley.Stream(x + .5f) - Valley.Stream(x - .5f)));

    /// <summary>What it sees in front and beside it, and what it feels through the water.</summary>
    private static void Feels(Trout f, Hunter h, float pace, bool wades, float dark)
    {
        var to = Flat(h.Feet - f.At); float far = Length(to); f.Fear = f.Fear < 0 ? MathF.Min(0, f.Fear + .0035f) : MathF.Max(0, f.Fear - .0035f); if (far > 9) return;
        bool behind = far > .01f && Dot(Unit(to), f.Ahead) < -Tail; float moves = Math.Clamp(pace / 1.6f, 0, 1.6f);
        float sight = behind ? 0 : (h.Crouched ? 2.6f : 5.2f) * dark; if (far < sight) f.Fear += .035f * moves * (1.15f - far / sight) + (far < .8f ? .004f : 0);
        float steps = (wades ? .5f : .2f) + h.Noise * (wades ? 5.5f : 2.6f); if (far < steps) f.Fear += .06f * h.Noise * (1.1f - far / steps);
        f.Fear = MathF.Min(f.Fear, 1.4f);
    }

    private void Stands(ProjectGame w, Trout f)
    {
        if (f.Fear >= 1) { Flees(w, f); return; }
        // It leaves its place only a hand wide, and more often when something is wrong. Now and then it takes a fly from the skin of the water.
        float t = (w.Tick % 1_000_000 + f.Own * 977) / 60f; var (s, _) = SinCos(t * .7f); var (q, _) = SinCos(t * .31f + f.Own); var up = Up(f.Home.X); var goal = f.Home + Scale(Right(up), .10f * s) + Scale(up, .13f * q - .35f * f.Fear);
        bool calm = f.Fear < .15f; if (calm && f.Rises < 0 && (w.Tick + f.Own * 311) % 1500 == 0 && SeededNoise.At(f.Own, (int)(w.Tick / 1500 % 10000), 612) < .55f) f.Rises = 0;
        if (f.Rises >= 0) { if (!calm || ++f.Rises > 130) f.Rises = -1; else { goal += Scale(up, .22f); if (f.Rises < 62) goal.Y = Valley.Level(f.Home.X) - .035f; if (f.Rises == 56) { w.Cue("splash", f.At, .07f); Ring(f.At, .10f); } } }
        f.Speed = Mix(f.Speed, Scale(goal - f.At, 1.5f), .05f); f.At += Scale(f.Speed, 1 / 60f);
        var nose = up + Scale(f.Speed, 1.6f); f.Bend = Mix(f.Bend, 0, .1f); f.Roll = Mix(f.Roll, 0, .02f); f.Ahead = Exact.Turn(f.Ahead, Unit(Flat(nose)), .03f);
        f.Force = Mix(f.Force, .30f + .5f * f.Fear, .06f); f.Beat += (1.5f + 2.6f * f.Fear + (f.Rises is >= 0 and < 60 ? 1.6f : 0)) / 60;
    }

    /// <summary>One stroke of the tail, and it is gone. Whoever stands beside it goes too.</summary>
    public void Flees(ProjectGame w, Trout f)
    {
        f.Fear = 1; f.Rises = -1; f.Do(Does.Darts); News = "a trout flees"; f.Speed = Scale(Unit(f.Hole - f.At), .4f); if (Far(f.At, w.Hunter.Feet) < 7) w.Cue("splash", f.At, .16f * f.Size); Ring(f.At, .22f);
        foreach (var o in All) if (o != f && o.Now == Does.Stands && Far(o.At, f.At) < 2.6f) o.Fear += .75f;
    }
    private static void Darts(Trout f)
    {
        // Out into the middle first, then round and under the bank.
        var way = f.Hole - f.At; float far = Length(way); if (far < .10f || f.Since > 150) { f.Do(Does.Hides); return; }
        var to = Unit(way); f.Speed = Mix(f.Speed, Scale(to, MathF.Min(3.4f, .5f + far * 3.2f)), .16f); f.At += Scale(f.Speed, 1 / 60f); float low = Ground.Height(f.At.X, f.At.Z) + .04f, high = Valley.Level(f.At.X) - .05f; f.At.Y = MathF.Min(MathF.Max(f.At.Y, low), high);
        var ahead = Exact.Turn(f.Ahead, Unit(Flat(to)), .24f); float turn = Dot(Right(f.Ahead), ahead); f.Bend = Mix(f.Bend, turn * 6, .3f); f.Ahead = ahead; f.Force = Mix(f.Force, 1, .3f); f.Beat += 7.5f / 60;
        // It lies over in the turn, and for a blink the whole flank is silver.
        f.Roll = Mix(f.Roll, f.Since < 16 ? (f.Own % 2 == 0 ? 1.15f : -1.15f) : 0, .2f);
    }

    /// <summary>Out of the water before your eyes, and into the wet cloth at the belt.</summary>
    private void Taken(Trout f, Hunter h)
    {
        if (_lifted < 0) return; float t = _lifted / 70f, up = Smooth(0, .35f, t), down = Smooth(.72f, 1, t); var before = h.Eyes + Scale(h.Ahead, .52f) + new Vector3(0, -.30f, 0);
        f.At = Mix(f.At, Mix(before, h.Feet + new Vector3(0, .75f, 0), down), .06f + .3f * up); f.Ahead = Exact.Turn(f.Ahead, Right(h.Ahead), .14f); f.Force = .9f; f.Beat += 5.5f / 60; f.Roll = Mix(f.Roll, .35f, .1f); f.Bend = 0;
    }
    private static float Smooth(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

    // ---------------------------------------------------------------- the hands

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; if (!n._begun && !Mine(w)) yield break;
        if (!Mine(w)) { if (n._begun && w.Rival == null) foreach (var f in n.All) if (f.Now == Does.Stands && Far(f.At, h.Feet) < 1.5f) yield return new("trout", f.At, "Reach into the water", g => Of(g).Grab(g, f)) { Reach = 2.3f }; yield break; }
        if (n._begun && n._lifted < 0 && h.Feet.X is > Valley.Sink + 6 and < Valley.Ledge - 1 && Valley.Water(h.Feet.X, h.Feet.Z) < .7f)
        {
            float x = h.Feet.X + h.Ahead.X * 1.1f, z = h.Feet.Z + h.Ahead.Z * 1.1f; if (Valley.Water(x, z) <= 0) yield return new("trout.free", new(x, Valley.Level(x), z), "Let it go", g => Of(g).Free(g, new(x, 0, z))) { Reach = 2.6f };
        }
        if (w.Dog.Mood is Dogs.Heel or Dogs.Sit) yield return new("trout.dog", w.Dog.Feet + new Vector3(0, .5f, 0), "Hold it out", g => { g.Facts["trout"] = ""; g.Dog.Feed(); g.Cue("cloth", g.Hunter.Eyes, .5f); Of(g).News = "the dog eats"; }) { Reach = 2.2f };
    }

    /// <summary>From behind and without haste it lies between two hands before it knows. From the front there are only two wet hands.</summary>
    private void Grab(ProjectGame w, Trout f)
    {
        var h = w.Hunter; var to = Flat(h.Feet - f.At); bool behind = Dot(Unit(to), f.Ahead) < -.45f; w.Cue("splash", f.At, .45f); Ring(f.At, .4f); w.Cue("cloth", h.Eyes, .4f);
        // The old one has been in many hands.
        if (!behind || f.Fear > .55f || !h.Crouched || f.Size > 1.5f && f.Fear > .12f) { Flees(w, f); News = "it slips away"; return; }
        w.Facts["trout"] = "mine"; w.Facts["trout.size"] = f.Size.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); f.Do(Does.Taken); _held = f; _lifted = 0; News = "a trout in the hand"; w.Tell(f.Size > 1.5f ? "As long as your forearm, and one eye is white." : "Cold, and all of it one muscle.", 220);
        foreach (var o in All) if (o != f && o.Now == Does.Stands && Far(o.At, f.At) < 6) Flees(w, o); News = "a trout in the hand";
    }

    /// <summary>It stays beside the hand for a moment, as if it had to remember how one swims.</summary>
    private void Free(ProjectGame w, Vector3 at)
    {
        var f = _held ?? All[3]; w.Facts["trout"] = ""; w.Facts["trout.freed"] = "1"; float side = Math.Clamp(at.Z - Valley.Stream(at.X), -.8f, .8f); f.Home = Rest(at.X, side); f.At = f.Before = f.Home with { Y = Valley.Level(at.X) - .06f }; f.Roll = f.RollBefore = .9f; f.Fear = -2.5f; f.Speed = default; f.Force = .1f; f.Do(Does.Stands); _held = null;
        w.Cue("splash", f.At, .2f); Ring(f.At, .25f); News = "it swims";
    }

    // ---------------------------------------------------------------- the picture

    private long _tick;
    private void Ring(Vector3 at, float big) => _rings[_next++ % _rings.Length] = (at with { Y = Valley.Level(at.X) }, _tick, big);
    private readonly (Vector3 At, long Tick, float Big)[] _rings = new (Vector3, long, float)[8]; private int _next;

    private long _stirred = -1; private Vector3 _leg, _paw; private float _strode, _trod;
    /// <summary>What goes through the stream leaves rings on it: a mouth from below, a tail, the hunter and the dog.</summary>
    public static void Stir(ProjectGame w, WaterRipples rings)
    {
        if (!Games.TryGetValue(w, out var n) || !n._begun || n._stirred == w.Tick) return; var p = w.Hunter.Feet; rings.Focus = new(p.X, p.Z); if (w.Tick < n._stirred) n._stirred = -1;
        foreach (var (at, tick, big) in n._rings) if (big > 0 && tick > n._stirred && w.Tick - tick < 30) rings.Splash(new(at.X, at.Z), .10f + big * .5f, .03f + big * .22f);
        n._stirred = w.Tick; Wade(rings, p, ref n._leg, ref n._strode, .5f, .24f, .10f); if (w.Dog.Mood != Dogs.Away) Wade(rings, w.Dog.Feet, ref n._paw, ref n._trod, .26f, .15f, .06f);
    }
    private static void Wade(WaterRipples rings, Vector3 at, ref Vector3 was, ref float gone, float step, float wide, float deep)
    {
        float went = Far(at, was); was = at; if (went > .5f || Valley.Water(at.X, at.Z) > 0) return; gone += went; if (gone < step) return; gone = 0; rings.Splash(new(at.X, at.Z), wide, deep);
    }

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (!Games.TryGetValue(w, out var n) || !n._begun) return; List<Instance> close = [], far = [];
        foreach (var f in n.All)
        {
            if (f.Now == Does.Taken && n._lifted < 0 || !canvas.Sees(f.At, .4f, 30)) continue; var at = canvas.Between(f.Before, f.At); var ahead = Vector3.Normalize(Vector3.Lerp(f.AheadBefore, f.Ahead, canvas.Blend)); float beat = float.Lerp(f.BeatBefore, f.Beat, canvas.Blend);
            (Vector3.Distance(at, canvas.Eye) < 7 ? close : far).Add(TroutBody.At(at, ahead, f.Roll, f.Size, beat, f.Force, f.Bend, f.Own));
        }
        TroutBody.Draw(canvas.Scene, close, far);
    }
}
