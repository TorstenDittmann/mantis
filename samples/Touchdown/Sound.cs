namespace MantisProject;

/// <summary>What the camera hears. Sets name what happened and where; this file turns it into sound and mixes it like a film.</summary>
public sealed partial class ProjectGame
{
    /// <summary>Every sound and how many versions of it there are. Art/sounds.cs builds the files from recordings.</summary>
    static readonly Dictionary<string, Lazy<SoundClip[]>> Clips = new (string Kind, int Count)[]
    {
        ("roar", 0), ("deep", 0), ("gale", 0), ("rain", 0), ("churn", 0), ("siren", 0), ("score", 0), ("neon", 0), ("bell", 0), ("bang", 0), ("burst", 0), ("haul", 0), ("horn", 0),
        ("groan", 2), ("crash", 2), ("thunder", 3), ("arc", 3), ("glass", 4), ("wall", 5), ("whoosh", 5), ("house", 6), ("wood", 6), ("tin", 6)
    }.ToDictionary(s => s.Kind, s => new Lazy<SoundClip[]>(() => s.Count == 0 ? [Read(s.Kind)] : [.. Enumerable.Range(1, s.Count).Select(i => Read($"{s.Kind}-{i}"))]));

    static SoundClip Read(string name) { using var file = Assets.Open(typeof(ProjectGame).Assembly, $"sounds/{name}.ogg") ?? throw new FileNotFoundException(name); return SoundClip.Load(file); }

    public ProjectGame()
    {
        Audio.VoiceLimit = 40; Audio[AudioGroup.Ambience] = .72f; Audio[AudioGroup.Effects] = .8f; Audio[AudioGroup.Music] = .72f;
        // The recordings bring their own rooms. The bus only glues them together.
        Audio.Bus(AudioGroup.Effects).Effects.Add(new Reverb { RoomSize = .6f, Damping = .6f, Wet = .05f });
        Audio.Master.Effects.Insert(0, new Compressor { Threshold = -9, Ratio = 2, Attack = .03f, Release = .25f, Makeup = 0 });
    }

