using MantisProject.Mountain;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>
    /// The first gate of the dark mountain. Sky.
    /// firstgate:road from below, :rack, :shelf, :beam, :back from the mountain, :sorted. :seal has turned them all, :hunter comes after the ape, :soon the day before it.
    /// </summary>
    private static readonly Site FirstGate = new("firstgate")
    {
        Reach = 340, Solids = Gate.Solids, Bare = Gate.Tended, Tick = Gate.Step, Draw = Gate.Draw,
        Stage = (w, words) =>
        {
            var (at, to) = Gate.From(words[1]); if (words[1] == "seal") for (int i = 0; i < 3; i++) w.Facts["gate.turned." + i] = "1"; if (words[1] == "hunter") w.Facts["hunt.ape"] = "settled"; if (words[1] == "soon") w.Facts["ape.terms"] = "1";
            return (at, Math.Atan2(at.X - to.X, at.Z - to.Z));
        },
    };
}
