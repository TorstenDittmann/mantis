using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>Every sound of the mine, built from tones, noise and plucked strings.</summary>
internal sealed class Sound
{
    /// <summary>Pixels per meter for the ear.</summary>
    public const float Tile = 16;

    private static readonly SoundClip Step = SoundClip.Sweep(60, 190, 90, .75f, .10f), Jump = SoundClip.Sweep(150, 210, 430, .2f, .10f),
        Land = SoundClip.Sweep(130, 120, 50, .6f, .24f), Kindle = SoundClip.Sweep(900, 90, 260, .85f, .34f), Flare = SoundClip.Sweep(520, 520, 110, .8f, .34f),
        Cinder = SoundClip.Notes(70, 1046, 1318, 1568), Hurt = SoundClip.Sweep(520, 330, 55, .45f, .3f), Back = SoundClip.Notes(110, 294, 440),
        Press = SoundClip.Sweep(180, 130, 70, .5f, .3f), Door = SoundClip.Notes(170, 294, 370, 440, 587, 740, 880), Home = SoundClip.Notes(240, 587, 740, 880, 1175),
        Crackle = Fire(), Cave = SoundClip.Hum(4000, 55, .55f, .10f), Chain = SoundClip.Hum(600, 82, .35f, .12f), Moan = SoundClip.Hum(1600, 104, .3f, .13f),
        Grind = SoundClip.Hum(400, 60, .8f, .2f), Song = Strings();

    public Sound(AudioMixer mixer)
    {
        mixer.Bus(AudioGroup.Effects).Effects.Add(new Reverb { RoomSize = .8f, Damping = .45f, Wet = .28f });
        mixer.Bus(AudioGroup.Music).Effects.Add(new Reverb { RoomSize = .9f, Damping = .3f, Wet = .4f });
        mixer[AudioGroup.Music] = .5f;
    }

    private static Vector3 At(Vector2 place) => new(place / Tile, 0);

    public SpatialSound? For(string what, Mine mine)
    {
        SpatialSound Here(SoundClip clip, float volume = 1) => new(clip, At(mine.Keeper.Center), volume, 8, 40);
        return what switch
        {
            // Two feet, two pitches.
            "step" => Here(Step, .7f) with { Pitch = mine.Tick / 20 % 2 == 0 ? 1 : 1.12f },
            "jump" => Here(Jump, .7f),
            "land" => Here(Land, .8f),
            "kindle" => Here(Kindle),
            "flare" => Here(Flare),
            "cinder" => Here(Cinder, .55f) with { Pitch = 1 + .03f * (mine.Cinders % 6) },
            "hurt" => Here(Hurt),
            "back" => Here(Back, .5f),
            "press" => Here(Press),
            "release" => Here(Press, .6f) with { Pitch = .8f },
            "door" => new(Door, Volume: .8f),
            "home" => new(Home, Volume: .8f),
            _ => null
        };
    }

    public void Loops(AudioLoops loops, Mine mine)
    {
        loops.Add("cave", new(Cave, Volume: .8f, Group: AudioGroup.Ambience));
        loops.Add("song", new(Song, Volume: mine.Left > 0 ? .3f : .8f, Group: AudioGroup.Music));
        if (mine.Flame > 0 && mine.Dying == 0) loops.Add("torch", new(Crackle, At(mine.Torch), .25f + .35f * mine.Flame, 8, 40));
        var fire = mine.Braziers.Where(b => b.Since >= 0).MinBy(b => Vector2.DistanceSquared(b.At, mine.Keeper.Center));
        if (fire != null) loops.Add("brazier", new(Crackle, At(fire.At), 1, 3, 14, Pitch: .72f));
        loops.Add("lift", new(Chain, At(mine.Lifts.MinBy(l => Vector2.DistanceSquared(l.At, mine.Keeper.Center))!.At), .7f, 3, 14));
        float close = mine.Glooms.Min(g => Vector2.Distance(g.At, mine.Keeper.Center));
        float fear = Math.Clamp(1 - (close - 30) / 90, 0, 1);
        if (fear > 0) loops.Add("gloom", new(Moan, Volume: fear * fear, Pitch: .8f + .35f * fear));
        if (mine.Gate != mine.GateBefore) loops.Add("gate", new(Grind, At(mine.Gate), 1, 4, 24));
    }

    // Short clicks at random times over a soft hiss.
    private static SoundClip Fire()
    {
        var random = new Random(5);
        var samples = new float[SoundClip.SampleRate * 2];
        for (int n = 0; n < 46; n++)
        {
            int at = random.Next(samples.Length);
            float loud = .05f + .22f * random.NextSingle() * random.NextSingle(), fade = .97f + .02f * random.NextSingle();
            for (int i = 0; i < 500; i++, loud *= fade) samples[(at + i) % samples.Length] += loud * (2 * random.NextSingle() - 1);
        }
        float low = 0;
        for (int round = 0; round < 2; round++)
            for (int i = 0; i < samples.Length; i++)
            {
                low += .02f * (2 * random.NextSingle() - 1 - low);
                if (round == 1) samples[i] += low * .35f;
            }
        return new(samples);
    }

    // A slow round of plucked strings in D minor. A pluck is noise that runs around a ring as long as its wave.
    private static SoundClip Strings()
    {
        const int beat = SoundClip.SampleRate / 2;
        float[][] bars = [[147, 220, 294, 349, 294, 220], [117, 175, 233, 294, 233, 175], [131, 196, 262, 330, 262, 196], [110, 165, 220, 277, 220, 165]];
        var samples = new float[beat * 6 * bars.Length];
        var random = new Random(11);
        for (int b = 0; b < bars.Length; b++)
            for (int n = 0; n < 6; n++)
            {
                var ring = new float[(int)(SoundClip.SampleRate / bars[b][n])];
                float soft = 0;
                for (int i = 0; i < ring.Length; i++) ring[i] = soft += .35f * (2 * random.NextSingle() - 1 - soft);
                int start = (b * 6 + n) * beat;
                for (int i = 0, r = 0; i < beat * 5; i++, r = r + 1 == ring.Length ? 0 : r + 1)
                {
                    samples[(start + i) % samples.Length] += ring[r] * (n == 0 ? .34f : .22f);
                    ring[r] = .4985f * (ring[r] + ring[r + 1 == ring.Length ? 0 : r + 1]);
                }
            }
        return new(samples);
    }
}
