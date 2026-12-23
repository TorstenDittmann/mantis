using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>Where things stand, in meters. North is -Z, where the boarded wall faces the yard.</summary>
internal static class Room
{
    public const float West = -3.1f, East = 3.1f, North = -2.5f, South = 2.5f, Top = 2.85f, Thick = .3f;
    // The boarded opening. Six boards hang from the lintel, flush with the outer half of the wall.
    public const int Boards = 6;
    public const float OpenWest = -1.05f, OpenEast = 1.95f, Lintel = 2.4f, BoardZ = -2.63f, BoardWidth = (OpenEast - OpenWest) / Boards,
        BoardThick = .045f, BoardHeight = 2.32f, BoardFoot = .05f;
    public const float Ground = -.1f, YardWest = -5.5f, YardEast = 6.5f, YardNorth = -10.5f;
    public const float BenchTop = .88f, BenchEast = -2.2f, BenchNorth = -1.75f, BenchSouth = .85f;
    // The chest of drawers, at 82% of its scanned size, stands against the east wall.
    public const float ChestScale = .82f, ChestTop = 1.09f * ChestScale, ChestWest = East - .02f - 1.01f * ChestScale, ChestNorth = -1.35f, ChestSouth = ChestNorth + 1.716f * ChestScale;
    public static readonly Vector3 Hook = new(-2.3f, Top - .02f, -.45f), Lamp = Hook with { Y = 1.98f };
    public static readonly Vector3 MusicBox = new(2.6f, ChestTop, -.62f), Door = new(.35f, 1.05f, South), Start = new(.35f, 0, 1.9f);

    public static float BoardX(int i) => OpenWest + (i + .5f) * BoardWidth;

    /// <summary>What neither the maker nor a tool passes through.</summary>
    public static readonly PhysicsBox[] Solids =
    [
        Box(West - Thick, -.4f, North - Thick, East + Thick, 0, South + Thick),
        Box(-20, -.6f, -30, 20, Ground, North - Thick), Box(-20, -.6f, North - Thick, 20, -.4f, 20),
        Box(West - Thick, 0, North - Thick, West, Top, South + Thick), Box(East, 0, North - Thick, East + Thick, Top, South + Thick),
        Box(West - Thick, 0, South, East + Thick, Top, South + Thick), Box(West - Thick, Top, North - Thick, East + Thick, Top + .3f, South + Thick),
        // The north wall on both sides of the boards, and the beam above them.
        Box(West, 0, North - Thick, OpenWest, Top, North), Box(OpenEast, 0, North - Thick, East, Top, North), Box(OpenWest, Lintel, North - Thick, OpenEast, Top, North),
        Box(OpenWest, 0, North - Thick, OpenEast, .03f, North),
        // Bench, vice, drawers, shelves and the crate.
        Box(West, BenchTop - .09f, BenchNorth, BenchEast, BenchTop, BenchSouth), Box(West, 0, BenchNorth + .1f, BenchEast - .1f, .2f, BenchSouth - .1f),
        Box(-2.95f, 0, BenchNorth + .08f, -2.3f, BenchTop - .09f, BenchNorth + .2f), Box(-2.95f, 0, BenchSouth - .2f, -2.3f, BenchTop - .09f, BenchSouth - .08f),
        Box(-2.52f, BenchTop, .48f, -2.2f, BenchTop + .2f, .68f),
        Box(ChestWest, 0, ChestNorth, East, ChestTop, ChestSouth), Box(2.49f, ChestTop, -.73f, 2.71f, ChestTop + .1f, -.51f),
        Box(1.55f, 0, South - .6f, 2.95f, 2.08f, South), Box(2.24f, 0, .47f, 3.06f, .33f, .9f),
        // The yard's walls.
        Box(YardWest - .4f, Ground, YardNorth, YardWest, 1.6f, North - Thick), Box(YardEast, Ground, YardNorth, YardEast + .4f, 1.6f, North - Thick),
        Box(YardWest - .4f, Ground, YardNorth - .4f, YardEast + .4f, 1.6f, YardNorth),
        Box(YardWest, Ground, North - Thick, West - Thick, 1.6f, North), Box(East + Thick, Ground, North - Thick, YardEast, 1.6f, North)
    ];

    private static PhysicsBox Box(float x0, float y0, float z0, float x1, float y1, float z1) => PhysicsBox.FromBounds(new(x0, y0, z0), new(x1, y1, z1));
}
