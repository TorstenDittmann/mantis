using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Blade;
using MantisProject.Hounds;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>What the wet woman does. She is away, washes her hair, holds out the child, goes under with a laugh, reads the prints, looks for the next one, lies round the stone, follows whoever refused, fights, and lies there when she can do no more.</summary>
internal enum Wets { Away, Washes, Offers, Under, Reads, Seeks, Coils, Follows, Circles, Lunges, Reels, Lies, Takes, Sits, Gone, Sweeps }

/// <summary>
/// A woman washes her hair at a rain pool beside the road, and asks whoever comes by to hold her child. Toriyama Sekien drew the Nure-onna in 1776: wet hair, and the body of a snake. On the coast of Iwami
/// one tells that the child grows heavier until it is a stone that cannot be put down, and of a man who wore gloves and threw both away together.
/// Her eyes are full of hair. She hunts by <see cref="Prints"/>, with her tongue, and goes exactly the way that one has gone. Whoever knows that can write her way: onto stone, back into their own prints, or in a
/// circle, until she crosses herself and lies in a knot. Whoever puts the child down at once has her round them instead, with open eyes.
/// Facts: wet is "bound", "killed" or "fed" at the end. wet.guards is "lost" when one has left the arm guards round the stone. wet.nights counts how often one woke at the pool.
/// </summary>
internal sealed class WetWoman(ProjectGame w) : Foe(8)
{
    private static readonly ConditionalWeakTable<ProjectGame, WetWoman> Games = [];
    public static WetWoman Of(ProjectGame w) => Games.GetValue(w, g => new(g));
    internal static void Forget(ProjectGame w) { Games.Remove(w); if (w.Hunter is { } h) (h.Load, h.Cradles) = (0, false); }

    // ---------------------------------------------------------------- the place

    /// <summary>How high the pool stands, and the middle of it. It is a hollow that the land has by itself.</summary>
    public const float Level = 2.75f; public static readonly Vector3 Pool = new(-1254, Level, 620), Middle = new(-1246, 0, 603);
    /// <summary>How deep the water is at a point, 0 beside the pool.</summary>
    public static float Depth(Vector3 p) => MathF.Abs(p.X - Pool.X) > 24 || MathF.Abs(p.Z - Pool.Z) > 17 ? 0 : MathF.Max(0, Level - Ground.Height(p.X, p.Z));
    /// <summary>Where she stands, a step from the shore in the water, and where the road is before her.</summary>
    public static Vector3 Bath => _bath.Value; private static readonly Lazy<Vector3> _bath = new(() => { var p = new Vector3(-1251, 0, 601); while (Level - Ground.Height(p.X, p.Z) < .10f && p.Z < 620) p.Z += .1f; return Ground.On(p); });
    public static readonly Vector3 Before_ = new(-1250.4f, 0, 599);
    /// <summary>Flat stones that take no print: where, how large, and how high.</summary>
    public static readonly (float X, float Z, float R, float High)[] Slabs =
    [
        (-1240.6f, 594.2f, .95f, .24f), (-1238.4f, 592.6f, .75f, .20f), (-1236.3f, 591.3f, .85f, .26f), (-1234.0f, 590.6f, .70f, .20f), (-1231.6f, 588.9f, 1.05f, .30f), (-1229.6f, 587.0f, .70f, .22f),
        (-1262.4f, 593.0f, .90f, .24f), (-1264.6f, 591.4f, .75f, .20f), (-1266.4f, 589.4f, .95f, .28f), (-1268.6f, 588.2f, .70f, .22f), (-1231.0f, 604.4f, .85f, .24f), (-1229.2f, 606.2f, .95f, .28f), (-1227.2f, 607.8f, .75f, .22f)
    ];
    public static bool Tended(Vector3 p) { foreach (var s in Slabs) if (Far(p, new(s.X, 0, s.Z)) < s.R + 1.5f) return true; foreach (var o in Others) if (Far(p, o) < .75f) return true; return Depth(p) > .05f || Far(p, Bath) < 4.4f || Ground.SegmentFar(p, Bath, Before_) < 2.4f; }
    /// <summary>Others have stood here before: where their stones went into the earth.</summary>
    public static readonly Vector3[] Others = [new(-1259.6f, 0, 604.6f), new(-1264.2f, 0, 603.0f), new(-1267.4f, 0, 605.8f), new(-1271.0f, 0, 603.6f), new(-1262.4f, 0, 607.2f), new(-1242.6f, 0, 603.4f), new(-1275.4f, 0, 602.4f)];
    /// <summary>No trees round the pool and where one walks in circles.</summary>
    public static bool Opens(Vector3 p) => Far(p, new(-1246, 0, 606)) < 27;
    public static void Solids(Plan plan) { foreach (var s in Slabs) plan.Box(Ground.On(new(s.X, 0, s.Z), -.4f), new(s.R * 1.7f, .4f + s.High, s.R * 1.5f), s.X, new(1, 1, 1, 0)); }

    // ---------------------------------------------------------------- the rain

    private float _falls, _soft;
    /// <summary>The rain that comes with her and the ground that stays soft for a while after it, at a point, from 0 to 1.</summary>
    public static (float Falls, float Soft) Rain(ProjectGame w, Vector3 at)
    {
        if (!Games.TryGetValue(w, out var n) || n._soft <= 0) return default; float near = Easing.Smooth(Math.Clamp((190 - Far(at, Middle)) / 70, 0, 1)); return (Easing.Smooth(n._falls) * near, Easing.Smooth(MathF.Min(1, n._soft * 1.6f)) * near);
    }

    // ---------------------------------------------------------------- her body

