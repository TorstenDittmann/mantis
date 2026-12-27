using System.Numerics;

namespace MantisProject.Pass;

/// <summary>
/// The next step at each place of the pass, in one plain line and with the point it lies at. Tale asks here and shows it. The line begins with the key in square brackets, if there is one.
/// Null means that there is nothing to do here at the moment, or that the fight of the lord or of the roots runs, which Great answers for.
/// </summary>
internal static class Steps
{
    /// <summary>Contracts first, then the open moments.</summary>
    public static readonly string[] All = ["water", "lord", "roots", "gate", "watch", "nobody", "harp"];
    public static (string Do, Vector3 At)? Next(ProjectGame w, string id) => id switch
    {
        "water" => ColdWater.Next(w), "lord" => Castle.Next(w), "roots" => Roots.Next(w), "gate" => ShutGate.Next(w), "watch" => Watch.Next(w), "nobody" => Nobody.Next(w), "harp" => Harp.Next(w), _ => null
    };
}
