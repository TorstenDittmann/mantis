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
    public static string How(Verdict verdict) => verdict switch { Verdict.Killed => "taken", Verdict.Bound => "bound", _ => "given" };
    /// <summary>What the scroll says once, beside the picture of whom one has it from: the drawing, and one sentence.</summary>
    public static (string Picture, string Words)? Leaf(ProjectGame w, string hunt) => (hunt, w.Fact("hands.leap")) switch
    {
        ("tengu", "given") => ("hands_leap", "He has shown you how to let go. From a height the wind takes you far."),
        ("tengu", "taken") => ("hands_leap", "You have seen how he lets go. From a height you come down like a stone."),
        ("tengu", "bound") => ("hands_leap", "The page shows how he lets go. From a height it carries you too."),
        _ => null
    };
    public static void Learns(ProjectGame w, string what, string how) { if (Has(w, what)) return; w.Facts["hands." + what] = how; w.Cue("breath", w.Hunter.Eyes, .8f); }
}
