using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>How far the ground lets a foot slide. The rules read it, for you and for whatever runs at you.</summary>
internal static class Slick
{
    /// <summary>From 0, where every foot holds, to 1 for boards in the rain. Under a roof it is dry, and earth under leaves holds better than stone.</summary>
    public static float At(ProjectGame w, Vector3 at)
    {
        float wet = Math.Clamp((Skies.Air.Over(w, at).Wet - .3f) / .5f, 0, 1); if (wet <= 0 || Covered(w, at)) return 0;
        if (Ground.Floor(at with { Y = at.Y + .3f }) > Ground.Height(at.X, at.Z) + .12f) return wet;
        return wet * (w.Here?.Kind is "town" or "village" || Isle.RoadOff(at.X, at.Z) < 2 ? .85f : .65f);
    }

    // Walls on three sides.
    internal static bool Covered(ProjectGame w, Vector3 at)
    {
        if (w.Here == null) return false; int walls = 0; var e = at + new Vector3(0, 1.6f, 0);
        foreach (var way in Ways) if (Ground.Hidden(e, e + way)) walls++; return walls >= 3;
    }
    private static readonly Vector3[] Ways = [new(7, 0, 0), new(-7, 0, 0), new(0, 0, 7), new(0, 0, -7)];
}
