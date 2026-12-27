using System.Runtime.CompilerServices;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// Tells the keys of a fight at the moment they are needed, one at a time, until the hands have used them once: cut, turn away, step aside, heavy cut, dog, paper.
/// And whoever takes three blows of the same kind without ever having answered it is told what answers it, and again after three more.
/// The beasts of the first hunt have lessons of their own, see <see cref="ProjectGame.Teach"/>. This is for everybody else, and for the keys.
/// </summary>
internal sealed class Lessons
{
    private static readonly ConditionalWeakTable<ProjectGame, Lessons> All = []; public static Lessons Of(ProjectGame w) => All.GetValue(w, _ => new()); public static void Forget(ProjectGame w) => All.Remove(w);
    private const int Quiet = 150, Again = 1100, Most = 4;
    private readonly Dictionary<string, (int Times, long Last)> _told = []; private readonly Dictionary<string, int> _hits = []; private long _spoke = -999, _began = -1, _slid = -9999; private string _due = ""; private (string How, bool Turns) _last = ("", true); private int _stale, _wait, _light, _charms = -1; private bool _ready;

    /// <summary>What answers a blow of this name. A blade turns most of them, so only the others have words of their own.</summary>
    public static string Words(string how, bool parry) => how switch
    {
        "hair" => "[low] Go down, and her hair goes over you", "swallow" => "[fire] Cut into its mouth while it breathes in", "butt-low" => "He draws it back for the long thrust: run in past the point",
        "sword-quick" => "That blow was false. Keep still, and he falls over it", "dark-hop" => "[guard] Turn it away when it comes down. Then hold [fire]", "snap" => "[guard] Turn it away, when it has folded flat", "fire" => "[step] Aside, out of its breath",
        _ => parry ? "[guard] Raise the blade just before it lands: that turns it away" : "[step] Aside: no blade stops that"
    };

    private static bool Used(ProjectGame w, string key) => w.Fact("key." + key) != "";
    private static void Uses(ProjectGame w, string key) { if (!Used(w, key)) w.Facts["key." + key] = "1"; }

    /// <summary>This one hurt. The third time without an answer it is said what helps.</summary>
    public void Hit(ProjectGame w, string how, bool parry)
    {
        _last = (how, parry); if (w.Rival == w.Ape) return; int n = _hits[how] = _hits.GetValueOrDefault(how) + 1; bool first = n == 1 && !Used(w, parry ? "turn" : "step") && !w.Hunter.Met(how);
        if (!first && n % 3 != 0) return; (_due, _wait, _stale) = (Said(w, how, parry), 26, 0);
    }
    private static string Said(ProjectGame w, string how, bool parry) => w.Answers_(how) is { Length: > 0 } own ? own : Words(how, parry);
    /// <summary>For whoever lies on the ground and has never answered what threw them there.</summary>
    public string After(ProjectGame w) => _last.How == "" || w.Hunter.Met(_last.How) ? "" : Said(w, _last.How, _last.Turns);
    /// <summary>It has been answered, so counting begins again.</summary>
    public void Answered(string how) => _hits.Remove(how);
    /// <summary>A quick cut that did nothing at all. After as many as this it is said why.</summary>
    public void Slid(ProjectGame w, string what, int after) { int n = _hits[what] = _hits.GetValueOrDefault(what) + 1; if (n >= after && w.Tick - _slid > 700) { _slid = w.Tick; (_due, _wait, _stale) = ("Hold [fire] for a heavy cut: this goes through", 8, 0); } }

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; if (h.SinceParry == 0) { Uses(w, "turn"); Answered(h.LastBlow); } if (h.Dodging) Uses(w, "step");
        if (h.Act == Act.Cut && h.Ticks == 1) { if (h.Heavy) Uses(w, "heavy"); else _light++; if (w.Rival != null && w.Chapter != Chapter.Litter) Uses(w, "cut"); }
        bool fight = w.Rival is { Hostile: true } && h.Act != Act.Down; if (_charms > w.Charms && fight) Uses(w, "paper"); _charms = w.Charms; if (_ready && !w.Dog.Ready && fight) Uses(w, "dog"); _ready = w.Dog.Ready;
        if (w.LineTicks > 0) _spoke = w.Tick; if (!fight) { _began = -1; if (_due == "" || h.Act == Act.Down || ++_stale > 120) { _due = ""; return; } } else if (_began < 0) (_began, _light) = (w.Tick, 0);
        if (w.Reading || w.Choosing || h.Act is Act.Down or Act.Held or Act.Thrown) return;
        if (_due != "") { if (_wait > 0) { _wait--; return; } w.Tell(_due, 230); _due = ""; return; }
        if (!fight || w.Running is Tale.Parade || w.Tick - _spoke < (Used(w, "cut") ? Quiet : 50) || h.Act != Act.Ready) return;
        var foe = w.Rival!; float far = Far(foe.Feet, h.Feet); long since = w.Tick - _began;
        // A blow that is on its way, if there is still time to read it.
        if (foe.Soon is > 24 and < 70 && foe.NowComes is not "" and var how && far < 6 && !h.Met(how) && !Used(w, foe.CanTurn ? "turn" : "step")) { if (Says(w, foe.CanTurn ? "turn" : "step", Words(how, foe.CanTurn))) return; }
        if (foe.Soon >= 0) return;
        if (!Used(w, "cut") && foe.Cuttable && far < (foe == w.Ape ? 7 : 4) && since > 30) { if (Says(w, "cut", "[fire] Cut. The way you walk is the way you cut")) return; }
        else if (!Used(w, "dog") && w.Dog.Mood == Dogs.Fight && w.Dog.Ready && foe.Reachable && since > 480) { if (Says(w, "dog", "[dog] Send the dog at it: it lets go of you")) return; }
        else if (!Used(w, "paper") && w.Charms > 0 && foe.HeedsPaper && far is > 1.5f and < 9 && since > 360) { if (Says(w, "paper", "[charm] Throw the paper with its name")) return; }
        else if (!Used(w, "heavy") && _light >= 8 && foe.Open) Says(w, "heavy", "Hold [fire] for a heavy cut, now that it stands open");
    }
    private bool Says(ProjectGame w, string key, string text)
    {
        var (times, last) = _told.GetValueOrDefault(key, (0, -99999)); if (times >= Most || w.Tick - last < Again) return false; _told[key] = (times + 1, w.Tick); w.Tell(text, 240); return true;
    }
}
