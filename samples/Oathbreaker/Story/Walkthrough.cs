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
internal sealed class Walker(ProjectGame game, bool down, bool brisk, float skill = .95f, int seed = 7)
{
    // Where to walk, in order. The way starts over from the nearest reachable point after a death.
    private static readonly Vector3[] Road = [new(.4f, RoadLow, 150), new(.2f, RoadHigh, 86), new(-1.2f, BridgeHeight, 72), new(-1.2f, BridgeHeight, 62), new(0, BridgeHeight, 50), new(0, 0, 36), new(0, 0, 21)];
    private static readonly Vector3[] Down = [new(9, 0, 8), new(15.5f, 0, 6), new(15.5f, CryptFloor, -9.5f), new(11, CryptFloor, -18), new(7, CryptFloor, -22.6f), new(7, 0, -37.6f), new(0, 0, -38.4f)];
    private static readonly Vector3[] Up = [new(-20.6f, 0, 7.4f), new(-21.6f, Ledges[0], 7.4f), new(-21.6f, Ledges[1], 4.4f), new(-23.4f, Walk, 4.4f), new(-23.4f, Walk, -11), new(-23.4f, Walk, -13.4f), new(-25, Walk, -16), new(-12, Walk, -16), new(-8, Gallery, -16), new(-5, 0, -18), new(0, 0, -38.4f)];
    private static readonly Vector3[] Hall = [new(0, 0, -42), new(0, HallFloor, -50), new(0, HallFloor, -64), new(0, HallFloor, -84)];

    private readonly Vector3[] _way = [.. Road, .. down ? Down : Up, .. Hall];
    private int _next = -1, _stuck, _tick; private Vector3 _was; private PlayerButtons _held;
    /// <summary>Nothing has moved for a long time.</summary>
    public bool Lost => _stuck > 60 * 40;
    public Vector3 Goal => _way[Math.Max(0, _next)];

    public PlayerCommand Next()
    {
        _tick++; var tale = game.Tale; PlayerButtons want = 0; Vector2 move = default; double turn = 0, lean = 0;
        if (tale.Page != null) want = Menu(tale, ref move);
        else if (tale.Phase == Phase.Dead) { want = tale.Age > 100 && _tick % 20 < 6 ? PlayerButtons.Jump : 0; _next = -1; }
        else if (tale.Cutscene != null) want = brisk && tale.Player.Tick > 30 ? PlayerButtons.Jump : 0;
        else if (tale.Phase == Phase.Play) want = Play(tale, ref move, ref turn, ref lean);
        _stuck = Vector3.Distance(_was, game.World.Hero.Feet) > .6f || tale.Cutscene != null || tale.Phase != Phase.Play ? 0 : _stuck + 1; if (_stuck == 0) _was = game.World.Hero.Feet;
        var command = new PlayerCommand(Math.Round(move.X, 2), Math.Round(move.Y, 2), Math.Round(turn, 3), 0, lean, want, want & ~_held, _held & ~want); _held = want; return command;
    }

    private PlayerButtons Menu(Tale tale, ref Vector2 move)
    {
        if (tale.Clock < 90 || _tick % 24 >= 5) return 0;
        string wish = tale.Page == Page.End ? "Close the book" : tale.Page == Page.Title ? "Begin" : "Go on"; int at = Array.FindIndex(tale.Rows, r => r.Text == wish);
        if (at == tale.Focus || at < 0) return PlayerButtons.Jump; move.Y = at > tale.Focus ? -1 : 1; return 0;
    }

