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
        var ids = new Dictionary<string, AcousticRoom>(); foreach (var (name, min, max) in Chambers.Rooms) ids[name] = _air.AddRoom(name, min, max, Answers(name));
        var ways = new Dictionary<string, AcousticPortal>(); foreach (var way in Chambers.Ways) ways[way.Name] = _air.AddPortal(way.Name, way.At, ids[way.Room], way.Other == null ? null : ids[way.Other], way.Open);
        (_chapelDoor, _hallDoor, _hallRoof) = (ways["chapel-door"], ways["ante-door"], ways["roof"]);
    }

    private static RoomAcoustics Answers(string room) => room switch
    {
        "gate" => new(.62f, .45f, .2f), "ward" => new(.76f, .6f, .10f), "tower" => new(.7f, .45f, .2f), "stair" => new(.7f, .4f, .24f), "crypt" => new(.83f, .3f, .27f),
        "vault" => new(.86f, .25f, .3f), "chapel" => new(.9f, .3f, .3f), "ante" => new(.74f, .4f, .22f), _ => new(.965f, .24f, .34f),
    };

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
