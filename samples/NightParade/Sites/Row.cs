namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The boat that is yours, wherever it lies. Stages: row:pier, row:out and row:goes.</summary>
    private static readonly Site Row = new("row") { At = () => Island.Isle.Of("amagaura").At, Ahead = 240, Parts = Coast.Mine.Parts, Forget = Coast.Mine.Forget, Handles = Coast.Mine.Handles, Draw = (canvas, w) => Coast.Mine.Of(w).Draw(canvas, w), Stage = Coast.Mine.Stage };
}
