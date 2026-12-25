using System.Numerics;

namespace MantisProject.Homes;

/// <summary>The places of Homes that stand alone in the country, so that everybody else has to name them only once.</summary>
internal static class Outlying
{
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        ColdSmithy.Draw(canvas, w); LoneBell.Draw(canvas, w);
    }
    public static void Step(ProjectGame w)
    {
        ColdSmithy.Step(w); LoneBell.Step(w);
    }
    /// <summary>Where nothing may grow.</summary>
    public static bool Tended(Vector3 p) => ColdSmithy.Tended(p) || LoneBell.Tended(p);
    /// <summary>Where a line comes from that somebody says there.</summary>
    public static Vector3? Voice(ProjectGame w, string text) => ColdSmithy.Voice(w, text);
}
