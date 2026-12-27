using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;
using static Mantis.Game.PlayerButtons;

namespace MantisProject.Blade;

/// <summary>Where there is water that one can go into: the places that tell of theirs, the pond of the mill, and the still water of the reed ferry.</summary>
internal static class Deep
{
    /// <summary>How high the water stands at a point, or nothing where there is none.</summary>
    public static float? Level(ProjectGame w, Vector3 p)
    {
        if (Sites.All.Water(w, p) is { } own) return own;
        if (Far(p, Yokai.MillPond.Middle) < Yokai.MillPond.Yard + 2) return Yokai.MillPond.Level + Yokai.MillersDaughter.Risen(w);
        return Island.Lagoon.Edge(p.X, p.Z) < 0 ? Island.Lagoon.Level : null;
    }
    /// <summary>How deep it is at a point, down to the land.</summary>
    public static float Depth(ProjectGame w, Vector3 p) => Level(w, p) is { } level ? MathF.Max(0, level - Ground.Height(p.X, p.Z)) : 0;

    public const float Body = .30f;
    /// <summary>Whoever swims goes from one point to another, as a ball of <see cref="Body"/>: not into the land, and not into what stands there. A place with a way below the land says itself where one may go.</summary>
    public static Vector3 Goes(ProjectGame w, Vector3 was, Vector3 to, float level) => Sites.All.Dives(w, was, to) ?? Land(w, was, to, level);
    /// <summary>The same where only the land and what stands on it are in the way.</summary>
    public static Vector3 Land(ProjectGame w, Vector3 was, Vector3 to, float level)
    {
        for (int round = 0; round < 2; round++)
        {
            foreach (var p in Ground.Around(to))
            {
                float far = Far(to, p.Foot), least = p.Radius + Body; if (far >= least || to.Y > p.Foot.Y + p.Height + Body) continue;
                to += Scale(far > 1e-4f ? Scale(Flat(to - p.Foot), 1 / far) : new(1, 0, 0), least - far);
            }
            foreach (var b in Ground.In((int)MathF.Floor(to.X / 16), (int)MathF.Floor(to.Z / 16)).Blocks)
            {
                var (x, z) = b.Inside(to); float y = to.Y - b.Middle.Y, ox = b.Half.X + Body - MathF.Abs(x), oy = b.Half.Y + Body - MathF.Abs(y), oz = b.Half.Z + Body - MathF.Abs(z); if (ox <= 0 || oy <= 0 || oz <= 0) continue;
                if (oy <= ox && oy <= oz) to.Y += y < 0 ? -oy : oy; else to += ox < oz ? Scale(Right(b.Front), x < 0 ? -ox : ox) : Scale(b.Front, z < 0 ? -oz : oz);
            }
        }
        // The ground comes up under one, slowly at a shore. A bank stops one, and one goes along it.
        Vector3? Over(Vector3 p) { float land = Ground.Height(p.X, p.Z) + Body; if (land > level + .1f || Level(w, p) == null) return null; if (p.Y >= land) return p; return land - was.Y > .10f + 1.6f * Far(was, p) ? null : p with { Y = land }; }
        return Over(to) ?? Over(to with { Z = was.Z }) ?? Over(to with { X = was.X }) ?? Over(was with { Y = to.Y }) ?? was;
    }
}

/// <summary>
/// The long breath, which the kappa gives (briefs/hands.md). Whoever crouches in water that is deep enough goes under, and swims where the eyes look. The step key goes up, crouching goes down.
/// The white bar is the breath. Given, it lasts a minute and the eyes learn to see down there. Taken, it lasts half as long, and one can push off hard. When it is over the body wants up by itself, and the first time the water gives one back.
/// </summary>
internal sealed partial class Hunter
{
    /// <summary>So deep must it be to go under, and so shallow to stand again.</summary>
    private const float Goes_ = .84f, Stands_ = .80f, Float = .17f, Low_ = .30f; private const int Dark_ = 150, Wakes = 215;
    private bool _swims, _wasDown, _waits; private Vector3 _pace, _shore; private float _level; private int _airless, _heart, _pushes;
    /// <summary>In water without ground under the feet, at the top of it or below.</summary>
    public bool Swims => _swims;
    /// <summary>The eyes are below the water.</summary>
    public bool Under => _swims && Eyes.Y < _level; public float Surface => _level;
    /// <summary>How long the eyes have been below the water, in ticks, and how long ago they came up.</summary>
    public int Dives { get; private set; } public int Rose { get; private set; } = 9999;
    /// <summary>Where the arms are in their stroke, from 0 to 1, and how much they swim at all. Only the picture asks.</summary>
    public float Stroke { get; private set; } public float StrokeBefore { get; private set; } public float Arms_ { get; private set; } public float ArmsBefore { get; private set; }
    /// <summary>How far one has got used to the dark down there.</summary>
    public float Used { get; private set; }
    /// <summary>How near the end of the breath is, from 0 to 1.</summary>
    public float Choke => !_swims || !Under ? 0 : Math.Clamp((40 - Guard) / 40, 0, 1);
    public float Shut(float blend) => _airless <= 0 ? 0 : _airless < Wakes ? Easing.Smooth(Math.Clamp((_airless + blend - Dark_) / 50, 0, 1)) : 1 - Easing.Smooth(Math.Clamp((_airless + blend - Wakes) / 90, 0, 1));
    /// <summary>How fast one goes through the water, in metres of one second.</summary>
    public float Pace => Length(_pace) * 60;