    /// <summary>Points along her from the head to the end of the tail, a quarter of a metre from one to the next.</summary>
    public const int Points = 40; public const float Gap = .25f, Long = (Points - 1) * Gap;
    public readonly Vector3[] Line = new Vector3[Points], LineBefore = new Vector3[Points];
    /// <summary>How high she carries her head, how far she is under water or grass, and how far her hair hangs before her eyes.</summary>
    public float High = 1.45f, HighBefore = 1.45f, Sunk, SunkBefore, Veil = 1, VeilBefore = 1;
    /// <summary>How far the tongue is out, and how far she holds the child toward one.</summary>
    public float Tongue, TongueBefore, Holds, HoldsBefore;
    public Vector3 AheadBefore = new(0, 0, 1);
    private readonly List<Vector3> _way = [];

    public Wets Mood { get; private set; } public int Ticks { get; private set; } public int Age { get; private set; }
    private void Go(Wets mood) => (Mood, Ticks) = (mood, 0);

    public override Vector3 Ink => new(.06f, .36f, .38f); public override Vector3? Lurks => Mood is Wets.Washes or Wets.Offers ? Feet : null;
    public override bool Here => Mood is not (Wets.Away or Wets.Gone or Wets.Sits) && Sunk < .9f;
    public override bool Hostile => Mood is Wets.Circles or Wets.Lunges or Wets.Sweeps or Wets.Reels || Mood is Wets.Reads or Wets.Seeks or Wets.Coils;
    public override bool Open => Mood is Wets.Reels or Wets.Coils || Mood == Wets.Lunges && Ticks > Darts + 6 || Unguarded > 0;
    public override bool Treads => false; public override Vector3 Head => Body[0].A; public override Vector3 Heart => Body[1].A; public override bool Reachable => Mood is Wets.Circles or Wets.Reels or Wets.Coils or Wets.Seeks;
    public override string ToString() => $"{Mood} {Ticks} load {w.Hunter.Load:F2} print {_at} health {Health:F0} ring {_ring:F1}";

    /// <summary>She lies down along a way that begins at her head and goes back in long bends.</summary>
    private void Lay(Vector3 head, Vector3 back)
    {
        _way.Clear(); var side = Right(back); for (float s = Long + 1; s >= 0; s -= .1f) _way.Add(Flat(head) + Scale(back, s * .72f) + Scale(side, 1.1f * SinCos(s * 1.05f).Sin * MathF.Min(1, s))); Feet = Ground.On(head); Shape(); Array.Copy(Line, LineBefore, Points); Array.Copy(Body, Before, Body.Length);
    }
    /// <summary>Everything behind the head goes where the head has been.</summary>
    private void Shape()
    {
        int i = _way.Count - 1; var last = _way[i]; float left = 0; _hides = Math.Clamp(_hides + (Mood is Wets.Washes or Wets.Offers ? 1 : -.012f), 0, 1); Line[0] = Floats(last);
        for (int k = 1; k < Points; k++)
        {
            left += Gap; while (i > 0) { float step = Far(last, _way[i - 1]); if (step > left) break; left -= step; last = _way[--i]; } if (i > 0 && left > 0) { last = Mix(last, _way[i - 1], left / MathF.Max(1e-4f, Far(last, _way[i - 1]))); left = 0; } Line[k] = Floats(last, Hides(k));
        }
        if (_way.Count > 1500) _way.RemoveRange(0, 700);
        // The first metre rises. What one can hit: her head, her breast, and six pieces of what lies on the ground.
        Vector3 Up(int k) => Line[k] + new Vector3(0, MathF.Max(0, (High - .2f) * (1 - k * Gap / 1.1f)) + .18f, 0); var face = Up(0) + Scale(Ahead, .10f + .25f * MathF.Max(0, 1 - High)); Body[0] = new(face, face + new Vector3(0, .12f, 0), .17f); Body[1] = new(Up(1) - new Vector3(0, .15f, 0), Up(2), .20f);
        for (int b = 0; b < 6; b++) { int a = 4 + b * 6; Body[2 + b] = new(Line[a] + new Vector3(0, .14f, 0), Line[Math.Min(Points - 1, a + 6)] + new Vector3(0, .12f, 0), MathF.Max(.10f, .25f - .024f * b)); }
    }
    /// <summary>While she asks, nobody sees from the road what she is: all that comes behind the first hand's breadth lies under water. Only the tip of the tail, metres away, now and then comes up and turns.</summary>
    private float _hides; private float Hides(int k) { if (_hides <= 0) return 0; int tip = Points - 1 - k; float wave = MathF.Max(0, SinCos(Age * .011f).Sin - .55f) * 2.2f; return _hides * (tip < 5 ? .85f * (1 - wave * (1 - tip / 5f)) : .85f * MathF.Min(1, k / 3f)); }
    private static Vector3 Floats(Vector3 p, float deep = 0) { float land = Ground.Height(p.X, p.Z); return new(p.X, MathF.Max(land - deep * .6f, Depth(p) > 0 ? Level - .12f - deep : land), p.Z); }
    /// <summary>One tick of her head toward a point. Returns how far it still is.</summary>
    private float Slides(Vector3 to, float fast, float bends = .09f)
    {
        var way = Flat(to - Feet); float far = Length(way); if (far < .02f) return far; Ahead = Turn(Ahead, Unit(way), bends * (far < 1 ? 2 : 1)); float go = MathF.Min(far, fast / 60); var on = far < .5f ? Unit(way) : Ahead; Feet = Ground.Walk(Feet, Scale(on, go), .18f); _way.Add(Flat(Feet)); return Far(Feet, to);
    }

    // ---------------------------------------------------------------- the child

