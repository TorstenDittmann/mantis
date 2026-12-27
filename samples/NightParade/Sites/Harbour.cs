namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The tower, the huts and the flags of Amagaura, for whoever comes over the rise. What they stop stands in the plan of the village, so that the smoke of the evening finds their roofs.</summary>
    private static readonly Site Harbour = new("harbour") { At = () => Isle.Of("amagaura").At, Reach = 700, Ahead = 420, Open = Homes.Harbour.Open, Bare = Homes.Harbour.Bare, Draw = Homes.Harbour.Draw, Parts = Homes.Harbour.Parts };
    /// <summary>What one does on the tower: up the ladder, the look over the bay, and the lamp in the nights when nobody lights it. Stages tower:foot, tower:gallery, tower:dark (all is there to light it), tower:lit (a boat is out), tower:head (something has come up beside it) and tower:led, with an hour behind an @.</summary>
    private static readonly Site Tower = new("tower") { At = () => Isle.Of("amagaura").At, Tick = Homes.LightTower.Tick, Forget = Homes.LightTower.Forget, Handles = Homes.LightTower.Handles, Hands = Homes.LightTower.Hands, Parts = Homes.LightTower.Parts, Stage = Homes.LightTower.Stage };
}
