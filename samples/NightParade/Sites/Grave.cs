namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>A small grave with fresh flowers, in the wood above Momiji. Hounds.</summary>
    private static readonly Site Grave = new("grave")
    {
        At = () => Hounds.Astray.Grave.To, Reach = 290, Tick = Hounds.Grave.Tick, Handles = Hounds.Grave.Handles, Forget = Hounds.Grave.Forget, Draw = Hounds.Grave.Draw, Parts = Hounds.Grave.Parts, Stage = Hounds.Grave.Stage,
    };
}
