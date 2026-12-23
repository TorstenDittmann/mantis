using System.Numerics;
using static System.MathF;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>Who waits where.</summary>
internal static class Cast
{
    public static void Place(World world)
    {
        Pack.Forget(world);
        // The pass: a first thrall alone on the road, then three at the head of the bridge.
        Thrall(world, "thrall-1", Thralls.Hook, new(1.2f, Road(128), 128), 0, 101);
        Thrall(world, "thrall-2", Thralls.Fork, new(-1.6f, Road(103), 103), .3f, 102); Thrall(world, "thrall-3", Thralls.Torch, new(1.0f, Road(101), 101), -.2f, 103); Thrall(world, "thrall-4", Thralls.Hook, new(-.2f, Road(98), 98), 0, 104);
        // The ward: Ilie, the Keeper of the Gate.
        Brother(world, "ilie", Brothers.Gate, new(0, 0, 8), 0, 201, (new(-WardHalf, -1, WardNorth), new(WardHalf, 3, WardSouth)));
        // The walls and the tower: villagers on the walkway, Matei below the bell.
        Thrall(world, "thrall-5", Thralls.Fork, new(-23.4f, Walk, -4), 0, 105); Thrall(world, "thrall-6", Thralls.Hook, new(-23.6f, Walk, -7), .1f, 106);
        Brother(world, "matei", Brothers.Tower, new(-25, Walk, -16), .4f, 202, (new(TowerWest, Walk - 1, TowerNorth), new(TowerEast, Walk + 3, TowerSouth + 4)));
        // The crypt: they sleep between the graves and hang from the ceiling.
        Sleeper(world, "strigoi-1", new(17.5f, CryptFloor, -17), PI, 301); Sleeper(world, "strigoi-2", new(5.5f, CryptFloor, -21), PI / 2, 302); Hanger(world, "strigoi-3", new(12, CryptCeiling, -24), PI, 303);
        Sleeper(world, "strigoi-4", new(-6.5f, CryptFloor, -31), PI / 2, 304); Hanger(world, "strigoi-5", new(-2, CryptCeiling, -29), 0, 305);
        // The chapel: Toma, the Reader of the Office.
        Brother(world, "toma", Brothers.Office, new(0, 0, -34), 0, 203, (new(-ChapelHalf, -1, ChapelNorth), new(ChapelHalf, 3, ChapelSouth)));
        // The hall: the lord. He sits until the story lets him rise, and kneels when he is beaten.
        world.Foes.Add(new("radu", Throne, 0, Radu.Duel) { Kneels = true, Mind = new RaduMind(new(Throne, 0) { After = "radu-risen", Sees = 80, View = 180, Hears = 3, Room = (new(-HallHalf, 1, HallNorth), new(HallHalf, 6, HallSouth)) }, 900) });
    }

    private static float Road(float z) => float.Lerp(RoadHigh, RoadLow, Math.Clamp((z - RoadTop) / (RoadFoot - RoadTop), 0, 1));
    private static void Thrall(World world, string id, Kind kind, Vector3 at, float yaw, int seed) => world.Foes.Add(new(id, at, yaw, kind) { Mind = new ThrallMind(new(at, yaw), seed) });
    private static void Brother(World world, string id, Kind kind, Vector3 at, float yaw, int seed, (Vector3, Vector3) room) => world.Foes.Add(new(id, at, yaw, kind) { Mind = new BrotherMind(new(at, yaw) { After = id + "-met", Sees = 17, Room = room }, seed) });
    // The strigoi follow him onto the stairs, but not up into the chapel, where a brother waits.
    private static readonly (Vector3, Vector3) Crypt = (new(VaultWest, CryptFloor, CryptNorth), new(CryptEast, CryptFloor + 2.4f, StairNorth + 3));
    private static void Sleeper(World world, string id, Vector3 at, float yaw, int seed) => world.Foes.Add(new(id, at, yaw, Strigoi.Kind) { Mind = new StrigoiMind(new(at, yaw) { Hears = .8f, Room = Crypt }, seed) });
    private static void Hanger(World world, string id, Vector3 at, float yaw, int seed)
    {
        var it = new Fighter(id, at, yaw, Strigoi.Kind) { Mind = new StrigoiMind(new(at, yaw) { Hears = .7f, Hangs = -Vector3.UnitY, Sees = 9, View = 100, Room = Crypt }, seed) };
        // It holds on from the start. While a scene plays nobody thinks, and it would fall.
        Prowl.Of(it).Cling(it, at, -Vector3.UnitY, Turn.Heading(yaw)); world.Foes.Add(it);
    }
}
