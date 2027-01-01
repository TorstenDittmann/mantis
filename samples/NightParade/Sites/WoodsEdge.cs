namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The edge of the wood above Momiji, where the ape sits in the evening if one has settled with it.</summary>
    private static readonly Site WoodsEdge = new("woodsedge") { At = () => Tale.WoodsEdge.Near, Reach = 140, Tick = Tale.WoodsEdge.Tick, Forget = Tale.WoodsEdge.Forget, Handles = Tale.WoodsEdge.Handles, Draw = Tale.WoodsEdge.Draw, Stage = Tale.WoodsEdge.Stage };
}
