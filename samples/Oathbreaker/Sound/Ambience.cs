using System.Numerics;
using Mantis.Game;
using static System.MathF;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>
/// The sound of standing still: wind that leans on the place where the ear is, the tone of a room, fire, water, wolves far
/// off, and those who have not noticed the knight yet. Chance comes from the clock alone.
/// </summary>
internal sealed class Ambience(Rooms rooms)
{
    private static readonly (string Key, SoundClip? Clip, float Level)[] Beds =
    [
        ("bed-gorge", Takes.Get("bed_gorge"), .9f), ("bed-wall", Takes.Get("bed_wall"), .8f), ("bed-yard", Takes.Get("bed_yard"), .9f), ("bed-river", Takes.Get("bed_river"), .5f),
        ("bed-crypt", Takes.Get("bed_crypt"), .9f), ("bed-chapel", Takes.Get("bed_chapel"), .8f), ("bed-hall", Takes.Get("bed_hall"), 1), ("bed-fallen", Takes.Get("bed_fallen"), .6f),
    ];
    private const int Gorge = 0, Wall = 1, Yard = 2, River = 3, Crypt = 4, Chapel = 5, Hall = 6, Fallen = 7;
    private readonly float[] _level = new float[Beds.Length], _aim = new float[Beds.Length];
    private float _muffle = 1;

    /// <summary>What burns, and how big: .5 for a torch, 1 for a brazier, and less than zero for the blue flames of the pass.</summary>
    private static readonly (Vector3 At, float Size)[] Fires =
    [
        .. Braziers.Select(b => (b.At + Vector3.UnitY, 1f)), (new(-3.1f, DaisHeight + 1, -96.2f), .9f), (new(3.1f, DaisHeight + 1, -96.2f), .9f),
        (new(-3.45f, 2.9f, GateSouth), .5f), (new(3.45f, 2.9f, GateSouth), .5f), (new(-3.55f, 2.9f, ChapelSouth + .6f), .5f), (new(3.55f, 2.9f, ChapelSouth + .6f), .5f), .. PassThings.Cairns.Select(c => (new Vector3(c.X, Pass.Road(c.Z) + .7f, c.Z), -1f)),
    ];
    private readonly List<(int Fire, float Far)> _near = [];

    public void Reset() { Array.Clear(_level); _muffle = 1; }

    /// <summary>Things that happen by chance. Each call may start one-shots through play.</summary>
    public delegate void Player(string family, Vector3? at, float volume, float reach, float far, float pitch, float dull);

    public void Tick(int clock, World world, Vector3 ear, float fight, in Showing show, Player play)
    {
        string? room = rooms.At(ear); Array.Clear(_aim); bool open = room is null or "ward" or "gate" or "tower";
        // How much sky the ear has. Indoors the wind stays outside and loses its edge.
        float gorge = Math.Clamp((ear.Z - GateSouth) / 14, 0, 1), high = Math.Clamp((ear.Y - 5) / 5, 0, 1) * (1 - gorge) * (open ? 1 : 0), sky = room switch { null or "ward" => 1, "gate" => .7f, "tower" => .55f, "stair" => .3f, "hall" => .10f + .8f * rooms.RoofOpen, "chapel" => .16f, _ => .06f }, still = world.Facts.Contains("dawn") ? .45f : 1;
        _aim[Gorge] = gorge * still; _aim[River] = gorge * (.6f + .4f * Math.Clamp((90 - Math.Abs(ear.Z - 67)) / 60, 0, 1)); _aim[Wall] = high * sky * still; _aim[Yard] = (1 - gorge) * (1 - .8f * high) * sky * still;
        _aim[Crypt] = room is "crypt" or "vault" ? 1 : room == "stair" ? .4f : 0; _aim[Chapel] = room is "chapel" ? 1 : room == "ante" ? .5f : 0; _aim[Hall] = room == "hall" ? 1 : room == "ante" ? .4f : 0;
        // The fallen are heard where they knelt: in the hall, as long as nobody fights there and the oath still holds.
        _aim[Fallen] = room == "hall" && fight < .3f && !world.Facts.Contains("radu-risen") ? .5f : world.Facts.Contains("radu-kneels") ? .8f : 0;
        float hush = show.Paused ? .4f : 1; for (int i = 0; i < _aim.Length; i++) _level[i] += (_aim[i] * hush - _level[i]) * .02f; _muffle += ((open || rooms.RoofOpen > .3f ? 1 : 0) - _muffle) * .04f;

        _near.Clear(); for (int i = 0; i < Fires.Length; i++) { float far = Vector3.Distance(Fires[i].At, ear); if (far < 16) _near.Add((i, far)); }
        if (_near.Count > 3) { _near.Sort((a, b) => a.Far.CompareTo(b.Far)); _near.RemoveRange(3, _near.Count - 3); }
        if (!show.Paused) Chance(clock, world, ear, room, gorge, high, fight, play);
    }

