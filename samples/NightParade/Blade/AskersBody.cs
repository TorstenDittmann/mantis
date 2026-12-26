using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Blade;

internal static partial class AskersShape
{
    /// <summary>One of the three, with what he holds.</summary>
    private static void Man(Canvas canvas, ProjectGame w, Askers t, Asker man)
    {
        var p = ManPose.Between(man.Was, man.Pose, canvas.Blend); float since = (man.Age + canvas.Blend) / 60;
        string id = "kyuzo/ask" + man.Role; Folk.People.Draw(canvas, new(id, p.Feet, p.Ahead, canvas.Eye, Bow: p.Bow, Sits: man.Mood == Bears_.Kneels));
        if (man.Armed) Steel(canvas, Grip(p.World(p.Steel.Hilt), Way(p, p.Steel.Point), Way(p, p.Steel.Edge)), "ask-blade" + man.Role, large: man.Role == 1 ? .64f : 1);
    }
    private static Vector3 Way(in ManPose p, Vector3 own) => Exact.Right(p.Ahead) * own.X + new Vector3(0, own.Y, 0) + p.Ahead * own.Z;
}
