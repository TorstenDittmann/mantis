using System.Numerics;

namespace MantisProject.Sounds;

/// <summary>
/// What the hunter's blade meets. Of each blow one hears the matter it goes into, and of a heavy one the weight behind it. What the foe says about it by itself
/// (steel in cloth, a scale that clatters) stays under it, so that nothing is heard twice. The rules never read it.
/// </summary>
internal sealed class Meets
{
    private Blade.Landed? _last; private string? _met; private (long Tick, Vector3 At) _steel = (-1, default);
    public void Reset() => (_last, _met, _steel) = (null, null, (-1, default));

    /// <summary>Under which name this cue is heard, and how strongly.</summary>
    public (string Name, float Strength) Of(ProjectGame w, string name, Vector3 at, float strength)
    {
        // Whoever holds his blade in the way is not touched. Then it is steel on steel, and nothing under it is heard.
        if (name == "clash") _steel = (w.Tick, at); else if (name is "met-cloth" or "met-flesh" or "met-bone" && _steel == (w.Tick, at)) { if (w.Hunter.Blows is [.., var held]) _last = held; return ("met-steel", 1); }
        if (w.Hunter.Blows is not [.., var blow] || blow.Tick != w.Tick || blow.At != at) return name.StartsWith("met-", StringComparison.Ordinal) ? Now(name[4..], strength >= 1) : (name, strength);
        if (name.StartsWith("met-", StringComparison.Ordinal)) { _last = blow; return Now(blow.Who is Yokai.WetWoman ? "water" : name[4..], blow.Heavy); }
        // The first ape is cut in its own way: skin, mane, or the bone right under it.
        if (blow.Who is Great.Ape or null) return name == "flesh" ? Now("flesh", blow.Heavy) : (name, strength);
        if (_last != blow) _met ??= What(blow.Who, name);
        return (name, name is "cut" or "flesh" or "wood" or "geta" or "paper" or "cloth" or "armour-hit" or "ice-chip" or "stone" or "bar-knock" or "roots-cut" ? strength * .4f : strength);
    }
    private static (string, float) Now(string what, bool heavy) => ((heavy ? "heavy-" : "met-") + what, 1);

    /// <summary>At the end of the tick: a foe for which nobody has said what it is made of is struck all the same.</summary>
    public string? Mute(ProjectGame w)
    {
        string? met = _met; _met = null; if (w.Hunter.Blows is not [.., var blow] || blow.Tick != w.Tick || _last == blow || blow.Who is Great.Ape or null) return null; _last = blow;
        return met ?? blow.Who switch { Hounds.Nozuchi => "shell", Blade.Straw => "straw", _ => null };
    }

    private static string? What(Foe who, string cue) => (who, cue) switch
    {
        (Yokai.WetWoman, "cut") or (_, "wade") => "water",
        (_, "flesh") or (Great.Hanzaki or Great.Satori, "cut") => "flesh",
        (Yokai.Kappa, "stone") => "shell",
        (_, "ice-chip") => "ice", (_, "armour-hit") => "plate",
        (Blade.Stander, _) => "straw",
        (_, "wood" or "roots-cut" or "bar-knock" or "branch") => "wood",
        (_, "paper") => "paper", (_, "cloth") => "cloth",
        _ => null
    };
}
