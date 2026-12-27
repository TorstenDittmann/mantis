using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The next step in each story of the land, in one plain line and with the point it lies at. Tale asks here and shows it. The line begins with the key in square brackets, if there is one.
/// Null means that there is nothing to do here at the moment: the story is over, or one has to go on one's way first and will find something changed on coming back.
/// </summary>
internal static class Steps
{
    /// <summary>People first, then the small things beside the road.</summary>
    public static readonly string[] All = ["ropeway", "wreck", "steps", "orchard", "graves", "shore", "hush", "rope", "kasa", "six", "door", "boat"];
    public static (string Do, Vector3 At)? Next(ProjectGame w, string id) => id switch
    {
        "ropeway" => TwoRoofs.Next(w), "wreck" => Stranger.Next(w), "steps" => Terraces.Next(w), "orchard" => Orchard.Next(w), "graves" => Graves.Next(w), "shore" => Driftwood.Next(w), "hush" => Hushed.Next(w), "rope" => Handrail.Next(w), "kasa" => Wayside.Next(w), "six" or "door" or "boat" when w.Chapter == Chapter.Free => Finds.Next(w, id), _ => null
    };

    /// <summary>What has been begun here and lies within sight. It is the goal for as long as one stays, and whoever walks on is not called back. With "looks" one has come to look round, and it need not have been begun.</summary>
    internal static (string Id, string Do, Vector3 At)? Beside(ProjectGame w, bool looks, string but)
    {
        (string, string, Vector3)? best = null; float near = 60;
        foreach (string id in All) if (id != but && (looks || Begun(w, id)) && Next(w, id) is { } n && Far(n.At, w.Hunter.Feet) is var far && far < near) (best, near) = ((id, n.Do, n.At), far);
        return best;
    }
    private static bool Begun(ProjectGame w, string id)
    {
        bool Has(params string[] facts) { foreach (string f in facts) if (w.Fact(f) != "") return true; return false; }
        return id switch
        {
            "ropeway" => Has("ropeway.talk.west", "ropeway.talk.east", "ropeway.thread", "ropeway.hood", "ropeway.over", "ropeway.end"), "wreck" => Has("wreck.talk", "wreck.faces", "wreck.turned", "wreck.end", "wreck.ash", "wreck.top"), "steps" => Has("steps.talk", "steps.night", "steps.word", "steps.basket", "steps.end"),
            "orchard" => Has("said.priest", "orchard.paper", "orchard.rub", "orchard.end"), "graves" => Has("graves.talk", "graves.long", "graves.bed", "graves.end"), "shore" => Has("shore.talk", "shore.board", "shore.end"), "hush" => Has("hush.pebble", "hush.heard", "hush.plug"),
            "rope" => Has("rope.read", "rope.pull", "rope.name"), "kasa" => Has("kasa", "kasa.sandal"), "six" => Has("six", "six.seen"), "door" => Has("door"), "boat" => Has("boat.down"), _ => false
        };
    }

    /// <summary>Somebody is needed who sleeps, so one can sit down there until it is light.</summary>
    internal static Handle Morning(string id, Vector3 at, string says) => new(id, at, "Sit down and wait for the morning", g => { g.Hour = 6.5f; g.Cue("cloth", at, .4f); g.Tell(says, 360); }) { Reach = 2.8f };
}
