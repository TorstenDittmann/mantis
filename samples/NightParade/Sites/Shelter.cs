namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>A straw roof beside the snow road, where one waits for the night of the white fox. Hounds. Stages: shelter and shelter:road.</summary>
    private static readonly Site Shelter = new("shelter")
    {
        At = () => Hounds.Shelter.Roof, Open = Hounds.Shelter.Tended, Bare = Hounds.Shelter.Trodden, Tick = Hounds.Doze.Tick, Forget = Hounds.Doze.Forget, Handles = Hounds.Shelter.Handles, Lid = Hounds.Doze.Lid, Draw = Hounds.Shelter.Draw, Stage = Hounds.Shelter.Stage,
    };
}
