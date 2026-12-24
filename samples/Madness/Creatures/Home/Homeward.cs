using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// An Old One in the air. It flies where it looks, a stroke of the wings makes it faster, and falling does too. The way home is known: the farther it
/// strays the more the wind brings it back, and near the end it comes down by itself.
/// </summary>
/// <param name="way">Where it goes, first where it is and last where it lands.</param>
/// <param name="ground">How high the ground is under a place.</param>
internal sealed class Homeward(Vector3[] way, Func<float, float, float> ground) : Elder
{
    private Vector3 _at = way[0], _go; private float _speed = 7, _bank, _own; private int _next = 1, _cool, _flap; private double _was;
    /// <summary>It stands on the ground again.</summary>
    public bool Landed { get; private set; }
    public Vector3 At => _at;
    public Vector3 Go => _go;
    /// <summary>How many points of the way lie behind it.</summary>
    public int Passed => _next - 1;

    public override void Begin(World world)
    {
        var hero = world.Hero; var to = way[1] - way[0]; hero.Lit = false; hero.Yaw = _was = Math.Atan2(to.X, -to.Z); hero.Pitch = .1; hero.Roll = 0; hero.Eye = _at; hero.Feet = _at - new Vector3(0, Tall, 0); Aloft = 1; world.Cut = true; world.Say("wings", _at, who: "hero");
    }
    public override void Tick(World world, in PlayerCommand command)
    {
        if (Landed) return; var hero = world.Hero; Turn(world, command, -1.1f, 1.0f); var ahead = hero.Forward; float dt = World.Dt; var last = way[^1]; float left = Length(last + new Vector3(0, Tall, 0) - _at); bool lands = _next == way.Length - 1 && left < 55;
        if (_cool > 0) _cool--; bool beats = (command.Pressed & (PlayerButtons.Jump | PlayerButtons.Sprint)) != 0 && _cool == 0; if (beats || _flap == 0 && _speed < 11) { _flap = 44; if (beats) { _cool = 44; _speed = MathF.Min(30, _speed + 6.5f); _own = 1; } else _speed += 2; world.Say("wings", _at, ahead, beats ? 1 : .5f, "hero"); }
        if (_flap > 0) _flap--; _own *= .97f; Stroke = 1 - _flap / 44f; float slow = MathF.Max(0, command.MoveY < -.3 ? 1 : 0); _speed = Math.Clamp(_speed - ahead.Y * 8.5f * dt - (_speed - 14) * (.16f + .8f * slow) * dt, 5, 34);
        var want = Scale(ahead, _speed) + new Vector3(0, 3.4f * _own, 0); if (lands) want = Exact.Lerp(want, Scale(last + new Vector3(0, Tall, 0) - _at, MathF.Max(3, left * .42f) / MathF.Max(.2f, left)), Math.Clamp((55 - left) / 30, 0, 1));
        // The wind of the way.
        var (from, to) = (way[_next - 1], way[_next]); var leg = to - from; float part = Math.Clamp(Dot(_at - from, leg) / MathF.Max(1, Dot(leg, leg)), 0, 1); var off = from + Scale(leg, part) - _at; float strays = Length(off); if (strays > 45) want += Scale(off, MathF.Min(14, (strays - 45) * .16f) / strays);
        _go = Exact.Lerp(_go, want, .040f); float gust = .5f * SinCos(world.Tick * .031).Sin + .3f * SinCos(world.Tick * .083).Sin; _at += Scale(_go, dt) + new Vector3(0, gust * dt * MathF.Min(1, Length(world.Air.Wind.X, world.Air.Wind.Y) / 14), 0);
        float low = ground(_at.X, _at.Z) + (lands ? Tall : 5.5f); if (_at.Y < low) { _at.Y += (low - _at.Y) * .2f; if (_go.Y < 0) _go.Y *= .8f; }
        if (_next < way.Length - 1 && (Length((_at - to) with { Y = 0 }) < 34 || part >= 1)) _next++;
        double turn = Math.IEEERemainder(hero.Yaw - _was, Math.Tau); _was = hero.Yaw; _bank += ((float)Math.Clamp(turn * 26, -.55, .55) - _bank) * .05f; hero.Roll = _bank; Aloft = lands ? Math.Clamp((left - 2.5f) / 9, .05f, 1) : 1; hero.Eye = _at; hero.Feet = _at - new Vector3(0, Tall, 0); hero.Speed = Length(_go); hero.Pace = new(_go.X, _go.Z); hero.Grounded = false; Body.Tick(world, this);
        if (lands && left < .9f) { Landed = true; hero.Roll = 0; hero.Pace = default; hero.Place(world, world.Level.Floor(last + new Vector3(0, .4f, 0)), hero.Yaw); world.Say("land", hero.Feet, Vector3.UnitY, .6f, "hero", "ice"); world.Be(new Elder()); }
    }
    private static float Length(float x, float y) => MathF.Sqrt(x * x + y * y);
    public override CameraPose Eyes(World world) { var hero = world.Hero; return new(_at, _at + hero.Forward, (1.36f + .16f * Math.Clamp((_speed - 12) / 20, 0, 1)) * world.Settings.Field / 1.15f, hero.Roll); }
    public override IEnumerable<(string, string)> Prompts(World world) { if (world.Tick < 60 * 14 || _speed < 9) yield return ("jump", "Beat your wings"); }
    public override PlayerCommand Guide(World world) => Toward(world, way[_next] + new Vector3(0, _next == way.Length - 1 ? 6 : 0, 0)) with { MoveY = 0, MoveX = 0, Held = 0, Pressed = _cool == 0 && _speed < 21 ? PlayerButtons.Jump : 0 };
}
