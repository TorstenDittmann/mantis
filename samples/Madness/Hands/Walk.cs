using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>On foot. A plain first version: Hands makes it a body.</summary>
/// <param name="eyes">How high the eyes are.</param>
internal sealed class Walk(float eyes = Hero.EyeHeight) : Role
{
    public const float Pace = 1.9f, Run = 4.2f, Low = 1.0f;
    private readonly float _tall = eyes; private float _stride, _eye = eyes, _height; private int _hold; private Handle? _held;

    /// <summary>What the hands would do now, or null, and how far they are with it, from 0 to 1.</summary>
    public Handle? Aimed { get; private set; }
    public float Share => Aimed is { Hold: > 0 } h ? Math.Clamp(_hold / (h.Hold * 60), 0, 1) : 0;

    public override void Begin(World world)
    {
        // Whoever climbs out of a plane or a boat stands on the ground next to it.
        var hero = world.Hero; hero.Roll = 0; if (hero.Capsule == null || Length(hero.Capsule.Feet - hero.Feet) > .1f) hero.Place(world, hero.Feet, hero.Yaw); _height = hero.Feet.Y;
    }

    public override void Tick(World world, in PlayerCommand command)
    {
        var hero = world.Hero; var body = hero.Capsule!; Turn(world, command);
        if ((command.Pressed & PlayerButtons.Crouch) != 0) hero.Crouched = !hero.Crouched;
        bool runs = (command.Held & PlayerButtons.Sprint) != 0 && command.MoveY > .3 && world.Needs.Breath > .05f; if (runs) hero.Crouched = false;
        var (s, c) = SinCos(hero.Yaw); float x = (float)command.MoveX, y = (float)command.MoveY, length = MathF.Sqrt(x * x + y * y);
        float speed = (hero.Crouched ? Low : runs ? Run : Pace) / MathF.Max(1, length) * (y < 0 ? .75f : 1);
        var before = body.Feet; bool air = !body.Grounded; float fall = body.Velocity.Y;
        body.Move(new(new((s * y + c * x) * speed, (-c * y + s * x) * speed), (command.Pressed & PlayerButtons.Jump) != 0 && body.Grounded, (command.Held & PlayerButtons.Jump) != 0));
        hero.Feet = body.Feet; hero.Grounded = body.Grounded; float dx = hero.Feet.X - before.X, dz = hero.Feet.Z - before.Z; hero.Speed = MathF.Sqrt(dx * dx + dz * dz) / World.Dt; hero.Noise *= .95f;
        var stuff = world.Level.Of(body.Ground, hero.Feet);
        if (air && body.Grounded && fall < -2) world.Say("land", hero.Feet, Vector3.UnitY, -fall / 6, "hero", stuff.ToString().ToLowerInvariant());
        if (body.Grounded && (_stride += hero.Speed * World.Dt / (runs ? 1.05f : .72f)) >= 1) { _stride -= 1; hero.Noise = MathF.Max(hero.Noise, hero.Crouched ? 2 : runs ? 16 : 7); world.Say("step", hero.Feet, Vector3.UnitY, runs ? 1 : hero.Crouched ? .3f : .6f, "hero", stuff.ToString().ToLowerInvariant()); }
        if ((command.Pressed & PlayerButtons.Use) != 0) { hero.Lit = !hero.Lit; world.Say("click", hero.Eye, who: "hero"); }
        _eye += ((hero.Crouched ? _tall * .63f : _tall) - _eye) * .15f; _height += (hero.Feet.Y - _height) * (body.Grounded ? .3f : 1); hero.Eye = new(hero.Feet.X, _height + _eye, hero.Feet.Z);
        world.Arms.Tick(world, command); if (hero.Feet.Y < -400) world.Lose("fell"); Grasp(world, command);
    }

    private void Grasp(World world, in PlayerCommand command)
    {
        var hero = world.Hero; var ahead = hero.Forward; Aimed = null; float best = .80f;
        foreach (var handle in world.Level.Handles)
        {
            if (!handle.Open(world)) continue; var way = handle.At - hero.Eye; float far = Length(way); if (far > handle.Reach) continue;
            float fit = far < .4f ? 1 : Dot(way, ahead) / far; if (fit > best) (best, Aimed) = (fit, handle);
        }
        bool holds = (command.Held & PlayerButtons.Interact) != 0, pressed = (command.Pressed & PlayerButtons.Interact) != 0;
        if (Aimed != _held) (_held, _hold) = (Aimed, 0); if (Aimed == null || !holds) { _hold = Math.Max(0, _hold - 2); return; }
        if (Aimed.Hold > 0 ? ++_hold < Aimed.Hold * 60 : !pressed) return;
        var done = Aimed; done.Used = true; (_hold, _held) = (0, null); world.Say("use", done.At, who: done.Id, what: done.Grip); done.Use?.Invoke(world);
    }