    public override AudioListener Listener => new(_film.Ear, _film.Right);

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        if (!int.TryParse(item.ObjectId, out int i) || i >= _film.Heard.Count || !Clips.TryGetValue(item.Kind == "rubble" ? "wall" : item.Kind, out var clips)) return base.SpatialSoundFor(item);
        var (kind, at, loud) = _film.Heard[i]; var pick = clips.Value[(Tick * 7 + i * 3) % clips.Value.Length]; float pitch = .88f + .22f * ((Tick * 37 + i * 11) % 100) / 100f;
        return kind switch
        {
            "bang" => new(pick, Volume: loud) { Priority = 9 },
            "thunder" => new(pick, at, Volume: loud, ReferenceDistance: 480, MaxDistance: 5000) { Priority = 8 },
            "arc" or "horn" => new(pick, at, Volume: loud, ReferenceDistance: 22, MaxDistance: 500) { Priority = 8, DistanceLowPass = 4000 },
            "burst" or "groan" or "haul" or "crash" => new(pick, at, Volume: loud, ReferenceDistance: 60, MaxDistance: 700) { Priority = 7, DistanceLowPass = 5000 },
            "house" or "wall" => new(pick, at, Volume: loud, ReferenceDistance: 60, MaxDistance: 600, Pitch: pitch) { Priority = 5, DistanceLowPass = 5000 },
            "whoosh" => new(pick, at, Volume: loud, ReferenceDistance: 4, MaxDistance: 40, Pitch: pitch) { Priority = 3 },
            _ => new(pick, at, Volume: loud, ReferenceDistance: 26, MaxDistance: 400, Pitch: pitch) { DistanceLowPass = 5000 }
        };
    }

    public override void Loops(AudioLoops loops)
    {
        if (_film.Now is not { } set) return;
        // The nearer the core wall, the louder the roar. Big blows push the beds down for a moment, so that they have room.
        // After the last cut the wind dies down in the dark, and only the end of the score rings.
        bool dark = Tick >= _film.Length; float t = set.Now(1), tail = 1 - Math.Clamp((Tick - _film.Length) / 50f, 0, 1), rise = Math.Clamp(Tick / 70f, 0, 1), duck = 1 - .5f * _film.Punch; var axis = set.Storm.Axis(2, t); float away = Vector2.Distance(axis, new(_film.Ear.X, _film.Ear.Z)), near = Math.Clamp(1.35f - Log(1 + away / 60) * .55f, .12f, 1), wind = Math.Clamp(set.Storm.Wind(_film.Ear, t).Length() / 75, 0, 1);
        float second = (_film.From + Tick) / 60f; Audio[AudioGroup.Effects] = .62f * Fader(Blows, second); float air = Fader(Beds, second) * tail * duck, music = Fader(Music, second);
        void Bed(string kind, float volume, float pitch = 1, AudioGroup group = AudioGroup.Ambience, float offset = 0) { if (volume > .002f) loops.Add(kind, new(Clips[kind].Value[0], Volume: Math.Clamp(volume, 0, 1), Pitch: pitch, Group: group) { StartOffset = offset }); }
        Bed("roar", .5f * near * rise * air, .9f + .2f * near); Bed("deep", (.18f + .3f * near) * rise * air); Bed("gale", (.10f + .34f * wind) * rise * air, .9f + .25f * wind); Bed("rain", dark ? 0 : .30f * set.Weather.Rain * rise * air);
        Bed("churn", Math.Clamp(set.Works.Pieces.FreeCount / 2200f, 0, 1) * .6f * near * air); Bed("siren", dark ? 0 : _film.Index switch { 0 => .30f * rise, 1 => .10f, 2 => .03f, _ => 0 });
        Bed("score", Tick < Film.End - 12 ? .9f * music * (.7f + .3f * duck) : 0, 1, AudioGroup.Music, _film.From / 60f); if (dark) return;
        if (set.Power > .02f && set.Hums is { } hum) loops.Add("neon", new(Clips["neon"].Value[0], hum, Volume: .5f * set.Power, ReferenceDistance: 4, MaxDistance: 50));
        if (set.Rings is { } bell) loops.Add("bell", new(Clips["bell"].Value[0], bell, Volume: .75f, ReferenceDistance: 9, MaxDistance: 250) { DistanceLowPass = 5000 });
    }

    // The mix, as faders in decibels at seconds of the film. The air drops away just before the cuts, before the truck leaves
    // the ground and before the tank lands: silence makes the next blow heavy.
    static readonly (float At, float Db)[] Beds = [(0, -4), (4.8f, -3), (5.55f, -6), (5.85f, -22), (5.99f, -22), (6, 1), (8, -3), (11, -1), (11.7f, -3), (11.9f, -20), (11.99f, -20), (12, 1), (13.1f, 0), (13.3f, -20), (13.45f, -20), (13.5f, 3), (16.6f, 0), (16.9f, -16), (17, -2), (18, -7), (19.45f, -8), (19.8f, -18), (19.96f, -1), (22.4f, -5), (22.85f, -18), (23, 1), (25, -3), (28.5f, 2), (28.62f, 2), (28.82f, -22), (28.99f, -22), (29, -5), (30, -20)];
    static readonly (float At, float Db)[] Music = [(0, -4), (3, -2), (6, 1), (11, 0), (12, -1), (13.3f, -6), (13.5f, -1), (16, 2), (17, 0), (19.65f, -2), (19.96f, 1), (23, -3), (26, -3), (28.6f, 1), (28.8f, -14), (28.98f, -14), (29, 4), (30, 3)];
    static readonly (float At, float Db)[] Blows = [(0, 0), (5.6f, 0), (5.85f, -16), (5.98f, -16), (6, 0), (11.75f, 0), (11.92f, -14), (11.98f, -14), (12, 0), (13.15f, 0), (13.32f, -15), (13.44f, -15), (13.47f, 1), (16.8f, 0), (16.95f, -14), (17, 0), (18, -4), (19.45f, -4), (19.75f, -14), (19.94f, -14), (19.97f, 2), (22.6f, -2), (22.95f, -14), (23, 0), (23.8f, -5), (26, -4), (28.2f, 1), (28.6f, 0), (28.8f, -18), (28.97f, -18), (29, 4), (30, 2)];
    static float Fader((float At, float Db)[] line, float second)
    {
        int i = 0; while (i < line.Length - 2 && line[i + 1].At <= second) i++; var (a, b) = (line[i], line[i + 1]); float k = Math.Clamp((second - a.At) / Max(b.At - a.At, .001f), 0, 1); return Pow(10, (a.Db + (b.Db - a.Db) * k) / 20);
    }
}
