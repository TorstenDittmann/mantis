namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Your teacher's hut, which becomes yours: roof, hearth and alcove. It lies over what <see cref="Mountain.Hermit"/> has built. Stages: own:road, own:roof, own:fire, own:block, own:alcove, own:sky, own:back.</summary>
    private static readonly Site Own = new("own")
    {
        At = () => Mountain.Hermit.Home.On(0, 0, 0), Tick = Homes.Own.Step, Forget = Homes.Own.Forget, Handles = Homes.Own.Handles, Lid = Homes.Own.Lid, Draw = Homes.Own.Draw, Stage = Homes.Own.Stage, Parts = () => [.. Homes.Own.Pieces.Select(p => (Action)(() => { while (p.Ahead()) { } }))],
    };
}
