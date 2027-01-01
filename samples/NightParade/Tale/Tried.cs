using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The first use of what the hands have learnt (<see cref="Blade.Hands"/>). Each strength has a place close to where it is won, and until one has used it there, that place is the next goal.
/// Nobody has to: whoever chooses something else in the scroll, walks away or takes longer than four minutes goes on with that.
/// </summary>
internal static class Tried
{
    private const float Close = 300, /* The lord gives it in the castle, and its first wind blows before the gate. */ Castle = 800; private const int Waits = 60 * 240;
    private static readonly (string What, Func<ProjectGame, (string Do, Vector3 At)?> Next)[] All =
    [
        ("leap", Stones), ("guard", w => Blade.Saddle.Held(w) ? null : Blade.Steps.Next(w, "saddle")), ("warm", w => Blade.Sister.Open(w) ? null : Blade.Steps.Next(w, "sister")), ("rope", Bough), ("breath", Yokai.UnderDam.Next)
    ];
    /// <summary>Whoever has leapt once still has to get down from the stones.</summary>
    private static (string, Vector3)? Stones(ProjectGame w) => w.Fact("hands.leap.used") == "" ? Blade.WindStones.Onward(w.Hunter.Feet) : Blade.WindStones.Down(w.Hunter.Feet);
    private static (string, Vector3)? Bough(ProjectGame w)
    {
        var beam = Pass.Roots.Bough; if (w.Fact("roots.threads") != "") return null;
        return !w.Hunter.Roped ? ("[look] Throw the rope over " + beam.Name, beam.At) : w.Hunter.Hanging && Length(beam.At - w.Hunter.Holds_) < 1.9f ? ("[look] Look at the threads", Pass.Roots.Tied) : ("Look up and climb the rope", beam.At);
    }

    /// <summary>What the hands could try out here. It counts the time that somebody has spent near it.</summary>
    internal static Goal? Next(ProjectGame w, int went)
    {
        foreach (var (what, next) in All)
        {
            if (w.Fact("tried." + what) != "" || what != "breath" && !Blade.Hands.Has(w, what)) continue;
            bool up = what == "leap" && w.Hunter.Feet.Y > 20 && Blade.WindStones.From(w.Hunter.Feet) < .5f && w.Fact("hands.leap.used") != "";
            if (what == "rope" && (Far(Pass.Roots.Middle, w.Hunter.Feet) > 14 || w.Hunter.Feet.Y > Pass.Roots.Middle.Y + 5) || what == "breath" && Far(Yokai.MillPond.Middle, w.Hunter.Feet) > 60) continue;
            if (next(w) is not { } step) { if (what != "breath" || w.Fact("hands.breath.used") != "") w.Facts["tried." + what] = "1"; continue; }
            if (Far(step.At, w.Hunter.Feet) > (what == "guard" ? Castle : Close)) continue;
            int spent = (int.TryParse(w.Fact("trying." + what), out int s) ? s : 0) + went; w.Facts["trying." + what] = $"{spent}"; if (spent > Waits && !up) { w.Facts["tried." + what] = "left"; w.Facts.Remove("trying." + what); continue; }
            return new("try-" + what + "." + Goals.Bare(Goals.Front(step.Do)), Goals.Front(step.Do), step.At) { Near = true };
        }
        return null;
    }
}
