using System.Numerics;
using Mantis.Game;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>How the castle answers a sound: a gorge that calls back, a stone yard, a dripping crypt and a hall with a long tail.</summary>
internal sealed class Rooms
{
    private readonly AudioEnvironment _air;
    private readonly AcousticPortal _chapelDoor, _hallDoor, _hallRoof;
    private readonly Delay _echo = new() { Time = .58f, Feedback = .28f, Wet = 0 };
    private static readonly RoomAcoustics Gorge = new(.93f, .62f, .075f), Heights = new(.55f, .85f, .02f);
    private float _open;

    public Rooms(AudioMixer mixer)
    {
        _air = new(mixer) { Blend = 2.4f, WallOcclusion = .92f, PortalLoss = .12f, Outdoors = Gorge };
        // A reverb adds up what is too low to hear: every one of its echoes pushes the same way. So nothing below the lowest drum goes in.
        _air.Bus.Effects.Insert(0, _echo); _air.Bus.Effects.Insert(0, new HighPassFilter { Cutoff = 28 });
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        var gate = _air.AddRoom("gate", V(-GateHalf - 1, -5, GateNorth), V(GateHalf + 1, GateTall + 1, GateSouth), new(.62f, .45f, .2f));
        // The yard reaches up over the walkway, so that a duel below is heard from the wall.
        var ward = _air.AddRoom("ward", V(-WardHalf - 4, -1.1f, WardNorth), V(WardHalf + 4, 16, WardSouth), new(.76f, .6f, .10f));
        var tower = _air.AddRoom("tower", V(TowerWest, 0, TowerNorth), V(TowerEast, TowerTop, TowerSouth), new(.7f, .45f, .2f));
        var stair = _air.AddRoom("stair", V(StairWest - 1, CryptFloor - 1, StairNorth), V(StairEast + 1, -1.1f, StairSouth), new(.7f, .4f, .24f));
        var crypt = _air.AddRoom("crypt", V(CryptWest, CryptFloor - 1, CryptNorth), V(CryptEast, CryptCeiling + .1f, StairNorth), new(.83f, .3f, .27f));
        var vault = _air.AddRoom("vault", V(VaultWest, CryptFloor - 1, CryptNorth), V(CryptWest, CryptCeiling + .1f, VaultSouth), new(.86f, .25f, .3f));
        var chapel = _air.AddRoom("chapel", V(-ChapelHalf, CryptCeiling + .1f, ChapelNorth), V(ChapelHalf, ChapelTall, ChapelSouth), new(.9f, .3f, .3f));
        var ante = _air.AddRoom("ante", V(-AnteHalf, -.6f, AnteNorth), V(AnteHalf, 12, ChapelNorth), new(.74f, .4f, .22f));
        var hall = _air.AddRoom("hall", V(-HallHalf, 0, HallNorth), V(HallHalf, HallTall + 4, HallSouth), new(.965f, .24f, .34f));
        _air.AddPortal("gate-south", V(0, 1, GateSouth), gate); _air.AddPortal("gate-north", V(0, 1, GateNorth), gate, ward);
        _air.AddPortal("sky", V(0, 14, 10), ward, null, .7f); _air.AddPortal("tower-door", V(-23.5f, Walk + 1.5f, TowerSouth), tower, ward); _air.AddPortal("belfry", V(-25, 20, -16), tower, null, .9f);
        _air.AddPortal("stair-top", V(15.5f, 0, StairSouth), stair, ward); _air.AddPortal("stair-foot", V(15.5f, CryptFloor + 1.5f, StairNorth), crypt, stair); _air.AddPortal("vault", V(CryptWest, CryptFloor + 1.5f, -28), vault, crypt);
        _air.AddPortal("crypt-exit", CryptExit, crypt, chapel); _air.AddPortal("gallery", V(-ChapelHalf, Gallery + 1.5f, RoofBridgeZ), chapel, tower, .8f);
        _chapelDoor = _air.AddPortal("chapel-door", V(0, 2, ChapelSouth), chapel, ward, 0); _hallDoor = _air.AddPortal("ante-door", V(0, 2, ChapelNorth), ante, chapel, 0);
        _air.AddPortal("hall-door", V(0, HallFloor + 2, HallSouth), hall, ante); _hallRoof = _air.AddPortal("roof", V(0, HallTall, -80), hall, null, 0);
    }

    /// <summary>The share of the hall's vault that has fallen, from 0 to 1.</summary>
    public float RoofOpen { get; set; }

    public void Reset() => (_open, RoofOpen) = (0, 0);

    public void Update(World world, Vector3 ear)
    {
        _open += (RoofOpen - _open) * .02f;
        _chapelDoor.Open = world.Facts.Contains("chapel-open") ? 1 : 0; _hallDoor.Open = world.Facts.Contains("hall-open") || ear.Z < ChapelNorth ? 1 : .12f; _hallRoof.Open = _open;
        // The gorge answers on the road and the bridge. High on the wall the wind takes everything away.
        float gorge = Math.Clamp((ear.Z - GateSouth) / 12, 0, 1); var o = _air.Outdoors = Mix(Heights, Gorge, gorge); _ = o;
        _air.Update(ear); _echo.Wet = .15f * gorge;
        // Without its vault the hall keeps the echo of the walls and loses the long tail.
        if (_open > 0 && ear.Z < HallSouth) { _air.Reverb.RoomSize = float.Lerp(_air.Reverb.RoomSize, .8f, _open); _air.Reverb.Wet = float.Lerp(_air.Reverb.Wet, .13f, _open); _air.Reverb.Damping = float.Lerp(_air.Reverb.Damping, .6f, _open); }
    }
    private static RoomAcoustics Mix(RoomAcoustics a, RoomAcoustics b, float t) => new(float.Lerp(a.RoomSize, b.RoomSize, t), float.Lerp(a.Damping, b.Damping, t), float.Lerp(a.Wet, b.Wet, t));

    public SpatialSound Place(SpatialSound sound, Vector3 ear) => _air.Place(sound, ear);
    public string? At(Vector3 point) => _air.RoomAt(point)?.Name;

    /// <summary>What a boot stands on: snow, stone, wood, water or dirt.</summary>
    public static string Under(Vector3 feet)
    {
        if (feet.Z > GateSouth) return feet.Z is > GapNorth and < GapSouth ? "wood" : "snow";
        if (feet.Z > GateNorth) return "stone";
        if (feet.Y > Walk - 1 && feet.X < -WardHalf + 3 && feet.Z > TowerSouth) return "snow";
        if (feet.X < TowerEast && feet.Z is < TowerSouth and > TowerNorth) return "wood";
        if (feet.X is > TowerEast and < -ChapelHalf && feet.Y > 4) return "wood";
        if (feet.Y < -1) return feet.X < CryptWest ? "water" : "stone";
        return feet.Z > ChapelSouth || ChapelSnow.Lies(feet) ? "snow" : "stone";
    }
}
