namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What sits under the bowl that is turned over by day.</summary>
    private static readonly Site Bowl = new("bowl") { At = () => Coast.Isa.Home.At, Reach = 40, Tick = Coast.Isa.Tick, Forget = Coast.Isa.Forget, Handles = Coast.Isa.Handles, Stage = Coast.Isa.Stage };
}
