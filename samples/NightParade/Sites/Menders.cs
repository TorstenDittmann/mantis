namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The hut of the two who mend nets, which one may enter. Its solids stand in the plan of the village. Stages menders:out, door, in, net, cords and bed, with the number of knots behind it.</summary>
    private static readonly Site Menders = new("menders") { At = () => Homes.Menders.Home.At, Reach = 200, Tick = Homes.Menders.Tick, Handles = Homes.Menders.Handles, Draw = Homes.Menders.Draw, Parts = Homes.Menders.Parts, Stage = Homes.Menders.Stage };
}
