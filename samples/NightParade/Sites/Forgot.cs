namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>An umbrella that nobody forgot, a hundred metres off the road in the rain. Hounds. Stages forgot:close, :behind, :caught, :dog, :you. It is asked everywhere, because it goes along for one road.</summary>
    private static readonly Site Forgot = new("forgot") { At = () => Hounds.Astray.Forgot.To, Tick = Hounds.Forgot.Tick, Forget = Hounds.Forgot.Forget, Handles = Hounds.Forgot.Handles, Draw = Hounds.Forgot.Draw, Stage = Hounds.Forgot.Stage };
}
