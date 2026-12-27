namespace MantisProject.Tale;

/// <summary>
/// What Momiji notices of things that one has done on the other side of the island. Nobody there knows who did it, and nobody thanks anybody: a sack comes back, a letter has arrived, somebody was greeted.
/// Each of them says only what reaches their own door, once, and then talks about the usual things again. Fact: "echo.HUNT".
/// </summary>
internal static class Echo
{
    /// <summary>Whose door it reaches, after which end of which thing, and what they say. The end stands in the fact with that name.</summary>
    private static readonly (string Who, string Fact, string End, string Text)[] All =
    [
        // Above the thousand steps, where Jinbei carries the rice.
        ("jinbei", "hunt.satori", "killed", "“No fire up there since then,” says Jinbei. “So he is on his way down.”"),
        ("jinbei", "hunt.satori", "bound", "“I have carried the rice up,” says Jinbei. “I did not know that it can be so quiet in a head.”"),
        ("jinbei", "hunt.satori", "settled", "“Somebody up there greeted me by name,” says Jinbei. “I had only thought it.”"),
        // Tokowa and its orchard. Otama has an aunt there.
        ("kichi", "hunt.sarugami", "killed", "“The monkeys came down as far as the road,” says Kichi. “They stood in a row and waited for somebody to begin.”"),
        ("otama", "hunt.sarugami", "bound", "“My aunt has written,” says Otama. “They still carry the tenth basket up, and in the evening they carry it down again.”"),
        ("otama", "hunt.sarugami", "settled", "“My aunt has sent me a pear,” says Otama. “The first one went up to the shrine, she writes.”"),
        // The monks buy their rice from the headman.
        ("tadasuke", "hunt.tengu", "killed", "“The monks pay for nine now,” says the headman. “I did not ask.”"),
        ("tadasuke", "hunt.tengu", "bound", "“The monks still pay for ten,” says the headman. “But nobody argues about the price any more.”"),
        ("tadasuke", "hunt.tengu", "settled", "“The monks have sent me a letter,” says the headman. “It says why I am right, and that is worse.”"),
        // The lord had his flour from the miller.
        ("miller", "hunt.lord", "killed", "“The sacks have come back from the castle,” says the miller. “Wet through, and neatly folded.”"),
        ("miller", "hunt.lord", "bound", "“A carter was up at the castle,” says the miller. “Very tidy, he says, and that he did not want to stay.”"),
        ("miller", "hunt.lord", "settled", "“The flour for the castle is paid for,” says the miller. “In a coin that my grandfather had to explain to me.”"),
        ("genzo", "castle.jiro", "home", "“A boy asked me for a knife,” says the smith. “He wanted one that does not cut.”"),
        // Yunomori. Shichi buys his cups there.
        ("shichi", "hunt.water", "killed", "“They ask everybody in Yunomori,” says Shichi. “Whether one has seen somebody, all in white.”"),
        ("shichi", "hunt.water", "bound", "“It is warm again in Yunomori,” says Shichi. “They complain about that as well.”"),
        ("shichi", "hunt.water", "settled", "“In Yunomori they leave a window open at night,” says Shichi. “In this cold!”"),
        // The road at night.
        ("chiyo", "hunt.lantern", "killed", "“Somebody always lit my way home,” says Chiyo. “I thought that it was the neighbour.”"),
        ("chiyo", "hunt.lantern", "bound", "“It is dark on the mill road,” says Chiyo. “I walk faster now.”"),
        ("chiyo", "hunt.lantern", "settled", "“A light went ahead of me on the road,” says Chiyo. “It waited at the bend.”"),
        // The pier. Granny Suma's sister married down there, and she writes.
        ("suma", "coast.seat", "sat", "“My sister has written,” says Granny Suma. “The soup was enough for everybody, and she has underlined it.”"),
        ("suma", "coast.seat", "door", "“My sister has written,” says Granny Suma. “They had a guest who wanted to sit in the draught.”"),
        // The silk house.
        ("kichi", "silk", "opened", "“A girl asked me what month it is,” says Kichi. “She had threads in her hair.”"),
        // The hollow cedar off the coast road, in the rain.
        ("kichi", "astray.refuge", "kept", "“I have found the fur of a hare, without a hare,” says Kichi. “It was dry. It had rained for three days.”"),
        ("kichi", "astray.refuge", "watched", "“I have counted the hares by the coast road,” says Kichi. “When it rains there is one more.”"),
        ("kichi", "astray.refuge", "less", "“The hares by the coast road do not sit together any more,” says Kichi. “Each of them has a bush.”"),
    ];

    /// <summary>What somebody has to tell now, or nothing. It is told as soon as somebody asks for it.</summary>
    internal static string? Says(ProjectGame w, string id)
    {
        if (w.Running != null || Bride.Waits(w) || w.Fact("hunt.home") == "" || id == "otama" && w.Fact("otama") is "" or "asked" || id is "tadasuke" or "chiyo" && Tablet.Says(w, id) != null) return null;
        // First the miller pays, and first somebody without a light gets one.
        if (id == "miller" && w.Fact("mill.paid") == "" || id == "shichi" && w.Hunter.Lamp.Where == LampAt.Lost) return null;
        foreach (var (who, fact, end, text) in All) if (who == id && w.Fact(fact) == end && w.Facts.TryAdd("echo." + fact, "1")) return text;
        return null;
    }

    /// <summary>How many great ones one has met to the end, however it ended. New papers hang on the board after the third, the fifth and the seventh.</summary>
    internal static int Ended(ProjectGame w) => Leaves.Ended(w).Count();
    internal static IEnumerable<(string Who, string Fact, string End, string Text)> Everything => All;
}
