using System.Runtime.CompilerServices;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// What one has only heard of. Whoever names a place in front of the hunter puts it on the map: not where it is, but about where, and in another hand, with the words of the one who said it.
/// Nobody here gives directions. They speak of what concerns them, and there is a place in it. Facts: "told.PLACE" holds the words that stand on the map, "told.last" is the newest, and "news.WHO" says that somebody has told theirs.
/// </summary>
internal static class Heard
{
    /// <summary>A piece of a sentence, the place in it, and what stands on the map afterwards. It works for every line of the game, whoever says it, and for everything that one reads.</summary>
    private static readonly (string Part, string Place, string Note)[] Words =
    [
        ("has not come down for his rice", "charcoal", "“His fire burns every night.”\nJinbei, who carries the rice"),
        ("There is light in the old hut", "hermit", "“There is light every evening.”\nJinbei"),
        ("My brother’s smithy lies on the road", "smithy", "“I send him coal, and he sends it back.”\nThe smith, of his brother"),
        ("In Tokowa nobody has died", "tokowa", "“Nobody has died there for forty years.”\nOtama, who had an aunt there"),
        ("I counted the fox gates", "foxgate", "“On the way back there was one more.”\nKichi"),
        ("Nobody has pulled that bell", "bell", "“I hear it when I cannot sleep.”\nChiyo"),
        ("The monks buy rice for nine", "monastery", "“They pay for ten.”\nThe headman"),
        ("My sister married down to Amagaura", "amagaura", "“They still sing, and nobody sleeps.”\nGranny Suma, from a letter"),
        ("I ground the flour for the lord", "castle", "“They never sent back the sacks.”\nThe miller"),
        ("went up to the pass with the lord", "castle", "“He was sixteen.”\nTazu, of her brother"),
        ("At the pans I buy", "salt", "“One sack on the left and one on the right.”\nTazu"),
        ("They say that the pass is open", "gatehouse", "“They say that it is open.”\nTazu"),
        ("In Tokowa I sell needles", "tokowa", "“Needles, never mirrors.”\nKinu"),
        ("Up at the steps one of us plants", "terraces", "“He is always nearly finished.”\nSakubei"),
        ("You will find him at the graves", "graves", "“The one who cooked it did not eat.”\nDenzo"),
        ("They are for the bridge,” says Umeno", "dolls", "“It is cold there, over the water.”\nUmeno"),
    ];

    /// <summary>What the people of Momiji tell when nothing else is on their mind: the one place that has something to do with them. It comes after the first hunts, and to somebody whom they have met before.</summary>
    private static readonly Dictionary<string, string> News = new()
    {
        ["jinbei"] = "“The charcoal burner has not come down for his rice,” says Jinbei. “But his fire burns every night.”",
        ["genzo"] = "“My brother’s smithy lies on the road to the pass,” says the smith. “I send him coal, and he sends it back.”",
        ["otama"] = "“In Tokowa nobody has died for forty years,” says Otama. “I had an aunt there. She does not write.”",
        ["kichi"] = "“I counted the fox gates in the wood,” says Kichi. “On the way back there was one more.”",
        ["chiyo"] = "“Nobody has pulled that bell up there since before I was born,” says Chiyo. “I hear it when I cannot sleep.”",
        ["tadasuke"] = "“The monks buy rice for nine,” says the headman. “They pay for ten.”",
        ["suma"] = "“My sister married down to Amagaura,” says Granny Suma. “She writes that they still sing, and that nobody sleeps.”",
        ["miller"] = "“I ground the flour for the lord and his forty men,” says the miller. “They never sent the sacks back over the pass.”",
    };
    /// <summary>What somebody tells now, or nothing.</summary>
    public static string? Says(ProjectGame w, string id) =>
        !News.TryGetValue(id, out var news) || w.Fact("met." + id) == "" || w.Fact("news." + id) != "" || Bride.Waits(w) || w.Running != null || w.Fact("hunt.home") != "none" || id == "otama" && w.Fact("otama") == "asked" || id is "tadasuke" or "chiyo" && Tablet.Says(w, id) != null
        || id == "miller" && w.Fact("hunt.mill") is not ("killed" or "bound" or "settled") ? null : news;

    private sealed class Now { public Place? Newest; public long At = -9999; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>The place that somebody has just named, and for how many ticks it has been on the map.</summary>
    public static (Place Place, long Since)? Newest(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Newest is { } p ? (p, w.Tick - n.At) : null;

    /// <summary>Every line that is read or spoken comes by here.</summary>
    public static void Hear(ProjectGame w, string text)
    {
        if (w.Chapter != Chapter.Free || text == "") return;
        foreach (var (id, news) in News) if (news == text) w.Facts["news." + id] = "1";
        foreach (var (part, place, note) in Words) if (text.Contains(part, StringComparison.Ordinal)) Tell(w, place, note);
    }

    /// <summary>A place comes onto the map. Whoever has been there knows it better, and the first words about it stay.</summary>
    public static void Tell(ProjectGame w, string place, string note)
    {
        if (w.Fact("told." + place) != "") return; w.Facts["told." + place] = note; if (w.Fact("seen." + place) != "") return;
        w.Facts["told.last"] = place; var n = Games.GetValue(w, _ => new()); (n.Newest, n.At) = (Isle.Of(place), w.Tick); w.Cue("brush", w.Hunter.Eyes, .5f);
    }

    /// <summary>One remembers something about a place that one knows by name already, and then this stands beside it.</summary>
    internal static void Mind(ProjectGame w, string place, string note) { w.Facts.Remove("told." + place); if (w.Fact("seen." + place) == "") Tell(w, place, note); else { w.Facts["told." + place] = note; w.Facts["told.last"] = place; w.Cue("brush", w.Hunter.Eyes, .5f); } }
    /// <summary>One place nobody has to name. It comes to mind after the second contract, when there is time to think of it.</summary>
    internal static void Remember(ProjectGame w)
    {
        if (w.Tick % 60 != 0 || w.Chapter != Chapter.Free || w.Running != null || w.Rival != null || w.VoiceTicks > 0 || w.Fact("told.hermit") != "" || w.Fact("hunt.home") != "none" || w.Fact("hunt.mill") is not ("killed" or "bound" or "settled")) return;
        Tell(w, "hermit", "My teacher’s hut.\nI have not been there for a long time.");
    }

    /// <summary>The places that one has heard of and never seen.</summary>
    public static IEnumerable<Place> Of(ProjectGame w) => Isle.Places.Where(p => w.Fact("told." + p.Id) != "" && w.Fact("seen." + p.Id) == "");
    public static bool Only(ProjectGame w, string place) => w.Fact("seen." + place) == "" && w.Fact("told." + place) != "";
    /// <summary>About where it is. Whoever has only heard of a place puts it down a few minutes beside it, and always at the same wrong spot.</summary>
    public static System.Numerics.Vector3 About(Place p) { float a = p.Id.Sum(c => c * 7) % 63 / 10f; var (sin, cos) = SinCos(a); return p.At + new System.Numerics.Vector3((float)cos * 46, 0, (float)sin * 46); }
}