    /// <summary>Whether one has it in the arms, how many steps already, and where it lies when it was put down.</summary>
    public bool Carried { get; private set; } public float Walked { get; private set; } public Vector3? Lies_ { get; private set; } public bool Stone => Walked > 44; public bool Chipped { get; private set; }
    /// <summary>In how many steps it is a stone. Before the first of the two one can still put it down like a child.</summary>
    public int Had { get; private set; }
    public const int Light = 18, Heavy = 80;
    /// <summary>How far the arms are out of the wet sleeves.</summary>
    public int Pulls { get; private set; } public const int Out = 150; private bool _pulls;
    public static float Weighs(float steps) => .04f + .96f * Easing.Smooth(Math.Clamp((steps - Light) / (Heavy - Light), 0, 1));

    private void Carry()
    {
        var h = w.Hunter; h.Load = Carried ? Weighs(Walked) : 0; h.Cradles = Carried; if (!Carried) { Had = 0; return; } Had++; float went = Far(h.Feet, h.FeetBefore); int was = (int)Walked; if (went < 1) Walked += went / Prints.Stride; int now = (int)Walked;
        if (was < 24 && now >= 24) { w.Tell("He is heavier than he was.", 200); w.Cue("cloth-breathes", h.Eyes - new Vector3(0, .3f, 0), 1); } if (was < 46 && now >= 46) w.Tell("He does not cry. He is cold.", 200); if (was < Heavy - 8 && now >= Heavy - 8) { w.Tell("It is a stone. The wet sleeves do not let go of your arms.", 280); w.Cue("stone-low", h.Feet, .6f); }
        if (_pulls && went < .012f) { if (++Pulls % 30 == 1) w.Cue("cloth", h.Eyes, .7f); if (Pulls >= Out) Drop(); } else if (_pulls) { _pulls = false; Pulls = 0; }
        if (Far(h.Feet, Middle) > 175) Drop();
    }
    private void Drop()
    {
        var h = w.Hunter; bool stone = Walked > Light; var at = Ground.On(h.Feet + Scale(h.Ahead, .55f)); Lies_ = at; (Carried, Pulls, _pulls, h.Load, h.Cradles) = (false, 0, false, 0, false);
        if (stone) { w.Facts["wet.guards"] = "lost"; w.Cue("slam", at, .8f); w.Tell("The stone goes into the earth, and your arm guards with it.", 240); if (Prints.Soft(w, at) > .05f) Prints.Of(w).Leave(h, Mark.Scuff, at, h.Ahead, false, 1); } else w.Cue("cloth", at, .5f);
    }

    // ---------------------------------------------------------------- what happens

    private long _at; private int _rest, _takes, _said, _tastes; private bool _ends; private Vector3 _start; private float _ring = 4.6f, _angle, _turns = 1; private Vector3 _middle, _aim; private bool _hit, _rage; private int _next;
    private static string End(ProjectGame w) => w.Fact("wet");
    /// <summary>How far the eyes are closed.</summary>
    public static float Lid(ProjectGame w, float blend) => Games.TryGetValue(w, out var n) ? Mix(n._lidBefore, n._lid, blend) : 0; private float _lid, _lidBefore;
    /// <summary>The knot, when she lies in one, and when she went into it.</summary>
    public Vector3? Knot { get; private set; }

