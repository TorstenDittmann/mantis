using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>What the player's hands feel of the fight. The strong motor is weight, the weak one is steel.</summary>
internal static class Shake
{
    /// <summary>The rumble of a cue. A later one replaces an earlier one, so of all cues in a tick only the strongest is felt.</summary>
    public static Rumble? For(World world, int index)
    {
        var own = Of(world.Hero, world.Cues[index]); if (own is not { } rumble) return null; float weight = Weight(rumble);
        for (int i = 0; i < world.Cues.Count; i++) if (i != index && Of(world.Hero, world.Cues[i]) is { } other && (Weight(other) > weight || Weight(other) == weight && i > index)) return null;
        return rumble;
    }
    private static float Weight(Rumble r) => (r.Strong + r.Weak * .7f) * (80 + r.Milliseconds);

    private static Rumble? Of(Fighter hero, in Cue cue)
    {
        bool mine = cue.Who == hero.Id, by = cue.By == hero.Id; float s = Math.Clamp(cue.Strength, .2f, 2), near = 1 - Math.Clamp(Vector3.Distance(cue.At, hero.Feet) / 14, 0, 1);
        Rumble? Make(float strong, float weak, float milliseconds) => new(Math.Clamp(strong, 0, 1), Math.Clamp(weak, 0, 1), (int)milliseconds);
        return cue.Name switch
        {
            "hit" when mine => Make(.55f * s, .30f * s, 130 + 70 * s),
            "hit" when by => Make(.30f + .40f * s, .50f, 90 + 90 * s),
            "thud" when mine => Make(.45f * s, .30f, 90 + 40 * s),
            "clash" when mine => Make(.36f * s, .60f, 80 + 40 * s),
            "clash" when by => Make(.22f + .20f * s, .70f, 90 + 40 * s),
            "step" when mine && s > 1.2f => Make(.35f, 0, 90),
            "parry" when mine => Make(.45f, 1, 150),
            "parry" when by => Make(.85f, .85f, 230),
            "break" when mine => Make(1, .6f, 380),
            "break" when by => Make(.60f, .35f, 220),
            "clang" when mine => Make(.15f, .60f, 75),
            "charge" when mine => Make(0, .35f, 130),
            "evade" when mine => Make(0, .22f, 50),
            "land" when mine => Make(.42f * s, .10f * s, 60 + 80 * s),
            "grab" when mine && s > .4f => Make(.30f, .18f, 60),
            "heave" when mine => Make(.14f * s, 0, 160),
            "kneel" or "death" when mine => Make(1, .4f, 650),
            "death" when by => Make(.5f, .2f, 180),
            "timber" when near > 0 => Make(.5f * s * near, .3f * near, 160 + 60 * s),
            "rubble" or "slam" when near > 0 => Make(.8f * s * near, .35f * near, 220 + 120 * s),
            _ => null
        };
    }
}
