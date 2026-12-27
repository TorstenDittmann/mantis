using System.Runtime.CompilerServices;
using Mantis.Core;
using MantisProject.Island;

namespace MantisProject.Skies;

/// <summary>
/// The year of the island. In each of the four regions one great hunt can end, and each end moves the season of all of them on by one: autumn, winter, spring, summer.
/// It does not jump. For an hour of the island the old weather goes and the new one comes, and the sun takes its new height only while it is down.
/// Facts: "season.PLACE" once the great hunt of a place has counted. It counts once, also if somebody wakes up again what slept there.
/// Whoever writes or renames the end of a great hunt changes <see cref="Ends"/>. <c>rounds.cs -- year</c> plays the endings and finds what is missing here.
/// </summary>
internal sealed class Year
{
    private static readonly string[] Verdicts = ["killed", "bound", "settled"];
    /// <summary>The facts in which the great hunts leave how they went, and the words that mean an end.</summary>
    internal static readonly (string Place, string Fact, string[] Words)[] Ends =
    [
        ("monastery", "hunt.tengu", Verdicts), ("castle", "hunt.lord", Verdicts), ("roots", "hunt.roots", Verdicts),
        ("temple", "temple", ["sung"]), ("temple", "hunt.temple", Verdicts)
    ];
    /// <summary>The dark mountain has no season, and its hunt is the last night.</summary>
    internal const string Outside = "hall";

    private static bool Ended(ProjectGame w, string place) { foreach (var e in Ends) if (e.Place == place && Array.IndexOf(e.Words, w.Fact(e.Fact)) >= 0) return true; return false; }
    private static bool Counts(ProjectGame w, string place) => w.Fact("season." + place) != "" || Ended(w, place);
    /// <summary>How many great hunts have ended.</summary>
    internal static int Moved(ProjectGame w) { int n = 0; foreach (var place in Places) if (Counts(w, place)) n++; return n; }
    private static readonly string[] Places = [.. Ends.Select(e => e.Place).Distinct()];

    /// <summary>A region keeps its own season as long as a story lives there that cannot do without it: the white fox and the woman of the snow need the snow, and the broken pipe needs the rain.</summary>
    private static bool Keeps(ProjectGame w, Region region) => region switch
    {
        Region.Shut => w.Fact("fox.end") == "" || Array.IndexOf(Verdicts, w.Fact("hunt.water")) < 0,
        Region.Rain => w.Fact("nozuchi") is not ("heard" or "killed" or "bound"),
        _ => false
    };

    private static readonly ConditionalWeakTable<ProjectGame, Year> Games = [];
    /// <summary>Another game begins or is opened: what this one remembers is not true there.</summary>
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>An hour of the island.</summary>
    internal const int Takes = 9000;
    private struct Turn { public int From, To; public long Since; }
    // One for each region, in the order of Region, and one for the island.
    private readonly Turn[] _turns = new Turn[5]; private bool _known; private int _sun; private float _hour;

    private static int Goal(ProjectGame w, int which) => which < 4 && Keeps(w, (Region)which) ? 0 : Moved(w);
    private static (int From, int To, float Share) Of(ProjectGame w, int which)
    {
        if (!Games.TryGetValue(w, out var n) || !n._known) { int now = Goal(w, which); return (now, now, 1); }
        var t = n._turns[which]; return (t.From, t.To, t.From == t.To ? 1 : Easing.Smooth(MathF.Min(1, (w.Tick - t.Since) / (float)Takes)));
    }
    private static int Now(ProjectGame w, int which) { var (from, to, share) = Of(w, which); return share < .5f ? from : to; }
    /// <summary>The season that goes from a region, the one that comes, and how much of it is there. Without a change both are the same. The four seasons bear the names of the regions that have them in the beginning.</summary>
    internal static (Region From, Region To, float Share) Of(ProjectGame w, Region region) { if (region == Region.Dark) return (region, region, 1); var (from, to, share) = Of(w, (int)region); return (Drift.Turned(region, from), Drift.Turned(region, to), share); }
    /// <summary>The season of a region, for everything that has only one.</summary>
    internal static Region At(ProjectGame w, Region region) => region == Region.Dark ? region : Drift.Turned(region, Now(w, (int)region));
    /// <summary>How much hangs in the air of what belongs to the season of a region: nothing in the moment in which <see cref="At"/> changes.</summary>
    internal static float Full(ProjectGame w, Region region) { if (region == Region.Dark) return 1; var (from, to, share) = Of(w, (int)region); return from == to ? 1 : Easing.Smooth(MathF.Min(1, MathF.Abs(2 * share - 1) * 1.6f)); }
    /// <summary>The season of the island, 0 in the beginning.</summary>
    internal static int Now(ProjectGame w) => Now(w, 4);
    /// <summary>The season after which the sun goes.</summary>
    internal static int Sun(ProjectGame w) => Games.TryGetValue(w, out var n) && n._known ? n._sun : Moved(w);

    internal static void Tick(ProjectGame w)
    {
        var n = Games.GetValue(w, _ => new()); foreach (var place in Places) if (w.Fact("season." + place) == "" && Ended(w, place)) w.Facts["season." + place] = "1";
        float passed = MathF.Abs(w.Hour - n._hour); n._hour = w.Hour; bool slept = passed is > .7f and < 23.3f;
        // A game begins or goes on in the season it has. Whoever sleeps wakes up in the new one.
        if (!n._known) { for (int i = 0; i < 5; i++) n._turns[i] = new() { From = Goal(w, i), To = Goal(w, i) }; n._sun = Moved(w); n._known = true; return; }
        for (int i = 0; i < 5; i++)
        {
            ref var t = ref n._turns[i]; int goal = Goal(w, i); if (goal != t.To) t = new() { From = Now(w, i), To = goal, Since = w.Tick };
            if (t.From != t.To && (slept || w.Tick - t.Since >= Takes)) t.From = t.To;
        }
        var all = n._turns[4]; if (n._sun != all.To && all.From == all.To && (slept || w.Hour is < 4.2f or > 20)) n._sun = all.To;
    }
}
