namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The house on the road to the shut gate where capes of straw were sold. Stages capes:road, door, in, rack, straw and back, with taken, worn, given or gone behind it.</summary>
    private static readonly Site Caped = new("capes")
    {
        At = () => Homes.Capes.Home.At, Reach = 260, Solids = Homes.Capes.Solids, Dig = Homes.Capes.Dig, Open = p => Homes.Capes.Stands(p, 1.6f), Bare = p => Homes.Capes.Stands(p, .2f), Tick = Homes.Capes.Tick, Warm = Homes.Capes.Warm, Handles = Homes.Capes.Handles, Draw = Homes.Capes.Draw, Parts = Homes.Capes.Parts, Stage = Homes.Capes.Stage,
    };
}
