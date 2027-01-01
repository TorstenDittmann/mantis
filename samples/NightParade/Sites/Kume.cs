namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The bowl from the table of Kume and the night at the cord. Her room stands in the plan of Tokowa. Stages kume:road, door, in, jars, beds and cord, with held, set, eaten or seen behind it.</summary>
    private static readonly Site EmptyBowl = new("kume") { At = () => White.Kume.Room.Home.At, Tick = White.Kume.Nights, Handles = White.Kume.Handles, Draw = White.Kume.Hand, Stage = White.Kume.Stage };
}
