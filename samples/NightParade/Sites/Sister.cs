using MantisProject.Blade;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The room behind the harp of ice. Blade. sister@hour stands before the shut ice with the warm breath, sister:half with half of it gone, sister:open, sister:in within, sister:road further away; :hair and :heard for how the song has ended, :comb with the comb in the pocket, :taken, :bound or :none for how one has the breath, and :goes for somebody who does it.</summary>
    private static readonly Site Sister_ = new("sister")
    {
        At = () => Sister.Door, Reach = 120, Dig = Sister.Dig, Bare = p => Sister.Bare(p), Solids = Sister.Solids, Tick = Sister.Tick, Forget = Sister.Forget, Handles = Sister.Handles, Draw = Sister.Draw, Parts = Sister.Parts, Stage = Sister.Stage,
    };
}
