namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Six large things that people have put up beside the roads. Stages: sign:crow, sign:gate, sign:carps, sign:wheel, sign:lamp, sign:snow.</summary>
    private static readonly Site Landmarks = new("sign")
    {
        At = () => Isle.Of("tokowa").At, Ahead = 9999, Solids = Island.Landmarks.Solids, Open = Island.Landmarks.Open, Bare = Island.Landmarks.Bare, Handles = Island.Landmarks.Handles, Draw = Island.Landmarks.Draw, Parts = Island.Landmarks.Parts, Stage = Island.Landmarks.Stage,
    };
}
