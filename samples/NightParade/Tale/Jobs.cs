using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// Every contract that one can take now, for the leaf of the scroll that lists them: how far it is, what it pays and how dangerous it is.
/// Nobody has to take them in any order. Whoever chooses one is led there (fact "goal.want"), and whoever changes their mind chooses another: what has begun waits.
/// </summary>
internal static class Jobs
{
    /// <summary>Danger goes from 1 to 4. It comes from what whole played games have cost in health and falls, and not from how somebody feels about it.</summary>
    internal sealed record Row(string Id, string Title, string Do, Vector3 At, string Pay, int Danger, (float From, float To)? Hours) { public bool Begun { get; init; } }
    private static readonly Dictionary<string, (string Title, string Pay, int Danger)> Known = new()
    {
        ["ape"] = ("To sit where the bride sits", "40 mon", 3), ["mill"] = ("The mill pond", "40 mon, long breath", 3), ["otama"] = ("A face at the windows", "30 mon", 1),
        ["satori"] = ("A fire that burns alone", "blows felt early", 3), ["tengu"] = ("The monastery of the long wind", "a long leap", 3), ["sarugami"] = ("The orchard of Tokowa", "paid in fruit", 2),
        ["lord"] = ("The shut gate in the pass", "a stronger guard", 4), ["roots"] = ("The hall of roots", "a climbing rope", 2), ["temple"] = ("The drowned temple", "?", 2),
        ["water"] = ("The bath of Yunomori", "60 mon, warm hands", 4), ["seat"] = ("The pier of Amagaura", "40 mon", 1), ["ladle"] = ("What knocks in Amagaura", "nobody pays", 2),
        ["board"] = ("New papers on the board", "see there", 0), ["let"] = ("House to let", "20 mon", 1), ["leaves"] = ("Somebody pays with leaves", "30 mon", 2), ["count"] = ("A rat in the loft", "60 mon", 2)
    };

    internal static bool Lists(string id) => Known.ContainsKey(id);
    internal static Row[] Of(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return []; var feet = w.Hunter.Feet; string runs = w.Running?.Id ?? "";
        return [.. Goals.Works(w).Where(t => Known.ContainsKey(t.Id)).Select(t => (t, k: Known[t.Id])).Select(x => new Row(x.t.Id, x.k.Title, Goals.Bare(x.t.Do), x.t.At, x.t.Id == "mill" && w.Fact("mill.terms") == "quiet" ? "20 mon, long breath" : x.k.Pay, x.k.Danger, x.t.Hours) { Begun = x.t.Id == runs || w.Fact("hunt." + x.t.Id) != "" }).OrderBy(r => Far(r.At, feet))];
    }
    internal static string Want(ProjectGame w) => w.Fact("goal.want");
    /// <summary>The one that the goal leads to now, chosen or not.</summary>
    internal static string Leads(ProjectGame w) { if (Want(w) is { Length: > 0 } want) return want; string id = Goals.Current(w)?.Id ?? ""; if (id.StartsWith("bride.")) return "ape"; return id.StartsWith("open.") && Known.ContainsKey(id[5..]) ? id[5..] : id.Split('.')[0]; }
    /// <summary>Choose it, or leave it again. Somebody who has pointed at a place on the map before wants this now.</summary>
    internal static void Choose(ProjectGame w, string id) { w.Facts.Remove("goal.pick"); bool takes = Want(w) != id; if (takes) w.Facts["goal.want"] = id; else w.Facts.Remove("goal.want"); Goals.Again(w); w.Cue("brush", w.Hunter.Eyes, .6f); if (takes) w.Cue("contract-taken", w.Hunter.Eyes, .8f); }
    internal static string When((float From, float To)? hours) => hours switch { null => "at any hour", { From: > 14 and < 17.6f } => "in the evening", { From: > 17.5f } => "by night", _ => "by day" };
}
