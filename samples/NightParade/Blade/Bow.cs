using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>One arrow, from the string until somebody takes it back.</summary>
internal sealed class Arrow
{
    public Vector3 At, Before, Go, Way, WayBefore;
    /// <summary>How far the string was drawn, from 0 to 1.</summary>
    public float Pull;
    public int Ticks, Since;
    /// <summary>It sticks: in the ground, in wood, or in somebody.</summary>
    public bool Sticks; public Foe? In; public int Part;
    /// <summary>Where it sticks in the boat, which carries it along.</summary>
    public Vector3? Aboard;
    /// <summary>It is of no more use to anybody.</summary>
    public bool Broken;
    // Where it sticks in a body: how far along the bone, and from there to the side, seen from how the body stands.
    public float Along; public Vector3 Off, Lean;
}

/// <summary>
/// The hunter's bow. It takes both hands and two thirds of a second until it is drawn, and then the arms begin to tire. What it is good for: something that
/// has not seen you, something that sits in a tree, and the first blow. Close by there is no guard until the sword is in the hand again.
/// </summary>
internal sealed class Bow(ProjectGame game)
{
    public const PlayerButtons Key = Inventory;
    /// <summary>Ticks to change bow and sword, to draw it, until the arms tremble, until they give way, and until the next arrow is on the string.</summary>
    public const int Takes = 26, Full = 42, Tires = 100, Gives = 300, Nocks = 30, Quiver = 7;
    /// <summary>Metres that an arrow flies in one tick when the string was at the ear.</summary>
    public const float Quick = .92f;

    public bool Owned => game.Fact("bow") != "";
    public int Arrows;
    /// <summary>It is in your hands and not the sword.</summary>
    public bool Out { get; private set; }
    /// <summary>How far you are in changing them, or 0.</summary>
    public int Change { get; private set; }
    public int Drawn { get; private set; } public int DrawnBefore { get; private set; }
    /// <summary>Ticks since the last one flew.</summary>
    public int Since { get; private set; } = 999;
    public readonly List<Arrow> Flown = [];
    /// <summary>What they hit, for the blood.</summary>
    public readonly List<Landed> Hits = [];
    private bool _let;

    /// <summary>How far the string is back. The last hand's width is the hardest.</summary>
    public static float Pull(float drawn) { float t = MathF.Min(1, drawn / Full); return t * (2 - t); }
    public bool Ready => Out && Change == 0 && Arrows > 0 && Since >= Nocks;

    public void Reset() { (Out, Change, Drawn, DrawnBefore, Since, _let) = (false, 0, 0, 0, 999, false); Arrows = Owned ? Quiver : 0; Flown.Clear(); Hits.Clear(); }
    /// <summary>A blow knocks the arrow off the string.</summary>
    public void Drop() => (Drawn, Change) = (0, 0);
    public void Give() { game.Facts["bow"] = "1"; Arrows = Quiver; }
    /// <summary>Nothing moves in this tick.</summary>
    public void Stand() { DrawnBefore = Drawn; foreach (var a in Flown) (a.Before, a.WayBefore) = (a.At, a.Way); }

