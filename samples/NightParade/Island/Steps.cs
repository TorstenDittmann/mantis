using System.Numerics;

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

    /// <summary>Somebody is needed who sleeps, so one can sit down there until it is light.</summary>
    internal static Handle Morning(string id, Vector3 at, string says) => new(id, at, "Sit down and wait for the morning", g => { g.Hour = 6.5f; g.Cue("cloth", at, .4f); g.Tell(says, 360); }) { Reach = 2.8f };
}
