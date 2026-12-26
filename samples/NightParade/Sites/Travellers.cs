namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Those who are on the way between the places by day. Folk. They are everywhere, so they have no reach, and look themselves who is near.</summary>
    private static readonly Site Travellers = new("travellers")
    {
        At = () => default, Tick = Folk.Travellers.Tick, Forget = Folk.Travellers.Forget, Handles = Folk.Travellers.Handles, Draw = Folk.Travellers.Draw, Mouth = Folk.Travellers.Mouth, Stage = Folk.Travellers.Stage, Open = Folk.Travellers.Open, Bare = Folk.Travellers.Bare,
    };
}
