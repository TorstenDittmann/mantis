using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>What is said. A line plays as a loop that begins at the tick the talk has reached, so that it stays in step when the game is held.</summary>
internal sealed class Voices
{
    private readonly Rooms _rooms;
    public Voices(AudioMixer mixer, Rooms rooms)
    {
        _rooms = rooms; mixer.Bus(AudioGroup.Dialogue).Effects.Add(new Compressor { Threshold = -20, Ratio = 2.5f, Attack = .008f, Release = .16f, Makeup = 3 });
    }

    /// <summary>Whose eyes the player looks through.</summary>
    public static string Self(World world) => world.Chapter.Number switch { 3 or 4 => "gedney", 11 => "elder", _ => "dyer" };

    private string? _ended;
    /// <summary>Whoever is in the middle of a word does not finish it.</summary>
    public void End(string who) => _ended = who;

    public void Loops(World world, AudioLoops loops, Vector3 ear)
    {
        if (_ended != null && world.Talk.Now?.Who != _ended) _ended = null; if (_ended != null) return;
        if (world.Talk.Now is not { } line || Takes.Get("say_" + line.Id) is not { } clip) return; float at = world.Talk.Since / 60f; if (at > clip.Duration - .3f || loops.Count >= AudioLoops.Limit - 1) return;
        var said = new SpatialSound(clip, Group: AudioGroup.Dialogue) { StartOffset = at, Priority = 20 }; string key = $"say-{line.Id}"; bool inside = line.Who is "book" or "diary" or "elder" || world.Role is Fly || line.Who == Self(world);
        var mouth = inside ? null : (world.Beings.Find(b => b.Id == line.Who) ?? (line.Who.StartsWith("shed-") ? world.Beings.Where(b => b.Id.StartsWith("shed-") && !b.Dead).OrderBy(b => b.Doing == "call" ? 0 : 1).ThenBy(b => Vector3.DistanceSquared(b.Head, ear)).FirstOrDefault() : null))?.Head; if (mouth is not { } head) { loops.Add(key, said with { Volume = .9f }); return; }
        // A voice is never lost: it comes from the mouth, and a part of it always reaches the ear.
        float wall = Rooms.Between(world, ear, head); bool calls = line.Loud || line.How.Contains("shout") || line.How.Contains("call") || line.How.Contains("scream") || line.How.Contains("roar") || line.How.Contains("bellow");
        loops.Add(key, said with { Volume = .30f }); loops.Add(key + "-there", said with { Position = head, Volume = .85f, ReferenceDistance = calls ? 14 : 4.5f, MaxDistance = calls ? 160 : 60, DistanceLowPass = 4200, Occlusion = wall * .7f });
    }
}
