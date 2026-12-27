namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>One face from half a metre away in the light of the island, for pictures: faces:oyuki@10, faces:genzo:lamp@21, faces:miller:rain@14. Folk. In the game nothing of it is ever there.</summary>
    private static readonly Site Faces = new("faces") { At = () => default, Draw = Folk.Portrait.Draw, Stage = Folk.Portrait.Stage };
}
