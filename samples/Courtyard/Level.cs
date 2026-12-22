using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The square's measurements in meters, Y up, and the boxes that collide. The arch faces +Z into the
/// square. The low terrace lies along the west side, so an evening sun reaches the paving over it.
/// </summary>
public static class Level
{
    public const float West = -8, East = 8, North = -7, South = 9;
    public const float TerraceTop = 2.4f, TerraceBack = -11.6f;
    public const float ArchHalf = 1.75f, ArchSpring = 2.3f, ArchCrown = ArchSpring + ArchHalf;
    public const float DoorZ = -11.5f, HallFront = -11.82f, HallBack = -19.2f, HallHalf = 4.6f, HallTop = 4.5f;
    public const float Eaves = 7.4f;
    public const float StairFoot = -2.3f, StairOuter = -6.55f, Tread = .3f, Riser = .2f;
    public const int Steps = 12;
    public const float LandingZ = StairFoot - (Steps - 1) * Tread;
    public const float TrellisSouth = 2, TrellisNorth = 0;
    public const float GateZ = StairFoot + .15f;

    public static readonly Vector3 Fountain = new(2.4f, 0, 1.3f), Tree = new(5.2f, 0, -4.1f);
    public static readonly Vector3 KeyHook = new(-10.6f, TerraceTop + .93f, 4.6f);
    public static readonly Vector3 GateBolt = new((West + StairOuter) / 2, 1, GateZ);
    public static readonly Vector3 DoorHandle = new(.45f, 1.1f, DoorZ);
    public static readonly Vector3 HallLamp = new(1.7f, .98f, -16.2f);
    public static readonly Vector3 Hearth = new(0, .55f, HallBack + .35f);
    /// <summary>The door leaf turns about this line and sweeps this far into the passage.</summary>
    public static readonly Vector3 Hinge = new(-.616f, .04f, DoorZ + .154f);
    public const float LeafWidth = 1.22f;

    private static PhysicsBox Box(float x0, float y0, float z0, float x1, float y1, float z1) =>
        PhysicsBox.FromBounds(new(x0, y0, z0), new(x1, y1, z1));

    /// <summary>Boxes that never move. Their order is fixed, because a climbing hold refers to a box by index.</summary>
    public static readonly PhysicsBox[] Solids =
    [
        Box(-20, -1, -24, 20, 0, 20),
        // The terrace comes second: it is the face that the traveller climbs.
        Box(TerraceBack - 1, 0, North, West, TerraceTop, South),
        // North range, pierced by the arch, then the haunches and crown of the vault.
        Box(-13, 0, HallFront, -ArchHalf, Eaves, North),
        Box(ArchHalf, 0, HallFront, 10, Eaves, North),
        Box(-ArchHalf, ArchCrown, HallFront, ArchHalf, Eaves, North),
        Box(-ArchHalf, 3.45f, HallFront, -1.25f, ArchCrown, North),
        Box(1.25f, 3.45f, HallFront, ArchHalf, ArchCrown, North),
        // The doorway in the end wall of the passage.
        Box(-ArchHalf, 0, DoorZ - .32f, -.62f, ArchCrown, DoorZ + .12f),
        Box(.62f, 0, DoorZ - .32f, ArchHalf, ArchCrown, DoorZ + .12f),
        Box(-.62f, 2.3f, DoorZ - .32f, .62f, ArchCrown, DoorZ + .12f),
        // Hall.
        Box(-HallHalf - .6f, 0, HallBack - .6f, -HallHalf, HallTop, HallFront),
        Box(HallHalf, 0, HallBack - .6f, HallHalf + .6f, HallTop, HallFront),
        Box(-HallHalf, 0, HallBack - .6f, HallHalf, HallTop, HallBack),
        Box(-HallHalf - .6f, HallTop, HallBack - .6f, HallHalf + .6f, HallTop + .5f, HallFront),
        Box(-1.3f, 0, HallBack, 1.3f, 2.2f, HallBack + .55f),
        Box(.75f, 0, -16.75f, 2.65f, .8f, -15.65f),
        Box(-4.16f, 0, HallBack, -2.14f, 2.2f, HallBack + .7f),
        // East and south ranges.
        Box(East, 0, North, East + 2, Eaves, South),
        Box(-13, 0, South, 10, Eaves, South + 2),
        // Terrace: back parapet, front balustrade with a gap above the trellis and another at the stair.
        Box(TerraceBack - .3f, TerraceTop, North, TerraceBack, TerraceTop + 1, South),
        Box(West - .3f, TerraceTop, TrellisSouth, West, TerraceTop + .95f, South),
        Box(West - .3f, TerraceTop, LandingZ, West, TerraceTop + .95f, TrellisNorth),
        // Stair flank, then the furniture of the square.
        Box(StairOuter - .02f, 0, North, StairOuter + .16f, TerraceTop + .9f, LandingZ),
        Box(Fountain.X - 1.45f, 0, Fountain.Z - .6f, Fountain.X + 1.45f, .62f, Fountain.Z + .6f),
        Box(Fountain.X - 1.05f, 0, Fountain.Z - 1.05f, Fountain.X + 1.05f, .62f, Fountain.Z + 1.05f),
        Box(Fountain.X - .6f, 0, Fountain.Z - 1.45f, Fountain.X + .6f, .62f, Fountain.Z + 1.45f),
        Box(Tree.X - .75f, 0, Tree.Z - .75f, Tree.X + .75f, .5f, Tree.Z + .75f),
        Box(Tree.X - .14f, .5f, Tree.Z - .14f, Tree.X + .14f, 2, Tree.Z + .14f),
        Box(6.35f, 0, 3.1f, 7.15f, .74f, 3.9f),
        Box(-7.7f, 0, 7.5f, -6.1f, .95f, 8.7f),
        // Clock, armchair and chair in the hall.
        Box(3.03f, 0, HallBack, 3.67f, 2.2f, HallBack + .46f),
        Box(-2.15f, 0, -17.6f, -1.35f, 1, -16.8f),
        Box(2.8f, 0, -16.5f, 3.42f, 2, -15.9f),
        // The outer rail of the stair steps down with it.
        .. Enumerable.Range(0, Steps - 1).Select(i => Box(StairOuter - .02f, 0, StairFoot - (i + 1) * Tread, StairOuter + .16f,
            (i + 1) * Riser + .9f, StairFoot - i * Tread)),
        .. Enumerable.Range(0, Steps).Select(i => Box(West, 0, i == Steps - 1 ? North : StairFoot - (i + 1) * Tread,
            StairOuter, (i + 1) * Riser, StairFoot - i * Tread)),
    ];

    /// <summary>The iron gate at the foot of the stair, while it is bolted.</summary>
    public static readonly PhysicsBox Gate = Box(West, 0, GateZ - .04f, StairOuter + .16f, 1.95f, GateZ + .04f);
    public static readonly PhysicsBox DoorShut = Box(-.62f, 0, DoorZ - .02f, .62f, 2.3f, DoorZ + .13f);
    public static readonly PhysicsBox DoorOpen = Box(-.6f, 0, Hinge.Z, -.46f, 2.26f, Hinge.Z + LeafWidth);

    /// <summary>Roofs that keep the rain off: the passage with the hall behind it, and the awning.</summary>
    public static readonly WeatherShelter[] Shelters =
    [
        new(new(-13, ArchCrown, HallFront), new(10, Eaves, North)),
        new(new(-HallHalf - .6f, HallTop, HallBack - .6f), new(HallHalf + .6f, HallTop + .5f, HallFront)),
        new(new(5.75f, 2.55f, 1.6f), new(East, 3.1f, 5.6f))
    ];
}
