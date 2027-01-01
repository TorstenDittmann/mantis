namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The hall of roots. The place is Pass, the hunt is Great.</summary>
    private static readonly Site Roots = new("roots")
    {
        Reach = 420, Dig = Pass.Roots.Dig, Solids = Pass.Roots.Solids, Tick = Pass.Roots.Tick, Forget = Pass.Roots.Forget, Handles = w => Pass.Roots.Handles(w).Concat(Pass.Roots.AtBough(w)).Concat(Great.Repairs.AtGrave(w)), Draw = (canvas, w) => { Pass.Roots.Draw(canvas, w); Great.Repairs.Burning(canvas, w); }, Beams = w => w.Running == null ? [Pass.Roots.Bough] : [], Mouth = Great.Promise.Voice, Parts = () => [.. Pass.Roots.Parts(), .. Great.NurseLook.Parts(), .. Great.RootsPicture.Parts()], Warm = Pass.Roots.Warm, Thought = Pass.Roots.Thought, Stage = Pass.Roots.Stage,
        Open = p => Pass.Roots.Stands(p.X, p.Z, 1.2f), Bare = p => Pass.Roots.Stands(p.X, p.Z, -.6f),
    };
}
