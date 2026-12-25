using System.Text.RegularExpressions;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// Which of the prompts of a role are still worth reading. One that the player has followed for a second fades away, and it comes back only when he
/// has not touched its button for eight seconds. One that he does not follow goes after six seconds and returns after twelve, then after twenty-four.
/// The roles need to do nothing for it: they go on saying what the buttons do now.
/// </summary>
/// <remarks>
/// What stands at a thing, such as a door, is its name and shows at once, until the player has used four of the same name. Whatever ends with "!" always
/// shows, because it is about the moment. "Let go" is understood once it was obeyed twice, and it returns when somebody holds on for too long.
/// </remarks>
internal sealed partial class Prompts
{
    /// <summary>One prompt over the picture. <c>On</c> is how much of it shows.</summary>
    public sealed class Line { public required string Key; public string Text = ""; public float On, Was; public bool Offered; }
    // What the player knows about one text of one role.
    private sealed class Known { public int Done, Idle, Offered, Obeyed, Shown, Away, Pause = 720, Last = -9999; }

    private const int Second = 60, Forgotten = 480, Halfway = 120;
    private readonly Dictionary<(Type, string, string), Known> _known = []; private readonly List<Line> _lines = []; private List<(Known Known, string Key)> _before = [], _asked = [];
    private int _now; private double _yaw, _pitch;

    /// <summary>From the top to the bottom, with those that are just fading.</summary>
    public IReadOnlyList<Line> Lines => _lines;
    public void Reset() { _known.Clear(); _lines.Clear(); _before.Clear(); }

    public void Tick(World world, in PlayerCommand command)
    {
        _now++; var hero = world.Hero; bool looks = Math.Abs(hero.Yaw - _yaw) + Math.Abs(hero.Pitch - _pitch) > .002; (_yaw, _pitch) = (hero.Yaw, hero.Pitch);
        foreach (var line in _lines) (line.Was, line.Offered) = (line.On, false); _asked.Clear();
        foreach (var (key, text) in world.Role.Prompts(world))
        {
            bool shows = world.Role is Compare || text.EndsWith('!') || Wanted(world.Role.GetType(), key, text, command, looks);
            var line = _lines.Find(l => l.Key == key && !l.Offered); if (line == null) { if (!shows) continue; _lines.Add(line = new() { Key = key }); }
            // Other words on the same button: the old ones must not be read while they fade.
            if (shows) line.Text = text; else if (Plain(line.Text) == Plain(text)) line.Text = text;
            line.Offered = true; line.On = Math.Clamp(line.On + (shows ? .12f : -.04f), 0, 1);
        }
        foreach (var line in _lines) if (!line.Offered) line.On -= .15f;
        // A press often ends what was offered, so that it is gone in the tick in which it was followed.
        foreach (var (known, key) in _before) if (known.Last != _now && Uses(key, command, looks, out bool pressed) && pressed) (known.Done, known.Obeyed) = (Math.Min(known.Done + 20, Second), known.Obeyed + 1);
        (_before, _asked) = (_asked, _before); _lines.RemoveAll(l => l.On <= 0 && l.Was <= 0);
    }

    private bool Wanted(Type role, string key, string text, in PlayerCommand command, bool looks)
    {
        var id = (role, key, Plain(text)); if (!_known.TryGetValue(id, out var k)) _known[id] = k = new(); bool again = _now - k.Last > 1, long_ago = _now - k.Last > Second; k.Last = _now; _asked.Add((k, key));
        bool uses = Uses(key, command, looks, out bool pressed);
        if (key is "fire" or "interact" or "aim" && Release().IsMatch(text)) { if (again) { if (k.Offered > 0) k.Obeyed++; k.Offered = 0; } return ++k.Offered > 90 || k.Obeyed < 2; }
        if (typeof(Walk).IsAssignableFrom(role) || role == typeof(Flee))
        {
            if (again) k.Offered = 0; k.Offered++; if (pressed) k.Obeyed++; if (key == "interact") return k.Obeyed < 4 || k.Offered > 60;
            // What one may do on the way, like throwing what one carries, is said for eight seconds in all.
            return k.Obeyed < 1 && ++k.Shown < 480;
        }
        // A new thing within reach is worth a word, even if one knows the button.
        if (long_ago && key == "interact") k.Done = Math.Min(k.Done, Second - 15);
        if (uses) { k.Done = Math.Min(k.Done + (pressed ? 20 : 1), Second); k.Idle = 0; }
        // Whoever stops in the middle of something is reminded sooner.
        else if (++k.Idle > (text.Contains('%') ? Halfway : Forgotten)) (k.Done, k.Idle) = (0, 0);
        if (uses || long_ago) (k.Shown, k.Away) = (0, 0); if (k.Done >= Second) return false;
        // It was read, and he does something else.
        if (k.Away > 0) { k.Away--; return false; } if (++k.Shown > 360) (k.Shown, k.Away, k.Pause) = (0, k.Pause, 1440);
        return true;
    }

    private static bool Uses(string key, in PlayerCommand c, bool looks, out bool pressed)
    {
        pressed = false; if (key == "move") return Math.Abs(c.MoveX) + Math.Abs(c.MoveY) > .3; if (key == "look") return looks;
        if (!Enum.TryParse<PlayerButtons>(key, true, out var button)) return false; pressed = (c.Pressed & button) != 0; return pressed || (c.Held & button) != 0;
    }
    // Without the numbers, so that "Haul 40 %" and "Haul 41 %" are one.
    private static string Plain(string text) => Numbers().Replace(text, "").TrimEnd();
    [GeneratedRegex(@"\d+( %)?")] private static partial Regex Numbers();
    [GeneratedRegex(@"^Let go|\. Let go|ease off|\b[Ww]ait\b")] private static partial Regex Release();
}
