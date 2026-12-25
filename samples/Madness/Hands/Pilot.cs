using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>The one who plays by himself on foot. He follows the goals, and the tests of the game follow him.</summary>
internal partial class Walk
{
    /// <summary>Turn the eyes toward a point as fast as a calm player does.</summary>
    public static PlayerCommand Toward(World world, Vector3 at)
    {
        var way = at - world.Hero.Eye; return Look(world, Math.Atan2(way.X, -way.Z), Math.Atan2(way.Y, Math.Sqrt(way.X * way.X + way.Z * way.Z)));
    }
    /// <summary>The same for a direction.</summary>
    public static PlayerCommand Look(World world, double yaw, double pitch)
    {
        double turn = yaw - world.Hero.Yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau; return new(LookX: Math.Round(Math.Clamp(turn * .2, -.09, .09), 4), LookY: Math.Round(Math.Clamp((pitch - world.Hero.Pitch) * .2, -.06, .06), 4));
    }

    private Goal? _goal; private Vector3[] _way = []; private int _passed, _stuck, _vain; private Vector3 _was;
    public override PlayerCommand Guide(World world)
    {
        var hero = world.Hero; if (Person.Help(world) is { } help) return help; if (world.Arms.Guide(world) is { } fight) return fight; if (world.Goal is not { At: { } end } goal) return default; var toys = world.Level.Toys;
        // Whoever does not get on looks for another way first, and only then does he jump at what is before him.
        if (goal != _goal || _stuck is 40 or > 240) { if (goal.Text != _goal?.Text) _vain = 0; (_goal, _passed, _stuck) = (goal, 0, goal == _goal && _stuck == 40 ? 41 : 0); _way = goal.Way ?? Paths.Find(world.Level, hero.Feet, end, goal.Handle != null ? 1.5f : .4f, goal.Handle != null, 24000 >> _vain); _vain = _way.Length > 0 ? 0 : Math.Min(_vain + 1, 4); }
        var way = _way; while (_passed < way.Length && hero.Flat(way[_passed]) is var off && off < (_passed + 1 < way.Length ? .45f : .7f) && (off < .2f || _passed + 1 == way.Length || Paths.Open(world.Level, hero.Feet, way[_passed + 1]))) _passed++;
        bool last = _passed >= way.Length; var at = last ? end : way[_passed]; var handle = goal.Handle is { } id ? world.Level.Handle(id) : null; if (last && handle != null) at = handle.At;
        // Something to throw at: fetch the nearest loose thing, and throw from where it carries.
        Thing? fetch = goal.Handle != null ? toys.Thing(goal.Handle) : null; if (fetch != null && last) at = fetch.At;
        if (last && toys.Marks.Find(m => m.Id == goal.Handle) is { } mark)
        {
            var to = mark.At(); if (hero.Carries is not { } load) { float near = float.MaxValue; foreach (var thing in toys.Things) if (!thing.Gone && thing.Loose && !thing.Flies && !thing.Sort.Heavy && hero.Flat(thing.At) is var d && d < near) (near, fetch) = (d, thing); if (fetch != null) at = fetch.At; }
            else if (hero.Flat(to) < 11 && world.Level.Sees(hero.Eye, to - Scale(to - hero.Eye, .1f)))
            {
                // As high as gravity asks for on the way.
                var off = to - hero.Eye; double flat = Math.Sqrt(off.X * off.X + off.Z * off.Z), v = 14 - 2 * Math.Min(2, load.Sort.Weight), g = 9.81, root = v * v * v * v - g * (g * flat * flat + 2 * off.Y * v * v), pitch = Math.Atan2(v * v - Math.Sqrt(Math.Max(0, root)), g * flat) - .12; var aim = Look(world, Math.Atan2(off.X, -off.Z), pitch);
                return aim with { Pressed = Math.Abs(aim.LookX) < .003 && Math.Abs(aim.LookY) < .003 && hero.Speed < .3f ? PlayerButtons.Fire : 0 };
            }
            else at = to; handle = null;
        }
        float stop = handle != null ? handle.Reach * .75f : .4f; var way3 = at - hero.Eye; bool there = last && (fetch != null ? Length(way3) < 1.9f : handle != null ? Length(way3) < stop : hero.Flat(at) < stop);
        var command = Toward(world, there ? at : new(at.X, hero.Eye.Y + (handle != null && hero.Flat(at) < 4 ? at.Y - hero.Eye.Y : 0), at.Z));
        if (there) return handle == null && fetch == null ? command : command with { Held = PlayerButtons.Interact, Pressed = (fetch != null ? Loose == fetch : Aimed == handle) && world.Tick % 20 == 0 ? PlayerButtons.Interact : 0, MoveY = handle != null && Aimed != handle && world.Tick % 90 > 60 ? hero.Flat(at) < .7f ? -.7 : .5 : 0 };
        _stuck = hero.Flat(_was) > .5f ? 0 : _stuck + 1; if (_stuck == 0) _was = hero.Feet; bool leap = _stuck > 40;
        // Bend down where only a lower body fits, and get up behind it.
        var step = Direction(hero.Yaw, 0); PlayerButtons bow = 0; bool upright = Hero.Fits(world, Posture.Stand, hero.Feet + Scale(step, .5f), .5f);
        if (world.Tick % 8 == 0 && hero.Grounded && !hero.Slides) { if (!hero.Crouched && !toys.Narrow(hero.Feet) && !toys.Narrow(hero.Feet + Scale(step, .9f)) && !upright && Hero.Fits(world, Posture.Crawl, hero.Feet + Scale(step, .5f), .3f)) bow = PlayerButtons.Crouch; else if (hero.Crouched && upright && Hero.Fits(world, Posture.Stand, hero.Feet) && Hero.Fits(world, Posture.Stand, hero.Feet + Scale(step, 1), .5f)) bow = PlayerButtons.Crouch; }
        if (hero.Crouched) leap &= _stuck > 90; var held = hero.Flat(at) > 12 && !hero.Crouched && world.Needs.Breath > (hero.Speed > 3 ? .1f : .5f) ? PlayerButtons.Sprint : leap && _stuck % 60 < 20 ? PlayerButtons.Jump : 0;
        if (Aimed == null && toys.Rail(hero.Feet + new Vector3(0, 1, 0), 1.1f) != null && Length(new(world.Air.Wind.X, 0, world.Air.Wind.Y)) > 13) held |= PlayerButtons.Interact;
        return command with { MoveY = Math.Abs(command.LookX) > .08 ? .3 : 1, MoveX = leap ? _stuck / 90 % 2 == 0 ? .7 : -.7 : 0, Held = held, Pressed = bow | (leap && _stuck % 40 == 0 ? PlayerButtons.Jump : 0) };
    }
}
