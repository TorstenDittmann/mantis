using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>The shapes and the tuning of the truck, and what the pressure of its tires changes.</summary>
internal static class Truck
{
    public const float Radius = .54f, Track = .92f, Front = 1.62f, Rear = -1.68f;

    /// <summary>One setting of the tire valves. A soft tire is wide, so it sinks less, and it must roll slowly. The rest is
    /// what it costs to roll on each ground, as a loss of acceleration.</summary>
    public readonly record struct Pressure(string Name, float Bar, float Width, float Speed, float Sand, float Mud, float Snow, float Firm);

    public static readonly Pressure[] Pressures = [new("soft", .9f, .66f, .6f, 0, 1.1f, 0, .5f), new("medium", 1.8f, .46f, .78f, .75f, .1f, .6f, .15f), new("hard", 3.2f, .32f, 1, 1.5f, .5f, 1.2f, 0)];

    public static readonly VehicleDesign Design = new()
    {
        Chassis =
        [
            RigidShape.Box(new(.5f, .16f, 2.55f), new(0, .02f, 0), density: 1150),                     // frame, engine and axles
            RigidShape.Box(new(.98f, .34f, .82f), new(0, .52f, 1.72f), density: 260),                  // cab
            RigidShape.Box(new(.9f, .36f, .62f), new(0, 1.2f, 1.62f), density: 60),
            RigidShape.Box(new(1.02f, .07f, 1.6f), new(0, .42f, -1.02f), density: 420),                // bed
            RigidShape.Box(new(1.0f, .55f, 1.55f), new(0, 1.05f, -1.02f), density: 105)                // canvas and load
        ],
        Wheels =
        [
            Wheel(Track, Front), Wheel(-Track, Front), Wheel(Track, Rear), Wheel(-Track, Rear)
        ],
        Grip = 1.45f, SuspensionHertz = 1.35f, SuspensionDamping = .42f, Bump = .2f, Droop = .24f,
        TopSpeed = 17, Acceleration = 6.8f, ReverseSpeed = 4.5f, Braking = 8, Coasting = .5f, MaxSteer = .62f, SteerSpeed = 1.7f, Cornering = 4.5f
    };

    private static VehicleWheel Wheel(float x, float z) => new(new(x, -.3f, z), Radius, Steered: z > 0, Handbrake: z < 0) { Width = Pressures[0].Width };
}
