using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A little moonlight on Ilie while the knight fights him, from beside the eye and above. His rust is as dark as the walls behind him,
/// and a player has to read every wind-up. It ends before it reaches the ground.
/// </summary>
internal static class Moonlight
{
    private const float From = 6, To = 9;

    public static void Fall(World world, in Sight sight)
    {
        if (!world.Hero.Alive) return;
        foreach (var foe in world.Foes)
        {
            if (!foe.Alive || foe.Mind == null || foe.Kind.Name != "ilie") continue; float far = Vector3.Distance(foe.Feet, world.Hero.Feet), near = 1 - Turn.Smooth(From, To, far); if (near <= 0) continue;
            var middle = Vector3.Lerp(foe.PlacementAt(0).Translation, foe.PlacementAt(1).Translation, sight.Blend) + Vector3.UnitY * (1.25f * foe.Kind.Scale); var away = middle - sight.Eye; away.Y = 0; if (away.LengthSquared() < .04f) continue; away = Vector3.Normalize(away);
            var at = middle - away * 1.5f + new Vector3(-away.Z, 0, away.X) * 1.7f + Vector3.UnitY * 1.5f;
            sight.Lights.Add(LocalLight.Spot(at, new Vector3(.55f, .72f, 1) * (12 * near), 4.2f, Vector3.Normalize(middle - at), .42f, .72f) with { Scatter = 0, Specular = .7f });
        }
    }
}
