namespace MantisProject;

/// <summary>What the camera hears. Sets name what happened and where; this file turns it into sound.</summary>
public sealed partial class ProjectGame
{
    static readonly Dictionary<string, Lazy<SoundClip[]>> Clips = new()
    {
        ["roar"] = One(Synth.Roar), ["howl"] = One(Synth.Howl), ["hiss"] = One(Synth.Hiss), ["neon"] = One(Synth.Neon), ["drone"] = One(Synth.Drone), ["bell"] = One(Synth.Bell),
        ["wood"] = Some(5, Synth.Wood), ["brick"] = Some(4, Synth.Brick), ["metal"] = Some(4, Synth.Metal), ["glass"] = Some(3, Synth.Glass), ["whoosh"] = Some(4, Synth.Whoosh), ["thunder"] = Some(3, Synth.Thunder),
        ["groan"] = Some(2, i => Synth.Groan(i, 52 + i * 9)), ["arc"] = One(Synth.Arc), ["splash"] = One(Synth.Splash), ["horn"] = One(Synth.Horn), ["hit"] = One(Synth.Hit)
    };
    static Lazy<SoundClip[]> One(Func<SoundClip> make) => new(() => [make()]);
    static Lazy<SoundClip[]> Some(int n, Func<int, SoundClip> make) => new(() => [.. Enumerable.Range(1, n).Select(make)]);

    public ProjectGame()
    {
        Audio.VoiceLimit = 40; Audio[AudioGroup.Ambience] = .42f; Audio[AudioGroup.Effects] = 1; Audio[AudioGroup.Music] = .6f;
        Audio.Bus(AudioGroup.Effects).Effects.Add(new Reverb { RoomSize = .72f, Damping = .55f, Wet = .16f });
        Audio.Master.Effects.Insert(0, new Compressor { Threshold = -12, Ratio = 2.5f, Attack = .012f, Release = .2f, Makeup = 3 });
    }

    public override AudioListener Listener => new(_film.Ear, _film.Right);

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        if (!int.TryParse(item.ObjectId, out int i) || i >= _film.Heard.Count || !Clips.TryGetValue(item.Kind, out var clips)) return base.SpatialSoundFor(item);
        var (kind, at, loud) = _film.Heard[i]; var pick = clips.Value[(Tick * 7 + i * 3) % clips.Value.Length]; float pitch = .86f + .3f * ((Tick * 37 + i * 11) % 100) / 100f;
        return kind switch
        {
            "hit" => new(pick, Volume: loud) { Priority = 9 },
            "thunder" => new(pick, at, Volume: loud, ReferenceDistance: 420, MaxDistance: 4000, Pitch: .9f) { Priority = 8 },
            "arc" => new(pick, at, Volume: loud, ReferenceDistance: 16, MaxDistance: 400) { Priority = 8, DistanceLowPass = 3000 },
            "splash" or "groan" or "horn" => new(pick, at, Volume: loud, ReferenceDistance: 30, MaxDistance: 600) { Priority = 7, DistanceLowPass = 3500 },
            "whoosh" => new(pick, at, Volume: loud, ReferenceDistance: 3, MaxDistance: 40, Pitch: pitch),
            _ => new(pick, at, Volume: loud, ReferenceDistance: 20, MaxDistance: 400, Pitch: pitch * (kind == "metal" ? .8f : 1)) { DistanceLowPass = 3200 }
        };
    }

    public override void Loops(AudioLoops loops)
    {
        if (_film.Now is not { } set) return;
        // The nearer the core wall, the louder and higher the roar. After the last cut the wind dies down in the dark.
        float t = set.Now(1), tail = 1 - Math.Clamp((Tick - _film.Length) / 54f, 0, 1), rise = Math.Clamp(Tick / 80f, 0, 1); var axis = set.Storm.Axis(2, t); float away = Vector2.Distance(axis, new(_film.Ear.X, _film.Ear.Z)), near = Pow(Math.Clamp(1.2f - away / (set.Storm.Core * 7), .3f, 1), 1.5f), wind = Math.Clamp(set.Storm.Wind(_film.Ear, t).Length() / 75, 0, 1); bool dark = Tick >= _film.Length;
        void Bed(string kind, float volume, float pitch = 1, AudioGroup group = AudioGroup.Ambience) { if (volume * tail > .002f) loops.Add(kind, new(Clips[kind].Value[0], Volume: Math.Clamp(volume * tail, 0, 1), Pitch: pitch, Group: group)); }
        Bed("roar", near * rise, .82f + .3f * near); Bed("howl", (.15f + .55f * wind) * rise, .8f + .45f * wind); if (!dark) Bed("hiss", .18f + .30f * set.Weather.Rain * rise);
        Bed("drone", .26f * rise * (dark ? tail : 1), 1, AudioGroup.Music); if (dark) return;
        if (set.Power > .02f && set.Hums is { } hum) loops.Add("neon", new(Clips["neon"].Value[0], hum, Volume: .5f * set.Power, ReferenceDistance: 4, MaxDistance: 50));
        if (set.Rings is { } bell) loops.Add("bell", new(Clips["bell"].Value[0], bell, Volume: .8f, ReferenceDistance: 7, MaxDistance: 200) { DistanceLowPass = 4000 });
    }
}
