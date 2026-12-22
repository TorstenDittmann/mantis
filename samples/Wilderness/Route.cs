using System.Numerics;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The recorded walk to the cairn and back. Each leg says how far along the trail it goes, how fast and where to look. The
/// recording is made from the line of the trail alone, so it holds the input a player would give and the game still has to
/// follow it over the ground and between the trees.
/// </summary>
internal static class Route
{
    /// <param name="Until">Distance from the trailhead at which the leg ends, in meters. Smaller than the last one on the way back.</param>
    /// <param name="Speed">Meters per second.</param>
    /// <param name="Glance">Camera heading against the trail at the end of the leg in degrees. Positive looks right.</param>
    /// <param name="Pitch">Camera pitch at the end of the leg in degrees, up positive.</param>
    /// <param name="Wait">Ticks to stand still at the start of the leg.</param>
    /// <param name="Tap">Buttons pressed on the leg's first tick.</param>
    private readonly record struct Leg(double Until, double Speed, double Glance, double Pitch, int Wait = 0, PlayerButtons Tap = 0);

    // Tab switches between the camera that follows and the nearest bookmark.
    private static readonly Leg[] Legs =
    [
        new(12, 1.5, 0, 4, 90, PlayerButtons.Inventory),      // The trailhead, from a fixed camera.
        new(44, 3, 12, 6, 0, PlayerButtons.Inventory),        // Into the forest.
        new(62, 1.5, -28, 8),                                 // Up at the crowns.
        new(80, 1.5, 0, -6, 0, PlayerButtons.Inventory),      // Low between the ferns.
        new(118, 3.2, 10, -2, 0, PlayerButtons.Inventory),
        new(134, 3, 0, 0),
        new(158, 1.5, 0, -6, 0, PlayerButtons.Inventory),     // Out of the trees, from the grass of the clearing.
        new(176, 1.5, 35, -14, 0, PlayerButtons.Inventory),   // Down at the grass that gives way.
        new(216, 3.2, -14, 5),                                // Across, with the ridge ahead.
        new(300, 3.3, 8, 2),                                  // The climb.
        new(332, 2.8, -12, 4),
        new(352, 1.8, 0, 0, 0, PlayerButtons.Inventory),      // The last trees.
        new(392, 2.4, 60, -4, 0, PlayerButtons.Inventory),    // Along the ridge, looking into the next valley.
        new(1e9, 1.5, 0, -6),                                 // To the cairn.
        new(1e9, 0, -115, -8, 260),                           // Back over the way.
        new(400, 1.6, -20, -8, 0, PlayerButtons.Inventory),   // The whole valley from the ridge.
        new(330, 3.2, 0, -10, 0, PlayerButtons.Inventory),
        new(214, 3.4, -10, -7),
        new(170, 3.4, 12, -2),
        new(140, 2.4, -20, 3),
        new(70, 3.4, 8, 3),
        new(26, 3.4, -8, 6),
        new(0, 2, 0, 0, 0, PlayerButtons.Inventory),          // Home.
    ];

    public static Replay<PlayerCommand> Record()
    {
        var line = Valley.Trail.Points;
        var along = new double[line.Count];
        for (int i = 1; i < line.Count; i++) along[i] = along[i - 1] + Vector2.Distance(Flat(line[i]), Flat(line[i - 1]));
        double whole = along[^1];

        var inputs = new List<ScheduledInput<PlayerCommand>>();
        int tick = 0, look = 0;
        double x = line[0].X, z = line[0].Z, at = 0, heading = 0, glance = 0, pitch = -2, pace = 0, view = 0;
        bool back = false;
        foreach (var leg in Legs)
        {
            double from = at, until = Math.Min(leg.Until, whole);
            back |= until < at;
            double length = Math.Max(Math.Abs(until - from), .01);
            for (int i = 1; ; i++)
            {
                bool waiting = i <= leg.Wait;
                if (!waiting && (back ? at <= until + .02 : at >= until - .02)) break;
                double t = waiting && leg.Speed == 0 ? i / (double)leg.Wait : waiting ? 0 : Math.Clamp(Math.Abs(at - from) / length, 0, 1), ease = t * t * (3 - 2 * t);
                double aside = glance + (leg.Glance - glance) * ease, tilt = pitch + (leg.Pitch - pitch) * ease;
                // Slow down for the end of the trail, and change pace gently.
                double end = back ? at : whole - at, want = waiting ? 0 : Math.Min(leg.Speed, .5 + 1.4 * end);
                pace += Math.Clamp(want - pace, -.05, .05);
                if (pace > .01)
                {
                    // Walk towards a place a little ahead on the line, which rounds its corners.
                    var goal = Place(back ? at - 1.3 : at + 1.3);
                    heading = Math.Atan2(goal.X - x, -(goal.Z - z));
                }
                if (pace > .01 || back) look = 1;
                double facing = look == 0 ? Math.Atan2(Place(2).X - x, -(Place(2).Z - z)) : heading;
                // The camera turns more slowly than the feet.
                view += Wrap(facing - view) * (tick == 0 ? 1 : .035);
                double yaw = Math.Round(view + aside * Math.PI / 180, 4), turn = heading - yaw, push = Math.Round(pace, 2) / Traveller.RunSpeed;
                var tap = i == 1 ? leg.Tap : 0;
                inputs.Add(new(++tick, new PlayerCommand(Math.Round(Math.Sin(turn) * push, 3), Math.Round(Math.Cos(turn) * push, 3),
                    yaw, Math.Round(tilt * Math.PI / 180, 4), 0, tap | PlayerButtons.Sprint, tap, i == 2 ? leg.Tap : 0, AbsoluteLook: true)));
                x += Math.Sin(heading) * pace / 60;
                z -= Math.Cos(heading) * pace / 60;
                at = Math.Clamp(at + (back ? -1 : 1) * pace / 60, 0, whole);
            }
            (glance, pitch) = (leg.Glance, leg.Pitch);
        }
        // Stand still until the visit ends.
        for (int i = 0; i < 120; i++) inputs.Add(new(++tick, inputs[^1].Input with { MoveX = 0, MoveY = 0, Pressed = 0, Released = 0 }));
        return new([.. inputs]);

        static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
        static double Wrap(double a) => a - Math.Tau * Math.Floor((a + Math.PI) / Math.Tau);

        (double X, double Z) Place(double distance)
        {
            distance = Math.Clamp(distance, 0, whole);
            int i = Array.BinarySearch(along, distance);
            if (i < 0) i = ~i;
            i = Math.Clamp(i, 1, along.Length - 1);
            double t = (distance - along[i - 1]) / (along[i] - along[i - 1]);
            return (line[i - 1].X + (line[i].X - (double)line[i - 1].X) * t, line[i - 1].Z + (line[i].Z - (double)line[i - 1].Z) * t);
        }
    }
}
