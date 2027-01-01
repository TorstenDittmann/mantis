namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What shines by itself by night: trunks with moon-night mushrooms beside the road up the dark mountain.</summary>
    private static readonly Site NightTrunks = new("nighttrunks")
    {
        At = () => Island.NightLights.Middle, Reach = 420, Solids = Island.NightLights.Solids, Draw = Island.NightLights.Draw, Parts = Island.NightLights.Parts,
        Open = p => Island.NightLights.Stands(p, 1.1f), Bare = p => Island.NightLights.Stands(p, .7f),
    };
    /// <summary>One stem in the bamboo that listens is gold inside by night.</summary>
    private static readonly Site NightStem = new("nightstem") { At = () => Island.Isle.Of("bamboo").At, Reach = 120, Draw = Island.NightLights.DrawStem, Parts = Island.NightLights.StemParts, Handles = Island.NightLights.Handles };
}
