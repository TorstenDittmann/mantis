using System.Numerics;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The recorded visit. Each leg holds one set of controls while the camera eases to a new heading. The
/// legs are data, not a pilot: nothing here looks at the world, so the same input runs in every condition.
/// </summary>
internal static class Route
{
    /// <param name="Ticks">How long the leg lasts.</param>
    /// <param name="Forward">Walk along the camera heading, from -1 to 1.</param>
    /// <param name="Yaw">Camera heading at the end of the leg in degrees. Zero faces the arch, 90 the east side.</param>
    /// <param name="Pitch">Camera pitch at the end of the leg in degrees, up positive.</param>
    /// <param name="Tap">Buttons pressed on the leg's first tick.</param>
    /// <param name="Hold">Buttons held for the whole leg.</param>
    private readonly record struct Leg(int Ticks, float Forward, float Yaw, float Pitch = -4, PlayerButtons Tap = 0, PlayerButtons Hold = 0);

    private static readonly Leg[] Legs =
    [
        new(70, 0, -10, -2, PlayerButtons.Inventory),                                     // Look over the square.
        new(100, 1, -53, -3, PlayerButtons.Inventory),                                  // Cross to the trellis.
        new(110, 1, -53, -3, 0, PlayerButtons.Sprint),
        new(110, 1, -88, 6),
        new(190, 1, -90, 2),                                     // Climb it and pull up onto the terrace.
        new(60, 0, -147, -6),
        new(110, 1, -147, -8),                                   // Take the key from its post.
        new(50, 0, -150, -8, PlayerButtons.Interact),
        new(80, 0, -10, -8),
        new(140, 1, 2, -4, 0, PlayerButtons.Sprint),             // Along the terrace to the stair.
        new(46, 1, 4, -6),
        new(60, 1, 88, -10),
        new(76, 1, 92, -14),
        new(50, 1, 176, -14),
        new(150, 1, 181, -10),                                   // Down to the gate.
        new(50, 0, 178, -8, PlayerButtons.Interact),             // Draw the bolt.
        new(56, 1, 176, -6),
        new(70, 1, 74, -4),                                      // Across to the arch.
        new(196, 1, 70, -2),
        new(90, 1, 0, 1, PlayerButtons.Inventory),
        new(262, 1, 0, 0),                                      // Through the shade to the door.
        new(100, 0, 2, -2, PlayerButtons.Interact),
        new(224, 1, 4, -4),                                      // Into the hall.
        new(40, 0, 55, -12),
        new(60, 0, 74, -12, PlayerButtons.Interact),             // Light the lantern.
        new(200, 0, 20, -3),
    ];

    public static Replay<PlayerCommand> Record()
    {
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        int tick = 0;
        float yaw = 0, pitch = -4;
        foreach (var leg in Legs)
        {
            for (int i = 1; i <= leg.Ticks; i++)
            {
                double t = i / (double)leg.Ticks, ease = t * t * (3 - 2 * t);
                double look = yaw + (leg.Yaw - yaw) * ease, tilt = pitch + (leg.Pitch - pitch) * ease;
                var tap = i == 1 ? leg.Tap : 0;
                inputs.Add(new(++tick, new PlayerCommand(0, leg.Forward, Math.Round(look * Math.PI / 180, 4), Math.Round(tilt * Math.PI / 180, 4), 0,
                    leg.Hold | tap, tap, i == 2 ? leg.Tap : 0, AbsoluteLook: true)));
            }
            (yaw, pitch) = (leg.Yaw, leg.Pitch);
        }
        return new([.. inputs]);
    }
}
