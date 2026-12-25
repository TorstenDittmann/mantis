using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The prepared assets, by group. Only what a chapter names in <see cref="Chapter.Packs"/> is in memory. A recipe puts its assets into groups,
/// see Art/recipes.cs. Whatever is in no group is always there, so keep that small.
/// </summary>
internal static class Stock
{
    public static Assets Core { get; } = Assets.Load(typeof(ProjectGame).Assembly);

    /// <summary>The assets of a group, with everything that is always there. Inside <see cref="Place.Load"/> and Draw it is ready.</summary>
    public static Assets Of(string group) { if (!Core.Groups.Contains(group)) return Core; var load = Core.LoadGroup(group); return load.IsCompleted ? load.Assets : load.Wait(); }

    /// <summary>Begin to load what a chapter needs, and forget the rest. Returns whether all of it is there.</summary>
    public static bool Fetch(string[] groups, bool wait)
    {
        foreach (string old in Core.LoadedGroups.ToArray()) if (!groups.Contains(old)) { Core.Unload(old); Relief.Forget(); }
        bool ready = true; foreach (string group in groups) if (Core.Groups.Contains(group)) { var load = Core.LoadGroup(group); if (wait) load.Wait(); ready &= load.IsCompleted; }
        if (ready) Takes.Gather(); return ready;
    }
}
