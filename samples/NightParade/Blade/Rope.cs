using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;
using static Mantis.Game.PlayerButtons;

namespace MantisProject.Blade;

/// <summary>Something that a rope can go over: a beam, a ring or a thick branch, with nothing below it that is in the way.</summary>
/// <param name="At">The top of it, where the rope lies.</param>
/// <param name="Along">Which way it runs.</param>
/// <param name="Thick">How thick it is, from its middle to its outside.</param>
/// <param name="Name">What stands in the offer, as in "the trunk".</param>
internal readonly record struct Beam(string Id, Vector3 At, Vector3 Along, float Thick, string Name);

/// <summary>Where there is something to throw a rope over. Places tell of theirs in <see cref="Sites.Site.Beams"/>.</summary>
internal static class Beams
{
    /// <summary>As long as six men, and how far one throws it.</summary>
    public const float Long = 10.5f, Throw = 11.5f;
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var h = w.Hunter; if (!Hands.Has(w, "rope") || h.Roped || h.Deck != null || h.Seated || h.Swims || h.Leaping || h.Grips || h.Cradles) yield break;
        foreach (var beam in Sites.All.Beams(w)) if (beam.At.Y > h.Eyes.Y + 1.2f && Length(beam.At - h.Eyes) < Throw) yield return new("rope." + beam.Id, beam.At, "Throw the rope over " + beam.Name, g => g.Hunter.Throws(beam)) { Reach = Throw };
    }
}

/// <summary>
/// The rope of bast, which the old woman in the hall of roots gives (briefs/hands.md). One throws it over something above, and holds its end. One looks up and goes up, looks down and slides down, and leans to swing.
/// The key for the step lets go, and whoever has the leap flies on from there. Given, it holds by itself. Taken, it is a rope like any other, and the hands get tired.
/// </summary>
internal sealed partial class Hunter
{
    /// <summary>Ticks until it leaves the hand, until it lies over the beam, and until both hands have it.</summary>
    public const int Casts = 20, Catches = 44, Tight = 62; private const float Grip_ = 1.72f, Least_ = 1.15f, Weight_ = 9.8f / 3600, /* Over a drop one holds the rope lower down, falls a little, and it catches. */ Slack_ = 3.2f;
    private int _ties = -1; private Beam _beam; private float _long; private Vector3 _swing; private bool _hangs_; private int _kicks, _pulls;
    /// <summary>The rope is in the hands, or on its way. And one hangs on it, with nothing below the feet.</summary>
    public bool Roped => _ties >= 0; public bool Hanging => _ties >= Tight && _hangs_;
    /// <summary>How long ago it was thrown, in ticks, over what, and how much of it is between that and the hands.</summary>
    public int Ties => _ties; public Beam Over => _beam; public float Rope_ => _long;
    /// <summary>How fast one swings, in metres of one tick.</summary>
    public Vector3 Swung => _swing;
    /// <summary>How far the hands are at the rope, how far they have climbed in metres, and how long ago one let go. Only the picture asks.</summary>
    public float Ropes { get; private set; } public float RopesBefore { get; private set; } public float Climbed { get; private set; } public float ClimbedBefore { get; private set; } public int Freed_ { get; private set; } = 9999;
    /// <summary>Where the hands hold it.</summary>
    public Vector3 Holds_ => Feet + new Vector3(0, Grip_, 0);

    private void Unties() { if (_ties < 0) return; _ties = -1; _hangs_ = false; _swing = default; Freed_ = 0; }

    internal void Throws(Beam beam)
    {
        if (Roped || Act is Act.Down or Act.Held or Act.Thrown or Act.Stuck) return; (_ties, _beam, _hangs_, _swing, _kicks, _pulls) = (0, beam, false, default, 0, 0); (_put, _flick, Guarding, _dodge) = (-1, -1, false, 0); Bow.Drop(); Hook.Reset(); if (Act != Act.Ready) Go(Act.Ready); game.Cue("cloth", Eyes, .8f);
    }