    public override IEnumerable<(string, string)> Prompts(World world) => Aimed is { } a ? [("interact", Share > 0 ? $"{a.Text}  {(int)(Share * 100)} %" : a.Text)] : [];

    // ---- The one who plays by itself

    /// <summary>Turn the eyes toward a point as fast as a calm player does.</summary>
    public static PlayerCommand Toward(World world, Vector3 at)
    {
        var way = at - world.Hero.Eye; double yaw = Math.Atan2(way.X, -way.Z), pitch = Math.Atan2(way.Y, Math.Sqrt(way.X * way.X + way.Z * way.Z)), turn = yaw - world.Hero.Yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau;
        return new(LookX: Math.Round(Math.Clamp(turn * .2, -.09, .09), 4), LookY: Math.Round(Math.Clamp((pitch - world.Hero.Pitch) * .2, -.06, .06), 4));
    }

    // Shoot at whoever attacks and can be seen, and step back from whoever is close.
    private static PlayerCommand? Fight(World world)
    {
        Being? foe = null; float near = 40; foreach (var being in world.Beings) if (being.Foe) { float far = Length(being.Head - world.Hero.Eye); if (far < near && world.Level.Sees(world.Hero.Eye, being.Feet + new Vector3(0, being.Tall * .6f, 0))) (foe, near) = (being, far); }
        if (foe == null || world.Arms.Has.Count == 0) return null; var arms = world.Arms; bool dry = arms.Now is { Holds: > 0 } && arms.Rounds is (0, 0), spare = arms.Has.Any(w => w != arms.Now); if (dry && spare && world.Tick % 40 == 0) return new(Pressed: PlayerButtons.Vault);
        var command = Toward(world, foe.Feet + new Vector3(0, foe.Tall * .6f, 0)); bool on = Math.Abs(command.LookX) < .006 && Math.Abs(command.LookY) < .006; return command with { MoveY = arms.Now!.Holds == 0 ? near > 1.6f ? 1 : 0 : near < 5 ? -1 : 0, MoveX = near < 6 ? world.Tick / 90 % 2 == 0 ? .6 : -.6 : 0, Held = PlayerButtons.Aim, Pressed = on && arms.Wait == 0 ? PlayerButtons.Fire : 0 };
    }

    private Goal? _goal; private Vector3[] _way = []; private int _passed, _stuck; private Vector3 _was;
    public override PlayerCommand Guide(World world)
    {
        var hero = world.Hero; if (Person.Help(world) is { } help) return help; if (Fight(world) is { } fight) return fight; if (world.Goal is not { At: { } end } goal) return default;
        if (goal != _goal || _stuck > 240) { (_goal, _passed, _stuck) = (goal, 0, 0); _way = goal.Way ?? Paths.Find(world.Level, hero.Feet, end, goal.Handle != null ? 1.5f : .4f, goal.Handle != null); } var way = _way; while (_passed < way.Length && hero.Flat(way[_passed]) < (_passed + 1 < way.Length ? .45f : .7f)) _passed++;
        bool last = _passed >= way.Length; var at = last ? end : way[_passed]; var handle = goal.Handle is { } id ? world.Level.Handle(id) : null; if (last && handle != null) at = handle.At;
        float stop = handle != null ? handle.Reach * .75f : .4f; var way3 = at - hero.Eye; bool there = last && (handle != null ? Length(way3) < stop : hero.Flat(at) < stop);
        var command = Toward(world, there ? at : new(at.X, hero.Eye.Y + (handle != null && hero.Flat(at) < 4 ? at.Y - hero.Eye.Y : 0), at.Z)); if (there) return handle == null ? command : command with { Held = PlayerButtons.Interact, Pressed = Aimed == handle && world.Tick % 20 == 0 ? PlayerButtons.Interact : 0 };
        _stuck = hero.Flat(_was) > .5f ? 0 : _stuck + 1; if (_stuck == 0) _was = hero.Feet; bool leap = _stuck > 40;
        return command with { MoveY = Math.Abs(command.LookX) > .08 ? .3 : 1, MoveX = leap ? _stuck / 90 % 2 == 0 ? .7 : -.7 : 0, Held = hero.Flat(at) > 12 && world.Needs.Breath > (hero.Speed > 3 ? .1f : .5f) ? PlayerButtons.Sprint : leap && _stuck % 60 < 20 ? PlayerButtons.Jump : 0, Pressed = leap && _stuck % 40 == 0 ? PlayerButtons.Jump : 0 };
    }
}
