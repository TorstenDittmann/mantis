using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The island after the second ending. Nobody knocks any more, no light goes along the mountain, and nothing waits beside a road. It is not broken, only quiet. People do by night what they never dared to do.
/// Somebody misses the knocking and says so. The dog barks once, at a place where nobody is, and that is all of it.
/// Facts: "quiet.bark" when it has barked, "quiet.fell" those whom one had never met. Other places ask <see cref="Here"/> before one of theirs comes out by night.
/// </summary>
internal static class Quiet
{
    /// <summary>Nothing that is not a person or an animal goes about on this island any more.</summary>
    internal static bool Here(ProjectGame w) => After.How(w) == "dark";
    /// <summary>What people do to each other goes on. The rest has nobody left to be about.</summary>
    internal static bool May(ProjectGame w, Hunt h) => !Here(w) || h.Id is "home" or "roads" or "bath" or "seat" or "again";
    /// <summary>All of them came to the light that went out, those too whom one had never met. Their places stay empty.</summary>
    internal static void Falls(ProjectGame w)
    {
        // Whoever was never met has an end as well: every place asks how its contract ended, and so nobody walks behind the door of the castle and nobody hums below the water.
        foreach (string id in (string[])["satori", "tengu", "lord", "roots", "temple", "water"]) if (w.Fact("hunt." + id) is not ("killed" or "bound" or "settled")) { w.Facts["hunt." + id] = "killed"; w.Facts["quiet.fell"] = w.Fact("quiet.fell") + id + " "; if (id == "lord") w.Facts["castle.end"] = "thaw"; if (id == "temple") (w.Facts["temple"], w.Facts["temple.end"]) = ("awake", "gone"); }
        foreach (string fact in (string[])["wet", "nozuchi"]) if (w.Fact(fact) == "") w.Facts[fact] = "gone";
        if (w.Fact("umbrellas") != "free") w.Facts["umbrellas"] = "free"; w.Facts.Remove("umbrellas.home"); if (w.Fact("kasa") != "home") (w.Facts["kasa"], w.Facts["kasa.sandal"]) = ("home", "given"); w.Facts["kasa.thanks"] = "1";
    }
    /// <summary>Whether this one only came to the light that went out. It was never met, and so it has no page, and nobody rings for it.</summary>
    internal static bool Fell(ProjectGame w, string id) => w.Fact("quiet.fell").Contains(id);
    private static bool Night(ProjectGame w) => w.Hour is > 19.8f or < 1.5f;

    /// <summary>The children stay out for as long as they like. Nobody calls them in, because nobody has a reason.</summary>
    internal static Vector3? Out(ProjectGame w, string id) => !Here(w) || w.Running != null || !Night(w) || w.Fact("oyuki.home") == "" && w.Fact("hunt.wake") != "none" ? null : id switch
    {
        "kichi" => Wake.On(13.2f + 4.2f * SinCos(w.Hour * 41).Sin, .3f + 1.5f * SinCos(w.Hour * 41).Cos), "chiyo" => Wake.On(13.6f, -2.3f), "suzu" when w.Fact("hunt.mill") is "killed" or "bound" or "settled" => Wake.On(17.5f + 1.2f * SinCos(w.Hour * 29).Sin, 1.1f), _ => null
    };

    internal static string? Says(ProjectGame w, string id)
    {
        if (Again.Says(w, id) is { } again && !Night(w)) return again;
        if (Out(w, id) != null) return id switch { "kichi" => "“You are it,” says Kichi.", "chiyo" => "“We are finding out how late one can stay out,” says Chiyo. “It does not stop.”", _ => "“It is dark, and nothing happens,” says Suzu. “I have tried it everywhere.”" };
        return !After.First(w) ? null : id switch
        {
            "suma" => "“Nobody has knocked,” says Granny Suma. “I cooked for eight, as always, and now I am eating it alone.”",
            "oyuki" => "“I lay awake and listened for it,” says Oyuki.",
            "otama" => "“So quiet,” says Otama. “I can hear myself swallow.”",
            "tadasuke" => "“Nobody puts rice before the door any more,” says the headman. “One can sell it.”",
            "chiyo" => "“I went out last night,” says Chiyo. “As far as the bridge. Then I went home again.”",
            "kichi" => "“I called them,” says Kichi. “I called them quite loudly.”",
            "jinbei" => "“I shall carry by night now,” says Jinbei. “It is cooler. It always was.”",
            "genzo" => "“Hang it on the wall,” says the smith, and looks at your sword. “They look well there.”",
            "shichi" => "“My kettle is gone,” says Shichi. “And there is nobody left who could have taken it.”",
            "miller" => "“The wheel turns,” says the miller. “That is all it does.”",
            "suzu" => "“I shouted into the pond,” says Suzu. “It is a pond.”",
            _ => null
        };
    }

    /// <summary>Where a stage begins: litter, head, mine, out or morning.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string how)
    {
        foreach (var (fact, value) in ((string, string)[])[("parade.end", "dark"), ("hunt.ape", "settled"), ("ape.name", "Hihi"), ("hunt.wake", "none"), ("hunt.home", "none"), ("hunt.roads", "none"), ("hunt.mill", "settled"), ("mill.night", "1"), ("oyuki.home", "suma")]) w.Facts[fact] = value; Falls(w);
        if (how != "morning") w.Facts["after.days"] = "2"; if (how == "out") w.Facts["again.end"] = "open"; if (how is "head" or "mine") (w.Facts["hunt.again"], w.Facts["again.how"]) = ("night", how); w.Hour = how switch { "out" => 21.5f, "morning" => 8, _ => 19.2f };
        var at = how == "out" ? Wake.On(9.2f, .6f) : Wake.On(17.6f, 2.6f); var to = (how == "out" ? Wake.On(14.6f, -.6f) : Bride.Stands) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }

    private sealed class Now { public int Barks; public Vector3 At; } private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>Another game begins or is opened: what this one remembers is not true there.</summary>
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    internal static void Tick(ProjectGame w)
    {
        if (!Here(w)) return; var n = Games.GetValue(w, _ => new()); var h = w.Hunter;
        if (n.Barks == 0)
        {
            // Once, by night, on a road, far from every house.
            if (w.Tick % 30 != 0 || w.Fact("quiet.bark") != "" || After.First(w) || !Night(w) || w.Running != null || w.Rival != null || w.Dog.Mood != Hounds.Dogs.Heel || Far(h.Feet, h.FeetBefore) * 60 < 1 || Island.Isle.Places.Any(p => Far(p.At, h.Feet) < p.Radius + 12)) return;
            var ahead = h.Feet + Scale(Flat(h.Ahead), 11); if (Island.Isle.Beds.Min(b => b.Min(p => Far(p, ahead))) > 7) return; n.Barks = 1; n.At = Ground.On(ahead); w.Facts["quiet.bark"] = "1";
        }
        n.Barks++; if (n.Barks == 3) w.Dog.Visit(Ground.On(Mix(h.Feet, n.At, .45f)), n.At + new Vector3(0, .9f, 0)); if (n.Barks == 95) w.Cue("bark", w.Dog.Feet, 1); if (n.Barks == 420) { w.Dog.Leave(); n.Barks = 0; }
    }
}
