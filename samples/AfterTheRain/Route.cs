using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The recorded walk. The traveller keeps to a line through the street while the camera glances aside, so each
/// leg gives the pace and where to look. Nothing here reads the game: the same input runs in every weather.
/// </summary>
internal static class Route
{
    /// <param name="Ticks">How long the leg lasts.</param>
    /// <param name="Pace">Walk along the line, from 0 to 1.</param>
    /// <param name="Glance">Camera heading against the street at the end of the leg in degrees. Positive looks right.</param>
    /// <param name="Pitch">Camera pitch at the end of the leg in degrees, up positive.</param>
    /// <param name="Tap">Buttons pressed on the leg's first tick.</param>
    private readonly record struct Leg(int Ticks, double Pace, double Glance, double Pitch, PlayerButtons Tap = 0);

    private static readonly Leg[] Legs =
    [
        new(150, 0, 0, -4, PlayerButtons.Inventory),   // Look down the street while the last drops fall.
        new(120, 1, 0, -5, PlayerButtons.Inventory),   // Set out.
        new(230, 1, 14, -7),                           // Past the first lanterns on the right.
        new(320, 1, -30, -6),                          // The baker's window on the left.
        new(230, 1, -8, -38),                          // Down at the paving: every lantern is offscreen.
        new(130, 1, 0, -6),
        new(334, 1, 18, -2),
        new(50, 0, 24, -1),                            // The lantern that went out.
        new(150, 0, 26, -2, PlayerButtons.Interact),
        new(160, 1, -4, -8),
        new(430, 1, 0, -5, PlayerButtons.Inventory),   // The low camera at the bend.
        new(510, 1, 0, -3, PlayerButtons.Inventory),   // On to the tower.
        new(170, 0, 0, 4),
    ];

    public static Replay<PlayerCommand> Record()
    {
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        int tick = 0;
        double glance = 0, pitch = -4, z = ProjectGame.StartZ;
        foreach (var leg in Legs)
        {
            for (int i = 1; i <= leg.Ticks; i++)
            {
                double t = i / (double)leg.Ticks, ease = t * t * (3 - 2 * t);
                double aside = (glance + (leg.Glance - glance) * ease) * Math.PI / 180, tilt = (pitch + (leg.Pitch - pitch) * ease) * Math.PI / 180;
                double heading = Math.Atan2(Line(z - .05) - Line(z + .05), .1);
                z -= leg.Pace * Traveller.WalkSpeed / 60 * Math.Cos(heading);
                var tap = i == 1 ? leg.Tap : 0;
                inputs.Add(new(++tick, new PlayerCommand(Math.Round(-Math.Sin(aside) * leg.Pace, 3), Math.Round(Math.Cos(aside) * leg.Pace, 3),
                    Math.Round(heading + aside, 4), Math.Round(tilt, 4), 0, tap, tap, i == 2 ? leg.Tap : 0, AbsoluteLook: true)));
            }
            (glance, pitch) = (leg.Glance, leg.Pitch);
        }
        return new([.. inputs]);
    }

    /// <summary>The line of the walk: the middle of the street, with a step aside to the dark lantern.</summary>
    public static double Line(double z)
    {
        double bend = 1.7 * (1 - Math.Cos(Math.Tau * Math.Clamp(-z / Street.Bend, 0, 1)));
        double near = Math.Clamp(1 - Math.Abs(z - Street.PostZ(Street.Dark)) / 6, 0, 1);
        return bend + 1.25 * near * near * (3 - 2 * near);
    }
}