    private PlayerButtons Play(Tale tale, ref Vector2 move, ref double turn, ref double lean)
    {
        var world = game.World; var hero = world.Hero; var feet = hero.Feet; float yaw = game.StickYaw;
        if (_next < 0) _next = Enumerable.Range(0, _way.Length).MinBy(i => Vector3.Distance(_way[i], feet) + 9 * Abs(_way[i].Y - feet.Y));
        while (_next < _way.Length - 1 && Passed(feet)) _next++;
        // Fallen off a climb: begin again below.
        while (_next > 0 && hero.Doing == Doing.Free && _way[_next].Y - feet.Y > Climb.Tallest && _way[_next - 1].Y > feet.Y + 1) _next--;
        var goal = _way[_next]; PlayerButtons want = 0; bool runs = false;
        if (tale.Choosing) { if (!down) return _tick % 30 < 5 ? PlayerButtons.Interact : 0; if (world.Foes.Find(f => f.Id == "radu") is { } lord) { goal = lord.Feet; if (Vector3.Distance(goal, feet) < 2.4f) return _tick % 30 < 5 ? PlayerButtons.Fire : 0; } }
        else if (world.Foes.Where(Heeds).MinBy(f => Vector3.Distance(f.Feet, feet)) is { } foe)
        {
            // The fight's own bot decides, and its will is pressed on the player's buttons. It may not touch the game itself.
            var was = hero.Target; var will = _bot.Think(hero, world); hero.Target = was; if (tale.Marked == null && Vector3.Distance(foe.Feet, feet) < 7 && _tick % 24 < 3) lean = -1; if (tale.Marked == null) Face(foe.Feet - feet, yaw, ref turn); move = Stick(new(will.Move.X, 0, will.Move.Y), yaw); if (will.Pace == Pace.Walk) move *= .5f;
            if (will.Guard) want |= PlayerButtons.Aim; if (will.Pace == Pace.Sprint && will.Move != default) want |= PlayerButtons.Sprint;
            bool again = _tick - _pressed > 4; if (again && will.Act != Act.None) { _pressed = _tick; switch (will.Act) { case Act.Light: want |= PlayerButtons.Fire; break; case Act.Heavy: lean = 1; break; case Act.Dodge: want |= PlayerButtons.Jump; break; case Act.Bash: want |= PlayerButtons.Vault; break; case Act.Heal: want |= PlayerButtons.Reload; break; } }
            return want;
        }
        var way = goal - feet; way.Y = 0; runs = way.Length() > 6; if (way.Length() < .1f)
        {
            // Right below a ledge it goes on the way it came, up against the wall.
            if (goal.Y - feet.Y < 1.5f || _next == 0) return want; way = (goal - _way[_next - 1]) with { Y = 0 };
        }
        way = Vector3.Normalize(way);
        // Turn the view along the way first, and walk relative to it as a player does.
        Face(way, yaw, ref turn); move = Stick(way, yaw); if (runs && hero.Stamina > 30) want |= PlayerButtons.Sprint;
        if (goal.Y - feet.Y > 1.5f && (_stuck > 20 || (goal - feet) is var up && new Vector2(up.X, up.Z).Length() < 3.2f)) want |= _tick % 14 < 4 ? PlayerButtons.Jump : 0;
        return want;
    }
    // Foes behind a wall or on another floor do not matter yet.
    private bool Heeds(Fighter foe) { var hero = game.World.Hero; return foe.Alive && foe.Mind != null && Abs(foe.Feet.Y - hero.Feet.Y) < 2 && Vector3.Distance(foe.Feet, hero.Feet) < 9 && Player.Sees(game.World, hero, foe); }
    private Bot? _fights; private Bot _bot => _fights ??= new(skill, (uint)seed) { Heeds = Heeds }; private int _pressed;

    private static Vector2 Stick(Vector3 way, float yaw) { var view = Turn.Heading(yaw); return new(Vector3.Dot(way, new(-view.Z, 0, view.X)), Vector3.Dot(way, view)); }

    private bool Passed(Vector3 feet)
    {
        var goal = _way[_next]; float flat = new Vector2(goal.X - feet.X, goal.Z - feet.Z).Length(); return flat < .5f && Abs(goal.Y - feet.Y) < 1.6f;
    }
    private static void Face(Vector3 way, float yaw, ref double turn) => turn = -Math.Clamp(Turn.Wrap(Atan2(way.X, way.Z) - yaw) * .12f, -.06f, .06f);
}