    private void Dry() { _swims = false; _pace = default; Dives = 0; }

    /// <summary>For a place with floors of its own: from here on one swims, with the eyes at this point. Take your <see cref="Deck"/> away before.</summary>
    internal void Dive(Vector3 eyes) { if (_swims) return; _swims = true; (_put, _flick, Guarding, _dodge, _push, _slide, _pace) = (-1, -1, false, 0, default, default, default); Act = Act.Ready; Bow.Drop(); Hook.Reset(); Eye = Low_; Feet = eyes - new Vector3(0, Low_, 0); }
    /// <summary>And here one gets out, on to a floor of that place. Set your <see cref="Deck"/> as well.</summary>
    internal void Climb(Vector3 feet) { float eye = Eyes.Y - feet.Y; Dry(); _wasDown = false; Rose = 0; Feet = feet; Eye = Math.Clamp(eye, .3f, Tall); }

    /// <summary>The dog stays where its feet are dry, and comes when yours are.</summary>
    private void Calls() { if (!_waits) return; _waits = false; game.Dog.Leave(); }

    /// <summary>One tick in the water. True as long as it carries you.</summary>
    private bool Dives_(PlayerCommand input)
    {
        (StrokeBefore, ArmsBefore) = (Stroke, Arms_); Rose = Math.Min(9999, Rose + 1); if (_airless >= Wakes && ++_airless > Wakes + 90) _airless = 0;
        if (!Hands.Has(game, "breath") || Deck != null || Seated || Act != Act.Ready) { if (_swims) Dry(); Arms_ = MathF.Max(0, Arms_ - .06f); return false; }
        var here = _swims ? Eyes : Feet; if (Deep.Level(game, here) is not { } level) { if (_swims) Dry(); Calls(); Arms_ = MathF.Max(0, Arms_ - .06f); return false; }
        _level = level; float depth = level - Ground.Height(Feet.X, Feet.Z); bool down = (input.Held & Crouch) != 0, up = (input.Held & Jump) != 0;
        if (!_swims)
        {
            Wade(MathF.Max(_depth, depth)); if (depth < .3f) { _shore = Feet; Calls(); } else if (depth > .42f && !_waits && game.Dog.Mood == Dogs.Heel && Far(_shore, Feet) < 30) { _waits = true; game.Dog.Visit(_shore, Feet); } Arms_ = MathF.Max(0, Arms_ - .06f); if (depth < Goes_) return false;
            if (game.Rival == null) game.Once("[low] Go under, where the water is deep", 260);
            // Where one cannot stand any more, the water carries one without being asked.
            if ((!down || Guard < 12) && depth < Tall - .15f) return false;
            _swims = true; _pace = new(0, -.012f, 0); (_put, _flick, Guarding, _dodge, _push, _slide) = (-1, -1, false, 0, default, default); Bow.Drop(); Hook.Reset();
        }
        Crouched = false; if (_airless > 0 && _airless < Wakes) { Sinks_(); return true; }
        // Arms and legs give one push in each stroke, and between two of them one glides.
        var move = Walks(input); bool wants = Length(move) > .2f, hard = (input.Held & Sprint) != 0 && wants; bool under = Under, given = Hands.Given(game, "breath");
        var way = Scale(Right(Ahead), move.X) + Scale(under ? Sight : Ahead, move.Z);
        Arms_ = Mix(Arms_, 1, .10f); Stroke += wants ? hard ? 1f / 64 : 1f / 84 : Stroke is > 0 and < 1 ? 1f / 110 : 0; if (Stroke >= 1) { Stroke -= 1; if (!wants) Stroke = 0; }
        if (StrokeBefore < .34f && Stroke >= .34f && wants) game.Cue(under ? "swim" : "wade", Eyes, hard ? .9f : .6f);
        float pull = Stroke is > .30f and < .74f ? 1 - MathF.Abs(Stroke - .52f) / .22f : 0; _pace = Scale(_pace, .966f); if (wants) _pace += Scale(way, (hard ? .0044f : .0030f) * pull + .00012f);
        _pace.Y += (up ? .00085f : 0) - (down ? .00085f : 0) + (under && !down && !wants ? .00012f : 0);
        // Whoever took it by force pushes off with both legs, wherever there is something to push off from.
        if (_pushes > 0) _pushes--; if (under && !given && _pushes == 0 && (input.Pressed & Jump) != 0 && wants && Guard > 15) { _pushes = 70; _pace += Scale(way, .055f); Guard -= 7; game.Cue("splash", Eyes, .3f); Shake = .4f; }
        if (under && Guard <= 0) { _airless = Math.Min(0, _airless) - 1; _pace.Y += .0014f; if (_airless < -200) { _airless = 1; game.Cue("breath-let", Eyes, 1); } } else if (_airless < 0) _airless = 0;
        Settles(Eyes + _pace, down, level); bool now = Under;
        if (now) { Dives++; Rose = 0; Lamp.Lit = false; Guard = MathF.Max(0, Guard - 100f / 60 / (given ? 60 : Hands.How_(game, "breath") == "bound" ? 45 : 35) * (hard ? 1.5f : 1)); } else { Guard = MathF.Min(100, Guard + .75f); }
        Used = now ? MathF.Min(1, Used + (given ? 1f / 240 : 1f / 700)) : MathF.Max(0, Used - 1f / 400);
        if (now && !_wasDown) { game.Cue("dive", Eyes, 1); if (game.Fact("hands.breath.used") == "") { game.Facts["hands.breath.used"] = "1"; game.Tell("[rise] Up. The white bar is your breath.", 260); } }
        if (!now && _wasDown) { game.Cue("splash", Eyes, .6f); if (Dives > 90) game.Cue(Guard < 40 ? "breath-burst" : "breath-let", Eyes, Guard < 40 ? 1 : .6f); Dives = 0; } _wasDown = now;
        if (now && Guard < 40 && --_heart <= 0) { _heart = 30 + (int)(Guard * .9f); game.Cue("own-heart", Eyes, .5f + .5f * Choke); }
        Gait.Stand(); Noise = now ? 0 : wants ? .4f : .1f; Sunk = 0; Wet = 1; _depth = 0;
        // Back on the feet, where the water reaches no higher than the hips.
        if (!now && !down && Sites.All.Dives(game, Eyes, Eyes) == null && level - Ground.Height(Feet.X, Feet.Z) < Stands_) { float eye = Eyes.Y; Dry(); _wasDown = false; Feet.Y = Ground.Floor(Feet with { Y = level }); Eye = eye - Feet.Y; }
        return true;
    }

