using System.Numerics;

namespace MantisProject;

/// <summary>
/// A member of the expedition. The names are "dyer", "danforth", "lake", "gedney", "pabodie", "atwood", "carroll", "ropes", "sherman", "mctighe",
/// "larsen", "moulton", "fowler", "mills", "boudreau", "orrendorf", "watkins", "douglas" and "thorfinnssen".
/// </summary>
internal sealed class Person(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    /// <summary>His torch is burning.</summary>
    public bool Lit { get; set; }
}
