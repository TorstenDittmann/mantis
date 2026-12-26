namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>A straw roof beside the road after the lord, the abbot and the cold guest, and what stands before it in the morning. Tale. In three regions, so it is asked everywhere.</summary>
    private static readonly Site Morning = new("morning") { At = () => default, Open = Tale.Morning.Tended, Bare = Tale.Morning.Trodden, Tick = Tale.Morning.Step, Forget = Tale.Morning.Forget, Handles = Tale.Morning.Mats, Lid = Tale.Morning.Lid, Draw = Tale.Morning.Draw, Stage = Tale.Morning.Stage };
}
