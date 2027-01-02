namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What nobody has carried away from the beach of Amagaura. The ways and the sand themselves are in the ground, see <see cref="Island.Land"/> and <see cref="Island.Woods"/>.</summary>
    private static readonly Site Strandways = new("strandways") { At = () => Isle.Of("amagaura").At, Reach = 260, Ahead = 320, Draw = Island.Strandways.Draw, Parts = Island.Strandways.Parts };
}
