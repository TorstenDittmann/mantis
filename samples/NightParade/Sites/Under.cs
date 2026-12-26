using System.Numerics;
using MantisProject.Blade;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Going under. Blade. It is no place of its own, only where a stage begins: under:pond@15 at the edge of the mill pond, under:reeds at the reed ferry, and :below in the water, with :taken or :bound for how one has learnt it, and :none for not at all.</summary>
    private static readonly Site Under = new("under")
    {
        At = () => Yokai.MillPond.Middle, Reach = 40,
        // Only for the test of the breath: a roof over the water, half a metre below its surface, which one does not get through.
        Dives = (w, from, to) => w.Fact("under.roof") == "" || from.Y > Yokai.MillPond.Level - .5f ? null : Blade.Deep.Land(w, from, to, Yokai.MillPond.Level) is var at ? at with { Y = MathF.Min(at.Y, Yokai.MillPond.Level - .5f) } : null,
        Stage = (w, words) =>
        {
            string how = words.Contains("taken") ? "taken" : words.Contains("bound") ? "bound" : "given"; if (!words.Contains("none")) w.Facts["hands.breath"] = how; w.Facts["hunt.mill"] = how == "given" ? "settled" : how == "taken" ? "killed" : "bound";
            if (words.Contains("roof")) w.Facts["under.roof"] = "1"; var m = words.Contains("reeds") ? new Vector3(-128, 0, 349) : Yokai.MillPond.Middle; var from = words.Contains("reeds") ? new Vector3(-160.5f, 0, 337.2f) : m + new Vector3(3, 0, 9.5f); var to = m - from; return (words.Contains("below") ? m : from, MathF.Atan2(-to.X, -to.Z));
        },
    };
}
