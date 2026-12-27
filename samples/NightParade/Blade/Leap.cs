using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The long leap, which the abbot of the long wind gives (briefs/hands.md). Whoever runs at an edge and presses the key for the step does not step aside, but lets go.
/// Given, one flies far, steers a little and lands without a sound. Taken, one flies less far and comes down hard, on whoever stands there. An edge that one misses by the length of an arm one still gets hold of.
/// </summary>
internal sealed partial class Hunter
{
    // Up for less than half a second, and down as everything falls, a little slower, because he taught it.
    private const float Lifts_ = 4.3f / 60, Falls_ = 9.2f / 3600, Far_ = 7.0f / 60, Hard_ = 6.5f / 60, Steers = .035f / 60; private const int Gathers = 5, Pulls = 34;
    private int _air = -1, _grips = -1; private Vector3 _flies, _lip, _hangs; private float _from_; private bool _given;
    /// <summary>You are in the air by yourself.</summary>
    public bool Leaping => _air >= 0;
    /// <summary>You hang at an edge and pull yourself up.</summary>
    public bool Grips => _grips >= 0;
    /// <summary>How long you have been in the air, in ticks, and how fast you fall at the moment, in metres of one second.</summary>
    public int Air => Math.Max(0, _air); public float Drops => Leaping ? MathF.Max(0, -_flies.Y * 60) : 0;
    /// <summary>How far the body is in the leap, from 0 to 1. Only the picture asks.</summary>
    public float Wind { get; private set; } public float WindBefore { get; private set; } public Vector3 Lip => _lip;
    /// <summary>How far the pull at an edge has come, from 0 to 1, or less than 0.</summary>
    public float Pulled(float blend) => _grips < 0 ? -1 : Math.Clamp((_grips - 1 + blend) / Pulls, 0, 1);

    /// <summary>Whether the ground ends in front of you that way, within three steps.</summary>
    private bool Ends(Vector3 way) { for (int i = 2; i <= 9; i++) { float land = Ground.Floor(Feet + Scale(way, i * .3f)); if (land > Feet.Y + .6f) return false; if (land < Feet.Y - 1.5f && Ground.Floor(Feet + Scale(way, i * .3f - .6f)) - land > 1) return true; } return false; }

    /// <summary>The key for the step was pressed. True if it was a leap.</summary>
    private bool Leaps_(Vector3 move)
    {
        if (Deck != null || Seated || Winded || Load > .3f || Wet > .3f || move.Z < .3f || !Hands.Has(game, "leap")) return false; var way = Unit(Scale(Right(Ahead), move.X) + Scale(Ahead, move.Z)); if (!Ends(way)) return false;
        _given = Hands.Given(game, "leap"); _flies = Scale(way, (_given ? Far_ : Hard_) * (.55f + .45f * _rush)) + new Vector3(0, Lifts_, 0); (_air, _wantStep, _from_, Guarding, _dodge) = (0, 0, Feet.Y, false, 0); _push = _slide = default; Spend(Leaps); if (game.Fact("hands.leap.used") == "") { game.Facts["hands.leap.used"] = "1"; if (game.Line == Lets) game.Tell("", 1); } if (Act != Act.Ready) Go(Act.Ready); game.Cue("cloth", Eyes, .8f); return true;
    }

    private const string Lets = "[leap] Let go, at the edge";
    /// <summary>Once, when somebody runs towards an edge who has learnt it and has never done it.</summary>
    private void Edges(Vector3 way) { if (game.Tick % 6 == 0 && Hands.Has(game, "leap") && game.Fact("hands.leap.used") == "" && Deck == null && Ends(way)) game.Once(Lets, 260); }

    private static Vector3 Walks(PlayerCommand input) { var move = new Vector3((float)input.MoveX, 0, (float)input.MoveY); return Length(move) > 1 ? Unit(move) : move; }
    /// <summary>The ground is not there any more: whoever walks over an edge falls as everything falls.</summary>
    private void Drop(Vector3 old, Vector3 way) { _given = Hands.Given(game, "leap"); Feet = old + Scale(way, MathF.Max(.05f, Far(old, Feet))) with { Y = 0 }; _flies = Scale(way, 1.6f / 60); (_air, _from_, Guarding, _dodge) = (Gathers, old.Y, false, 0); }

