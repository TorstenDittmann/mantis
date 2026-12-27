namespace MantisProject.Tale;

/// <summary>
/// For each of the seven great ones there is one thing in the world that turns its fight (Great, <see cref="Great.Favour"/>). Two of the three signs for it are words, and they stand here: what somebody says who knows nothing of the beast, and what one has noted on the map beside its place.
/// Neither says what it is good for. The ape has its own: Jinbei, and the book of names. Fact: "sign.HUNT" once somebody has said theirs.
/// </summary>
internal static class Omens
{
    /// <summary>Set the first word to true as soon as the thing is in the world, not before: one must be able to go there and see it.</summary>
    // Ine and Doan walk together and are asked together: whoever is named in the line says it.
    private static readonly (bool There, string Hunt, string End, string Place, string Who, string Says, string Note)[] All =
    [
        (true, "satori", "hunt.satori", "charcoal", "genzo", "“When the bellows roar I do not think of anything,” says the smith. “That is my best hour.”", "Somebody has stopped the mouth of the kiln with moss."),
        (true, "sarugami", "hunt.sarugami", "orchard", "kinu", "“I have sold one mirror in Tokowa, to the shrine,” says Kinu. “They bought a cloth with it.”", "The mirror in the shrine wears a cloth."),
        (true, "tengu", "hunt.tengu", "monastery", "ine", "“They used to have bells up there,” says Doan. “He asked them not to interrupt him.”", "Under the eaves hang bells. The tongue of one has been let down on a cord."),
        (true, "lord", "hunt.lord", "castle", "tazu", "“In the afternoon the ice on the pass groans,” says Tazu. “In the morning it says nothing.”", "Late in the day the sun comes in at the west windows."),
        (true, "roots", "hunt.roots", "roots", "suma", "“I burn a stick for those who have nobody,” says Granny Suma. “As long as it burns, they lie still.”", "A stub of incense, and round it a ring where no root grows."),
        (true, "temple", "temple.end", "temple", "ine", "“When the sea goes out, they sleep in Amagaura,” says Ine. “For an hour. Then it comes back.”", "The bell hums only when the sea stands high."),
    ];
    private static bool Open(ProjectGame w, string end) => !Bride.Waits(w) && w.Fact(end) is not ("killed" or "bound" or "settled") && w.Fact("parade.end") == "";

    /// <summary>What somebody happens to say now, or nothing. Each of them says it once, and only to somebody whom they have met before.</summary>
    internal static string? Says(ProjectGame w, string who)
    {
        if (w.Running != null) return null;
        foreach (var s in All) if (s.There && s.Who == who && Open(w, s.End) && (w.Fact("said." + (who == "ine" ? "quiet" : who)) != "" || w.Fact("news." + who) != "") && w.Facts.TryAdd("sign." + s.Hunt, "1")) return s.Says;
        return null;
    }
    /// <summary>What one has noted beside a place where one has been, as long as somebody still waits there.</summary>
    internal static string Note(ProjectGame w, string place) { foreach (var s in All) if (s.There && s.Place == place && Open(w, s.End)) return s.Note; return ""; }
    internal static IEnumerable<(bool There, string Hunt, string End, string Place, string Who, string Says, string Note)> Everything => All;
}
