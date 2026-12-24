using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static System.Math;

namespace MantisProject;

/// <summary>
/// Plays the game with the same buttons as a person: it follows one man after the other through the house, climbs to the
/// ceiling when it is in his room, and leaves when a lantern finds it. The recorded run and the tests come from it.
/// </summary>
internal sealed class Pilot(ProjectGame game, int start)
{
    private static readonly Lazy<Replay<PlayerCommand>> Run = new(() => Record(60 * 60 * 14));
    public static Replay<PlayerCommand> Recorded => Run.Value;

    private double _yaw = PI, _pitch = -.42;
    private NavPath? _path;
    private int _next, _planned, _hide, _stuck, _leapt, _pressed, _aside, _side = 1;
    private Vector3 _was, _refuge, _pathTo;
    private Man? _target;
    private readonly Random _dice = new(start);
    /// <summary>What it is doing, for whoever watches.</summary>
    public string Plan { get; private set; } = "";

    /// <summary>Play a whole game and keep what was pressed.</summary>
    public static Replay<PlayerCommand> Record(int most, int start = 300, Action<ProjectGame, Pilot>? watch = null)
    {
        var game = new ProjectGame();
        game.Reset();
        var pilot = new Pilot(game, start);
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        while (!game.Ended && game.Tick < most)
        {
            var command = pilot.Think();
            inputs.Add(new(game.Tick + 1, command));
            game.StepCommand(command);
            watch?.Invoke(game, pilot);
        }
        return new([.. inputs]);
    }

    private static Vector3 Flat(Vector3 v) => v with { Y = 0 };
    private bool Ceiling => game.You.Up.Y < -.6f;