    /// <summary>One tick in the air, or at an edge. True as long as the ground has not got you back.</summary>
    private bool Flies_(Vector3 move)
    {
        WindBefore = Wind;
        if (_grips >= 0) { Pulls_(); return true; } if (_air < 0) { Wind = MathF.Max(0, Wind - .08f); return false; }
        _air++; if (_air < Gathers) { Eye = Mix(Eye, 1.30f, .35f); Feet = Ground.Walk(Feet, Flat(_flies), .30f); return true; }
        if (_air == Gathers) game.Cue(_given ? "whoosh" : "whoosh-big", Eyes, .8f); Wind = MathF.Min(1, Wind + .07f); Eye = Mix(Eye, _flies.Y > 0 ? Tall : 1.45f, .12f); _flies.Y -= Falls_;
        // Whoever was given it can lean into the wind.
        if (_given) { float pace = Length(Flat(_flies)); var leans = Flat(_flies) + Scale(Scale(Right(Ahead), move.X) + Scale(Ahead, move.Z), Steers * 60 / 18); float now = Length(leans); if (now > pace) leans = Scale(leans, pace / now); _flies = leans with { Y = _flies.Y }; }
        var next = Feet + _flies; var beside = Ground.Walk(next with { Y = MathF.Max(next.Y, Ground.Height(Feet.X, Feet.Z) + .31f) }, default, .30f); next = new(beside.X, next.Y, beside.Z); float land = Ground.Floor(next);
        // A wall of rock in front: one gets hold of its edge, or slides down along it.
        if (land > next.Y + Ground.Step && land > Feet.Y - .1f) { next = new(Feet.X, next.Y, Feet.Z); _flies = new(0, _flies.Y, 0); land = Ground.Floor(next with { Y = Feet.Y }); }
        if (_flies.Y < 0 && Edge_(next) is { } lip) { (_grips, _lip, _hangs) = (0, lip, next); game.Cue("cloth", Eyes, 1); game.Cue("thud", lip, .5f); Shake = .6f; return true; }
        Feet = next; if (Feet.Y > land || _flies.Y > 0) return true;
        // On a wall of rock nobody stands. One slides on, and the fall goes on with it.
        if (_air < 900 && land < Ground.Height(next.X, next.Z) + .05f && Ground.Slope(next.X, next.Z) > 2.4f) { const float d = .6f; var down = new Vector3(Ground.Height(next.X - d, next.Z) - Ground.Height(next.X + d, next.Z), 0, Ground.Height(next.X, next.Z - d) - Ground.Height(next.X, next.Z + d)); Feet.Y = land; var slides = Flat(_flies) + Scale(Unit(down), .012f); if (Length(slides) > .09f) slides = Scale(Unit(slides), .09f); _flies = slides with { Y = MathF.Max(_flies.Y, -.16f) }; return true; }
        Feet.Y = land; float fell = _from_ - land; Lands(fell); return false;
    }
    /// <summary>An edge in front of you between the hips and the top of your reach, with room to stand on it.</summary>
    private Vector3? Edge_(Vector3 at)
    {
        if (Length(Flat(_flies)) < .001f && _air % 3 != 0) return null; var way = Length(Flat(_flies)) > .001f ? Unit(Flat(_flies)) : Ahead;
        for (int i = 1; i <= 3; i++) { var p = at + Scale(way, i * .28f); float top = Ground.Floor(p with { Y = at.Y + 1.5f }); if (top < at.Y + .55f || top > at.Y + 1.75f) continue; var on = p + Scale(way, .35f); float there = Ground.Floor(on with { Y = top + .2f }); if (MathF.Abs(there - top) > .6f) continue; return on with { Y = there }; }
        return null;
    }
    private void Pulls_()
    {
        _grips++; float t = _grips / (float)Pulls, up = Easing.InOutQuad(Math.Clamp((t - .18f) / .58f, 0, 1)), over = Easing.Smooth(Math.Clamp((t - .55f) / .45f, 0, 1)); Eye = Mix(Eye, t < .75f ? 1.15f : Tall, .15f); Wind = MathF.Max(0, Wind - .06f);
        Feet = Mix(_hangs with { Y = _hangs.Y - .25f * MathF.Sin(MathF.Min(1, t / .3f) * MathF.PI) }, _lip, over) with { Y = Mix(_hangs.Y, _lip.Y, up) - .16f * MathF.Sin(MathF.Min(1, t / .25f) * MathF.PI) * (1 - up) };
        if (_grips == 8) game.Cue("breath", Eyes, .7f); if (_grips < Pulls) return; (_grips, _air, Feet) = (-1, -1, _lip); game.Cue("foot", Feet, .7f);
    }
    private void Lands(float fell)
    {
        _air = -1; float most = _given ? 9 : 6.5f; _push = Scale(Flat(_flies), _given ? .75f : .35f); Eye = _given ? 1.05f : .85f; Shake = _given ? .5f : 1.6f; game.Cue(_given ? "foot" : "thud", Feet, _given ? .4f : 1.2f); if (!_given) game.Quake(Feet, .3f); Noise = _given ? .1f : 1;
        if (!_given) foreach (var foe in game.Foes) { if (!foe.Here || !foe.Hostile || Far(foe.Feet, Feet) > 2.0f || MathF.Abs(foe.Feet.Y - Feet.Y) > 1.5f) continue; game.Struck(foe, 1, 13, foe.Heart, true); game.Stop(5); break; }
        if (fell > most) { game.Cue("hurt", Eyes, .7f); Wound(MathF.Min(70, (fell - most) * 9), Scale(Ahead, -1)); }
    }
}
