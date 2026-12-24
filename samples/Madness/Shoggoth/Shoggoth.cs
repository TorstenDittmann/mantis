using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>The shoggoth. It fills a tunnel fifteen feet wide and is as long as it wants to be. Acts: "still", "search", "hunt".</summary>
internal sealed class Shoggoth(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public override float Tall => 4.4f;
    protected override (float, Vector3) Grey => (4.4f, new(.03f, .035f, .03f));
    /// <summary>It has the player.</summary>
    public bool Caught(World world) => Length(world.Hero.Feet - Feet) < 2.6f;
}
