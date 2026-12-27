using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// How the last night begins. On the post in the teacher's hut the last sign lacks one stroke, and in the evening one can cut it. That is the whole question, and nobody asks it.
/// It can be cut by whoever has met three of the great ones, however that ended, and has been at the end of their own wake. Whoever goes away again has time, for as long as they like.
/// Before the knife touches the wood the game keeps a second saved game, "The evening before", which nothing overwrites. See <see cref="MenuGame"/>.
/// Facts: "hermit.last" when that stroke is cut, "eve.kept" in a game that began from the second saved one, "eve.ID" when somebody has said something about it.
/// </summary>
internal static class Eve
{
    /// <summary>So many great ones, or one less for whoever has done so much else on the island. And nobody is called before that many minutes of play: the last night should not come in the middle of the island.</summary>
    private const int Calls = 4, Small = 6; private const int Early = 155;
    /// <summary>The great ones, and the fact in which each has left how it went.</summary>
    private static readonly string[] Great = ["hunt.ape", "hunt.satori", "hunt.sarugami", "hunt.tengu", "hunt.roots", "castle.end", "whale.end", "fox.end", "temple", "nozuchi", "wet"];
    private static bool Ended(ProjectGame w, string fact) => fact == "temple" ? w.Fact("temple") == "sung" || w.Fact("temple.end") is "killed" or "bound" or "settled" : fact == "castle.end" && w.Fact("hunt.lord") is ("killed" or "bound" or "settled") || (fact.StartsWith("hunt.") ? w.Fact(fact) is "killed" or "bound" or "settled" : w.Fact(fact) is not ("" or "awake" or "heard" or "met" or "1"));
    /// <summary>How many of them one has met to the end.</summary>
    internal static int Met(ProjectGame w) => Great.Count(f => Ended(w, f));
    /// <summary>The hut waits for whoever comes. It never waits in vain.</summary>
    internal static bool Called(ProjectGame w) => !Young(w) && (Met(w) >= Calls || Met(w) == Calls - 1 && Echo.Ended(w) >= Small) && w.Fact("hunt.wake") == "none" && w.Fact("parade.end") == "" && !Cut(w);
    /// <summary>The minutes since the game began. They are counted from the very beginning or not at all, so a game from before this rule waits for nothing.</summary>
    private static bool Young(ProjectGame w) => w.Fact("goal.none") == "" && int.TryParse(w.Fact("eve.lived"), out int minutes) && minutes < Early;
    private static void Lives(ProjectGame w)
    {
        if (!w.Facts.TryGetValue("eve.lived", out var lived)) { if (w.Fact("hunt.wake") == "" && w.Staged == null && Show.Stage == null) w.Facts["eve.lived"] = "0"; }
        else if (w.Tick % 3600 == 0 && int.TryParse(lived, out int minutes) && minutes < Early) w.Facts["eve.lived"] = (minutes + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
    internal static bool Cut(ProjectGame w) => w.Fact("hermit.last") != "";
    private static bool Evening(ProjectGame w) => w.Hour is >= 19 or < 2.5f;
    /// <summary>Whether the knife may be put to the post now, and whether there is only a place for it.</summary>
    internal static bool May(ProjectGame w) => w.Fact("hermit.stroke") != "" && w.Fact("hermit.tidy") != "" && (Called(w) || After.Due(w) && !After.Cut(w)) && Evening(w) && w.Running == null;
    internal static bool Room(ProjectGame w) => w.Fact("hermit.stroke") != "" && w.Fact("hermit.tidy") != "" && (w.Fact("parade.end") == "" && !Cut(w) || After.Due(w) && !After.Cut(w)) && !May(w) && w.Tick - _felt > 600;
    private static long _felt = -9999; private static long _cut = long.MinValue / 2;
    internal static void Feel(ProjectGame w) { _felt = w.Tick; w.Tell(Called(w) || After.Due(w) ? "Not by daylight." : "There is room for one.", 200); }

    /// <summary>The sixtieth. The lights on the mountain go out, all of them, and after a while there is one on the road.</summary>
    internal static void Cuts(ProjectGame w) { if (After.Due(w)) { _cut = w.Tick; After.Cuts(w); return; } w.KeepEvening(); w.Facts["hermit.last"] = "1"; _cut = w.Tick; w.Tell("Sixty.", 260); }
    /// <summary>How many ticks ago the knife went in, for the picture of the post.</summary>
    internal static long Since(ProjectGame w) => w.Tick - _cut is >= 0 and var t ? t : 99999;
    /// <summary>Whether the last sign has all its strokes now.</summary>
    internal static bool Whole(ProjectGame w) => Cut(w) && (!After.Due(w) || After.Cut(w));
    /// <summary>What has hung on the four pegs, in the order of the wall: what one sees, whether one has such a thing, and where there are some. Nobody says what they are good for.</summary>
    internal static readonly (string Text, Func<ProjectGame, bool> Has, string Place, string Note)[] Pegs =
    [
        ("A board has hung here. The smoke has gone round it for years.", _ => true, "", ""),
        ("A ladle has hung here, for a long time.", w => w.Fact("coast.ladle") != "" || w.Fact("parade.gave") != "", "amagaura", "There they have ladles, one for each boat."),
        ("A towel has hung here. It was seldom dry.", w => w.Fact("water.towel") != "", "yunomori", "A bath. Everybody there has a towel."),
        ("Smoke did not do this one. Somebody has drawn a very small coat, with a finger.", w => w.Fact("dolls.coat") != "", "dolls", "A bridge full of dolls. They wear coats."),
    ];
    internal static void Looks(ProjectGame w, int peg) { var (text, has, place, note) = Pegs[peg]; w.Facts["hermit.peg" + peg] = "1"; w.Tell(text, 320); if (place != "" && !has(w)) Heard.Mind(w, place, note); }
    /// <summary>When everything is done that one wanted to do, one can wait by the hearth for the evening.</summary>
    internal static bool Waits(ProjectGame w) => w.Fact("hermit.stroke") != "" && w.Fact("hermit.tidy") != "" && Called(w) && w.Running == null && w.Rival == null && w.Hour is > 6 and < 19;

    /// <summary>They come past the hut in the night in which it is cut. Whoever has gone away from them hears them again on another night.</summary>
    internal static bool Comes(ProjectGame w) => Cut(w) && w.Fact("parade.end") == "" && Since(w) > 420 && w.Hour is (>= 19 or < 3.2f) && Far(w.Hunter.Feet, Island.Isle.Of("hermit").At) < 60;
    /// <summary>Whoever has cut it and has gone away before they came sees them from wherever that is, on every evening until they have met.</summary>
    internal static void Reminds(ProjectGame w)
    {
        Lives(w);
        if (w.Tick % 60 != 0 || !Cut(w) || w.Fact("parade.end") != "" || w.Chapter != Chapter.Free) return; bool dark = w.Hour is > 19 or < 1; if (!dark) { w.Facts.Remove("eve.lights"); return; }
        if (w.Fact("eve.lights") != "" || w.Running != null || w.Rival != null || w.VoiceTicks > 0 || Since(w) < 3600 || Far(w.Hunter.Feet, Island.Isle.Of("hermit").At) < 90) return;
        w.Facts["eve.lights"] = "1"; Heard.Mind(w, "hermit", "Lights, in a row.\nThey go past my teacher’s hut."); w.Tell("Up on the mountain lights go along, in a row. They stop where the hut is.", 300);
    }
    /// <summary>In this night and after the last ending of all nobody goes along the mountain.</summary>
    internal static bool Out(ProjectGame w) => Cut(w) && w.Fact("parade.end") is "" or "dark";

    /// <summary>As soon as the lord in the ice or the abbot has come to an end, some begin to speak of the old hut. They do not know more than that something is coming.</summary>
    internal static bool Nears(ProjectGame w) => w.Fact("parade.end") == "" && !Cut(w) && (Called(w) || Ended(w, "castle.end") || Ended(w, "hunt.tengu"));
    // Ine and Doan are asked together.
    internal static readonly (string Who, string Says)[] Rumours =
    [
        ("tazu", "“From the pass I can see the old hut,” says Tazu. “It has light. Every evening a little earlier.”"),
        ("ine", "“This year we do not take the road past the old hut,” says Doan. “My father did. Once.”"),
        ("kinu", "“I sell lamp oil to the old hut,” says Kinu. “The money lies on the step. I have never seen anybody.”"),
        ("genzo", "“My father shut the smithy for one night,” says the smith. “He never told me which.”"),
    ];
    internal static string? Rumour(ProjectGame w, string who) { if (w.Running != null || !Nears(w)) return null; foreach (var (id, text) in Rumours) if (id == who && w.Facts.TryAdd("eve." + who, "1")) { w.Facts["eve.spoken"] = "1"; return text; } return null; }

    /// <summary>When it is time, three people in the town have noticed something. Each says it once.</summary>
    internal static string? Says(ProjectGame w, string id)
    {
        if (!Called(w) || w.Fact("eve." + id) != "" || w.Running != null) return null; string? text = id switch
        {
            "jinbei" => "“There is light in the old hut every evening,” says Jinbei. “Somebody should tell them what year it is.”",
            "suma" => "“Sixty years,” says Granny Suma. “I was so small that I slept through it.”",
            "kichi" => "“The small lights are nearer,” says Kichi. “I have measured it with my thumb.”",
            _ => null
        };
        if (text != null) { w.Facts["eve." + id] = "1"; w.Facts["told.last"] = "hermit"; } return text;
    }
}