    private PlayerCommand Think()
    {
        if (game.Phase == Phase.Title) return Press(game.Tick == start ? Fire : 0);
        if (game.Phase == Phase.Dead) { (_target, _path, _hide, _refuge, _lair) = (null, null, 0, default, default); return Press(game.PhaseTicks == 130 ? Fire : 0); }
        if (game.Phase != Phase.Play) return Press(0);
        var you = game.You;
        if (game.Deed != Deed.None || you.Flies) { Plan = "act"; return Press(0); }

        var men = game.Men.Where(m => m.Free).ToArray();
        if (game.Aimed.Kind == Grip.Heart && game.Heart is { Home: false, Carrier: null, Taken: false }) return Tap(Interact);
        // In the light, or seen by somebody with a light: away.
        bool found = men.Any(m => m.Knows && m.Lit && Vector3.Distance(m.Feet, you.At) < 10);
        if (game.Beam > .3f && game.Health < .85f || found || game.Health < .4f && men.Any(m => m.Lit && Vector3.Distance(m.Feet, you.At) < 6))
        {
            if (_hide < game.Tick) _refuge = Refuge(men);
            _hide = game.Tick + 200;
        }
        if (_hide > game.Tick || game.Health < .5f)
        {
            Plan = "hide";
            if (_refuge == default || Flat(you.At - _refuge).Length() < 2.5f && men.Any(m => Vector3.Distance(m.Feet, you.At) < 4.5f)) _refuge = Refuge(men);
            if (game.Carried != null) return Tap(Interact);
            return Lurk(_refuge, true);
        }

        if (game.Carried is { })
        {
            Plan = "carry";
            // The dead at the living, or up under the ceiling where they find him.
            var close = men.Where(m => m.Lit && Vector3.Distance(m.Chest, you.At) is > 2 and < 8 && game.Sees(you.At, m.Chest)).MinBy(m => Vector3.Distance(m.Chest, you.At));
            if (close != null) return Shot(close.Chest);
            return Tap(Interact);
        }
        if (men.Length == 0)
        {
            Plan = "wait";
            // Between the visits it puts out what still burns, and then waits where the stairs are.
            for (int i = 0; i < game.Lamps.Length; i++)
                if (game.Lamps[i] is { Lit: true, Broken: false } lamp && lamp.Plan.Name is not ("fire" or "chandelier")) return Douse(i);
            return Lurk(new(-8.5f, House.Upper, -1), false);
        }
        // A light within reach is a light too many.
        if (game.Aimed.Kind == Grip.Lamp && game.Lamps[game.Aimed.Index].Plan.Name != "chandelier" && !men.Any(m => Vector3.Distance(m.Feet, you.At) < 3.5f)) return Tap(Interact);

        // Over their heads in the hall nobody looks for it. It lets them pass.
        if (Ceiling && you.At.Y > 7.8f && _hide < game.Tick && men.Any(m => Company(m) > 0 && House.At(m.Feet + new Vector3(0, .4f, 0)) is Zone.Hall or Zone.Outside))
        {
            Plan = "above";
            return Command(0, 0, 0, men[0].Chest);
        }

        if (_target is not { Free: true } || game.Tick % 60 == 0) _target = men.MinBy(Worth);
        var man = _target!;
        var to = man.Chest - you.At;
        float flat = Flat(to).Length(), far = to.Length();
        bool sees = game.Sees(you.At, man.Chest);
        int company = Company(man);
        bool urgent = man.HasHeart || man.Mode is Mode.Stagger or Mode.Cower;

        // Whoever is in reach, if nobody would hold a light on it.
        if (game.Prey is { Ready: false } prey)
        {
            float reach = Vector3.Distance(prey.Chest, you.At);
            bool above = Ceiling && Flat(prey.Chest - you.At).Length() < 1.4f, behind = Vector3.Dot(Vector3.Normalize(you.At - prey.Head), prey.Look) < .15f;
            if (above && !men.Any(m => m.Knows) || (Company(prey) == 0 || urgent && prey == man) && (above || reach < 4.4f && (behind || !prey.Lit || prey.Mode is Mode.Stagger or Mode.Cower or Mode.Flee))) { Plan = $"take {prey.Who.Name}"; return Tap(Fire, prey.Chest); }
        }
        // Something hard for his lantern.
        if (game.Held != null && sees && man.Lit && far is > 2.5f and < 8) { Plan = "throw"; return Shot(man.Chest); }

        bool same = House.At(man.Feet + new Vector3(0, .4f, 0)) == House.At(you.At) && Abs(Man.Floor(you.At) - man.Feet.Y) < 1.5f;
        if (company == 0) _patience = 0;
        else _patience++;
        // After a while in the dark it dares to go above them.
        if (company > 0 && !urgent && !(_patience > 800 && _patience % 2400 > 800))
        {
            // Too many lights. It waits in the dark next door, and its voice brings one of them.
            Plan = "lurk";
            var closest = men.MinBy(m => Vector3.Distance(m.Feet, you.At))!;
            float near = Vector3.Distance(closest.Feet, you.At);
            if (closest.Mode == Mode.Check && near < 7 && Company(closest) == 0) { _target = man = closest; to = man.Chest - you.At; flat = Flat(to).Length(); same = true; }
            else
            {
                if (_lair == default || game.Tick > _lairAt + 1500 || men.Count(m => Vector3.Distance(m.Feet, _lair) < 5) > 1) (_lair, _lairAt) = (Lair(men), game.Tick);
                if (Ceiling && game.CanCall && Flat(you.At - _lair).Length() < 1 && near is > 4 and < 13 && closest.Mode == Mode.Work && game.WaveTicks > 660) return Tap(Reload);
                return Lurk(_lair, false);
            }
        }
        _lair = default;
        Plan = $"stalk {man.Who.Name}";
        if (same && man.Mode is not (Mode.Flee or Mode.Cower))
        {
            if (!Ceiling) return Leap(1.15);
            var over = man.Feet + man.Ahead * man.Moved * .35f;
            // Not in front of his light. Wait for his back.
            bool shows = men.Any(m => m.Lit && Vector3.Dot(Vector3.Normalize(you.At - m.Head), m.Look) > .8f && Vector3.Distance(m.Head, you.At) < 9 && game.Sees(m.Head, you.At));
            if (shows && flat > 2) return Toward(you.At + Vector3.Cross(Vector3.UnitY, Flat(to)) * _side, false, 1);
            return Toward(over, flat > 4 && man.Moved > 1, flat < .35f ? 0 : 1, man.Chest);
        }
        // A light comes this way. Up, over its edge.
        if (men.Any(m => m.Lit && Vector3.Dot(Vector3.Normalize(you.At - m.Head), m.Look) > .7f && Vector3.Distance(m.Head, you.At) < 8 && game.Sees(m.Head, you.At)))
        {
            if (!Ceiling) return Leap(1.15);
            if (_lair == default) _lair = Lair(men);
            return Command(0, 0, 0, man.Chest);
        }
        return Go(man.Feet, far > 9 || man.Mode == Mode.Flee || man.HasHeart);
    }
    private Vector3 _lair;
    private int _lairAt, _patience;

