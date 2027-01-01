namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Two stretches of the old road that are still paved, behind Amagaura and before the thousand steps. Nothing happens there.</summary>
    private static readonly Site Paving = Paved("paving", 0), Paving_ = Paved("paving2", 1);
    private static Site Paved(string id, int way) => new(id) { At = () => Island.Paving.Middle(way), Reach = 120, Ahead = 260, Draw = (canvas, _) => Island.Paving.Draw(canvas, way), Parts = () => Island.Paving.Parts(way), Bare = way == 0 ? Island.Paving.Bare : null };
}
