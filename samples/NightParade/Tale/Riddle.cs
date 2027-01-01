namespace MantisProject.Tale;

/// <summary>What the scroll asks while something is hunted: what one has found, and which of these names is the right one.</summary>
/// <param name="Found">What one has seen so far: the drawing that is packed as find_ and this name, and about three words of one's own.</param>
/// <param name="Written">The name that one has written, or -1.</param>
/// <param name="Bar">Why nothing can be written now, or empty.</param>
/// <param name="Write">Write the name with this number.</param>
internal sealed record Riddle((string Picture, string Words)[] Found, (string Name, string Called, string Book)[] Names, int Written, string Bar, Action<int> Write);

/// <summary>The scroll: a strip of paper with the names first, then the map, then everything whose story you have ended.</summary>
internal static class Leaves
{
    public const int Names = 0, Map = 1, Work = 2, Parade = 3, Hands = 4;
    /// <summary>The last leaf that has something on it.</summary>
    public static int End(ProjectGame w) => Blade.Hands.Learnt(w).Any() ? Hands : Parade;

    /// <summary>What is asked now, or null while nothing is hunted.</summary>
    public static Riddle? Riddle(ProjectGame w)
    {
        if (w.Chapter == Chapter.Free) return w.Running?.Riddle(w);
        string bar = !w.Camped ? "No brush yet." : w.Charms < 3 && w.Named >= 0 ? "The ink is dry." : "";
        return new([.. w.Trail.Signs.Where(s => s.Read && s.Telling).Select(s => (s.Look, Noted(s.Look, s.Text)))], [.. Nature.All.Select(n => (n.Name, n.Called, n.Book + " " + n.Weak))], w.Named, bar, w.Write);
    }

    /// <summary>What one writes beside the drawing of a thing. The drawing says the rest.</summary>
    private static string Noted(string look, string text) => look switch
    {
        "Hihi0" => "Sat here for hours", "Hihi1" => "Spit above the teeth", "Hihi2" => "Round and round", "Hihi3" => "Only the mouth",
        "Satori0" => "Round every one", "Satori1" => "Toes towards me", "Satori2" => "Up to the edge", "Satori3" => "Nobody threw it",
        "Sarugami0" => "Given, not stolen", "Sarugami1" => "Ten steps away", "Sarugami2" => "Seven, in a row", "Sarugami3" => "Aside, for the dog",
        _ => text
    };

    /// <summary>What was hunted, in the order in which it is painted: contract, name, picture, and how it ended.</summary>
    public static IEnumerable<(string Hunt, string Name, string Picture, string Ending)> Ended(ProjectGame w)
    {
        foreach (var (hunt, name, picture) in ((string, string, string)[])[("ape", w.Fact("ape.name") is { Length: > 0 } n ? n : "Hihi", "hihi"), ("mill", "Kappa", "kappa"), ("lantern", "Rin", "lantern"), ("water", "Tsurara-onna", "yuki"), ("satori", "Satori", "satori"), ("sarugami", "Sarugami", "sarugami"), ("tengu", "Tengu", "tengu"), ("lord", "The lord", "lord")])
            if (w.Fact("hunt." + hunt) is "killed" or "bound" or "settled" && !Quiet.Fell(w, hunt)) yield return (hunt, name, picture, w.Fact("hunt." + hunt));
        foreach (var h in Hunt.All) if (w.Fact("hunt." + h.Id) is ("killed" or "bound" or "settled") and var how && !Quiet.Fell(w, h.Id) && h.Page(how) is { } page) yield return (h.Id, page.Name, page.Picture, how);
    }

    /// <summary>What is written beside the newest picture: one sentence about what one leaves behind, and one about what one takes along.</summary>
    public static (string Said, string Taken) Last(ProjectGame w, string hunt)
    {
        string ending = w.Fact("hunt." + hunt);
        return ((hunt, ending) switch
        {
            ("ape", "killed") => "The women walk home behind you, and nobody speaks.",
            ("ape", "bound") => "The ink is still wet, and it breathes.",
            ("ape", _) => w.Nature.Settled,
            ("mill", "killed") => "In the morning one can see the bottom of the pond.",
            ("mill", "bound") => "The mill is quiet. The paper drips.",
            ("mill", _) when w.Fact("mill.suzu") == "given" => "It is quiet. That is what the paper said.",
            ("mill", _) when w.Fact("mill.suzu") == "free" => "At night somebody counts at the mill.",
            ("mill", _) => "The wheel turns a beat faster.",
            ("lantern", "killed") => "The road is dark now, as a road is.",
            ("lantern", "bound") => "One can read by this page at night.",
            ("water", "killed") => "The girl of the bath asks who that was.",
            ("water", "bound") => "This page is cold, even in summer.",
            ("water", _) => "In Yunomori a window stays open at night.",
            ("satori", "killed") => "It had known it before you drew.",
            ("satori", "bound") => "Whoever reads this page is read.",
            ("satori", _) => "Somebody up there knows what you think of him.",
            ("sarugami", "killed") => "The trees bear nothing, and nobody guards that now.",
            ("sarugami", "bound") => "This page smells of fruit in autumn.",
            ("sarugami", _) => "In front of the shrine there is always one more than one has brought.",
            ("tengu", "killed") => "The tenth mat is free.",
            ("tengu", "bound") => "This page turns by itself when there is wind.",
            ("tengu", _) => "He was right as well, he says.",
            ("lord", "killed") => "The seat in the hall is empty, and still cold.",
            ("lord", "bound") => "One has to thaw this page to read it.",
            ("lord", _) => "Enough. It was the last word of the letter.",
            ("lantern", _) => "Nobody has lit your lantern tonight.",
            _ => Hunt.Of(hunt)?.Page(ending)?.Said ?? ""
        }, ending switch { "killed" => "Your blade bites deeper.", "bound" => "It comes out once, in a fight.", _ => "It will remember you once, when you fall." });
    }