    /// <summary>Takes from the buttons what belongs to the bow, and gives back the rest for the sword.</summary>
    public PlayerCommand Tick(PlayerCommand input)
    {
        var h = game.Hunter; Stand(); Since++; if (Hits.Count > 8) Hits.RemoveAt(0);
        for (int i = Flown.Count - 1; i >= 0; i--) { Fly(Flown[i]); if (Flown[i].Broken) Flown.RemoveAt(i); }
        if (!Owned) return input;
        // The camp gives it to you, and the hands show how it goes.
        if (!game.Reading && game.LineTicks == 0) { if (!Out) game.Once("[bow] The hunters' bow, and seven arrows", 260); else if (Change == 0) game.Once("[fire] Hold to draw, let go to shoot", 240); }
        if (h.Seated || h.Act is Act.Down or Act.Held or Act.Stuck || h.Lamp.Where == LampAt.Hand) { (Drawn, Change) = (0, 0); if (h.Act is Act.Down or Act.Held) Out = false; return input; }
        bool swap = (input.Pressed & Key) != 0 || Out && (input.Pressed & (Aim | Use)) != 0 && Drawn == 0;
        if (swap && Change == 0 && h.Act == Act.Ready && !h.Guarding) { Change = 1; game.Cue(Out ? "steel" : "paper", h.Eyes, .5f); }
        if (Change > 0)
        {
            if (++Change == Takes / 2) { Out = !Out; Drawn = 0; Since = Out ? Nocks - 12 : 999; } if (Change > Takes) Change = 0;
            return input with { Held = input.Held & ~(Fire | Aim | Key | Sprint), Pressed = input.Pressed & ~(Fire | Aim | Key | Use) };
        }
        if (!Out) return input;
        bool held = (input.Held & Fire) != 0; if (!held) _let = false;
        if (Drawn > 0 && ((input.Pressed & Aim) != 0 || h.Dodging || h.Act != Act.Ready || Drawn > Gives)) { Drawn = 0; _let = true; }
        else if (held && !_let && h.Act == Act.Ready && !h.Dodging)
        {
            // With an empty quiver and something close by the hand goes to the sword by itself.
            if (Arrows == 0) { if ((input.Pressed & Fire) != 0) { game.Tell("No arrows. Some stick where you shot them.", 90); if (game.Rival is { Here: true } near && Far(near.Feet, h.Feet) < 9) { Change = 1; game.Cue("steel", h.Eyes, .5f); } } }
            else if (Since >= Nocks) { Drawn++; if (Drawn == 3) game.Cue("bow-draw", h.Eyes, 1); if (Drawn == Full) game.Cue("ready", h.Eyes, .5f); }
        }
        else if (!held && Drawn > 0) { if (Drawn >= 14) Loose(h); Drawn = 0; }
        return input with { Held = input.Held & ~(Fire | Aim | Key | (Drawn > 0 ? Sprint : None)), Pressed = input.Pressed & ~(Fire | Aim | Key | Use) };
    }

    /// <summary>Where it points now, right of and above where you look. Tired arms wander.</summary>
    public (float X, float Y) Wander(float tick)
    {
        float much = .0016f + .016f * Math.Clamp((Drawn - Tires) / 120f, 0, 1) + (game.Hunter.Noise > .3f ? .010f * game.Hunter.Noise : 0);
        return (SinCos(tick * .071).Sin * much + SinCos(tick * .31).Sin * much * .3f, SinCos(tick * .053 + 1).Sin * much + SinCos(tick * .37).Sin * much * .3f);
    }

    private void Loose(Hunter h)
    {
        float pull = Pull(Drawn); var (x, y) = Wander(game.Tick); var right = Exact.Right(h.Ahead); var up = Cross(right, h.Sight);
        // It leaves the bow a little below the eye, and meets where you look at thirty metres.
        var sight = Unit(h.Sight + Scale(right, x) + Scale(up, y)); var from = h.Eyes + Scale(h.Sight, .85f) - Scale(up, .10f) - Scale(right, .03f);
        if (game.Rival is { } near && Far(near.Feet, h.Feet) < 2.2f) from = h.Eyes + Scale(h.Sight, .35f) - Scale(up, .06f);
        var way = Unit(h.Eyes + Scale(sight, 30) + new Vector3(0, .62f / MathF.Max(.3f, pull), 0) - from);
        Flown.Add(new() { At = from, Before = from, Way = way, WayBefore = way, Go = Scale(way, Quick * (.30f + .70f * pull)), Pull = pull });
        Arrows--; Since = 0; h.Shake = MathF.Max(h.Shake, .25f); game.Cue("string", h.Eyes, .7f + .5f * pull);
    }

