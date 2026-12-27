namespace MantisProject.Tale;

/// <summary>
/// For each of the seven great ones there is one thing in the world that turns its fight (Great, <see cref="Great.Favour"/>). Two of the three signs for it are words, and they stand here: what somebody says who knows nothing of the beast, and what one has noted on the map beside its place.
/// Neither says what it is good for. The ape has its own: Jinbei, and the book of names. Fact: "sign.HUNT" once somebody has said theirs.
/// </summary>
internal static class Omens
{
    /// <summary>The hunt, the fact that stands once somebody has put the thing right (Great/Repairs.cs), how the hunt ends, the place, who says it, what they say, and the note.</summary>
    // Ine and Doan walk together and are asked together: whoever is named in the line says it.
    private static readonly (string Hunt, string Right, string End, string Place, string Who, string Says, string Note)[] All =
    [
        ("satori", "kiln.open", "hunt.satori", "charcoal", "genzo", "“When the bellows roar I do not think of anything,” says the smith. “That is my best hour.”", "Somebody has stopped the mouth of the kiln with moss."),
        ("sarugami", "orchard.mirror", "hunt.sarugami", "orchard", "kinu", "“I have sold one mirror in Tokowa, to the shrine,” says Kinu. “They bought a cloth with it.”", "The mirror in the old hall wears a cloth. It is not dusty."),
        ("tengu", "wind.tongue", "hunt.tengu", "monastery", "ine", "“They used to have bells up there,” says Doan. “He asked them not to interrupt him.”", "Bells without tongues. One tongue hangs on a long cord."),
        ("lord", "", "hunt.lord", "castle", "tazu", "“In the afternoon the ice on the pass groans,” says Tazu. “In the morning it says nothing.”", "Late in the day the sun comes in at the west windows."),
        ("roots", "roots.incense", "hunt.roots", "roots", "suma", "“I burn a stick for those who have nobody,” says Granny Suma. “As long as it burns, they lie still.”", "A cold dish of incense, and bare earth round it."),
        ("temple", "", "temple.end", "temple", "ine", "“When the sea goes out, they sleep in Amagaura,” says Ine. “For an hour. Then it comes back.”", "The bell hums only when the sea stands high."),
    ];
    private static bool Open(ProjectGame w, (string Hunt, string Right, string End, string Place, string Who, string Says, string Note) s) => !Bride.Waits(w) && (s.Right == "" || w.Fact(s.Right) == "") && w.Fact(s.End) is not ("killed" or "bound" or "settled") && w.Fact("parade.end") == "";

    /// <summary>What somebody happens to say now, or nothing. Each of them says it once, and only to somebody whom they have met before.</summary>
    internal static string? Says(ProjectGame w, string who)
    {
        if (w.Running != null) return null;
        foreach (var s in All) if (s.Who == who && Open(w, s) && (w.Fact("said." + (who == "ine" ? "quiet" : who)) != "" || w.Fact("news." + who) != "") && w.Facts.TryAdd("sign." + s.Hunt, "1")) return s.Says;
        return w.Fact("said." + (who == "ine" ? "quiet" : who)) != "" || w.Fact("news." + who) != "" ? Eve.Rumour(w, who) ?? Stones.Says(w, who) : null;
    }
    /// <summary>What one has noted beside a place where one has been, as long as somebody still waits there and nobody has put it right.</summary>
    internal static string Note(ProjectGame w, string place) { foreach (var s in All) if (s.Place == place && Open(w, s)) return s.Note; return ""; }
    internal static IEnumerable<(string Hunt, string Right, string End, string Place, string Who, string Says, string Note)> Everything => All;
}