    private void Chance(int clock, World world, Vector3 ear, string? room, float gorge, float high, float fight, Player play)
    {
        // One question every tenth tick, each with its own number, so that nothing falls into step.
        if (clock % 10 != 0) return; int n = clock / 10; float seconds = 1 / 6f;
        bool Now(int kind, float every) => Roll(n, kind) < seconds / every;
        Vector3 Around(int kind, float near, float far, float up) { float a = 2 * PI * Roll(n, kind + 50), r = float.Lerp(near, far, Roll(n, kind + 90)); return ear + new Vector3(r * Cos(a), up * (Roll(n, kind + 130) - .3f), r * Sin(a)); }
        float Pitch(int kind) => .92f + .16f * Roll(n, kind + 170);
        bool outside = room is null or "ward" or "gate"; bool calm = fight < .3f;
        if (outside && Now(1, calm ? 42 : 120)) play("howl", Around(1, 60, 110, 30), .75f, 45, 420, Pitch(1), 1400);
        if (outside && Now(2, 17)) play("gust", Around(2, 5, 9, 4), .35f + .4f * Math.Max(high, gorge), 7, 60, Pitch(2), 0);
        if (outside && calm && Now(3, 55)) play("raven", Around(3, 18, 40, 16), .5f, 14, 160, Pitch(3), 3000);
        if (room is "ward" or "gate" or "tower" && Now(4, 8)) play("banner", new(Roll(n, 5) < .5f ? -WardHalf : WardHalf, 7, float.Lerp(WardNorth, WardSouth, Roll(n, 6))), .5f, 5, 60, Pitch(4), 3000);
        if (room is "crypt" or "vault" or "stair" && Now(7, 1.5f)) play("drip", Around(7, 2, 9, 0) with { Y = CryptFloor }, .3f + .5f * Roll(n, 8), 2.5f, 22, .8f + .4f * Roll(n, 9), 4000);
        if (room is "tower" or "chapel" or "ante" or "gate" && Now(10, 13)) play("creak", Around(10, 3, 9, 6), .35f, 3, 30, .75f + .35f * Roll(n, 11), 3500);
        if (room is "gate" or "tower" or "hall" or "crypt" && Now(12, 19)) play("chain", Around(12, 3, 10, 7), .3f, 3, 30, Pitch(12), 3500);
        if (room is "chapel" or "tower" or "crypt" or "vault" && calm && Now(13, 34)) play("bat", Around(13, 2, 6, 5), .5f, 3, 25, Pitch(13), 5000);
        if (room is "hall" && Now(14, 26)) play("groan", Around(14, 8, 22, 18), .28f, 10, 90, .7f + .25f * Roll(n, 15), 1200);

        // Those who wait for somebody to come. They breathe, moan and dream.
        for (int i = 0; i < world.Foes.Count; i++)
        {
            var foe = world.Foes[i]; if (!foe.Alive) continue; float far = Vector3.Distance(foe.Middle, ear); if (far > 26) continue; int kind = 300 + 7 * i; bool aware = foe.Target == world.Hero;
            if (foe.Id.StartsWith("thrall", StringComparison.Ordinal)) { if (Now(kind, aware ? 4 : 7)) play("moan", foe.Middle, aware ? .75f : .5f, 4, 32, .86f + .28f * Hash((uint)i * 77), 2600); }
            else if (foe.Id.StartsWith("strigoi", StringComparison.Ordinal)) { if (aware ? Now(kind, 3.2f) : far < 11 && Now(kind, 5)) play(aware ? Roll(n, kind + 1) < .5f ? "click" : "hiss" : "sleeper", foe.Middle, aware ? .6f : .7f, 2.5f, 20, Pitch(kind), 3000); }
            else if (foe.Id is "ilie" or "matei" or "toma" && far < 12 && Now(kind, aware ? 1.7f : 3)) play("exhale", foe.Joint(Rig.Head).Position, aware ? .5f : .35f, 2, 14, .82f, 3000);
        }
    }

    public void Loops(int clock, AudioLoops loops)
    {
        for (int i = 0; i < Beds.Length; i++)
            if (Beds[i].Clip is { } clip && _level[i] > .004f && loops.Count < 15) loops.Add(Beds[i].Key, new(clip, null, Math.Clamp(_level[i] * Beds[i].Level, 0, 1), Group: AudioGroup.Ambience) { LowPass = i <= River && _muffle < .98f ? 500 * Pow(36, _muffle) : 0, StartOffset = i * 3.7f });
        foreach (var (i, _) in _near)
        {
            var (at, size) = Fires[i]; bool blue = size < 0; var clip = Takes.Get(blue ? "flame" : size < .7f ? "torch" : "fire", i % (blue ? 2 : 3)); if (clip == null || loops.Count >= AudioLoops.Limit) continue;
            loops.Add("fire-" + i, new(clip, at, blue ? .55f : Math.Clamp(.8f * size, 0, 1), blue ? 1.6f : 1.8f, 16) { Group = AudioGroup.Ambience, DistanceLowPass = 2500, StartOffset = i * 2.9f });
        }
    }

    private static float Roll(int n, int kind) => Hash(unchecked((uint)n * 0x9E3779B9u ^ (uint)kind * 0x85EBCA6Bu));
    private static float Hash(uint h) { unchecked { h ^= h >> 15; h *= 0x2C1B3C6D; h ^= h >> 12; h *= 0x297A2D39; h ^= h >> 15; } return (h & 0xffffff) / (float)0x1000000; }
}
