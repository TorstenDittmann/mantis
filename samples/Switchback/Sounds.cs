using System.Numerics;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>Every sound is made from tones and noise. A rewind plays them from the right moment again.</summary>
internal static class Sounds
{
    private static readonly SoundClip Engine = Motor(), Wind = SoundClip.Hum(2300, 60, noise: .97f, volume: .22f), Squeal = SoundClip.Hum(700, 620, noise: .55f, volume: .1f),
        Roar = SoundClip.Hum(900, 70, noise: .9f, volume: .3f), Tape = SoundClip.Hum(1100, 1500, noise: .7f, volume: .07f), Ready = SoundClip.Notes(140, 392), Go = SoundClip.Notes(420, 784),
        Ignite = SoundClip.Sweep(420, 90, 700, .8f, .3f), Thump = SoundClip.Sweep(230, 110, 38, .5f, .5f), Clatter = SoundClip.Sweep(480, 900, 130, .75f, .4f),
        Soft = SoundClip.Sweep(330, 260, 70, .8f, .3f), Crash = SoundClip.Sweep(900, 300, 40, .85f, .5f), Whirl = SoundClip.Sweep(700, 280, 900, .6f, .16f),
        Cheer = SoundClip.Notes(110, 523, 659, 784, 1047);

    // One second of a rough four-stroke. Its tones all fit into the second, so it loops without a click.
    private static SoundClip Motor()
    {
        var samples = new float[SoundClip.SampleRate];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)samples.Length, sum = 0;
            for (int n = 1; n <= 14; n++)
                sum += MathF.Sin(MathF.Tau * (36 * n * t + SeededNoise.At(n, 3))) / (n * .55f + .6f) * (n % 4 == 0 ? 1.5f : n % 2 == 0 ? 1 : .55f);
            samples[i] = MathF.Tanh(sum * .55f) * .2f;
        }
        return new(samples);
    }

    public static AudioListener Listener(ProjectGame game)
    {
        var shot = View.Frame(game, game.TimeControl.Mode, 1);
        return new(shot.Eye, Vector3.Normalize(Vector3.Cross(shot.Target - shot.Eye, shot.Up)));
    }

    public static SpatialSound? For(ProjectGame game, GameEvent item)
    {
        var at = game.Vehicle.Body.Position;
        return item.Kind switch
        {
            "ready" => new(Ready, Group: AudioGroup.UI),
            "go" => new(Go, Group: AudioGroup.UI),
            "finished" => new(Cheer, Group: AudioGroup.UI),
            "boost" => new(Ignite, at, ReferenceDistance: 8),
            "landed" => new(Thump, at, ReferenceDistance: 9),
            "smashed" => new(item.ObjectId == "foam" ? Soft : Clatter, at, ReferenceDistance: 9),
            "crashed" => new(Crash, at, ReferenceDistance: 10),
            "roll" => new(Whirl, at, ReferenceDistance: 8),
            _ => null
        };
    }

    public static void Loops(ProjectGame game, AudioLoops loops)
    {
        var car = game.Vehicle;
        float speed = MathF.Abs(car.Speed);
        // Five gears. The engine drops back with each one, and revs freely in the air.
        float gear = MathF.Min(4, MathF.Floor(speed / 8.5f)), share = (speed - gear * 8.5f) / 8.5f;
        float pitch = game.Flying ? 2.5f : speed < .5f ? .8f : .95f + gear * .16f + share * (1.05f - gear * .08f);
        loops.Add("engine", new(Engine, car.Body.Position, Volume: game.Home ? .35f : .8f, ReferenceDistance: 9, MaxDistance: 220, Pitch: Math.Clamp(pitch, .5f, 3)));
        loops.Add("wind", new(Wind, Volume: Math.Clamp(speed / 60, .04f, .6f), Group: AudioGroup.Ambience, Pitch: .7f + speed / 70));
        if (game.Boosting) loops.Add("boost", new(Roar, car.Body.Position, ReferenceDistance: 8, MaxDistance: 160));
        float slide = game.Flying ? 0 : MathF.Abs(Vector3.Dot(car.Body.Velocity, Vector3.Cross(car.Up, car.Forward)));
        if (slide > 2.5f) loops.Add("tires", new(Squeal, car.Body.Position, Volume: Math.Min(1, (slide - 2.5f) / 5), ReferenceDistance: 7, MaxDistance: 120));
    }

    /// <summary>What a player hears while time runs back.</summary>
    public static void TimeLoops(ProjectGame game, AudioLoops loops)
    {
        if (game.TimeControl.Mode == TimeMode.Rewind && game.TimeControl.Available > 0) loops.Add("tape", new(Tape, Group: AudioGroup.UI, Pitch: 1.4f));
    }
}