    public static void Step(ProjectGame w) => Of(w).Lives();
    private void Lives()
    {
        var h = w.Hunter; float far = Far(h.Feet, Middle); (HighBefore, SunkBefore, VeilBefore, TongueBefore, HoldsBefore, AheadBefore, _lidBefore) = (High, Sunk, Veil, Tongue, Holds, Ahead, _lid); Array.Copy(Line, LineBefore, Points); Array.Copy(Body, Before, Body.Length); Ticks++; Age++; if (_rest > 0) _rest--;
        if (Depth(h.Feet) is > .02f and var deep) h.Wade(deep);
        bool rains = Mood is not (Wets.Away or Wets.Gone) && !_ends; _falls = Math.Clamp(_falls + (rains ? 1 : -1) / 480f, 0, 1); _soft = Math.Clamp(_soft + (_falls > .05f ? 1 / 300f : -1 / 5400f), 0, 1);
        if (Mood == Wets.Away) { Comes(h, far); return; } if (Mood == Wets.Takes) { Brings(h); return; } _lid = MathF.Max(0, _lid - 1 / 110f);
        if (Mood is Wets.Gone) { if (_ends) Sunk = MathF.Min(1, Sunk + 1 / 200f); if (far > 220 || End(w) == "" && _rest == 0) Leaves(); return; }
        if (_staged != "") { string how = _staged; _staged = ""; Poses(how, h); }
        Carry(); bool listed = w.Foes.Contains(this), wants = Hostile || Mood is Wets.Washes or Wets.Offers or Wets.Follows or Wets.Lies; if (wants && !listed) w.Foes.Add(this); else if (!wants && listed) w.Foes.Remove(this);
        float high = 1.45f, sunk = 0, veil = 1, tongue = 0, holds = 0;
        switch (Mood)
        {
            case Wets.Sits: high = 1.05f; if (far > 200) Leaves(); break;
            case Wets.Washes:
                high = 1.25f; Ahead = Turn(Ahead, Unit(Flat(Pool - Feet)), .04f); if (Ticks % 220 == 40) w.Cue("wade", Feet, .25f); if (far > 200) { Leaves(); return; }
                _takes = Far(h.Feet, Feet) < 7.5f ? _takes + 1 : 0; if (_takes > 40) { Go(Wets.Offers); w.Cue("wade", Feet, .6f); w.Speak("“Hold him for a moment. My hands are wet.”", 200); w.Facts["wet.met"] = "1"; } break;
            case Wets.Offers:
                Ahead = Turn(Ahead, Unit(Flat(h.Feet - Feet)), .05f); holds = Ticks > 40 ? 1 : 0; float off = Far(h.Feet, Feet); if (off > 13 || Ticks > 60 * 40) { w.Speak("“Everybody is in a hurry,” she says.", 200); (_at, _start) = (Newest(h), Feet); Go(Wets.Follows); } break;
            case Wets.Follows:
                // She comes behind whoever would not help, no faster than the rain, and stops where it stops.
                high = .55f; if (Follow(h, 1.9f) == false && Ticks % 240 == 0) _at = Newest(h) - 6; if (Far(h.Feet, Feet) < 2.6f && far < 120) { Go(Wets.Offers); w.Speak("“Only for a moment.”", 140); Ticks = 1; } if (far > 130 || Ticks > 60 * 110) Under(); break;
            case Wets.Under:
                sunk = 1; high = .3f; if (Ticks < 60) Slides(Pool, 2.2f, .06f); if (Ticks == 2) w.Cue("water", Feet, .7f);
                if (Carried && Ticks > _wait && (Walked > 40 || Far(h.Feet, Bath) > 45 || Ticks > 60 * 50) && Prints.Of(w).Next(h, _at, Feet, 999) is { } first) { if (_wait > 0) _start = first.At; Lay(_start, Unit(Flat(Pool - _start) + new Vector3(.01f, 0, 0))); Sunk = SunkBefore = 1; Go(Wets.Reads); w.Cue("wade", Feet, 1); w.Cue("hiss", Feet, .8f); if (_said++ == 0) w.Tell("Behind you something comes out of the water. It does not hurry.", 260); }
                else if (!Carried && Lies_ == null && Ticks > 400) { _rest = 60 * 60; Go(Wets.Gone); }
                else if (!Carried && Lies_ != null && Ticks > MathF.Max(_wait, 300)) { Lay(_start, Unit(Flat(Pool - _start) + new Vector3(.01f, 0, 0))); Go(Wets.Reads); } break;
            case Wets.Reads: Reads(h, far, ref high, ref tongue); break;
            case Wets.Seeks: Seeks(h, ref high, ref tongue); break;
            case Wets.Coils:
                // She lies round the stone and dries it with her hair.
                high = .7f; float a = Ticks * .02f; if (Ticks < 420) { var (s, c) = SinCos(a); Slides(Lies_!.Value + new Vector3(s * 1.05f, 0, c * 1.05f), 2.0f, .2f); } if (Ticks % 200 == 20) w.Cue("breath", Feet, .6f); if (_home && Ticks > 200) Ends("fed"); else if (Ticks > 60 * 16) { Lies_ = null; Under(); } break;
            case Wets.Circles or Wets.Lunges or Wets.Sweeps or Wets.Reels: Fights(h, ref high, ref veil); break;
            case Wets.Lies:
                high = Mix(High, .25f, .1f); if (Knot != null && Ticks < 110) { var (s, c) = SinCos(Ticks * .21f); Ahead = Turn(Ahead, new(s, 0, c), .1f); if (Ticks % 26 == 4) w.Cue("wet-drag", Feet, .7f); }
                if (Ticks > 60 * 55) { Knot = null; Health = MathF.Max(Health, 30); Under(); } break;
        }
        High = Mix(High, high, .07f); Sunk += Math.Clamp(sunk - Sunk, -.022f, .022f); Veil = Mix(Veil, veil, Mood == Wets.Lunges ? .22f : .08f); Tongue = Mix(Tongue, tongue, .2f); Holds = Mix(Holds, holds, .07f); if (Mood is not (Wets.Gone or Wets.Away)) Shape();
        if (Mood is Wets.Washes or Wets.Offers or Wets.Coils or Wets.Lies or Wets.Follows && Cut(h)) Hit(h);
    }

    private long Newest(Hunter h) { var all = Prints.Of(w).All; for (int i = all.Count - 1; i >= 0; i--) if (all[i].Who == h) return all[i].Number; return 0; }
    private void Under() { _start = Bath; Go(Wets.Under); }
    private void Leaves() { w.Foes.Remove(this); if (w.Hunter is { } h) (h.Load, h.Cradles) = (0, false); (Carried, Walked, Lies_, Chipped, Knot, _ends, _said, _takes, Pulls, _pulls, _rage, _home, _wait, _tastes) = (false, 0, null, false, null, false, 0, 0, 0, false, false, false, 0, 0); Health = 90; (Sunk, SunkBefore, High, Holds, Veil) = (0, 0, 1.25f, 0, 1); Go(Wets.Away); }
    /// <summary>It begins to rain when somebody comes down the road, and she is there before one can see the pool.</summary>
    private void Comes(Hunter h, float far)
    {
        string end = End(w); if (_begins > 0) _begins--; if (w.Chapter != Chapter.Free || w.Running != null || w.Rival != null || _rest > 0 || far > 130 || far < 40 && _begins <= 0 || end is "bound" or "killed" || h.Deck != null) return;
        Leaves(); Lay(Bath, Unit(Flat(Pool - Bath) + new Vector3(.3f, 0, 0))); Ahead = AheadBefore = Unit(Flat(Pool - Bath)); Go(end == "fed" ? Wets.Sits : Wets.Washes);
    }
    private int _begins; internal void Begins() { Leaves(); _begins = 5; _rest = 0; _falls = _soft = 1; }