    /// <summary>How many others would see what happens to him.</summary>
    private int Company(Man man) => game.Men.Count(m => m != man && m.Free && m.Lit && Vector3.Distance(m.Feet, man.Feet) < 6 && game.Sees(m.Head, man.Chest));

    private float Worth(Man man)
    {
        float far = Vector3.Distance(man.Feet, game.You.At) + (Abs(man.Feet.Y - Man.Floor(game.You.At)) > 2 ? 9 : 0) + 12 * Company(man);
        if (man.HasHeart) far -= 60;
        if (!man.Lit) far -= 5;
        if (man.Mode is Mode.Hunt) far += 12;
        if (man.Mode is Mode.Flee) far -= 6;
        return far - (man == _target ? 4 : 0);
    }

    private static readonly Vector3[] Rooms = [.. House.Rooms.Skip(1).Select(r => ((r.Min + r.Max) / 2) with { Y = r.Min.Y }).Select(at => Man.Mesh.Nearest(at, 3, out var stand) ? stand : at)];
    private float Way(Vector3 at) => Vector3.Distance(at, game.You.At) + (Abs(at.Y - Man.Floor(game.You.At)) > 2 ? 9 : 0);
    private Vector3 Refuge(Man[] men) => Rooms.MaxBy(at => men.Select(m => Min(14, Vector3.Distance(m.Feet, at))).DefaultIfEmpty(14).Min() - .45f * Way(at));
    /// <summary>A dark room close to them, but not theirs.</summary>
    private Vector3 Lair(Man[] men) => Rooms.MinBy(at => { float near = men.Min(m => Vector3.Distance(m.Feet, at)); return Abs(near - 8.5f) * 1.5f + .5f * Way(at) + 14 * game.LightAt(at + new Vector3(0, 3, 0)) + men.Sum(m => Abs(m.Feet.Y - at.Y) > 2 ? 3 : 0); });

    /// <summary>Go somewhere and hang from the ceiling there.</summary>
    private PlayerCommand Lurk(Vector3 at, bool rush)
    {
        if (Flat(at - game.You.At).Length() > (Ceiling ? 1.6f : .9f) || Abs(Man.Floor(game.You.At) - at.Y) > 1.5f) return Go(at, rush);
        return Ceiling ? Command(0, 0, 0, game.Men.Where(m => m.Free).Select(m => m.Chest).DefaultIfEmpty(at).MinBy(c => Vector3.Distance(c, at))) : Leap(1.15);
    }

    private PlayerCommand Douse(int index)
    {
        var lamp = game.Lamps[index];
        if (game.Aimed.Kind == Grip.Lamp && game.Aimed.Index == index) return Tap(Interact);
        return Go(lamp.Plan.At with { Y = Man.Floor(lamp.Plan.At + new Vector3(0, .2f, 0)) }, false, lamp.Flame);
    }

    /// <summary>Along the floor to a place somewhere in the house.</summary>
    private PlayerCommand Go(Vector3 to, bool rush, Vector3? look = null)
    {
        var you = game.You;
        // From the roof of the hall it goes over the edge and down a wall. A leap would end between them.
        if (you.At.Y > 5 && House.At(you.At) == Zone.Hall && you.Up.Y < .5f) return Toward(new(you.At.X < 0 ? -9 : 9, 0, Math.Clamp(you.At.Z, 1f, 4f)), rush, 1);
        if (Ceiling || game.You.Up.Y < .5f && game.Tick < _aside) return Leap(-1.2);
        var feet = you.At - new Vector3(0, .3f, 0);
        if (_path == null || game.Tick > _planned + 70 || Vector3.Distance(_pathTo, to) > 1.5f)
        {
            (_planned, _pathTo, _next) = (game.Tick, to, feet.Y > Man.Floor(feet + new Vector3(0, .3f, 0)) + .35f ? 0 : 1);
            // From a table or a shelf it has to get down first.
            _path = Man.Mesh.Nearest(feet with { Y = Man.Floor(feet + new Vector3(0, .3f, 0)) }, 3, out var from) && Man.Mesh.Nearest(to, 2, out var stand) ? Man.Mesh.FindPath(from, stand) : null;
        }
        if (_path == null || _path.Points.Count < 2) return Toward(to, rush, 1, look);
        while (_next < _path.Points.Count - 1 && Flat(_path.Points[_next] - feet).Length() < .45f) _next++;
        var goal = _path.Points[_next];
        if (_next == _path.Points.Count - 1 && Flat(goal - feet).Length() < .3f) return look is { } at ? Command(0, 0, 0, at) : Press(0);
        return Toward(goal, rush, 1, look is { } l && Vector3.Distance(l, you.At) < 2.5f ? l : null);
    }