    private void Fly(Arrow a)
    {
        a.Ticks++;
        if (a.Sticks)
        {
            a.Since++;
            if (a.In is { } foe)
            {
                if (!foe.Here) { a.Broken = true; return; }
                var b = foe.Body[a.Part]; a.At = Mix(b.A, b.B, a.Along) + Out_(foe, a.Off); a.Way = Unit(Out_(foe, a.Lean)); return;
            }
            if (a.Aboard is { } on) a.At = Coast.Skiff.Of(game).To(on);
            // What lies about can be shot again.
            if (a.Since > 20 && Length(a.At - game.Hunter.Feet - new Vector3(0, .5f, 0)) < 1.3f && Arrows < Quiver) { Arrows++; a.Broken = true; game.Cue("wood", a.At, .35f); }
            return;
        }
        a.Go.Y -= 9.81f / 3600; a.Go = Scale(a.Go, .9985f); a.Way = Unit(a.Go); var next = a.At + a.Go; float first = 2; (Foe Foe, int Part, float Along)? met = null;
        foreach (var foe in game.Foes)
        {
            if (!foe.Here) continue;
            for (int i = 0; i < foe.Body.Length; i++)
            {
                var b = foe.Body[i]; var (s, t, far) = Closest(a.At, next, b.A, b.B); if (far > b.Radius + .02f || s >= first) continue; first = s; met = (foe, i, t);
            }
        }
        foreach (var p in Ground.Around(next))
        {
            if (p.Radius < .05f) continue; var (s, _, far) = Closest(a.At, next, p.Foot, p.Foot + new Vector3(0, p.Height, 0)); if (far < p.Radius && s < first) { first = s; met = null; }
        }
        if (first <= 1 && met is { } hit)
        {
            var at = Mix(a.At, next, first); var b = hit.Foe.Body[hit.Part]; var core = Mix(b.A, b.B, hit.Along); a.At = at;
            // The point is more than a hand's width deep, less in what is thin.
            (a.Sticks, a.In, a.Part, a.Along) = (true, hit.Foe, hit.Part, hit.Along); a.Off = In_(hit.Foe, core + Scale(Unit(at - core), b.Radius * .92f) + Scale(a.Way, MathF.Min(.09f, b.Radius * .5f)) - core); a.Lean = In_(hit.Foe, a.Way);
            var out_ = core + Scale(Unit(at - core), b.Radius); if (!hit.Foe.Dry) Hits.Add(new(game.Tick, out_, Scale(a.Way, -1), 3.4f, a.Pull > .9f, Who: hit.Foe));
            if (game.Shot(hit.Foe, hit.Part, 3 + 8 * a.Pull, out_) <= 0) a.Broken = true;
            if (hit.Foe != game.Ape) game.Hunter.Touches(hit.Foe, hit.Part, out_, a.Way, 3 + 8 * a.Pull, a.Pull > .9f, Tool.Arrow); return;
        }
        a.At = next;
        if (first <= 1) { a.At = Mix(a.Before, next, first); a.Sticks = true; game.Cue("arrow-wood", a.At, 1); }
        else if (Coast.Skiff.Of(game) is var boat && boat.Under(next) is { } boards) { (a.Aboard, a.Sticks) = (boards, true); game.Cue("arrow-wood", a.At, 1); }
        // The sea keeps it.
        else if (next.Y < Isle.Sea && boat.Inside(next) == null && Ground.Height(next.X, next.Z) < Isle.Sea - .3f) { a.Broken = true; game.Cue("splash", a.At, .3f); }
        else if (Ground.Floor(next with { Y = next.Y + .1f }) is var floor && next.Y <= floor) { a.At = next with { Y = floor + .02f }; a.Sticks = true; game.Cue("foot", a.At, .7f); }
        else if (a.Ticks > 400) a.Broken = true;
    }
    private static Vector3 In_(Foe foe, Vector3 v) { var r = Exact.Right(foe.Ahead); return new(Dot(v, r), v.Y, Dot(v, foe.Ahead)); }
    private static Vector3 Out_(Foe foe, Vector3 v) => Scale(Exact.Right(foe.Ahead), v.X) + new Vector3(0, v.Y, 0) + Scale(foe.Ahead, v.Z);
}
