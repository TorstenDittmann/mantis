namespace MantisProject.Tale;

/// <summary>
/// Which village is afraid of what, and who there has a word for the hunter when it is over. The picture of a village asks here, and so the shut doors and the first greeting change in the same moment as the words.
/// Whoever gave a contract speaks first when one comes back, once, and it depends on how it ended. Nobody thanks anybody.
/// </summary>
internal static class Givers
{
    /// <summary>A contract, the village that is afraid of it, since when they are, who gave it there and the fact that says that the first line afterwards was spoken. No name stands where nobody asked for it.</summary>
    internal sealed record Giver(string Hunt, string Village, Func<ProjectGame, bool> Since, string Who = "", string Told = "");
    internal static readonly Giver[] All =
    [
        new("ape", "momiji", _ => true),
        new("mill", "momiji", w => w.Fact("hunt.home") == "none", "miller", "mill.paid"),
        // The paper hangs before, but people only turn round after dark once one has slept there and seen the lights.
        new("lantern", "momiji", w => w.Fact("mill.night") != "", "shichi", "lantern.told"),
        new("let", "momiji", w => Echo.Ended(w) >= 3, "tadasuke", "let.paid"),
        new("water", "yunomori", _ => true, "shino", "water.paid"),
        new("sarugami", "tokowa", _ => true, "denzo", "orchard.told"),
        new("roots", "tokowa", _ => true),
        new("ladle", "amagaura", _ => true, "isa", "ladle.told"),
        new("tengu", "monastery", _ => true),
        // One man each, and no village.
        new("leaves", "", w => w.Fact("leaves") != "", "seller", "leaves.paid"), new("count", "", w => w.Fact("count") != "", "mohei", "count.paid")
    ];

    /// <summary>How a contract has ended, or empty. Whoever fell only because a light went out was never met, and nobody has a word for it.</summary>
    internal static string How(ProjectGame w, string hunt) => w.Fact("hunt." + hunt) is ("killed" or "bound" or "settled") and var how && !Quiet.Fell(w, hunt) ? how : "";
    private static bool Over(ProjectGame w, string hunt) => hunt == "ape" ? w.Fact("hunt.wake") == "none" : w.Fact("hunt." + hunt) is "killed" or "bound" or "settled";
    /// <summary>What a village is still afraid of, the oldest first, or nothing.</summary>
    internal static string? Fears(ProjectGame w, string village) { foreach (var g in All) if (g.Village == village && !Over(w, g.Hunt) && g.Since(w)) return g.Hunt; return null; }
    /// <summary>Whether this one still has the first word for the hunter. They look up from further away until it is spoken.</summary>
    internal static bool Waits(ProjectGame w, string who) { if (w.Running != null || Quiet.Here(w)) return false; foreach (var g in All) if (g.Who == who && g.Told != "" && How(w, g.Hunt) != "" && w.Fact(g.Told) == "") return true; return false; }

    internal static readonly (string Who, string Hunt, string End, string Text)[] Lines =
    [
        ("isa", "ladle", "killed", "“Sit where you like,” says Isa. “There is room now.”"),
        ("isa", "ladle", "bound", "“Do not put that bag down in here,” says Isa. “And do not take it out in the rain.”"),
        ("isa", "ladle", "settled", "“I still bail in my sleep,” says Isa. “Then I wake up, and the mat is dry.”"),
        ("denzo", "sarugami", "killed", "“Payment in fruit,” says Denzo, and puts a dried persimmon into your hand. “It is from before.”"),
        ("denzo", "sarugami", "bound", "“Payment in fruit,” says Denzo. “We have carried up ten baskets, and nobody was there. Take out what you like.”"),
        ("denzo", "sarugami", "settled", "“There was a pear before the door this morning,” says Denzo. “One. We cannot agree on who may cut it.”")
    ];
    /// <summary>The first word after it, once, or nothing.</summary>
    internal static string? First(ProjectGame w, string who)
    {
        if (!Waits(w, who)) return null;
        foreach (var g in All) if (g.Who == who && g.Told != "" && w.Fact(g.Told) == "") foreach (var (name, hunt, end, text) in Lines) if (name == who && hunt == g.Hunt && end == How(w, hunt)) { w.Facts[g.Told] = "1"; return text; }
        return null;
    }
}
