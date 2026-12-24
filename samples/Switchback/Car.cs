using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>The stunt car's shapes and tuning.</summary>
internal static class Car
{
    public const float Radius = .36f, TireWidth = .3f;

    public static readonly VehicleDesign Design = new()
    {
        Chassis =
        [
            RigidShape.Box(new(.84f, .16f, 1.98f), new(0, -.02f, 0), density: 420),
            RigidShape.Convex(Cabin(), density: 60),
        ],
        Wheels =
        [
            new(new(.86f, -.16f, 1.3f), Radius, Steered: true), new(new(-.86f, -.16f, 1.3f), Radius, Steered: true),
            new(new(.86f, -.16f, -1.25f), Radius, Handbrake: true), new(new(-.86f, -.16f, -1.25f), Radius, Handbrake: true)
        ],
        Grip = 2.1f, SuspensionHertz = 3, SuspensionDamping = .5f, Bump = .16f, Droop = .12f,
        TopSpeed = 44, Acceleration = 14, ReverseSpeed = 9, Braking = 20, Coasting = 1.2f, Cornering = 26, MaxSteer = .55f, SteerSpeed = 3.2f
    };

    private static ConvexHull Cabin() => ConvexHull.FromPoints(
    [
        new(-.78f, .14f, -1.6f), new(.78f, .14f, -1.6f), new(-.78f, .14f, 1), new(.78f, .14f, 1),
        new(-.55f, .8f, -.5f), new(.55f, .8f, -.5f), new(-.55f, .8f, .1f), new(.55f, .8f, .1f)
    ]);
}
