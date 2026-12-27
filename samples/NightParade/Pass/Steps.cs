using System.Numerics;
using MantisProject.Island;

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

    /// <summary>
    /// What lies at the place where one stands and is not done yet, for whoever came here without being sent: the watchman, the bathhouse for nobody, the blind woman, the gate, the castle.
    /// Yunomori and the hall of roots have a goal of their own. The bathhouse asks for its first night only, and then again while one sits in its water.
    /// </summary>
    public static string? Here(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Running != null || w.Rival != null) return null; var h = w.Hunter.Feet;
        foreach (var (id, place, far) in Small) if (Exact.Far(h, Isle.Of(place).At) < far && (id != "nobody" || w.Fact("nobody.nights") == "" || w.Hunter.Seated) && Next(w, id) != null) return id;
        return null;
    }
    private static readonly (string Id, string Place, float Far)[] Small = [("watch", "watch", 75), ("nobody", "bathhouse", 26), ("harp", "icefall", 32), ("gate", "gatehouse", 40), ("lord", "castle", 60)];
}