    /// <summary>One tick with the rope. True as long as it is in the hands.</summary>
    private bool Ties_(PlayerCommand input)
    {
        (RopesBefore, ClimbedBefore) = (Ropes, Climbed); Freed_ = Math.Min(9999, Freed_ + 1); if (_kicks > 0) _kicks--;
        if (_ties >= 0 && (Deck != null || Act != Act.Ready || Seated || _swims || Leaping || Grips)) Unties();
        // Whoever is somewhere else all at once, further away than it is long, no longer has it in the hands. Otherwise nobody could ever take a step again.
        if (_ties >= 0 && Length(_beam.At - Holds_) > Beams.Long + 2.5f) Unties();
        if (_ties < 0) { Ropes = MathF.Max(0, Ropes - .09f); return false; }
        _ties++; Ropes = MathF.Min(1, Ropes + .10f); Crouched = false; var move = Walks(input); var way = Scale(Right(Ahead), move.X) + Scale(Ahead, move.Z);
        if (_ties == Casts) game.Cue("rope-throw", Eyes, 1); if (_ties == Catches - 3) game.Cue("rope-lands", _beam.At, 1); if (_ties == Tight) { game.Cue("rope-taut", _beam.At, .7f); Shake = .3f; _long = Length(_beam.At - Holds_); if (game.Fact("hands.rope.used") == "") { game.Facts["hands.rope.used"] = "1"; game.Tell("Look up and go forward to climb   [rise] Push off, and let go", 340); } }
        Eye = Mix(Eye, _hangs_ ? 1.50f : Tall, .12f); if (_hangs_) Swings(input, move, way); else Stands(input, move, way); return _ties >= 0;
    }

    /// <summary>With the feet on the ground one walks about, and the rope comes along.</summary>
    private void Stands(PlayerCommand input, Vector3 move, Vector3 way)
    {
        bool holds = _ties >= Tight; if (holds && (input.Pressed & (Crouch | Fire | Aim)) != 0) { Unties(); return; }
        var old = Feet; float pace = holds ? 2.4f / 60 : .8f / 60; Feet = Go(Scale(way, pace)); Gait.Walk(Far(old, Feet), 0, Yaw - YawBefore, Pitch - PitchBefore); Guard = MathF.Min(100, Guard + .5f); var to = _beam.At - Holds_;
        // Whoever was set down somewhere else has no rope in the hand any more, and whoever goes on and on against its end lets it go.
        if (Length(_beam.At - (old + new Vector3(0, Grip_, 0))) > Beams.Long + 1) { Unties(); return; }
        if (Length(to) > Beams.Long) { Feet = old; to = _beam.At - Holds_; if (holds && ++_pulls > 75) { Unties(); return; } } else _pulls = Math.Max(0, _pulls - 2); if (!holds) return; _long = Length(to);
        // Over the edge, off the ground, or up along the rope.
        bool climbs = Pitch > .5 && move.Z > .3f && Length(Flat(to)) < 2.6f, jumps = (input.Pressed & Jump) != 0, falls = Feet.Y < old.Y - .22f;
        if (falls) { Feet = Feet with { Y = old.Y }; _long = Length(_beam.At - Holds_); _swing = Feet - old; } else if (jumps) _swing = Scale(Length(way) > .2f ? way : Ahead, 4.6f / 60) + new Vector3(0, 2.3f / 60, 0); else if (climbs) (_swing, _long) = (new(0, .02f, 0), _long - .05f); else return;
        _hangs_ = true; _long = MathF.Max(Least_, _long + (!jumps ? 0 : MathF.Min(Ground.Floor(Feet + Scale(Unit(Flat(_swing)), 2)), Ground.Floor(Feet + Scale(Unit(Flat(_swing)), 3.5f))) < Feet.Y - 3 ? Slack_ : -.22f)); _long = MathF.Min(Beams.Long, _long); if (jumps) Feet.Y += .05f; game.Cue("cloth", Eyes, .8f); game.Cue("rope-creak", _beam.At, .7f);
    }

