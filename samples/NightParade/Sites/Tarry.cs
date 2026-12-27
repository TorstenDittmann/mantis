namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The seats of the coast where one waits for the sea, the rain or the evening.</summary>
    private static readonly Site Tarry = new("tarry") { At = () => Island.Isle.Of("amagaura").At, Tick = Coast.Tarry.Tick, Forget = Coast.Tarry.Forget, Handles = Coast.Tarry.Handles, Lid = Coast.Tarry.Lid };
}
