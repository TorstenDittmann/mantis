namespace MantisProject;

/// <summary>The cut: which set runs when, and how each frame is exposed, focused and graded.</summary>
public sealed class Film
{
    sealed record Shot(float Seconds, Func<Set> Make);
    static readonly Shot[] Shots = [new(6, static () => new MainStreet()), new(6, static () => new Suburb()), new(5, static () => new Pickup()), new(6, static () => new Tower()), new(6, static () => new Crossing())];
    public const int End = 1800;

    readonly Scene _scene = new(); readonly Sky _sky = new(); readonly Task<Set>?[] _sets = new Task<Set>?[Shots.Length]; readonly int[] _starts = new int[Shots.Length + 1];
    public int Index { get; private set; }
    public Set? Now => _sets[Index] is { IsCompletedSuccessfully: true } done ? done.Result : null;
    static readonly int Only = int.TryParse(Environment.GetEnvironmentVariable("TOUCHDOWN_SHOT"), out int s) ? s : -1;

    /// <summary>What happened in this tick, for the ear, and where the camera listens.</summary>
    public readonly List<(string Kind, Vector3 At, float Loud)> Heard = []; public Vector3 Ear { get; private set; } public Vector3 Right { get; private set; } = Vector3.UnitX; public int Length => _starts[^1];
    public float Punch { get; private set; }
    /// <summary>The first tick of the shot that runs alone, on the clock of the whole film.</summary>
    public int From => Only < 0 ? 0 : (int)(Shots.Take(Only).Sum(static s => s.Seconds) * 60);

    public Film() { for (int i = 0; i < Shots.Length; i++) _starts[i + 1] = _starts[i] + (int)(Shots[i].Seconds * 60); }

    static readonly Lock Building = new();

    /// <summary>
    /// Build a set and run its storm up to the cut, on another thread while the shot before it plays. The result depends only
    /// on the set, so it is the same whenever it is ready. A browser has one thread and does it at the cut.
    /// </summary>
    void Prepare(int i)
    {
        if (_sets[i] != null || OperatingSystem.IsBrowser()) return;
        _sets[i] = Task.Run(() => Run(i));
    }
    Set Ready(int i) { var set = _sets[i] ??= Task.FromResult(Run(i)); return set.GetAwaiter().GetResult(); }
    static Set Run(int i) { lock (Building) { var set = Shots[i].Make(); Sky.Prepare(set.Weather); while (set.Tick < set.Before) set.Step(); return set; } }

    public void Step(int tick)
    {
        int last = Index; Index = 0; for (int i = 0; i < Shots.Length; i++) if (tick >= _starts[i] || i == Only) Index = i;
        if (Only >= 0) { _starts[Index] = 0; Index = Only; }
        for (int i = 0; i < Index; i++) _sets[i] = null;
        var set = Ready(Index); int due = tick - (Only >= 0 ? 0 : _starts[Index]) + set.Before; while (set.Tick <= due && set.Tick < set.Before + (int)(Shots[Index].Seconds * 60) + 2) set.Step();
        if (Only < 0 && Index + 1 < Shots.Length) Prepare(Index + 1);
        var now = Now!; float t = now.Now(1); var (eye, aim, _) = now.Camera(t); Ear = eye; Right = Vector3.Normalize(Vector3.Cross(aim - eye, Vector3.UnitY));
        Heard.Clear(); if (tick == Length) Heard.Add(("bang", eye, 1)); if (tick >= Length) return; if (tick <= 1 || Index != last) Heard.Add(("bang", eye, tick <= 1 ? .35f : .8f)); now.Listen(eye); Heard.AddRange(now.Cues);
        // How hard this tick hits the ear. It fades within half a second.
        Punch *= .93f; foreach (var (kind, at, loud) in Heard) if (kind is "bang" or "house" or "wall" or "crash" or "burst" or "haul" or "thunder" or "arc") Punch = Max(Punch, loud / (1 + (kind is "bang" or "thunder" ? 0 : Vector3.Distance(at, eye) * .009f)));
    }

    /// <summary>Up from black, and a hard cut to black before the wind dies down.</summary>
    float Fade(float tick) => Only >= 0 ? 1 : tick >= _starts[^1] ? 0 : Min(1, tick * tick / 1600);

    public Scene Draw(float aspect, float seconds, float blend)
    {
        // The film starts in the dark. The first tick builds the first set.
        if (Now is not { } set) return new() { ClearColor = Vector4.UnitW, ViewProjection = new CameraPose(Vector3.UnitZ, Vector3.Zero, 1).ViewProjection(aspect, .08f, 9000) };
        float t = set.Now(blend); var (eye, aim, fov) = set.Camera(t);
        if (Environment.GetEnvironmentVariable("TOUCHDOWN_EYE") is { } cam) { var f = cam.Split(',').Select(float.Parse).ToArray(); eye = new(f[0], f[1], f[2]); aim = new(f[3], f[4], f[5]); fov = f[6]; }
        else
        {
            // Keep the framing override locked. On the moving shots, brace
            // against sudden gusts so the operator can keep following debris.
            float gust = Min(1, set.Storm.Wind(eye, t).Length() / 75);
            var flutter = new Vector2(Forms.Noise(seconds * 4, 1, 1), Forms.Noise(seconds * 5, 2, 2)) - new Vector2(.5f);
            var drift = new Vector2(Forms.Noise(seconds * 1.1f, 3, 3), Forms.Noise(seconds * .9f, 4, 4)) - new Vector2(.5f);
            var shake = flutter * (.006f + .014f * gust) + drift * .015f;
            var ahead = Vector3.Normalize(aim - eye);
            var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY));
            aim = eye + ahead + right * shake.X + Vector3.Cross(right, ahead) * shake.Y;
            // Preserve room for the truck and the train on portrait screens.
            if (aspect < 1.3f)
                fov = Min(100, 360 / PI * Atan(Tan(fov * PI / 360) * 1.3f / aspect));
        }
        _scene.Batches.Clear(); _scene.ViewProjection = new CameraPose(eye, aim, fov * PI / 180).ViewProjection(aspect, .2f, 9000); _scene.CameraShot = Index;
        _sky.Apply(_scene, eye, seconds, set.Storm, t, set.Weather, set.Bolt, set.Power);
        set.Eye = eye; set.Draw(_scene, blend);
        _scene.SunShadows = new() { Cascades = 4, Distance = 170, Resolution = 2048, Softness = .22f, CasterReach = 90, ContactLength = .5f };
        _scene.AmbientOcclusion = new(1.1f, 1.7f); _scene.Reflections = new(1, 70, 0, .6f, .5f); _scene.Temporal = new(.9f); _scene.MotionBlur = new(.28f);
        _scene.HdrExposure = .75f; _scene.PostTint = new(Fade(seconds * 60)); _scene.Bloom = new Bloom(1.4f, .22f);
        _scene.Grading = new(-.03f, -.03f, 1.2f, .92f) { Lift = new(.004f, .007f, .008f) };
        return _scene;
    }
}