    /// <summary>One tick along the prints of the hunter. False when there is none that she can still read.</summary>
    private bool Follow(Hunter h, float fast)
    {
        if (Prints.Of(w).Next(h, _at, Feet, _tastes == 0 || Mood == Wets.Follows ? 12 : 2.7f) is not { } next) return false; float left = Slides(next.At, fast * (next.Deep > .6f ? 1.08f : 1), .14f);
        if (left < .34f) { _at = next.Number; if (++_tastes % 4 == 0) w.Cue("lick", Feet, .45f); } return true;
    }
    private const float Hunts = 2.65f;
    private void Reads(Hunter h, float far, ref float high, ref float tongue)
    {
        high = .42f; tongue = .55f + .45f * SinCos(Age * .23f).Sin; if (Caught(h)) return; if (Lies_ is { } stone && Far(Feet, stone) < 1.9f) { Go(Wets.Coils); w.Cue("breath", stone, 1); return; }
        if (Crosses() is { } knot) { Knot = knot; Go(Wets.Lies); w.Cue("cloth", knot, 1); w.Cue("hiss", knot, 1); if (Carried) w.Tell("She has crossed herself, and the more she pulls, the tighter it gets.", 260); return; }
        if (!Follow(h, Hunts)) Go(Wets.Seeks); else if (Ticks % 150 == 30) w.Cue("hiss", Feet, .5f);
    }
    /// <summary>The trail has ended. She holds still, then turns her head from side to side, and hears only what is very near and moves.</summary>
    private void Seeks(Hunter h, ref float high, ref float tongue)
    {
        high = .95f; tongue = .8f; if (Ticks == 1) (_aim, _heading) = (Feet, Ahead); if (Caught(h)) return; if (Ticks > 50) { var (s, c) = SinCos(Ticks * .021); Slides(_aim + Scale(Right(_heading), s * 1.6f) + Scale(_heading, 1.2f - 1.2f * c), 1.1f, .05f); }
        // A print that was made while she looked counts as well, if it is near enough to her tongue.
        if (Ticks % 12 == 0 && Prints.Of(w).Freshest(Feet, 2.7f, h) is { } fresh && fresh.Number > _at) { _at = fresh.Number - 1; Go(Wets.Reads); return; }
        if (Ticks % 120 == 60) w.Cue("hiss", Feet, .4f); if (Lies_ is { } stone && Ticks > 160 && Slides(stone, 2.0f) < 1.8f) { Go(Wets.Coils); return; }
        if (Ticks > 60 * 14) { if (Lies_ == null && !Carried) { _rest = 60 * 90; Under(); return; } _wait = 60 * 16; Go(Wets.Under); Ticks = 60; if (_said++ < 3) w.Tell("She has lost you.", 160); }
    }
    private int _wait; private Vector3 _heading;

    /// <summary>Where her head comes over her own body, more than two and a half metres behind it. The body lies where the prints were.</summary>
    private Vector3? Crosses() { for (int k = 11; k < Points; k++) if (Far(Line[k], Feet) < .34f) return Line[k]; return null; }
    /// <summary>She has whoever stands in her way, moves beside her or bumps into her. Whoever holds still an arm's length away has never been there.</summary>
    private bool Caught(Hunter h)
    {
        if (_home) return false; float near = Far(h.Feet, Feet); bool moves = Far(h.Feet, h.FeetBefore) > .008f; if (near > (moves ? 1.7f : .75f) || h.Act == Act.Down) return false;
        if (!Carried) { w.Cue("hiss", Feet, 1); Fight(h); return true; }
        Go(Wets.Takes); w.Foes.Remove(this); w.Hush(); w.Cue("hiss", h.Eyes, 1.2f); return true;
    }
    /// <summary>She does not kill with it either. One wakes at the pool, and it is dry.</summary>
    private void Brings(Hunter h)
    {
        _lid = MathF.Min(1, _lid + 1 / 38f); h.Feet = h.FeetBefore; if (Ticks < 130) return; int nights = int.TryParse(w.Fact("wet.nights"), CultureInfo.InvariantCulture, out int n) ? n + 1 : 1; w.Facts["wet.nights"] = $"{nights}"; bool had = w.Fact("wet.guards") == ""; w.Facts["wet.guards"] = "lost";
        Leaves(); _lid = _lidBefore = 1; _rest = 60 * 240; _falls = 0; h.Place(Ground.On(Bath + new Vector3(1.4f, 0, -2.2f)), Pool - Bath); h.Health = MathF.Min(h.Health, 55); w.Hour = (w.Hour + 5) % 24; if (w.Dog.Mood == Dogs.Heel) w.Dog.Place(Ground.On(Bath + new Vector3(3.2f, 0, -3)), Dogs.Heel);
        w.Tell(had ? "You wake at the edge of the pool. The rain is over. Your arm guards are gone, and your arms are blue to the elbow." : "You wake at the edge of the pool. Everything is dry but you.", 360);
    }

    // ---------------------------------------------------------------- when the child was put down

