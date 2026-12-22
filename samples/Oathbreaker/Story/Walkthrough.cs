using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static System.MathF;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>
/// Plays the whole game with a player's buttons, from the title to an ending. Set OATH_RUN to walk it:
/// <c>down</c> goes through the crypt and relieves Radu, <c>up</c> goes over the walls and leaves him to the sun. Add
/// <c>-brisk</c> to skip the cutscenes. Without it the recording is a short one that starts the game and walks a little.
/// </summary>
internal static class Walkthrough
{
    private static readonly Lazy<Replay<PlayerCommand>> Run = new(() => Studio.Run is { } way ? Record(way.StartsWith("down"), way.EndsWith("-brisk")) : Studio.Keys is { } keys ? Pressed(keys) : Short());
    public static Replay<PlayerCommand> Replay => Run.Value;

    // Begin, hold the skip button through the opening and walk up the road.
    private static Replay<PlayerCommand> Short()
    {
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        for (int t = 1; t <= 900; t++)
        {
            PlayerButtons At(int tick) => tick is >= 70 and < 76 || tick is > 120 and < 170 ? PlayerButtons.Jump : 0;
            inputs.Add(new(t, new(MoveY: Studio.Stage == null && t > 200 ? 1 : 0, Held: Studio.Stage == null ? At(t) : 0, Pressed: Studio.Stage == null ? At(t) & ~At(t - 1) : 0, Released: Studio.Stage == null ? At(t - 1) & ~At(t) : 0)));
        }
        return new([.. inputs]);
    }

    // "70:down,80-200:jump" as commands.
    private static Replay<PlayerCommand> Pressed(string keys)
    {
        var parts = keys.Split(',').Select(k => k.Split(':')).Select(k => (From: int.Parse(k[0].Split('-')[0]), To: int.Parse(k[0].Split('-')[^1]), Key: k[1])).ToArray(); var inputs = new List<ScheduledInput<PlayerCommand>>(); PlayerButtons before = 0;
        for (int t = 1; t <= parts.Max(p => p.To) + 600; t++)
        {
            PlayerButtons held = 0; int x = 0, y = 0;
            foreach (var (from, to, key) in parts) if (t >= from && t <= to) switch (key) { case "up": y = 1; break; case "down": y = -1; break; case "left": x = -1; break; case "right": x = 1; break; default: held |= Enum.Parse<PlayerButtons>(key, true); break; }
            inputs.Add(new(t, new(x, y, Held: held, Pressed: held & ~before, Released: before & ~held))); before = held;
        }
        return new([.. inputs]);
    }

    public static Replay<PlayerCommand> Record(bool down, bool brisk, int most = 60 * 60 * 25)
    {
        var game = new ProjectGame(); game.Reset(); var walker = new Walker(game, down, brisk); var inputs = new List<ScheduledInput<PlayerCommand>>();
        while (!game.IsComplete && inputs.Count < most && !walker.Lost) { var command = walker.Next(); game.StepCommand(command); inputs.Add(new(inputs.Count + 1, command)); }
        return new([.. inputs]);
    }
}

/// <summary>Sees what a player sees and answers with buttons.</summary>
internal sealed class Walker(ProjectGame game, bool down, bool brisk)
{
    // Where to walk, in order. The way starts over from the nearest reachable point after a death.
    private static readonly Vector3[] Road = [new(.4f, RoadLow, 150), new(.2f, RoadHigh, 86), new(-1.2f, BridgeHeight, 72), new(-1.2f, BridgeHeight, 62), new(0, BridgeHeight, 50), new(0, 0, 36), new(0, 0, 21)];
    private static readonly Vector3[] Down = [new(9, 0, 8), new(15.5f, 0, 6), new(15.5f, CryptFloor, -9.5f), new(11, CryptFloor, -18), new(7, CryptFloor, -22.6f), new(7, 0, -37.6f), new(0, 0, -38.4f)];
    private static readonly Vector3[] Up = [new(-20.6f, 0, 6), new(-23.4f, Walk, 6), new(-23.4f, Walk, -11), new(-25, Walk, -16), new(-12, Walk, -16), new(-8, Gallery, -16), new(-5, 0, -18), new(0, 0, -38.4f)];
    private static readonly Vector3[] Hall = [new(0, 0, -42), new(0, HallFloor, -50), new(0, HallFloor, -64), new(0, HallFloor, -84)];

