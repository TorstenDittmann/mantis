namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The long road over the pass in three stretches: poles and a sledge, ropes and the prints of something large, drifts and a frozen fall. Pass. Stages: roads:sledge, roads:wolves and roads:wind, and with :back the other way.</summary>
    private static readonly Site WhiteRoads = new("roads")
    {
        At = () => Pass.WhiteRoads.Middle, Reach = 700, Solids = Pass.WhiteRoads.Solids, Draw = Pass.WhiteRoads.Draw, Parts = Pass.WhiteRoads.Parts, Stage = Pass.WhiteRoads.Stage,
        Open = p => Pass.WhiteRoads.Stands(p, 1.0f), Bare = p => Pass.WhiteRoads.Stands(p, .1f),
    };
}