    private void Swings(PlayerCommand input, Vector3 move, Vector3 way)
    {
        // The key for the step lets go. What the body had it keeps, and whoever has learnt the leap throws himself after it.
        if ((input.Pressed & Jump) != 0) { var on = _swing; Unties(); LetsGo(on); return; }
        bool given = Hands.Given(game, "rope"); Guard = Math.Clamp(Guard + (given ? .09f : -.035f), 0, 100); bool tired = Guard <= 0;
        bool up = Pitch > .35 && move.Z > .3f && !tired, down = Pitch < -.45 && move.Z > .3f || (input.Held & Crouch) != 0 || tired; float was = _long;
        if (up) { float beat = Climbed / .46f; beat -= MathF.Floor(beat); _long = MathF.Max(Least_, _long - (1.9f * MathF.Sin(MathF.PI * MathF.Min(1, beat * 1.15f + .08f)) + .62f) / 60); Guard = MathF.Max(0, Guard - .07f); }
        else if (down) _long = MathF.Min(Beams.Long, _long + (tired ? 1.6f : 2.6f) / 60); if (down && tired && _long >= Beams.Long) { var on = _swing; Unties(); LetsGo(on); return; }
        float went = was - _long; if (went > 0 && (int)((Climbed + went) / .46f) != (int)(Climbed / .46f)) { game.Cue("rope-grip", Eyes, .8f); Shake = MathF.Max(Shake, .12f); } if (down && _ties % 26 == 0 && went < 0) game.Cue("rope-slides", Eyes, .7f); Climbed += went;
        // One leans, and it gets more with every swing, but nobody goes over the top.
        var hands = Holds_; var line = Scale(_beam.At - hands, 1 / MathF.Max(.1f, Length(_beam.At - hands))); float side = Length(Flat(line)); if (up || down) way = Scale(Right(Ahead), move.X);
        _swing = Scale(_swing + new Vector3(0, -Weight_, 0), .9985f); if (Length(way) > .1f) { bool with = Dot(way, _swing) > -.004f; _swing += Scale(way, (with ? 2.6f : 1.4f) / 3600 * MathF.Max(0, 1 - side * 1.05f)); }
        var next = hands + _swing; var off = next - _beam.At; float far = Length(off); if (far > _long) { next = _beam.At + Scale(off, _long / far); if ((far - _long) * 60 > 1.6f) { Shake = MathF.Max(Shake, MathF.Min(1.4f, (far - _long) * 14)); game.Cue("rope-taut", _beam.At, 1); game.Cue("rope-grip", Eyes, 1); } } float before = Dot(_swing, Ahead); _swing = next - hands; float fast = Length(_swing); if (fast > .22f) _swing = Scale(_swing, .22f / fast);
        // It creaks where it turns round, and the wind is loud where it is fastest.
        if (_ties % 5 == 0) { if (_fast_ < 0 && fast > MathF.Abs(_fast_) + .0004f && fast > .02f) game.Cue("rope-creak", _beam.At, MathF.Min(1, .4f + side)); bool more = fast > MathF.Abs(_fast_); if (!more && _fast_ > .075f) game.Cue("whoosh", Eyes, MathF.Min(1, fast * 7)); _fast_ = more ? fast : -fast; }
        var feet = next - new Vector3(0, Grip_, 0); var beside = Ground.Walk(feet with { Y = MathF.Max(feet.Y, Ground.Height(Feet.X, Feet.Z) + .31f) }, default, .30f); bool bumps = Far(beside, feet) > .002f; feet = new(beside.X, feet.Y, beside.Z); if (bumps) { _swing = new(_swing.X * .6f, _swing.Y, _swing.Z * .6f); if (_kicks == 0 && fast > .05f) { _kicks = 20; game.Cue("foot", feet, .8f); Shake = MathF.Max(Shake, .6f); } } float land = Ground.Floor(feet);
        // Both feet meet the rock, and push one off again.
        if (land > feet.Y + Ground.Step && Ground.Floor(feet with { Y = Feet.Y }) > Feet.Y - .1f && Ground.Height(feet.X, feet.Z) > Feet.Y + .3f)
        {
            feet = Feet with { Y = MathF.Max(feet.Y, Ground.Floor(Feet)) }; if (_kicks == 0) { game.Cue("foot", feet, 1); Shake = MathF.Max(Shake, MathF.Min(1.2f, fast * 9)); _kicks = 20; } var back = Ground.Height(Feet.X - .6f, Feet.Z) - Ground.Height(Feet.X + .6f, Feet.Z); var out_ = new Vector3(back, 0, Ground.Height(Feet.X, Feet.Z - .6f) - Ground.Height(Feet.X, Feet.Z + .6f)); out_ = Length(out_) > .01f ? Unit(out_) : Scale(Ahead, -1);
            float into = -Dot(_swing, out_); _swing = _swing + Scale(out_, MathF.Max(0, into) * 1.35f + .010f); land = Ground.Floor(feet);
        }
        Feet = feet; Gait.Stand(); Sunk = 0; Noise = .1f; _depth = 0;
        bool steep = land < Ground.Height(Feet.X, Feet.Z) + .05f && Ground.Slope(Feet.X, Feet.Z) > 2.2f; if (Feet.Y <= land && !up && !steep) { Feet.Y = land; _hangs_ = false; if (Length(Flat(_swing)) > .03f) _push = Scale(Flat(_swing), .5f); _swing = default; game.Cue("foot", Feet, .8f); Shake = .4f; }
        else if (Feet.Y < land) Feet.Y = land;
    }
    private float _fast_;

    /// <summary>In the air after the rope, as in the leap, and with all that the swing gave.</summary>
    private void LetsGo(Vector3 on)
    {
        bool leaps = Hands.Has(game, "leap"); _given = Hands.Given(game, "leap"); _flies = on + (leaps ? Scale(Length(Flat(on)) > .01f ? Unit(Flat(on)) : Ahead, 1.4f / 60) + new Vector3(0, 1.8f / 60, 0) : new Vector3(0, .5f / 60, 0)); (_air, _from_, Guarding, _dodge) = (Gathers, Feet.Y, false, 0); game.Cue("cloth", Eyes, .9f); game.Cue("rope-creak", _beam.At, .6f);
    }
}
