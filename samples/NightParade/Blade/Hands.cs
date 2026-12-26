namespace MantisProject.Blade;

/// <summary>
/// What the hands have learnt from the great ones (briefs/hands.md): "leap", "breath", "rope". It was given by one who was settled, taken from one who was killed, or written off the picture of one who was bound.
/// Facts: "hands.leap" and so on = given, taken or bound. Whoever has the last scene of a hunt calls <see cref="Learns"/> once.
/// </summary>
internal static class Hands
{
    public static bool Has(ProjectGame w, string what) => w.Fact("hands." + what) != "";
    /// <summary>It was given, so it is gentle and reaches further.</summary>
    public static bool Given(ProjectGame w, string what) => w.Fact("hands." + what) == "given";
    /// <summary>In which way one has it: given, taken or bound.</summary>
    public static string How_(ProjectGame w, string what) => w.Fact("hands." + what);
    public static string How(Verdict verdict) => verdict switch { Verdict.Killed => "taken", Verdict.Bound => "bound", _ => "given" };
    /// <summary>What can be learnt: what it is called in the facts, from which hunt it comes, its drawing, and a sentence for each way in which one has it. It stands on its own leaf of the scroll.</summary>
    private static readonly (string What, string Hunt, string Picture, string Given, string Taken, string Bound)[] All =
    [
        ("leap", "tengu", "hands_leap", "He has shown you how to let go. From a height the wind takes you far.", "You have seen how he lets go. From a height you come down like a stone.", "The page shows how he lets go. From a height it carries you too."),
        ("breath", "mill", "hands_breath", "It has shown you how long a breath is. In deep water you can go under.", "You were under for as long as it was. In deep water you can go down again.", "The page shows how it holds its breath. In deep water you can hold yours."),
        ("rope", "roots", "hands_rope", "She has given you her rope. It goes over whatever is above you, and it holds.", "You have cut a rope out of her. It goes over whatever is above you.", "The page shows how the rope is laid. Yours goes over whatever is above you."),
        ("guard", "lord", "hands_guard", "He has shown you how to stand. What is too heavy for a blade you hold with your knees, and whoever is behind you is safe.", "You have stood before him. What is too heavy for a blade you hold with your knees, and in the last moment you throw it back.", "The page shows how he stands. What is too heavy for a blade you hold with your knees."),
        ("warm", "water", "hands_warm", "She has left you the warmth that she could not use. You breathe on what is cold, and it lets go.", "It is hotter in you than it was in the bath. You breathe on ice, and it gives way.", "The page shows a mouth, and steam. You breathe on what is cold, and it lets go."),
        ("half", "satori", "hands_half", "It has shown you how it listens. You hear a blow half a second before it is there.", "You see with one eye what it saw with both. It is there half a second before the blow, and it hurts.", "The page shows an eye. Half a second before a blow there is ink in the air."),
    ];
    /// <summary>Everything that the hands have learnt, with its drawing and what stands under it.</summary>
    public static IEnumerable<(string What, string Picture, string Words)> Learnt(ProjectGame w) => All.Where(a => Has(w, a.What)).Select(a => (a.What, a.Picture, w.Fact("hands." + a.What) switch { "given" => a.Given, "taken" => a.Taken, _ => a.Bound }));
    /// <summary>Whether the hands have something from this hunt.</summary>
    public static bool From(ProjectGame w, string hunt) => All.Any(a => a.Hunt == hunt && Has(w, a.What));
    public static void Learns(ProjectGame w, string what, string how) { if (Has(w, what)) return; w.Facts["hands." + what] = how; w.Cue("breath", w.Hunter.Eyes, .8f); }
}
