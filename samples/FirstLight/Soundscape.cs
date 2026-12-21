using Mantis.Core;

// What the film's camera hears. Every value is a function of the tick, so a seek or a replay sounds the same.
partial class Film
{
    static readonly SoundClip Breeze = SoundClip.Hum(5000, 24, noise: .92f, volume: .1f);
    static readonly SoundClip Falls = SoundClip.Hum(4100, 38, noise: .95f, volume: .36f);
    static readonly SoundClip Brook = SoundClip.Hum(2300, 90, noise: .97f, volume: .12f);
    static readonly SoundClip Boot = SoundClip.Sweep(120, 105, 60, noise: .85f, volume: .17f);

    AudioEnvironment? acoustics;
    AcousticPortal rim = null!;
    AudioListener listener;
    // Below the rim the gorge is a deep stone bowl. The falls strike its floor.
    static readonly Vector3 Strike = new(5, -30, -44), River = new(5, 1, -49);

    void Listen()
    {
        if (acoustics is null)
        {
            Audio[AudioGroup.Ambience] = .85f;
            acoustics = new AudioEnvironment(Audio) { Blend = 4 };
            var gorge = acoustics.AddRoom("gorge", V(-40, -46, -62), V(44, -1, -3), new(.95f, .4f, .3f));
            rim = acoustics.AddPortal("rim", V(0, -1, -4), gorge, open: 0);
        }
        // The trees stop most of the roar. It opens up over the last steps to the edge.
        rim.Open = .12f + .88f * S(21, 6, new Vector2(eye.X, eye.Z).Length());
        acoustics.Update(eye);
        var right = Vector3.Cross(aim - eye, Y);
        listener = new(eye, right.LengthSquared() > 1e-6f ? Vector3.Normalize(right) : X);
    }

    void Footfall()
    {
        // The same cycle as Foot: each boot lands once per cycle, half a cycle apart.
        static float Count(float t) => (t - StopAt) * Cadence;
        if (walking > .15f && Floor(Count(time)) != Floor(Count(time - 1 / 60f))) Emit(new("step", "knight"));
    }

    public override AudioListener Listener => listener;

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind == "step"
        ? new(Boot, feet, Volume: .4f + .4f * walking, ReferenceDistance: 2, MaxDistance: 40, Pitch: (int)Floor((time - StopAt) * Cadence) % 2 == 0 ? 1 : .92f)
        : base.SpatialSoundFor(item);

    public override void Loops(AudioLoops loops)
    {
        // Gusts rise and fall slowly and the air stirs with the sunrise.
        float gust = .5f + .22f * Sin(time * .37f) + .13f * Sin(time * .91f + 1);
        loops.Add("breeze", new(Breeze, Volume: gust * (.75f + .25f * dawn), Group: AudioGroup.Ambience, Pitch: .92f + .16f * gust));
        loops.Add("falls", acoustics!.Place(new(Falls, Strike, ReferenceDistance: 26, MaxDistance: 190, Group: AudioGroup.Ambience)
        {
            DistanceLowPass = 2200
        }, eye));
        loops.Add("river", acoustics.Place(new(Brook, River, Volume: .8f * rim.Open, ReferenceDistance: 14, MaxDistance: 120, Group: AudioGroup.Ambience)
        {
            DistanceLowPass = 1800
        }, eye));
        // Mail and buckles stir with each stride.
        if (walking > .05f)
            loops.Add("mail", new(Rustle, feet + Y, Volume: walking * (.35f + .3f * Abs(Cos(phase))), ReferenceDistance: 1.6f, MaxDistance: 25, Group: AudioGroup.Effects));
    }
    static readonly SoundClip Rustle = SoundClip.Hum(700, 2600, noise: .97f, volume: .035f);
}
