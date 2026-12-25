using MantisProject.White;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The doll bridge and its stream. Folk.</summary>
    private static readonly Site Dolls = new("dolls")
    {
        Solids = White.Dolls.Solids, Tick = White.Dolls.Tick, Handles = White.Dolls.Handles, Draw = White.Dolls.Draw, Parts = White.Dolls.Parts,
        Reach = 340, Open = p => Brook.Edge(p.X, p.Z) < 1.4f, Bare = p => Brook.Edge(p.X, p.Z) < .25f,
    };
}
