using System.Numerics;

namespace MantisProject;

/// <summary>A sledge dog. Acts: "sit", "lie", "bark", "growl", "howl", "pull", "eat".</summary>
internal sealed class Dog(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw) { public override float Tall => .75f; public override Style Style => Style.Dog; protected override (float, Vector3) Grey => (.35f, new(.36f, .33f, .30f)); }

/// <summary>A penguin: a small one at the shore, or one of the six-foot blind white ones in the deep.</summary>
internal sealed class Penguin(string id, Vector3 feet, float yaw = 0, bool blind = false) : Being(id, feet, yaw) { public override float Tall => blind ? 1.85f : .7f; protected override (float, Vector3) Grey => (blind ? .75f : .3f, blind ? new(.85f, .84f, .80f) : new(.10f, .11f, .13f)); }

internal sealed class Seal(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw) { public override float Tall => .7f; protected override (float, Vector3) Grey => (1.6f, new(.20f, .19f, .18f)); }

/// <summary>An Old One, eight feet tall. Acts: "frozen" (a specimen), "cut" (on the table), "stand", "walk", "fly", "carve", "headless" (dead in the tunnel).</summary>
internal sealed class OldOne(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public override float Tall => 2.45f;
    public override Style Style => Style.Elder;
    /// <summary>It comes for the player, with the life of six men.</summary>
    public OldOne Attack(float life = 6) { (Life, Foe, Fierce) = (life, true, (3.1f, .3f)); Act("walk"); return this; }
     protected override (float, Vector3) Grey => (1.05f, new(.24f, .27f, .25f));
}
