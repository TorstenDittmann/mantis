using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static System.Math;

namespace MantisProject;

/// <summary>
/// Plays the game with the same buttons as a person: it looks where it goes, creeps when the thing is near, and hits it
/// with a vase when it has to. The recorded run and the tests come from it.
/// </summary>
internal sealed class Pilot(ProjectGame game, int start)
{
    private static readonly Lazy<Replay<PlayerCommand>> Run = new(() => Record(60 * 60 * 12));
    public static Replay<PlayerCommand> Recorded => Run.Value;

    private readonly NavMesh Mesh = new(new(new(.24f, .87f, .24f), .28f), [.. House.Masonry, .. House.Panes, .. House.Slabs, .. House.Rails, .. Furnishing.Solids], House.Ramps);
    private Vector3 _refuge;
    private Vector3 _was;
    private int _fled, _stuck, _aside, _side = 1;
    private NavPath? _path;
    private int _next, _planned, _tap, _wait;
    private readonly Dictionary<int, int> _tries = [];
    private double _yaw, _pitch;

    /// <summary>Play a whole game and keep what was pressed.</summary>
    public static Replay<PlayerCommand> Record(int most, int start = 311, Action<ProjectGame, PlayerCommand>? watch = null)
    {
        var game = new ProjectGame();
        game.Reset();
        var pilot = new Pilot(game, start);
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        while (!game.IsComplete && game.Tick < most)
        {
            var command = pilot.Think();
            inputs.Add(new(game.Tick + 1, command));
            game.StepCommand(command);
            watch?.Invoke(game, command);
        }
        return new([.. inputs]);
    }

    private PlayerCommand Think()
    {
        if (game.Phase is Phase.Title) return Press(game.Tick == start ? Fire : 0);
        if (game.Phase is Phase.Dead) return Press(game.PhaseTicks == 70 ? Fire : 0);
        if (game.Phase != Phase.Play) return Press(0);
        if (_wait > 0) _wait--;
        var hunter = game.Hunter;
        float far = Vector3.Distance(hunter.Feet, game.Feet);
        bool hunted = hunter.Mood is Mood.Chase or Mood.Alert or Mood.Seize or Mood.Reel;
        if (game.Closet >= 0)
        {
            // Out through the gap, after the thing as far as the doors allow.
            var line = hunter.Feet - game.Eye;
            double front = Furnishing.Closets[game.Closet].Out.X > 0 ? PI / 2 : -PI / 2, aim = front + Clamp(IEEERemainder(Atan2(line.X, -line.Z) - front, Tau), -.5, .5);
            _yaw += Clamp(IEEERemainder(aim - _yaw, Tau) * .06, -.05, .05);
            _pitch *= .95;
        }
        if (game.Closet >= 0) return Press(_wait == 0 && !hunted && far > 7 && _tap < game.Tick ? Tap() : 0);
        if (game.LockShare > 0) return Press(0);

        // A thing in the face of the thing buys time, best from close by.
        if (hunted && game.Held != null && hunter.Mood == Mood.Chase && far is > 1.8f and < 3.6f && game.Sees(game.Eye, hunter.Feet + new Vector3(0, .8f, 0)))
        {
            var aim = hunter.Feet + new Vector3(0, .85f + far * .02f, 0);
            var line = Vector3.Normalize(aim - game.Eye);
            bool ready = Abs(Atan2(line.X, -line.Z) - IEEERemainder(_yaw, Tau)) < .1 && Abs(Asin(line.Y) - _pitch) < .12;
            return Command(default, ready ? Fire : 0, 0, aim);
        }
        // Dark is better: it puts out what it passes when nothing is near.
        if (!hunted && far > 5 && _tap < game.Tick && game.Aimed.Kind != Grip.Lamp)
            foreach (var (i, lamp) in game.Lamps.Index())
                if (lamp.Lit && !lamp.Broken && !lamp.Fixed && Vector3.Distance(lamp.Flame, game.Eye) < 1.9f && game.Sees(game.Eye, lamp.Flame + new Vector3(0, .1f, 0)) && _tries.GetValueOrDefault(i) < 60)
                {
                    _tries[i] = _tries.GetValueOrDefault(i) + 1;
                    return Command(default, 0, 0, lamp.Flame - new Vector3(0, .1f, 0));
                }
        if (!hunted && game.Aimed.Kind == Grip.Lamp && _tap < game.Tick && game.Lamps[game.Aimed.Index].Lit) return Command(default, Tap(), 0, game.Lamps[game.Aimed.Index].Flame - new Vector3(0, .1f, 0));

        // Something to throw first, then the keys, then the front door.
        Vector3 goal;
        var use = Grip.Nothing;
        int which = -1;
        if (hunted && game.Held == null && Shelter(far) is { } closet) (goal, use, which) = (Furnishing.Closets[closet].Inside + Furnishing.Closets[closet].Out * 1.1f, Grip.Closet, closet);
        else if (hunted)
        {
            // Away from it, to where the way is shorter than for its claws.
            if (game.Tick >= _fled) (_refuge, _fled) = (hunter.Places.OrderByDescending(p => Vector3.Distance(p, hunter.Feet) - 1.1f * Vector3.Distance(p, game.Feet) - (Vector3.Dot(p - game.Feet, hunter.Feet - game.Feet) > 0 ? 8 : 0)).First(), game.Tick + 80);
            goal = _refuge;
        }
        else if (game.Held == null && Array.FindIndex(game.Items, i => !i.Broken && Vector3.Distance(i.Now.At, game.Feet) < 7 && Near(i.Now.At)) is >= 0 and var item) (goal, use, which) = (game.Items[item].Now.At, Grip.Item, item);
        else if (game.Keys.Where(k => !k.Taken).OrderBy(k => k.Number).FirstOrDefault() is { } key) (goal, use, which) = (key.At, Grip.Key, key.Number);
        else (goal, use) = (new(0, 0, 6.6f), Grip.Exit);

        // Wait in the dark until it has passed.
        bool near = far < 6.5f && !hunted && MathF.Abs(hunter.Feet.Y - game.Feet.Y) < 2.5f && hunter.Mood != Mood.Prelude;
        if (near && far < 4 && game.Exposure < .12f && game.Tick % 1200 < 700) return Command(default, 0, game.Crouched ? 0 : Crouch, null);
        if (game.Aimed.Kind == use && (which < 0 || game.Aimed.Index == which) && _tap < game.Tick) return Command(default, Tap(), 0, Point(goal, use, which));
        var to = Point(goal, use, which);
        // Close enough: only the eyes still have to find it.
        if (use != Grip.Nothing && Vector3.Distance(game.Eye, to) < 1.75f) return Command(default, 0, game.Crouched && !near ? Crouch : 0, to, slow: true);
        if (_path == null || game.Tick >= _planned)
        {
            _path = Mesh.Nearest(goal, 2.5f, out var stand) || Mesh.Nearest(goal with { Y = goal.Y - .8f }, 2.5f, out stand) ? Mesh.FindPath(game.Feet, stand) : null;
            (_next, _planned) = (1, game.Tick + 40);
        }
        if (_path is not { Points.Count: > 1 } path) return Command(default, 0, 0, to);
        while (_next < path.Points.Count - 1 && Flat(path.Points[_next] - game.Feet) < .07f) _next++;
        var way = path.Points[_next] - game.Feet;
        // Open what is in the way.
        foreach (var (i, door) in game.Doors.Index())
            if (door.Blocks && door.Goal < .5f && !door.Front && (door.Need < 0 || game.Keys[door.Need].Taken) && Vector3.Distance(door.Middle, game.Eye) < 1.7f && Vector3.Dot(Vector3.Normalize(door.Middle - game.Eye), Vector3.Normalize(way with { Y = 0 })) > .3f)
                return game.Aimed == new Target(Grip.Door, i) && _tap < game.Tick ? Command(default, Tap(), 0, door.Middle) : Command(default, 0, 0, door.Middle + new Vector3(0, .3f, 0), slow: true);
        // Caught on a corner: a step to the side.
        _stuck = Vector3.Distance(game.Feet, _was) < .002f ? _stuck + 1 : Max(0, _stuck - 1);
        _was = game.Feet;
        if (_stuck > 20) { (_aside, _stuck) = (game.Tick + 16, 0); _side = -_side; }
        if (game.Tick < _aside) way = new Vector3(-way.Z, 0, way.X) * _side - way * .5f;
        return Command(way, 0, near != game.Crouched ? Crouch : 0, null, runs: hunted);
    }

