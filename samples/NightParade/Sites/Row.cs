namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The boat that is yours, wherever it lies. Stages: row:pier, row:out, row:goes, row:sails, row:sea, and row:rope before the two tied rocks.</summary>
    private static readonly Site Row = new("row") { At = () => Island.Isle.Of("amagaura").At, Ahead = 1200, Parts = () => [.. Coast.Mine.Parts(), .. Coast.Ledges.Parts(), .. Coast.Wedded.Parts(), .. Coast.Gulls.Parts(), .. Coast.Beyond.Parts()], Forget = Coast.Mine.Forget, Handles = Coast.Mine.Handles, Draw = (canvas, w) => { Coast.Ledges.Draw(canvas, w); Coast.Wedded.Draw(canvas); Coast.CavePicture.Outside(canvas); Coast.Gulls.Draw(canvas, w); Coast.Beyond.Draw(canvas, w); Coast.Mine.Of(w).Draw(canvas, w); }, Stage = Coast.Mine.Stage };
}
