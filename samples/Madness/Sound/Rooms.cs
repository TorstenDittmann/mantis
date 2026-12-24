using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>How a place answers, by the <see cref="Zone.Echo"/> of where the listener stands, and what stands between the ear and a sound.</summary>
internal sealed class Rooms
{
    /// <param name="Size">How long it rings, from 0 to 1.</param>
    /// <param name="Dull">How soft its walls are.</param>
    /// <param name="Wet">How much comes back.</param>
    /// <param name="Late">Seconds until a far wall answers, and how loudly it does.</param>
    /// <param name="Tail">What a shot leaves behind, a family of recordings.</param>
    /// <param name="Shelter">How well it keeps the wind out, where the zone does not say more.</param>
    internal readonly record struct Echo(float Size, float Dull, float Wet, float Late, float Back, string Tail, float Shelter = 0);
    private static readonly Dictionary<string, Echo> Echoes = new()
    {
        ["open"] = new(.35f, .95f, .012f, .9f, 0, "tail_open"), ["tent"] = new(.12f, .95f, .05f, .02f, 0, "tail_open", .45f), ["cabin"] = new(.18f, .7f, .10f, .02f, 0, "tail_room", .75f),
        ["cave"] = new(.74f, .35f, .22f, .11f, .10f, "tail_room", .86f), ["hall"] = new(.90f, .30f, .25f, .24f, .16f, "tail_hall", .95f), ["vault"] = new(.97f, .28f, .30f, .42f, .22f, "tail_hall", .97f),
        ["tunnel"] = new(.82f, .5f, .18f, .16f, .12f, "tail_hall", .96f), ["tower"] = new(.94f, .5f, .24f, .52f, .24f, "tail_hall", .55f), ["alley"] = new(.62f, .45f, .13f, .31f, .20f, "tail_open", .35f),
        // A history in a wall. It is as large as a sea, and as deep as a hand.
        ["carved"] = new(.72f, .62f, .07f, .31f, .07f, "tail_room", .97f),
    };
    private readonly Reverb _verb = new() { Dry = 0, Wet = 0 }; private readonly Delay _back = new() { Dry = 1, Wet = 0, Feedback = .22f }; private readonly AudioBus _room;
    private Echo _now = Echoes["open"]; private float _share;

    public Rooms(AudioMixer mixer)
    {
        // What goes into this bus comes out with its room around it. Nothing too low to hear goes in, because a reverb would pile it up.
        _verb.Dry = 1; _room = mixer.AddBus("room", mixer.Bus(AudioGroup.Effects)); _room.Effects.Add(new HighPassFilter { Cutoff = 34 }); _room.Effects.Add(_back); _room.Effects.Add(_verb);
    }

    public string Bus => _room.Name;
    public Echo Now => _now;
    /// <summary>How well the listener is out of the wind, from 0 to 1. It follows a step through a door within a second.</summary>
    public float Shelter => _share;
    /// <summary>What the place is called that the listener is in.</summary>
    public string Kind { get; private set; } = "open";

    public void Reset() => (_now, _share, Kind) = (Echoes["open"], 0, "open");
    public void Update(World world, Vector3 ear, bool cut)
    {
        var zone = world.Level.Room(ear); Kind = zone?.Echo is { } echo && Echoes.ContainsKey(echo) ? echo : world.Role is Remember { Inside: true } ? "carved" : world.Air.Deep > .5f ? "hall" : "open"; var to = Echoes[Kind]; float t = cut ? 1 : .035f; float L(float a, float b) => a + (b - a) * t;
        _now = new(L(_now.Size, to.Size), L(_now.Dull, to.Dull), L(_now.Wet, to.Wet), L(_now.Late, to.Late), L(_now.Back, to.Back), to.Tail); _share = L(_share, Math.Max(Math.Max(zone?.Shelter ?? 0, to.Shelter), world.Air.Deep));
        (_verb.RoomSize, _verb.Damping, _verb.Wet) = (_now.Size, _now.Dull, _now.Wet); (_back.Time, _back.Wet) = (Math.Max(.01f, _now.Late), _now.Back);
    }

    /// <summary>How much stands between two points, from 0 to 1. A wall that one could look over or around takes less away.</summary>
    public static float Between(World world, Vector3 ear, Vector3 at)
    {
        var way = ear - at; float far = way.Length(); if (far < 1.2f) return 0; at += way / far * MathF.Min(.5f, far * .3f) + new Vector3(0, .15f, 0); if (world.Level.Sees(ear, at)) return 0;
        var side = new Vector3(-way.Z, 0, way.X) / far * 1.4f; var up = new Vector3(0, 1.6f, 0); int open = 0; if (world.Level.Sees(ear + up, at + up)) open++; if (world.Level.Sees(ear + side, at + side)) open++; if (world.Level.Sees(ear - side, at - side)) open++;
        return open switch { 0 => .9f, 1 => .6f, _ => .35f };
    }
}