    /// <summary>The places that stand on the map: those where one has been.</summary>
    public static Place[] Seen(ProjectGame w) => [.. Isle.Places.Where(p => w.Fact("seen." + p.Id) != "" || p.Id is "litter" or "den" && w.Fact("hunt.ape") != "" || p.Id == "mill" && w.Fact("mill.terms") != "")];

    /// <summary>All that stand on the map: those where one has been, and behind them those of which somebody has told.</summary>
    public static Place[] Known(ProjectGame w) { var seen = Seen(w); return [.. seen, .. Heard.Of(w).Except(seen)]; }

    /// <summary>What one thinks of a place. It never says what a thing means.</summary>
    public static string Thought(ProjectGame w, string place) => place switch
    {
        "litter" => Bride.Waits(w) ? "" : "What is left of a red litter. Nobody has come to fetch it.",
        "den" => w.Fact("hunt.ape") switch { "killed" => "Cold now. Eight bowls, stacked.", "bound" => "Somebody still keeps the fire.", "settled" => "The big bowl is full again.", _ => "" },
        "ridge" => "The bench looks the wrong way.",
        "hermit" when Eve.Nears(w) && !Eve.Called(w) && w.Fact("eve.spoken") != "" && w.Fact("hermit.stroke") == "" => "Every evening there is light in it, they say.",
        "hermit" when Eve.Called(w) => w.Fact("hermit.stroke") != "" ? "Fifty-nine strokes, and room for one." : "Every evening there is light in it, they say.",
        "lanterns" => Bride.Waits(w) ? "Seven lanterns. For two of them nobody brings oil." : "Seven lanterns, and a stack of stones.",
        "momiji" => Bride.Waits(w) ? w.Fact("ape.terms") != "" ? "A blade, to sit where the bride sits." : "A red litter stands in the street." : w.Fact("hunt.wake") == "none" && w.Fact("hunt.home") == "none" ? "One passes the board, whichever way one goes." : "Far too much smoke for a morning.",
        "mill" => w.Fact("hunt.mill") is "killed" or "bound" ? "The wheel stands." : w.Fact("mill.suzu") == "free" ? "At night somebody counts at the mill." : w.Fact("mill.suzu") == "given" ? "It is quiet. That is what the paper said." : w.Fact("seen.mill") == "" ? (w.Fact("mill.terms") == "dead" ? "Dead, forty mon." : "Quiet, twenty mon.") + Hearsay(w) : "The wheel turns a beat too slow." + Hearsay(w),
        "silk" => w.Fact("silk") switch { "opened" => "Nine pairs of sandals, and they point to the road.", "cut" => "One of them was breathing.", _ => w.Fact("silk.loft") != "" ? "Something hangs in the loft, and some of it breathes." : w.Fact("silk.cut") != "" ? "She feels it when one cuts." : w.Fact("silk.sandals") != "" ? "Nine pairs of sandals. All of them point into the house." : w.Fact("silk.met") != "" ? "A lady who reels, and never shows her face." : "" },
        _ => string.Join('\n', new[] { Sites.All.Of(place)?.Thought?.Invoke(w) ?? "", Omens.Note(w, place) }.Where(s => s != ""))
    };

    /// <summary>Where a contract that one has taken wants one to go. The map opens there.</summary>
    public static Place? Bound(ProjectGame w, Place[] seen) => Bride.Waits(w) && w.Fact("ape.terms") != "" ? seen.FirstOrDefault(p => p.Id == "momiji") : w.Fact("mill.terms") != "" && w.Fact("hunt.mill") == "" ? seen.FirstOrDefault(p => p.Id == "mill") : w.Fact("told.last") is { Length: > 0 } told && Heard.Only(w, told) ? seen.FirstOrDefault(p => p.Id == told) : null;

    /// <summary>What the guests of the wake have said about the miller, as somebody writes it down who walks: who was asked, stands here. Two lines contradict each other, and stay so.</summary>
    private static string Hearsay(ProjectGame w)
    {
        if (w.Fact("hunt.mill") is "settled") return ""; string all = "";
        foreach (var (who, note) in ((string, string)[])[("genzo", "The smith: it turned all summer."), ("tadasuke", "The headman: dry all summer."), ("kichi", "The boy: it bowed."), ("gonta", "Cucumbers."), ("sada", "The girl greets the water."), ("wife", "Nobody fetches water there."), ("suma", "His father promised as well."), ("otama", "“Twice.”")]) if (w.Fact("asked." + who) == "1") all += "\n" + note;
        all += (w.Fact("stone.town"), w.Fact("stone.wheel")) switch { ("1", "1") => "\nThe stone: both are right.", ("1", _) => "\nThe stone: no water in the town.", (_, "1") => "\nThe stone: high water at the wheel.", _ => "" };
        return all;
    }
}
