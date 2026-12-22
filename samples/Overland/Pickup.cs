using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>The truck's shapes and tuning, and its load of loose crates.</summary>
internal static class Pickup
{
    public const float Radius = .44f, TireWidth = .32f, BedFloor = .44f, CrateSize = .26f;

    public static readonly VehicleDesign Design = new()
    {
        Chassis =
        [
            RigidShape.Box(new(.7f, .12f, 1.95f), density: 700),                                 // frame
            RigidShape.Convex(Cab(), new(0, .1f, 0), density: 55),
            RigidShape.Box(new(.86f, .24f, .5f), new(0, .34f, 1.42f), density: 160),             // engine
            RigidShape.Box(new(.86f, .05f, .92f), new(0, BedFloor - .05f, -1.05f), density: 60), // bed
            RigidShape.Box(new(.04f, .29f, .92f), new(.82f, BedFloor + .29f, -1.05f), density: 60),
            RigidShape.Box(new(.04f, .29f, .92f), new(-.82f, BedFloor + .29f, -1.05f), density: 60),
            RigidShape.Box(new(.78f, .29f, .04f), new(0, BedFloor + .29f, -1.93f), density: 60)
        ],
        Wheels =
        [
            new(new(.88f, -.22f, 1.28f), Radius, Steered: true), new(new(-.88f, -.22f, 1.28f), Radius, Steered: true),
            new(new(.88f, -.22f, -1.12f), Radius, Handbrake: true), new(new(-.88f, -.22f, -1.12f), Radius, Handbrake: true)
        ],
        SuspensionHertz = 1.3f, SuspensionDamping = .4f, Bump = .2f, Droop = .18f,
        TopSpeed = 16, Acceleration = 5, ReverseSpeed = 5, Cornering = 6
    };

    /// <summary>The cab, narrower at the roof and with a sloped windshield.</summary>
    public static ConvexHull Cab() => ConvexHull.FromPoints(
    [
        new(-.86f, .02f, -.08f), new(.86f, .02f, -.08f), new(-.86f, .02f, .98f), new(.86f, .02f, .98f),
        new(-.86f, .5f, -.08f), new(.86f, .5f, -.08f), new(-.86f, .5f, .98f), new(.86f, .5f, .98f),
        new(-.72f, 1.05f, -.04f), new(.72f, 1.05f, -.04f), new(-.72f, 1.05f, .5f), new(.72f, 1.05f, .5f)
    ]);

    /// <summary>Where the crates stand in the bed.</summary>
    public static readonly Vector3[] Load =
    [
        new(.4f, 0, -.5f), new(-.4f, 0, -.5f), new(.4f, 0, -1.07f), new(-.4f, 0, -1.07f), new(.4f, 0, -1.65f), new(-.4f, 0, -1.65f)
    ];

    public static Vector3 Place(int crate) => Load[crate] with { Y = BedFloor + CrateSize + .005f };
}
