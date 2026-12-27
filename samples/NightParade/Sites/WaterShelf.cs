using MantisProject.Blade;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The shelf behind the water, in the gorge of the two roofs. Blade. behind:rim@hour stands under the trunk with the rope, behind:shelf on the shelf, with :taken, :bound or :none for how one has the rope, and :leap for whoever has the leap as well.</summary>
    private static readonly Site BehindTheWater = new("behind")
    {
        At = () => WaterShelf.Middle, Reach = 260, Dig = WaterShelf.Dig, Tick = WaterShelf.Tick, Handles = WaterShelf.Handles, Beams = _ => [WaterShelf.Beam], Draw = WaterShelf.Draw, Parts = WaterShelf.Parts, Stage = WaterShelf.Stage,
    };
}
