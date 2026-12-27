namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Five high things beside the roads that one sees from far away. Stages: afar:ice, afar:cloth, afar:umbrella, afar:white, afar:red.</summary>
    private static readonly Site Afar = new("afar")
    {
        At = () => Island.Afar.Red.Value, Ahead = 9999, Solids = Island.Afar.Solids, Open = Island.Afar.Open, Bare = Island.Afar.Bare, Handles = Island.Afar.Handles, Draw = Island.Afar.Draw, Parts = Island.Afar.Parts, Stage = Island.Afar.Stage,
    };
}