    /// <summary>Crawl toward a place, with the eyes on it or on something else.</summary>
    private PlayerCommand Toward(Vector3 to, bool rush, float speed, Vector3? look = null)
    {
        var way = Flat(to - game.You.At);
        // Whoever does not get anywhere tries another way around.
        if (game.Tick % 40 == 0)
        {
            _stuck = speed > 0 && Vector3.Distance(_was, game.You.At) < .35f ? _stuck + 1 : 0;
            _was = game.You.At;
            if (_stuck >= 2) { (_aside, _side, _stuck, _path) = (game.Tick + 45, -_side, 0, null); }
        }
        if (way.Length() < .05f) way = game.You.Ahead;
        double heading = Exact.Atan2(way.X, -way.Z);
        if (game.Tick < _aside) heading += _side * 1.4;
        var eyes = look ?? game.You.At + Vector3.Normalize(way) * 4 + new Vector3(0, Ceiling ? -2.4f : -.1f, 0);
        var line = eyes - game.Camera.Eye;
        Aim(look == null ? heading : Exact.Atan2(line.X, -line.Z), look == null ? Ceiling ? -.45 : -.22 : Exact.Asin(Clamp(line.Y / Max(.01f, line.Length()), -1, 1)));
        double off = heading - _yaw;
        var (side, ahead) = Exact.SinCos(off);
        return new(side * speed, ahead * speed, _yaw, _pitch, 0, rush ? Sprint : 0, 0, 0, AbsoluteLook: true);
    }

    private void Aim(double yaw, double pitch, double quick = 1)
    {
        double turn = IEEERemainder(yaw - _yaw, Tau);
        _yaw += Clamp(turn * .16, -.075, .075) * quick;
        _pitch += Clamp((Clamp(pitch, -1.25, 1.15) - _pitch) * .14, -.06, .06) * quick;
    }

    /// <summary>Look up or down, and leap there.</summary>
    private PlayerCommand Leap(double pitch)
    {
        Aim(_yaw, pitch, 1.6);
        bool ready = Abs(_pitch - pitch) < .16 && game.Tick > _leapt + 30;
        if (!ready) return new(0, 0, _yaw, _pitch, 0, 0, 0, 0, AbsoluteLook: true);
        _leapt = game.Tick;
        return new(0, 0, _yaw, _pitch, 0, Jump, Jump, 0, AbsoluteLook: true);
    }

    private PlayerCommand Command(double x, double y, PlayerButtons pressed, Vector3 look)
    {
        var line = look - game.Camera.Eye;
        Aim(Exact.Atan2(line.X, -line.Z), Exact.Asin(Clamp(line.Y / Max(.01f, line.Length()), -1, 1)), 1.5);
        return new(x, y, _yaw, _pitch, 0, pressed, pressed, 0, AbsoluteLook: true);
    }

    /// <summary>Throw what it holds, once the eyes are on the mark.</summary>
    private PlayerCommand Shot(Vector3 at)
    {
        var line = Vector3.Normalize(at - game.Camera.Eye);
        bool ready = Vector3.Dot(line, game.Camera.Way) > .995f;
        return Command(0, 0, ready ? Fire : 0, at);
    }

    private PlayerCommand Tap(PlayerButtons button, Vector3? look = null)
    {
        bool now = game.Tick > _pressed + 12;
        if (now) _pressed = game.Tick;
        return look is { } at ? Command(0, 0, now ? button : 0, at) : Press(now ? button : 0);
    }

    private PlayerCommand Press(PlayerButtons pressed) => new(0, 0, _yaw, _pitch, 0, pressed, pressed, 0, AbsoluteLook: true);
}
