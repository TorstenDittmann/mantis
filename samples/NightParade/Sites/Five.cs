namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The table for five, in the white wood. Hounds. Stages five:close, :poured and :drunk when one comes by again.</summary>
    private static readonly Site Five = new("five")
    {
        At = () => Hounds.Astray.Five.To, Reach = 330, Dig = Hounds.Five.Dig, Bare = Hounds.Five.Bare, Tick = Hounds.Five.Tick, Handles = Hounds.Five.Handles, Draw = Hounds.Five.Draw, Parts = Hounds.Five.Parts, Stage = Hounds.Five.Stage,
    };
}