    private void Settles(Vector3 to, bool down, float level)
    {
        // At the top of the water one lies like a piece of wood, until one wants down.
        if (to.Y > level - .06f && !down) { _pace.Y = Mix(_pace.Y, Math.Clamp((level + Float - to.Y) * .09f, -.02f, .03f), .25f); to.Y = MathF.Min(to.Y, MathF.Max(level + Float, Eyes.Y - .03f)); }
        var was = Eyes; var at = Deep.Goes(game, was, to with { Y = MathF.Min(to.Y, MathF.Max(level + Float, was.Y - .03f)) }, level); var went = at - was; if (Length(went) < Length(_pace)) _pace = Mix(_pace, went, .5f);
        // The body lies behind the eyes. The feet are where the rules look for you, a little below.
        float low = Mix(Eye, Low_, .12f); Feet = at - new Vector3(0, low, 0); Eye = low;
    }

    /// <summary>No breath is left. It gets dark, and the water carries one to where one went in.</summary>
    private void Sinks_()
    {
        _airless++; _pace = Scale(_pace, .95f); Settles(Eyes + _pace + new Vector3(0, -.002f, 0), true, _level); Gait.Stand(); if (_airless < Wakes) return;
        bool first = game.Fact("hands.breath.lost") == ""; game.Facts["hands.breath.lost"] = "1"; Dry(); _wasDown = false; var to = Far(_shore, Feet) < 80 && Length(_shore) > 1 ? _shore : Feet;
        Feet = FeetBefore = Ground.On(to); Guard = 25; Eye = EyeBefore = .36f; Go(Act.Thrown); Ticks = Flies + 1; game.Cue("breath-burst", Eyes, 1);
        if (first) game.Tell("The water gives you back, this time.", 260); else Wound(45, new(0, 0, 1));
    }
}