    private readonly Vector3[] _way = [.. Road, .. down ? Down : Up, .. Hall];
    private int _next, _stuck, _tick, _blow; private Vector3 _was; private PlayerButtons _held;
    /// <summary>Nothing has moved for a long time.</summary>
    public bool Lost => _stuck > 60 * 40;

    public PlayerCommand Next()
    {
        _tick++; var tale = game.Tale; PlayerButtons want = 0; Vector2 move = default; double turn = 0;
        if (tale.Page != null) want = Menu(tale, ref move);
        else if (tale.Phase == Phase.Dead) { want = tale.Age > 100 && _tick % 20 < 6 ? PlayerButtons.Jump : 0; _next = 0; }
        else if (tale.Cutscene != null) want = brisk && tale.Player.Tick > 30 ? PlayerButtons.Jump : 0;
        else if (tale.Phase == Phase.Play) want = Play(tale, ref move, ref turn);
        _stuck = Vector3.Distance(_was, game.World.Hero.Feet) > .6f || tale.Cutscene != null || tale.Phase != Phase.Play ? 0 : _stuck + 1; if (_stuck == 0) _was = game.World.Hero.Feet;
        var command = new PlayerCommand(Math.Round(move.X, 2), Math.Round(move.Y, 2), Math.Round(turn, 3), 0, 0, want, want & ~_held, _held & ~want); _held = want; return command;
    }

    private PlayerButtons Menu(Tale tale, ref Vector2 move)
    {
        if (tale.Clock < 90 || _tick % 24 >= 5) return 0;
        string wish = tale.Page == Page.End ? "Close the book" : tale.Page == Page.Title ? "Begin" : "Go on"; int at = Array.FindIndex(tale.Rows, r => r.Text == wish);
        if (at == tale.Focus || at < 0) return PlayerButtons.Jump; move.Y = at > tale.Focus ? -1 : 1; return 0;
    }

    private PlayerButtons Play(Tale tale, ref Vector2 move, ref double turn)
    {
        var world = game.World; var feet = world.Hero.Feet; float yaw = game.CameraYaw;
        while (_next < _way.Length - 1 && Passed(feet)) _next++;
        var goal = _way[_next]; PlayerButtons want = 0;
        var foe = world.Foes.Where(f => f.Alive && f.Mind != null).MinBy(f => Vector3.Distance(f.Feet, feet));
        if (tale.Choosing) { if (!down) return _tick % 30 < 5 ? PlayerButtons.Interact : 0; if (world.Foes.Find(f => f.Id == "radu") is { } lord) { goal = lord.Feet; if (Vector3.Distance(goal, feet) < 2.4f) return _tick % 30 < 5 ? PlayerButtons.Fire : 0; } }
        else if (foe != null && Vector3.Distance(foe.Feet, feet) < 9 && Abs(foe.Feet.Y - feet.Y) < 2)
        {
            goal = foe.Feet; if (Vector3.Distance(goal, feet) < 2.1f) { _blow = (_blow + 1) % 100; want = _blow % 34 < 4 && _blow < 72 ? PlayerButtons.Fire : _blow > 76 ? PlayerButtons.Aim : 0; goal = feet; Face(foe.Feet - feet, yaw, ref turn); return want; }
        }
        var way = goal - feet; way.Y = 0; if (way.Length() < .1f) return want; way = Vector3.Normalize(way);
        // Turn the view along the way first, and walk relative to it as a player does.
        Face(way, yaw, ref turn); var local = Vector3.Transform(way, Quaternion.Conjugate(Turn.Yaw(yaw))); move = new(local.X, -local.Z);
        if (goal.Y - feet.Y > 1.5f && _stuck > 20) want |= _tick % 40 < 6 ? PlayerButtons.Jump : 0;
        return want;
    }

    private bool Passed(Vector3 feet)
    {
        var goal = _way[_next]; float flat = new Vector2(goal.X - feet.X, goal.Z - feet.Z).Length(); return flat < .5f && Abs(goal.Y - feet.Y) < 1.6f;
    }
    private static void Face(Vector3 way, float yaw, ref double turn) => turn = -Math.Clamp(Turn.Wrap(Atan2(-way.X, -way.Z) - yaw) * .12f, -.06f, .06f);
}
