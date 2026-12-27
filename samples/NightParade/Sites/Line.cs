namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The fishing line in one's own boat. Stages: line:out, and line:0 to line:7 for what comes up.</summary>
    private static readonly Site Line = new("line") { At = () => Coast.DryStep.Middle, Ahead = 1200, Parts = Coast.Angler.Parts, Forget = Coast.Angler.Forget, Handles = Coast.Angler.Handles, Stage = Coast.Angler.Stage };
}
