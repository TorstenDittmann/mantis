using System.Numerics;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// Every sound is made from tones and noise. There is one pair of speakers for up to four views, so a kart sounds from the
/// side of its view instead of from its place in the garden.
/// </summary>
internal static class Sounds
{
    private static readonly SoundClip Engine = Motor(), Skid = SoundClip.Hum(620, 540, noise: .7f, volume: .08f), Ready = SoundClip.Notes(150, 392), Go = SoundClip.Notes(420, 784),
        Pluck = SoundClip.Notes(70, 660, 880), Pop = SoundClip.Sweep(90, 700, 240, .15f, .3f), Splat = SoundClip.Sweep(320, 420, 60, .7f, .4f), Whoosh = SoundClip.Sweep(520, 220, 760, .75f, .22f),
        Thump = SoundClip.Sweep(140, 150, 50, .45f, .4f), Cheer = SoundClip.Notes(110, 523, 659, 784, 1047), Hello = SoundClip.Notes(90, 523, 784), Bye = SoundClip.Notes(110, 523, 392),
        Birds = SoundClip.Hum(1500, 3100, noise: .96f, volume: .035f);

    // One second of a small two-stroke. Its tones all fit into the second, so it loops without a click.
    private static SoundClip Motor()
    {
        var samples = new float[SoundClip.SampleRate];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)samples.Length, sum = 0;
            for (int n = 1; n <= 10; n++) sum += MathF.Sin(MathF.Tau * (74 * n * t + SeededNoise.At(n, 8))) / (n * .7f + .4f) * (n % 2 == 0 ? 1 : .7f);
            samples[i] = MathF.Tanh(sum * .6f) * .15f;
        }
        return new(samples);
    }

    public static AudioListener Listener => new(default, Vector3.UnitX);

    // The first and third view are on the left, the second and fourth on the right.
    private static Vector3 Side(ProjectGame game, int kart)
    {
        int seat = 0, count = 0;
        for (int i = 0; i < ProjectGame.Field; i++)
            if (game.Seats[i] != SeatState.Empty) { if (i < kart) seat++; count++; }
        return new(count > 2 ? seat % 2 * 1.2f - .6f : 0, 0, -1);
    }

    public static SpatialSound? For(ProjectGame game, GameEvent item)
    {
        if (item.Kind == "ready") return new(Ready, Group: AudioGroup.UI);
        if (item.Kind == "go") return new(Go, Group: AudioGroup.UI);
        // Only karts with a player are heard.
        if (ProjectGame.KartOf(item) is not { } kart || game.Seats[kart] == SeatState.Empty && item.Kind != "left") return null;
        SoundClip? clip = item.Kind switch
        {
            "picked" => Pluck,
            "fired" => Pop,
            "hit" => Splat,
            "pushed" => Whoosh,
            "landed" or "bumped" or "returned" => Thump,
            "finished" => Cheer,
            "joined" or "back" => Hello,
            "left" or "unplugged" => Bye,
            _ => null
        };
        return clip == null ? null : new(clip, Side(game, kart), ReferenceDistance: 2);
    }

    public static void Loops(ProjectGame game, AudioLoops loops)
    {
        int players = Math.Max(1, game.Seats.Count);
        loops.Add("garden", new(Birds, Volume: .8f, Group: AudioGroup.Ambience));
        for (int i = 0; i < ProjectGame.Field; i++)
        {
            if (game.Seats[i] == SeatState.Empty) continue;
            var car = game.Vehicle(i);
            float speed = MathF.Abs(car.Speed), volume = 1 / MathF.Sqrt(players);
            // Each engine has its own pitch, so a player finds theirs.
            loops.Add($"engine{i}", new(Engine, Side(game, i), Volume: volume * (game.Karts[i].Home > 0 ? .35f : .7f), ReferenceDistance: 2, Pitch: Math.Clamp((.7f + speed * .055f) * (1 + .07f * i), .4f, 3)));
            if (game.Karts[i].Slide != 0) loops.Add($"skid{i}", new(Skid, Side(game, i), Volume: volume * .8f, ReferenceDistance: 2));
        }
    }
}