    private Vector3 Point(Vector3 goal, Grip use, int which) => use switch
    {
        Grip.Closet => Furnishing.Closets[which].Box.Center, Grip.Item => goal + Vector3.Transform(game.Items[which].Middle, game.Items[which].Now.Turn), Grip.Exit => new(0, 1.3f, 6.95f), _ => goal
    };
    private int? Shelter(float far)
    {
        for (int i = 0; i < Furnishing.Closets.Length; i++)
            if (Vector3.Distance(game.Feet, Furnishing.Closets[i].Inside) is var way && way < 6 && way < far * 1.2f) return i;
        return null;
    }
    private bool Near(Vector3 at) => Mesh.Nearest(at with { Y = at.Y - .8f }, 1.2f, out var stand) && MathF.Abs(stand.Y - at.Y) < 1.4f && Mesh.FindPath(game.Feet, stand) is { Complete: true, Length: < 9 };
    private float Length(Vector3 at) => Mesh.FindPath(game.Feet, at with { Y = at.Y - .7f })?.Length ?? 99;
    private static float Flat(Vector3 v) => MathF.Sqrt(v.X * v.X + v.Z * v.Z);
    private PlayerButtons Tap() { _tap = game.Tick + 30; return Interact; }
    private PlayerCommand Press(PlayerButtons pressed) => new(0, 0, Round(_yaw, 4), Round(_pitch, 4), 0, pressed, pressed, pressed, AbsoluteLook: true);

    private PlayerCommand Command(Vector3 way, PlayerButtons tap, PlayerButtons also, Vector3? look, bool slow = false, bool runs = false)
    {
        var to = look is { } point ? point - game.Eye : way with { Y = 0 };
        if (Flat(to) > .05f)
        {
            double aim = Atan2(to.X, -to.Z), tilt = look == null ? -.06 : Atan2(to.Y, Flat(to));
            aim += Round((_yaw - aim) / Tau) * Tau;
            _yaw += Clamp((aim - _yaw) * .14, -.09, .09);
            _pitch += Clamp((tilt - _pitch) * .12, -.06, .06);
        }
        if (slow && Flat(to) > .75f) way = to;
        double x = 0, y = 0;
        if (Flat(way) > .02f)
        {
            double heading = Atan2(way.X, -way.Z) - _yaw, share = slow ? .5 : Max(.25, Cos(heading));
            (x, y) = (Round(Sin(heading) * share, 3), Round(Cos(heading) * share, 3));
        }
        var pressed = tap | also;
        return new(x, y, Round(_yaw, 4), Round(_pitch, 4), 0, pressed | (runs ? Sprint : 0), pressed, pressed, AbsoluteLook: true);
    }
}
