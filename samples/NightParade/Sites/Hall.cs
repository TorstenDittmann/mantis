using Ring = MantisProject.Mountain.Hall;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>
    /// The hall where the gods met. Sky.
    /// hall:road, :in, :pool, :crater, :human, :sat, :pour with the dipper in the hands, :post, and one for each of the others: :fox, :ape, :crow, :sea, :silk, :ice, :root.
    /// </summary>
    private static readonly Site Hall = new("hall")
    {
        Reach = 440, Dig = (x, z, h) => Ring.Dig(x, z, Ring.Crest(x, z, h)), Solids = Ring.Solids, Open = Ring.Tended, Bare = Ring.Tended, Tick = Ring.Step, Forget = Ring.Forget, Draw = Ring.Draw,
        Stage = (w, words) => { var (at, to) = Ring.From(words[1]); Ring.Begin(w, words[1]); return (at, Math.Atan2(at.X - to.X, at.Z - to.Z)); },
    };
}
