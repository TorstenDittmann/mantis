namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The board in Isa's house that says who is at sea.</summary>
    private static readonly Site Tags = new("tags") { At = () => Coast.Isa.Home.At, Reach = 40, Ahead = 160, Tick = Coast.Tags.Tick, Forget = Coast.Tags.Forget, Handles = Coast.Tags.Handles, Stage = Coast.Tags.Stage, Parts = Coast.Tags.Parts };
}