    /// <summary>When her head comes, and when it is there.</summary>
    public const int Rears = 32, Darts = Rears + 13;
    /// <summary>The other thing she can do: she stands up high, her face stays shut, and the wet hair goes round. No blade turns hair. It passes over whoever is small. She does it once her head was turned away.</summary>
    public const int Swings = 50, Round_ = Swings + 12; private int _hair;
    private void Fight(Hunter h) { if (Health <= 0) Health = 90; (_middle, _ring, _next, _hit) = (h.Feet, 4.6f, 190, false); _hair = 0; var to = Flat(Feet - h.Feet); _angle = (float)Math.Atan2(to.X, to.Z); Go(Wets.Circles); w.Cue("hiss", Feet, 1.2f); }
    private void Fights(Hunter h, ref float high, ref float veil)
    {
        // She does not need the prints now. Her face one sees only when it comes.
        veil = Mood == Wets.Lunges && Ticks > Rears - 16 && Ticks < Darts + 12 ? 0 : 1; float pace = _rage ? 1.25f : 1; float near = Far(h.Feet, Feet); if (Far(h.Feet, Middle) > 90) { Under(); return; } if (h.Act == Act.Down) { high = .9f; return; }
        bool beside = Lies_ is { } child && !Chipped && Far(child, h.Feet) < 2.3f;
        if (Lies_ is { } hit && !Chipped && h.JustSwung && Far(hit, h.Feet) < 1.7f && Dot(h.Ahead, Unit(Flat(hit - h.Feet))) > .3f) { Chipped = _rage = true; w.Cue("stone", hit, 1.2f); w.Cue("scream", Head, 1); w.Tell("It rings. It was never a child.", 240); }
        switch (Mood)
        {
            case Wets.Circles:
                // Her head goes round, and the rest of her follows until the ring is shut. She never lays it over the child.
                high = .75f; var drift = Flat(h.Feet - _middle); _middle += Scale(drift, .022f); _ring = MathF.Max(beside ? 3.0f : 1.3f, _ring - .0058f * pace); _angle += _turns * 4.3f * pace / 60 / MathF.Max(1.2f, _ring); { var (s, c) = SinCos(_angle); Slides(_middle + new Vector3(s * _ring, 0, c * _ring), 5.4f * pace, .3f); }
                if (Ticks % 80 == 20) w.Cue("wet-drag", Feet, .8f); if (_ring < 1.55f && Far(h.Feet, _middle) < 1.3f) { Squeezes(h); return; }
                if (Ticks > _next && near is > 1.4f and < 6) { Go(_hair-- > 0 ? Wets.Sweeps : Wets.Lunges); _hit = false; w.Cue("hiss", Head, 1); } break;
            case Wets.Lunges:
                high = Ticks < Rears ? 1.55f : .95f; if (Ticks < Rears - 6) { Ahead = Turn(Ahead, Unit(Flat(h.Feet - Feet)), .16f); _aim = h.Feet; } if (Ticks == Rears) w.Cue("whoosh", Head, .9f);
                if (Ticks is >= Rears and < Darts) { var by = Unit(Flat(_aim - Feet)); if (Far(_aim, Feet) > .5f) { Ahead = by; Feet = Ground.Walk(Feet, Scale(by, .30f), .18f); } _way.Add(Flat(Feet)); } if (Ticks > Darts + 44) { if (!_hit) _hair = 1; Again(); } break;
            case Wets.Sweeps:
                high = Ticks < Swings ? 1.75f : 1.45f; var on = Flat(h.Feet - Feet); if (Ticks < Swings - 4) Ahead = Turn(Ahead, Unit(on + new Vector3(0, 0, .001f)), .14f); if (Ticks is > 6 and < Round_ && Length(on) > 1.35f) { Feet = Ground.Walk(Feet, Scale(Unit(on), Ticks < Swings - 8 ? .055f : .025f), .18f); _way.Add(Flat(Feet)); }
                if (Ticks == 12) w.Cue("wet-drag", Head, 1); if (Ticks == Swings) w.Cue("whoosh", Head, 1.2f); if (Ticks > Round_ + 26) Again(); break;
            case Wets.Reels: high = .35f; if (Ticks > 105) Again(); break;
        }
    }
    private void Again() { var to = Flat(Feet - w.Hunter.Feet); _angle = (float)Math.Atan2(to.X, to.Z); _middle = w.Hunter.Feet; _ring = 4.2f; _turns = -_turns; _next = _rage ? 110 : 165; Go(Wets.Circles); }
    private void Squeezes(Hunter h) { w.Cue("slam", h.Feet, 1); h.Throw(Unit(Flat(h.Feet - Feet)), .3f, 24); w.Once("The ring shuts. Cut it before it does.", 160); Again(); }

