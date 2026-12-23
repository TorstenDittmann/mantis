using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static System.Math;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

/// <summary>
/// The recorded visit. Each leg walks to a place on the floor while the eyes ease to a point in the room. The
/// controls follow from the plan alone: nothing here looks at the simulation.
/// </summary>
internal static class Route
{
    /// <param name="Ticks">How long the leg lasts.</param>
    /// <param name="To">Where it ends, X and Z.</param>
    /// <param name="Look">What the eyes rest on at the end.</param>
    /// <param name="Tap">A button pressed on the leg's last tick.</param>
    private readonly record struct Leg(int Ticks, Vector2 To, Vector3 Look, PlayerButtons Tap = 0);

    private static readonly Vector2 Middle = new(-.2f, .5f), Bench = new(-1.55f, -.35f), Chest = new(1.5f, -.55f);

    private static IEnumerable<Leg> Plan()
    {
        yield return new(110, new(.3f, 1.55f), new(-1.2f, 1.5f, -2.5f));                      // Look at the closed room.
        yield return new(120, Chest, Room.MusicBox + new Vector3(0, .08f, 0), Interact);     // Wind the music box.
        yield return new(130, Bench + new Vector2(.35f, 0), Room.Lamp);                      // Go to the bench.
        yield return new(20, Bench + new Vector2(.35f, 0), Room.Lamp, Fire);                 // Push the lamp.
        yield return new(210, new(-.1f, .9f), new(-2.6f, .95f, -.7f));                       // Watch its light go around.
        yield return new(115, Bench + new Vector2(.05f, -.75f), new(-2.5f, .94f, -1.25f), Interact);  // Take the plane from the bench.
        yield return new(90, Bench + new Vector2(.1f, .7f), new(-2.3f, 1.25f, .3f), Interact);       // Put it down further along.
        yield return new(70, Bench, new(Room.West + .065f, 1.7f, -.2f), Interact);           // Take the hammer.
        yield return new(110, new(-.55f, -1.35f), new(Room.BoardX(1), 1.4f, Room.BoardZ), Fire);
        yield return new(45, new(-.55f, -1.35f), new(Room.BoardX(1), 1.35f, Room.BoardZ), Fire);     // Two blows for a board.
        yield return new(80, new(-.1f, -1.3f), new(Room.BoardX(2), 1.4f, Room.BoardZ), Fire);
        yield return new(45, new(-.1f, -1.3f), new(Room.BoardX(2), 1.35f, Room.BoardZ), Fire);
        yield return new(70, new(.4f, -1.3f), new(Room.BoardX(3), 1.4f, Room.BoardZ), Fire);
        yield return new(45, new(.4f, -1.3f), new(Room.BoardX(3), 1.35f, Room.BoardZ), Fire);
        yield return new(70, new(.85f, -1.3f), new(Room.BoardX(4), 1.4f, Room.BoardZ), Fire);
        yield return new(45, new(.85f, -1.3f), new(Room.BoardX(4), 1.35f, Room.BoardZ), Fire);
        yield return new(190, new(.9f, 1.2f), new(-1.4f, 1.1f, -1.6f));                       // Step back and see the light.
        yield return new(130, new(.35f, -1.4f), new(.5f, .9f, -6));
        yield return new(150, new(.6f, -4.4f), new(1.8f, 1.1f, -8));                          // Out into the yard.
        yield return new(140, new(1.1f, -5.6f), new(-.4f, 1.3f, -1), Interact);               // Look back into the room and drop the hammer.
        yield return new(80, new(.9f, -5.4f), new(.6f, -.05f, -4.5f), Interact);              // Lift a board from the grass.
        yield return new(120, new(-.2f, -4.3f), new(-.3f, 1.2f, Room.BoardZ), Interact);      // Set it back where it was.
        yield return new(160, new(.6f, -1.4f), new(-.6f, 1.2f, .5f));
        yield return new(95, new(-.1f, .2f), new(0, 1.1f, -2.6f), Reload);                    // Put everything back.
        yield return new(200, new(-.3f, 1.3f), new(-1.9f, 1.2f, -1.2f));                       // The room is as it was.
        yield return new(110, new(.35f, 1.1f), Room.Door, Interact);
        yield return new(180, new(.35f, 1.1f), Room.Door);
    }

    public static Replay<PlayerCommand> Record()
    {
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        int tick = 0;
        double x = Room.Start.X, z = Room.Start.Z, yaw = 0, pitch = 0;
        foreach (var leg in Plan())
        {
            double dx = leg.To.X - x, dz = leg.To.Y - z, eye = (z < Room.North && leg.To.Y < Room.North ? Room.Ground : 0) + 1.62;
            double lx = leg.Look.X - leg.To.X, lz = leg.Look.Z - leg.To.Y;
            double aim = Atan2(lx, -lz), tilt = Atan2(leg.Look.Y - eye, Sqrt(lx * lx + lz * lz));
            aim += Round((yaw - aim) / Tau) * Tau;
            // Eyes lead, feet follow and stop a little before the hands act.
            int walk = Max(1, leg.Ticks - 14);
            for (int i = 1; i <= leg.Ticks; i++)
            {
                double t = Min(1, i / (leg.Ticks * .8)), ease = t * t * (3 - 2 * t);
                double look = yaw + (aim - yaw) * ease, up = pitch + (tilt - pitch) * ease;
                double vx = i <= walk ? dx / walk * 60 / 1.5 : 0, vz = i <= walk ? dz / walk * 60 / 1.5 : 0;
                double right = Cos(look) * vx + Sin(look) * vz, ahead = Sin(look) * vx - Cos(look) * vz;
                var tap = i == leg.Ticks ? leg.Tap : 0;
                inputs.Add(new(++tick, new PlayerCommand(Round(right, 4), Round(ahead, 4), Round(look, 4), Round(up, 4), 0, tap, tap, tap, AbsoluteLook: true)));
            }
            (x, z, yaw, pitch) = (leg.To.X, leg.To.Y, aim, tilt);
        }
        return new([.. inputs]);
    }
}
