using System.Numerics;
using MantisProject.Island;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The two roofs. The smoke over them is seen from afar.</summary>
    private static readonly Site Ropeway = new("ropeway")
    {
        At = () => new Vector3(-600, 0, 510), Reach = 700, Dig = TwoRoofs.Dig, Solids = TwoRoofs.Solids, Open = TwoRoofs.Open, Bare = TwoRoofs.Tended, Tick = TwoRoofs.Tick, Forget = TwoRoofs.Forget, Handles = TwoRoofs.Handles, Draw = TwoRoofs.Draw,
        Mouth = TwoRoofs.Mouth, Thought = TwoRoofs.Thought, Stage = TwoRoofs.Stage, Parts = TwoRoofs.Parts,
    };
}
