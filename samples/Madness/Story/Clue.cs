using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Notices when somebody does not get any nearer to his goal, and has the world show him the way: a friend turns to it and calls, or, when nobody is there, he writes down himself where it must be.
/// Whoever finds the way alone never meets it. It comes after forty seconds, and sooner when he has died here.
/// </summary>
internal sealed class Clue
{
    private Goal? _was; private float _best; private int _lost, _given; private Person? _shows; private int _until; private Func<Vector3>? _turns;
    /// <summary>What he adds to the goal about where it is, or null.</summary>
    public string? Words { get; private set; }
    /// <summary>The next place on the way there, as it was shown last.</summary>
    public Vector3 Toward { get; private set; }
    /// <summary>How often the way to this goal was shown.</summary>
    public int Given => _given;

    public void Reset() { (_was, _best, _lost, _given, Words, _shows) = (null, 1e9f, 0, 0, null, null); }

    /// <summary>One tick. Returns true when the way has just been shown, so that the goal is held up once more.</summary>
    public bool Tick(World world)
    {
        if (_shows != null && world.Tick >= _until) { if (_shows.Doing == "point") _shows.Act(null); if (_shows.Facing == _turns) _shows.Face(null); _shows = null; }
        var goal = world.Goal; if (goal?.Text != _was?.Text || goal?.At is { } now && _was?.At is { } then && Length(now - then) > 6) (_best, _lost, _given, Words) = (1e9f, 0, 0, null); _was = goal;
        if (goal?.At is not { } end || world.Role is not Walk or Homeward || world.Talk.Now != null || world.Arms.Bleeding > 0) return false;
        foreach (var being in world.Beings) if (being.Foe && !being.Dead && world.Hero.Flat(being.Feet) < 30) return false;
        // Five metres nearer is on the way, and whoever stands before it and works at it is not lost.
        float left = world.Hero.Flat(end) + 2 * MathF.Abs(world.Hero.Feet.Y - end.Y); if (left < _best - 5) { _best = left; if (_lost > 0) Words = null; _lost = 0; } if (left < 4) return false;
        if (++_lost < (_given > 0 ? 1500 : 2400 / (1 + Math.Min(world.Again, 3)))) return false;
        _lost = 0; _given++; Toward = Next(world, goal, end); Words = Where(world, Toward, end); Show(world); return true;
    }

    // The way there, a dozen steps ahead: by the points that the chapter knows, or by a search that is short enough for one tick, and else straight on.
    private static Vector3 Next(World world, Goal goal, Vector3 end)
    {
        var hero = world.Hero; if (hero.Flat(end) < 9 && world.Level.Sees(hero.Eye, end)) return end; var way = Route(world, goal, end);
        if (way.Length == 0) return end; var at = hero.Feet; float far = 0; foreach (var point in way) { far += Length(point - at); at = point; if (far > 9) break; } return at;
    }

    /// <summary>The turns of the way to the goal from where he stands, or nothing when none is known.</summary>
    public static Vector3[] Route(World world, Goal goal, Vector3 end)
    {
        var hero = world.Hero;
        if (goal.Way is { } known) { int near = 0; for (int i = 1; i < known.Length; i++) if (Length(known[i] - hero.Feet) < Length(known[near] - hero.Feet)) near = i; if (near + 1 < known.Length && Length(known[near + 1] - hero.Feet) < Length(known[near + 1] - known[near]) + 2 && (Seen(near + 1) || !Seen(near) || hero.Flat(known[near]) < 1.6f)) near++; return [.. known.AsSpan(near), end]; bool Seen(int i) => world.Level.Sees(hero.Eye, known[i] + new Vector3(0, 1.35f, 0)); }
        return Paths.Find(world.Level, hero.Feet, end, 1.6f, false, 300);
    }

    // In his own words, from where he stands and how he looks: no arrow, only what one would say to a friend.
    private static string Where(World world, Vector3 next, Vector3 end)
    {
        var hero = world.Hero; float x = next.X - hero.Feet.X, z = next.Z - hero.Feet.Z; var ahead = hero.Forward; float on = x * ahead.X + z * ahead.Z, side = z * ahead.X - x * ahead.Z, high = end.Y - hero.Feet.Y;
        string way = MathF.Abs(side) < on * .5f ? "straight on" : MathF.Abs(side) < -on * .8f ? "back there, behind me" : side > 0 ? "to the right" : "to the left"; float far = hero.Flat(end); return way + (high > 3.5f ? ", and up" : high < -3.5f ? ", and down" : far > 120 ? ", a long way" : "");
    }

    private void Show(World world)
    {
        Person? friend = null; foreach (var being in world.Beings) if (being is Person { Down: false, Dead: false, Foe: false, Facing: null } man && man.Doing is null or "" or "idle" or "stand" && world.Hero.Flat(man.Feet) < 16 && MathF.Abs(man.Feet.Y - world.Hero.Feet.Y) < 3 && (friend == null || world.Hero.Flat(man.Feet) < world.Hero.Flat(friend.Feet))) friend = man;
        if (friend == null) return; (_shows, _until) = (friend, world.Tick + 210); var to = Toward + new Vector3(0, 1.4f, 0); friend.Face(_turns = () => to); friend.Act("point"); friend.Call(world, "way", true);
    }
}