    public override void Tick() { }
    /// <summary>Ticks until the blow is there.</summary>
    public override int Soon => Mood == Wets.Lunges && !_hit && Ticks <= Rears + 4 ? Rears + 4 - Ticks : Mood == Wets.Sweeps && !_hit && Ticks <= Swings + 4 ? Swings + 4 - Ticks : -1;
    public override string NowComes => Mood == Wets.Sweeps ? "hair" : "serpent"; public override bool CanTurn => Mood != Wets.Sweeps;
    public override Lands? Marks => Mood == Wets.Sweeps && !_hit ? Blade.Lands.Fan(Feet with { Y = Depth(Feet) > 0 ? Level : -99 }, Ahead, 2.0f, .3f, Swings + 4 - Ticks, Swings, Tone.Water, 4) : null;
    public override void Touch()
    {
        var h = w.Hunter; if (Mood == Wets.Sweeps && !_hit && Ticks is >= Swings + 4 and < Swings + 9)
        {
            if (Far(Feet, h.Feet) > 2.0f || Dot(Ahead, Unit(Flat(h.Feet - Feet) + new Vector3(0, 0, .001f))) < .3f) return; _hit = true; if (h.Crouched) { _hair = 0; Go(Wets.Reels); w.Cue("wade", Feet, .9f); return; }
            if (h.Struck(16, Feet, false, "hair") == Answer.Hit) { w.Cue("wade", h.Feet, 1); w.Cue("flesh", h.Feet, .4f); } return;
        }
        if (Mood != Wets.Lunges || _hit || Ticks is < Rears or > Darts + 2 || Far(Body[0].A, h.Feet) > .95f) return; _hit = true; var answer = h.Struck(20, Feet, true, "serpent"); if (answer == Answer.Miss && h.Dodging) _hair = 2; if (answer == Answer.Parried) { _hair = 2; Go(Wets.Reels); w.Cue("scream", Head, .6f); } else if (answer == Answer.Hit) w.Cue("flesh", h.Feet, .8f);
    }
    public override bool Worries => true; public override bool Heeds => Soon > 6;
    public override void Startles(Vector3 at) { Go(Wets.Reels); Ticks = 52; w.Cue("hiss", Head, .8f); }
    private bool Cut(Hunter h) => h.JustSwung && !Carried && Far(h.Feet, Feet) < 2.6f && Dot(h.Ahead, Unit(Flat(Feet - h.Feet))) > .4f;
    private void Hit(Hunter h) { if (Mood == Wets.Lies) { Ends("killed"); return; } if (Mood != Wets.Coils) { w.Cue("scream", Head, .8f); Fight(h); } }
    public override Blade.Coat Wears(int part) => Blade.Coat.Hair; public override Blade.Drift? Drifts => Blade.Drift.Water; public override float Recoils => .8f;
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (Mood is Wets.Lies) { Ends("killed"); return force; } if (!Hostile) { Fight(w.Hunter); return 0; }
        float cost = force * (part <= 1 ? 1.2f : .7f) * (Mood == Wets.Coils ? 2.2f : Open ? 1.5f : 1); Hurt[part] += cost; Health -= cost; w.Cue("cut", at, .7f); if (Health <= 0) { Health = 0; Knot = null; Go(Wets.Lies); w.Cue("scream", Head, .9f); w.Tell("She lies in the rain and looks for the child with one hand.", 260); return cost; }
        if (Mood is Wets.Reads or Wets.Seeks or Wets.Coils) Fight(w.Hunter); else if (part >= 2 && Mood == Wets.Circles) { _ring = 4.8f; _turns = -_turns; w.Cue("hiss", at, .8f); w.Once("The ring opens.", 90); } return cost;
    }
    public override bool Bite() => Mood is Wets.Circles; public override void Gnaw() { Health = MathF.Max(1, Health - .04f); _ring = MathF.Min(4.6f, _ring + .01f); }

    // ---------------------------------------------------------------- the ends

    private void Ends(string how)
    {
        w.Facts["wet"] = how; if (how != "fed") { w.Facts["wet.ditch"] = string.Create(CultureInfo.InvariantCulture, $"{Feet.X:F1},{Feet.Z:F1}"); _lay = [.. Line]; } w.Foes.Remove(this); var h = w.Hunter; (Carried, h.Load, h.Cradles) = (false, 0, false); _ends = true; Lies_ = how == "fed" ? null : Lies_; Go(Wets.Gone); if (how != "killed") w.Charms++;
        if (how == "killed") { w.Cue("scream", Head, 1); w.Tell("The rain stops at once. What lies there is a ditch full of reeds, nine steps long.", 320); }
        else if (how == "bound") { w.Cue("cloth", Feet, 1); w.Tell("Tied with her own hair she becomes quiet, then green, then a ditch with reeds. It is only raining.", 320); }
        else { w.Cue("breath", Feet, .8f); w.Speak("“He is dry,” she says. “Nobody ever brought him back dry.”", 260); }
    }

    /// <summary>How far she has become a ditch with reeds, from 0 to 1.</summary>
    public float Ditch => End(w) is "bound" or "killed" ? Mood == Wets.Gone && _lay != null ? Math.Clamp(Ticks / 260f, 0, 1) : 1 : 0; private Vector3[]? _lay;
    /// <summary>She is still seen for a moment, while she sinks into the ground.</summary>
    public bool Ending => _ends && Mood == Wets.Gone && Sunk < .99f && End(w) != "";
    /// <summary>The bends in which she lay, also for whoever comes back in another year.</summary>
    public Vector3[] Left(ProjectGame w)
    {
        if (_lay != null) return _lay; var at = w.Fact("wet.ditch").Split(','); var from = at.Length == 2 && float.TryParse(at[0], CultureInfo.InvariantCulture, out float x) && float.TryParse(at[1], CultureInfo.InvariantCulture, out float z) ? new Vector3(x, 0, z) : new Vector3(-1258, 0, 604); return _lay = [.. Enumerable.Range(0, Points).Select(i => Ground.On(from + new Vector3(i * .19f, 0, .8f * SinCos(i * .27f).Sin)))];
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || w.Chapter != Chapter.Free) yield break; var h = w.Hunter; var before = h.Eyes + Scale(h.Sight, .75f);
        if (n.Mood == Wets.Offers && n.Holds > .5f) yield return new("wet.take", n.Feet + new Vector3(0, 1.15f, 0) + Scale(n.Ahead, .5f), "Take the child", _ => n.Give()) { Reach = 2.9f, Fights = true };
        if (n.Carried)
        {
            if (n.Mood == Wets.Lies && Far(h.Feet, n.Feet) < 3) yield return new("wet.back", n.Feet + new Vector3(0, .3f, 0), n.Stone ? "Lay the stone into her arms" : "Give the child back to her", _ => n.Ends("fed")) { Reach = 3, Fights = true };
            else if (n.Walked > 6 && Far(h.Feet, Bath) < 3.2f) yield return new("wet.shore", Bath + new Vector3(0, .1f, 0), "Lay him down where she stood", _ => n.Returns()) { Reach = 3.4f, Fights = true };
            else if (n.Walked <= Light) yield return new("wet.down", before, "Put the child down", _ => n.PutDown()) { Fights = true };
            else if (!n._pulls) yield return new("wet.sleeves", before, "Stand still and pull your arms out of the sleeves", _ => n._pulls = true) { Fights = true };
        }
        else if (n.Mood == Wets.Lies) { yield return new("wet.bind", (n.Knot ?? n.Feet) + new Vector3(0, .25f, 0), "Tie her with her own hair", _ => n.Ends("bound")) { Reach = 2.7f, Fights = true }; if (n.Lies_ is { } lies && !n.Chipped) yield return new("wet.child", lies + new Vector3(0, .15f, 0), "Take him up and lay him into her arms", _ => n.Ends("fed")) { Reach = 2.4f, Fights = true }; }
        else if (n.Hostile && n.Lies_ is { } down && !n.Chipped && n.Walked <= Light) yield return new("wet.again", down + new Vector3(0, .15f, 0), "Take the child up again", _ => n.Give()) { Reach = 2.2f, Fights = true };
    }
    private void Give()
    {
        var h = w.Hunter; bool again = Lies_ != null; (Carried, Lies_, Walked, _start, _at) = (true, null, again ? Light + 4 : 0, Bath, Newest(h)); _tastes = _wait = 0; w.Cue("cloth", h.Eyes, .8f); w.Cue("breath", Feet, .7f); if (again) w.Tell("At once she is gone. In your arms it is quiet.", 200); else w.Tell("He weighs nothing at all.", 180); Go(Wets.Under);
    }
    private void PutDown() { var h = w.Hunter; Drop(); w.Speak("“Not on the ground,” she says.", 150); if (Far(Feet, h.Feet) > 16 || Sunk > .5f) { Lay(Mix(Bath, h.Feet, Math.Clamp(1 - 7 / MathF.Max(7, Far(Bath, h.Feet)), 0, 1)), Unit(Flat(Bath - h.Feet))); Sunk = 1; } Fight(h); }
    private void Returns() { Drop(); w.Facts.Remove("wet.guards"); Lies_ = Ground.On(Bath + new Vector3(.2f, 0, -.5f)); _home = true; w.Tell("Here the sleeves let go of you. He lies in the shallow water, and something comes along the shore.", 300); if (Mood == Wets.Under) { Go(Wets.Seeks); Lay(Bath + new Vector3(-7, 0, 1), Unit(new(-1, 0, .4f))); } }
    private bool _home;

    // ---------------------------------------------------------------- the studio

    /// <summary>wetwoman:road, :waits right before her, :offers, :reads with the stone in the arms and her behind one, :knot, :ring, :fed, :bound, :killed.</summary>
    private static readonly string[] Says_ = ["“Hold him for a moment. My hands are wet.”", "“Everybody is in a hurry,” she says.", "“Only for a moment.”", "“Not on the ground,” she says.", "“He is dry,” she says. “Nobody ever brought him back dry.”"];
    /// <summary>Where her voice comes from, for the sound.</summary>
    public static Vector3? Mouth(ProjectGame w, string text) => Says_.Contains(text) ? Of(w).Head : null;
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string how = words.Length > 1 ? words[1] : "road"; if (how is "fed" or "bound" or "killed") w.Facts["wet"] = how; var n = Of(w); n.Begins(); n._staged = how; Vector3 at = how is "road" or "fed" ? new(-1222, 0, 597) : Bath + new Vector3(1.2f, 0, -4.6f), look = how == "road" ? new(-1260, 0, 600) : Bath; return (Ground.On(at), Math.Atan2(-(look.X - at.X), -(look.Z - at.Z)));
    }
    private string _staged = "";
    private void Poses(string how, Hunter h)
    {
        void Trail(Vector3 from, Vector3 to, float deep) { var way = Unit(Flat(to - from)); float all = Far(from, to); for (int i = 0; i * Prints.Stride < all; i++) Prints.Of(w).Leave(h, Mark.Sandal, Ground.On(from + Scale(way, i * Prints.Stride) + Scale(Right(way), i % 2 == 0 ? .11f : -.11f)), way, i % 2 == 0, deep); }
        switch (how)
        {
            case "offers": Go(Wets.Offers); Ticks = 60; break;
            case "holds": (Carried, Walked) = (true, 1); Go(Wets.Under); Sunk = 1; break;
            case "stone": (Carried, Walked) = (true, 78); Go(Wets.Under); Sunk = 1; break;
            case "reads": h.Place(Ground.On(new Vector3(-1266, 0, 599.5f)), new(1, 0, .02f)); Trail(new(-1251, 0, 604), new(-1256, 0, 599), .5f); Trail(new(-1256, 0, 599), new(-1266, 0, 599.4f), .9f); Lay(new(-1251, 0, 604), new(0, 0, 1)); (Carried, Walked, _at, _said) = (true, 50, 1, 1); Go(Wets.Reads); break;
            case "coils": Lies_ = Ground.On(h.Feet + Scale(h.Ahead, 3)); Walked = 80; Lay(Lies_.Value + new Vector3(1.1f, 0, 0), new(1, 0, 0)); Go(Wets.Coils); w.Facts["wet.guards"] = "lost"; break;
            case "face": Lay(h.Feet + Scale(h.Ahead, 2.1f), h.Ahead); High = HighBefore = 1.2f; Fight(h); _ring = 2.2f; _next = 2; break;
            case "ring": Lies_ = Ground.On(h.Feet + Scale(h.Ahead, .8f)); Fight(h); break;
            case "knot" or "down":
                var middle = h.Feet + Scale(h.Ahead, 3.4f); Lay(middle, h.Ahead); if (how == "knot") { _way.Clear(); for (int i = 0; i < 130; i++) { var (s, c) = SinCos(i * .083f); _way.Add(Flat(middle) + new Vector3(s * 1.25f, 0, c * 1.1f)); } Feet = Ground.On(_way[^1]); Knot = Feet; } High = .3f; Shape(); Go(Wets.Lies); Ticks = 200; break;
        }
    }
}
