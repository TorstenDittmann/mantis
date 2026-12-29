using System.Runtime.InteropServices.JavaScript;
using Mantis.Game;
using Mantis.Graphics;
using System.Text.Json.Nodes;
// Only this name, so that a type of the game called Task or Program does not hide one that the host uses.
using ProjectGame = MantisProject.ProjectGame;

[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]

namespace Mantis.Web;

internal static partial class Program
{
    private static readonly WebRenderer Renderer = new();
    private static GameSession _session = null!;

    public static void Main() { }

#if MANTIS_MIP_PREVIEW
    [JSExport]
    public static string TextureEncoding() => Renderer.Host.PreferAstc ? "astc4x4" : "bc";

    [JSExport]
    public static void RefineImage(string path, int format, int width, int height, byte[] prefix)
    {
        var image = Assets.Load(typeof(ProjectGame).Assembly).SceneImage(path);
        Renderer.Host.RefineImage(image, (Mantis.Rendering.TextureFormat)format, width, height, prefix);
    }
#endif

    [JSImport("read", "profiles")]
    private static partial string? ReadProfile(string key);

    [JSImport("write", "profiles")]
    private static partial void WriteProfile(string key, string value);

    // The page's loading notice. A total of 0 means the server sent no length.
    [JSImport("progress", "loading")]
    private static partial void LoadingProgress(double loaded, double total);

    // Exports with asset packs serve core.mpak from assets/. Fetch it before the game loads its assets.
    // Group packs download when the game calls LoadGroup. Embedded exports have no pack and keep their resources.
    [JSExport]
    public static async Task<bool> MountAssetPacks(string folder)
    {
#if MANTIS_ASSET_PACKS
        return await AssetPacks.MountAsync(new Uri(folder),
            progress: (loaded, total) => LoadingProgress(loaded, total ?? 0));
#else
        // Embedded exports never request a pack, so their sites have no missing files.
        return await Task.FromResult(false);
#endif
    }

#if MANTIS_ASSET_FILES
    // assets.js downloads the files and checks them. It has the core group before the game starts.
    private sealed partial class Downloads : IAssetDownloads
    {
        [JSImport("fetch", "assets")]
        private static partial Task Fetch(string group, [JSMarshalAs<JSType.Function<JSType.Number>>] Action<double> progress);

        [JSImport("cancel", "assets")]
        private static partial void Cancel(string group);

        [JSImport("read", "assets")]
        private static partial byte[]? ReadFile(string file);

        [JSImport("release", "assets")]
        private static partial void ReleaseGroup(string group);

        [JSImport("ahead", "assets")]
        private static partial void FetchAhead(string group);

        [JSImport("added", "assets")]
        internal static partial void Added();

        public async Task FetchAsync(string group, Action<double> progress, CancellationToken token)
        {
            using var stop = token.Register(() => Cancel(group));
            try { await Fetch(group, progress); }
            catch (JSException e)
            {
                token.ThrowIfCancellationRequested();
                throw new IOException(e.Message, e);
            }
        }

        public byte[]? Read(string file) => ReadFile(file);
        public void Release(string group) => ReleaseGroup(group);
        public void Ahead(string group) => FetchAhead(group);
    }

    private static readonly List<TextureDetail> Details = [];

    [JSExport]
    public static void MountAssetFiles(string index)
    {
        AssetFiles.DetailsAdded += Downloads.Added;
        AssetFiles.Mount(index, new Downloads());
    }

    /// <summary>The files with the sharper levels of textures loaded since the last call, as [id, file] pairs in JSON.</summary>
    [JSExport]
    public static string TextureDetails()
    {
        var list = new JsonArray();
        foreach (var detail in AssetFiles.TakeDetails())
        {
            list.Add((JsonNode)new JsonArray(Details.Count, detail.File(Encoding(detail))));
            Details.Add(detail);
        }
        foreach (var image in Renderer.Host.TakeLostRefinements())
            if (Details.FindIndex(detail => ReferenceEquals(detail.Image, image)) is >= 0 and var id)
                list.Add((JsonNode)new JsonArray(id, Details[id].File(Encoding(Details[id]))));
        return list.ToJsonString();
    }

    /// <summary>
    /// Add the levels from a downloaded file. The next frame that uses the texture draws them. A page that plays has
    /// little memory and can load the file again, so its renderer keeps them only until they are on the GPU.
    /// </summary>
    [JSExport]
    public static void RefineTexture(int id, byte[] content, bool playing)
    {
        var detail = Details[id];
        if (detail.Image is not { } image) return;
        var format = Encoding(detail);
        Renderer.Host.ReleaseRefinements = playing;
        Renderer.Host.RefineImage(image, format, detail.Width, detail.Height, detail.Levels(format, content));
    }

    private static Mantis.Rendering.TextureFormat Encoding(TextureDetail detail) =>
        Renderer.Host.PreferredEncoding(detail.Formats, detail.Width, detail.Height);

    [JSExport]
    public static void ResetHistory() => Renderer.ResetHistory();
#endif

    private static Mantis.Rendering.DebugLayers _layers;

    /// <summary>Show views such as "colliders,routes" over the picture. Call it before the game is configured.</summary>
    [JSExport]
    public static void ShowDebugDraw(string names) => _layers = Mantis.Rendering.DebugDraw.ParseLayers(names);

    private static Mantis.Rendering.DebugDraw? Shapes() => _layers == 0 ? null : new(_layers);

    /// <summary>Start for a player. An invitation joins an online room. Without one the game plays offline.</summary>
    [JSExport]
    public static void ConfigureLive(int seed, string invitation)
    {
        Mantis.Game.Game game = new ProjectGame { DebugDraw = Shapes() };
        if (invitation.Length != 0)
        {
            if (game is not IOnlineGame online) throw new InvalidOperationException($"{game.Title} does not play online.");
            online.Join(invitation);
        }
        if (!game.Cinematic && game is IProfileGame player)
            player.Profile.OpenBrowser(ReadProfile, WriteProfile);
        _session = new GameSession(game, seed);
        _plays = true;
    }

    /// <summary>The online room as JSON, or empty while the game plays offline.</summary>
    [JSExport]
    public static string Room() => (_session.Game as IOnlineGame)?.Room?.ToJson().ToJsonString() ?? "";

    [JSExport]
    public static void CloseProfile()
    {
        if (_session.Game is IProfileGame player) player.Profile.Close();
    }

    /// <summary>The last tick of the recording. A game's own is only made here, which can take seconds.</summary>
    [JSExport]
    public static int LastTick() => _session.LastTick;

    [JSExport]
    public static int Configure(int seed, string trace)
    {
        var game = new ProjectGame { DebugDraw = Shapes() };
        _session = trace.Length == 0 ? new GameSession(game, seed) : GameSession.Verify(game, trace);
        return _session.LastTick;
    }

#if MANTIS_LIVE
    // The page of `mantis live` replaces the game's assembly while it runs. The device, the renderer and unchanged
    // assets stay. The running game keeps drawing until the new one has reached its tick and drawn a frame.
    private static System.Reflection.Assembly _code = typeof(ProjectGame).Assembly, _nextCode = null!;
    private static GameSession? _next;

    /// <summary>
    /// Create the game from a newly built Game.dll and return its last tick, or -1 when the page has to load again
    /// because its controls would differ. Before Configure, this game becomes the first one.
    /// </summary>
    [JSExport]
    public static int LoadUpdate(byte[] code, bool assets, int seed)
    {
        _next = null;
        var assembly = _nextCode = System.Reflection.Assembly.Load(code);
        if (!assets && _session != null) Assets.Replace(assembly, Assets.Load(_code));
        var (game, next) = Named(() =>
        {
            var game = (Mantis.Game.Game)Activator.CreateInstance(assembly.GetType(typeof(ProjectGame).FullName!, throwOnError: true)!)!;
            game.DebugDraw = Shapes();
            return (game, new GameSession(game, _session?.Game.Seed ?? seed));
        });
        if (_session?.Game is { } running)
        {
            if (game is CommandGame != running is CommandGame || game.Cinematic != running.Cinematic || game.Orbits != running.Orbits
                || game.SupportsViewSwitch != running.SupportsViewSwitch) return -1;
            game.ViewerOrbit = running.ViewerOrbit;
            _next = next;
        }
        else
        {
            next.Seek(0);
            (_session, _code) = (next, assembly);
        }
        return next.LastTick;
    }

    /// <summary>Follow the replay toward a tick for some milliseconds. Returns true once the new game is there.</summary>
    [JSExport]
    public static bool PrepareUpdate(int tick, double milliseconds) => Named(() =>
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        // The running replay started again. Follow it from the start too.
        if (_next!.Game.Tick > tick || _next.Game.Tick == 0) _next.Seek(0);
        while (_next.Game.Tick < tick && timer.Elapsed.TotalMilliseconds < milliseconds)
            if (!_next.Step()) return true;
        return _next.Game.Tick >= tick;
    });

    /// <summary>Draw the new game and make it the running one. A game that cannot draw leaves the old one in place.</summary>
    [JSExport]
    public static int ApplyUpdate(bool is3D, double aspect, double yaw) => Named(() =>
    {
        var next = _next!;
        _next = null;
        next.Game.Output = new(Renderer.OutputWidth, Renderer.OutputHeight);
        var scene = next.Game.DrawFrame(is3D, (float)aspect, (float)yaw, 1);
        Renderer.ResetHistory();
        Renderer.Render(scene);
        (_session, _code) = (next, _nextCode);
        return next.Game.Tick;
    });

    // Report the cause, such as an engine member that this page's build left out, not the type or constructor around it.
    private static T Named<T>(Func<T> run)
    {
        try { return run(); }
        catch (Exception e) when (e.InnerException != null) { throw new InvalidOperationException(e.GetBaseException().Message, e); }
    }
#endif

    [JSExport]
    public static int Seed() => _session.Game.Seed;

    // Vsync can deliver two or three fast frames for each missed refresh. The median
    // remains on time even over a long run of drops. Limit only the premiere's upward
    // probes during these stretches. Preserve the requested budget and resolution floor.
    private static Mantis.Rendering.ResolutionSettings? _playbackRange;
    private static int _frames, _stable;
    private static double _elapsed;

    [JSExport]
    public static double PlaybackScale(double interval)
    {
        var range = _playbackRange ??= Renderer.Resolution;
        double drawn = Renderer.Host.RenderScale;
        if (!range.Adapts || range.FrameBudgetMs is not double budget) return drawn;
        if (interval <= 0 || interval > 250)
        {
            _frames = _stable = 0;
            _elapsed = 0;
            return drawn;
        }

        _elapsed += interval;
        if (++_frames < 15) return drawn;
        double ratio = _elapsed / (_frames * budget);
        _elapsed = 0;
        _frames = 0;
        float cap = Renderer.Resolution.MaxScale;
        float next = cap;
        if (ratio > 1.095)
        {
            next = Math.Max(range.MinScale, Math.Min((float)drawn, cap - (ratio > 1.2 ? .15f : .10f)));
            _stable = 0;
        }
        else if (ratio < 1.035 && ++_stable == 16)
        {
            next = Math.Min(range.MaxScale, cap + .05f);
            _stable = 0;
        }
        else if (ratio >= 1.035) _stable = 0;
        if (Math.Abs(next - cap) > .001f)
            Renderer.Resolution = range with { MaxScale = next };
        // Report the size of this submission, even when the next one will resize.
        return drawn;
    }

    [JSExport]
    public static string Title() => _session.Game.Title;

    [JSExport]
    public static bool Cinematic() => _session.Game.Cinematic;

    [JSExport]
    public static bool Orbits() => _session.Game.Cinematic && _session.Game.Orbits;

    // A pointer drag in CSS pixels and wheel steps, positive away from the viewer. Reset returns to the film's camera.
    [JSExport]
    public static void Orbit(double x, double y, double steps, bool reset)
    {
        var game = _session.Game;
        game.ViewerOrbit = reset ? default : game.ViewerOrbit.Drag((float)x, (float)y).Scroll((float)steps);
    }

    [JSExport]
    public static bool Commands() => _session.Game is CommandGame;

    [JSExport]
    public static string? PointerAction(double x, double y) =>
        _session.Game is CommandGame { IsComplete: false, WantsTextInput: false } game
            ? game.PointerAction((float)x, (float)y) : null;

    [JSExport]
    public static bool PointerHover(double x, double y)
    {
        if (_session.Game is not CommandGame { IsComplete: false, WantsTextInput: false } game) return false;
        game.PointerHover((float)x, (float)y);
        return game.PointerAction((float)x, (float)y) != null;
    }

    private static IReadOnlyList<TouchButton>? _touchButtons;

    /// <summary>The buttons for a touch screen as [action, label] pairs in JSON, or null while the game keeps its list.</summary>
    [JSExport]
    public static string? TouchButtons()
    {
        var buttons = ((CommandGame)_session.Game).TouchButtons;
        if (ReferenceEquals(buttons, _touchButtons)) return null;
        _touchButtons = buttons;
        return new JsonArray([.. buttons.Select(b => (JsonNode)new JsonArray(b.Action, b.Label))]).ToJsonString();
    }

    [JSExport]
    public static string CommandOptions()
    {
        var game = (CommandGame)_session.Game;
        var buttons = new JsonObject();
        foreach (var button in Enum.GetValues<PlayerButtons>()) buttons[button.ToString()] = (int)button;
        var choices = new JsonArray();
        foreach (string code in CommandBindings.Codes) choices.Add((JsonNode)code);
        var players = new JsonArray();
        int count = game is PartyGame party ? party.MaxPlayers : 1;
        for (int i = 0; i < count; i++)
            players.Add((JsonNode)new JsonObject
            {
                ["storage"] = CommandBindings.StorageKey(game.BindingId, i), ["defaults"] = DefaultBindings(i).ToJson()
            });
        return new JsonObject
        {
            ["players"] = players,
            ["party"] = game is PartyGame,
            ["buttons"] = buttons,
            ["choices"] = choices,
            ["escapePauses"] = game.EscapePauses
        }.ToJsonString();
    }

    [JSExport]
    public static string ChangeBindings(int player, string current, string from, string to, bool swap)
    {
        var bindings = CommandBindings.Parse(current, DefaultBindings(player));
        return (from.Length == 0 ? bindings : bindings.Remap(from, to, swap)).ToJson();
    }

    private static CommandBindings DefaultBindings(int player) =>
        _session.Game is PartyGame party ? party.BindingsFor(player) : ((CommandGame)_session.Game).Bindings;

    // Several players on this page. commands.js reports what every device does, and C# decides whose input it is.
    private static readonly Dictionary<int, CommandBindings> OwnBindings = [];
    private static PartyGame? _seated;
    private static PartyControls _party = null!;

    // An update of the page's game brings new seats.
    private static PartyControls Party(out PartyGame game)
    {
        game = (PartyGame)_session.Game;
        if (_seated == game) return _party;
        var defaults = game;
        _seated = game;
        return _party = new PartyControls(game, [.. Enumerable.Range(0, game.MaxPlayers).Select(i =>
            OwnBindings.GetValueOrDefault(i) ?? defaults.BindingsFor(i))]);
    }

    /// <summary>Use a player's own bindings from now on.</summary>
    [JSExport]
    public static void PartyBind(int player, string bindings)
    {
        OwnBindings[player] = CommandBindings.Parse(bindings, DefaultBindings(player));
        Party(out _).Bind(player, OwnBindings[player]);
    }

    /// <summary>A key, button or stick changed. The keyboard and mouse are device 0, touch buttons -1 and controllers count from 1.</summary>
    [JSExport]
    public static bool PartyControl(int device, string control, double value) => Party(out var game).Set(game, device, control, value);

    /// <summary>Whether a control does something for a player or could seat one.</summary>
    [JSExport]
    public static bool PartyKnows(string control) => Party(out _).Knows(control);

    [JSExport]
    public static void PartyMotion(double x, double y) => Party(out var game).Move(game, x, y);

    [JSExport]
    public static void PartyDisconnect(int device) => Party(out _).Disconnect(device);

    /// <summary>Let go of every control. With <paramref name="restart"/> the game goes to another tick and everyone sits down again.</summary>
    [JSExport]
    public static void PartyRelease(bool restart)
    {
        if (restart) Party(out _).Restart();
        else Party(out _).Release();
    }

    [JSExport]
    public static int AdvanceParty(int ticks)
    {
        var controls = Party(out var game);
        int before = game.Tick;
        Renderer.Trace?.Enter(FramePhase.Simulation);
        for (int i = 0; i < ticks; i++)
        {
            if (i > 0 && _session.Game.Waiting) break;
            bool editing = WantsTextInput();
            if (!_session.StepParty(controls.Take(game, editing)))
            {
                AudioHold();
                break;
            }
            if (editing && !WantsTextInput()) controls.Text.Clear();
            PlayEvents();
        }
        return Stepped(Math.Max(0, game.Tick - before));
    }

    [JSExport]
    public static bool SupportsViewSwitch() => _session.Game.SupportsViewSwitch;

    // On-demand inspection for browser tests. Never serialize state in the game loop.
    [JSExport]
    public static string Snapshot() => _session.Snapshot().ToJsonString();

    // Follow the replay without input or sound, carrying any excess steps into
    // the next loop. Paused frame links use Seek and never wrap.
    [JSExport]
    public static int Animate(int ticks)
    {
        Renderer.Trace?.Enter(FramePhase.Simulation);
        for (int i = 0; i < ticks; i++)
        {
            _session.Step();
            if (_session.Game.IsComplete)
            {
                _session.Seek(0);
                Renderer.ResetHistory();
            }
        }
        return Stepped(ticks);
    }

    [JSExport]
    public static string ActionLabel() => _session.Game.ActionLabel;

    [JSExport]
    public static int Seek(int tick)
    {
        Text.Clear();
        // A seek jumps the camera and objects. Start the anti-aliasing history again.
        Renderer.ResetHistory();
        return _session.Seek(tick);
    }

    private static readonly TextInputQueue OwnText = new();
    private static TextInputQueue Text => _session.Game is PartyGame ? Party(out _).Text : OwnText;

    [JSExport]
    public static bool WantsTextInput() => _session.Game is CommandGame { WantsTextInput: true, IsComplete: false };

    [JSExport]
    public static void InputText(string key, string value)
    {
        if (key == "clear") Text.Clear();
        else if (WantsTextInput())
        {
            switch (key)
            {
                case "Backspace": Text.Backspace(); break;
                case "Enter": Text.Submit(); break;
                case "Escape": Text.Cancel(); break;
                case "input": Text.Append(value); break;
            }
        }
    }

    [JSExport]
    public static int Advance(int ticks, int action)
    {
        int before = _session.Game.Tick;
        Renderer.Trace?.Enter(FramePhase.Simulation);
        for (int i = 0; i < ticks; i++)
        {
            if (i > 0 && _session.Game.Waiting) break;
            if (!_session.Step(action < 0 ? null : (GameInput)action))
            {
                AudioHold();
                break;
            }
            PlayEvents();
            if (action > 0)
                action = (int)GameInput.None;
        }
        return Stepped(Math.Max(0, _session.Game.Tick - before));
    }

    [JSExport]
    public static void UseController(bool on)
    {
        if (_session.Game is CommandGame game) game.OnController = on;
    }

    [JSExport]
    public static int AdvanceCommands(int ticks, double x, double y, double lean,
        double mouseX, double mouseY, double stickX, double stickY, int held, int pressed, int released)
    {
        int before = _session.Game.Tick;
        Renderer.Trace?.Enter(FramePhase.Simulation);
        // Stick deflection applies each tick. Consume relative mouse movement
        // and button edges once, even if the host is catching up several ticks.
        var continuous = new PlayerCommand(x, y, stickX, stickY, lean, (PlayerButtons)held);
        var first = continuous with
        {
            LookX = mouseX + stickX, LookY = mouseY + stickY,
            Pressed = (PlayerButtons)pressed, Released = (PlayerButtons)released
        };
        for (int i = 0; i < ticks; i++)
        {
            // A tick can begin a level that is not there yet. The ones after it wait for the next frame.
            if (i > 0 && _session.Game.Waiting) break;
            var command = WantsTextInput() ? new PlayerCommand { Text = Text.Take() } : i == 0 ? first : continuous;
            if (!_session.StepCommand(command))
            {
                AudioHold();
                break;
            }
            if (command.Text.Value != 0 && !WantsTextInput()) Text.Clear();
            PlayEvents();
        }
        return Stepped(Math.Max(0, _session.Game.Tick - before));
    }

    // Count the steps in the frame trace. What follows until the draw is the page's own time.
    private static int Stepped(int steps)
    {
        int tick = _session.Game.Tick;
        Renderer.Trace?.Stepped(tick, steps);
        Renderer.Trace?.Enter(FramePhase.Host);
        return tick;
    }

    /// <summary>The page drew nothing for a refresh because the device was behind.</summary>
    [JSExport]
    public static void TraceSkippedDraw() => Renderer.Trace?.SkippedDraw();

    /// <summary>The frame trace as JSON, as `mantis play --trace` writes it, or empty before the first frame. See docs/frame-traces.md.</summary>
    [JSExport]
    public static string FrameTraceJson() => Renderer.Trace == null ? "" : Renderer.Host.TraceJson();

    // Sound runs through the same C# mixer as the desktop host. JavaScript asks for blocks at the
    // AudioContext's rate and plays them from an AudioWorklet. Nothing plays until the page opens audio.
    private const int MaxMixFrames = 8192;
    private static readonly float[] MixBuffer = GC.AllocateArray<float>(2 * MaxMixFrames, pinned: true);
    private static SoundMixer? _mixer;
    private static AudioPlayer? _player;
    private static TracingHost? _trace;
    private static float _peak;

    [JSImport("rumble", "gamepad")]
    private static partial void Rumble(int pad, float strong, float weak, int milliseconds);

    private static void PlayEvents()
    {
        var game = _session.Game;
        _player?.Advance(_session);
        if (!_session.Played) return;
        foreach (var item in game.Events)
        {
            if (game.RumbleFor(item) is not { } rumble) continue;
            // Zero is the controller of a game for one player.
            int pad = 0;
            if (game is PartyGame party && party.PlayerFor(item) is { } player)
            {
                if (_seated != party || _party.DeviceOf(player) is not (> 0 and var device)) continue;
                pad = device;
            }
            Rumble(pad, rumble.Strong, rumble.Weak, rumble.Milliseconds);
        }
    }

    [JSExport]
    public static void AudioOpen(int sampleRate, bool trace)
    {
        // Silent until JavaScript reports a running clock, so a pending permission never queues sounds.
        _mixer = new SoundMixer(sampleRate) { Enabled = false };
        _trace = trace ? new TracingHost(_mixer) : null;
        _player = new AudioPlayer(_trace ?? (IAudioHost)_mixer);
    }

    /// <summary>False while muted, hidden or suspended: voices stop and new ones are refused.</summary>
    [JSExport]
    public static void AudioEnable(bool enabled)
    {
        if (_mixer != null) _mixer.Enabled = enabled;
    }

    [JSExport]
    public static void AudioHold()
    {
        _mixer?.HoldLoops();
        _trace?.HoldLoops();
    }

    [JSExport]
    public static void AudioStop()
    {
        _mixer?.Stop();
        _trace?.Clear();
    }

    /// <summary>Mix the next frames and return the address of the interleaved stereo samples.</summary>
    [JSExport]
    public static unsafe int AudioMix(int frames)
    {
        if (_mixer == null) return 0;
        var block = MixBuffer.AsSpan(0, 2 * Math.Clamp(frames, 0, MaxMixFrames));
        _mixer.Mix(block);
        while (_mixer.TryTakeFault(out var fault))
            Console.Error.WriteLine($"Mantis audio: the {fault.Source} failed and was silenced. {fault.Error}");
        foreach (float sample in block) _peak = MathF.Max(_peak, MathF.Abs(sample));
        fixed (float* samples = MixBuffer) return (int)samples;
    }

    /// <summary>Counters, the loudest sample mixed since the last call and, when tracing, every command, as JSON for tests.</summary>
    [JSExport]
    public static string AudioStatus()
    {
        var status = new JsonObject
        {
            ["sampleRate"] = _mixer?.SampleRate, ["clipsStarted"] = _mixer?.ClipsStarted,
            ["loopsStarted"] = _mixer?.LoopsStarted, ["activeVoices"] = _mixer?.ActiveVoices,
            ["peak"] = _peak, ["commands"] = _trace?.Log.DeepClone()
        };
        _peak = 0;
        return status.ToJsonString();
    }

    // Records each command with the clip's frame count, so tests can follow loops through a replay.
    private sealed class TracingHost(SoundMixer mixer) : IAudioHost
    {
        private readonly Dictionary<int, (int Frames, float Pitch)> _slots = [];
        private readonly JsonArray _log = [];

        public JsonArray Log => _log;

        public bool Start(int slot, SoundClip clip, bool loop, VoiceMix mix, int offset)
        {
            if (!mixer.Start(slot, clip, loop, mix, offset)) return false;
            _slots[slot] = (clip.Frames, mix.Pitch);
            _log.Add((JsonNode)new JsonArray("start", clip.Frames, loop, MathF.Round(mix.Pitch, 3), clip.Rate,
                clip.Streamed || clip.Samples.Any(x => x > 0)));
            return true;
        }

        public bool Update(int slot, VoiceMix mix)
        {
            if (!mixer.Update(slot, mix)) return false;
            if (_slots.TryGetValue(slot, out var voice) && voice.Pitch != mix.Pitch)
            {
                _slots[slot] = voice with { Pitch = mix.Pitch };
                _log.Add((JsonNode)new JsonArray("pitch", voice.Frames, MathF.Round(mix.Pitch, 3)));
            }
            return true;
        }

        public void Stop(int slot)
        {
            mixer.Stop(slot);
            if (_slots.Remove(slot, out var voice)) _log.Add((JsonNode)new JsonArray("stop", voice.Frames, slot >= AudioPlayer.MaxVoices));
        }

        public void Configure(AudioMixer settings) => mixer.Configure(settings);

        public void HoldLoops()
        {
            foreach (int slot in _slots.Keys.Where(slot => slot >= AudioPlayer.MaxVoices).Order().ToArray())
            {
                _log.Add((JsonNode)new JsonArray("stop", _slots[slot].Frames, true));
                _slots.Remove(slot);
            }
        }

        public void Clear() => _slots.Clear();
    }

    [JSExport]
    public static bool Completed() => _session.Finished;

    [JSExport]
    public static bool Succeeded() => _session.Game.Succeeded;

    /// <summary>Whether the page has to hold the simulation until the picture is complete.</summary>
    [JSExport]
    public static bool Waiting() => _session.Game.Waiting;

    private static IEnumerator<float>? _loading;

    /// <summary>Run the game's next loading step. Returns the share that is done, or -1 after the last step.</summary>
    [JSExport]
    public static double LoadStep()
    {
        _session.Game.Output = new(Renderer.OutputWidth, Renderer.OutputHeight);
        _loading ??= _session.Game.Loading().GetEnumerator();
        if (_loading.MoveNext()) return Math.Clamp(_loading.Current, 0, 1);
        _loading.Dispose();
        _loading = null;
        return -1;
    }

    private static IEnumerator<Mantis.Rendering.Scene>? _looks;
    private static int _prepared;

    /// <summary>
    /// Prepare the opening and then the next scene the game says it will show. Returns the shaders left to build over
    /// all of them, or -1 after the last one. The page calls it while loading, then BuildLooks until that returns 0.
    /// </summary>
    [JSExport]
    public static int PrepareLook(bool is3D, double aspect)
    {
        _session.Game.Output = new(Renderer.OutputWidth, Renderer.OutputHeight);
        SetPicture();
        _looks ??= _session.Opening(is3D, (float)aspect).GetEnumerator();
        if (!_looks.MoveNext())
        {
            _looks.Dispose();
            _looks = null;
            return -1;
        }
        // Keep what the looks upload until play shows it, and between two visits to the same place. The next frame shows
        // the opening itself.
        if (_prepared++ > 0) Renderer.Host.UploadCacheLimit = _session.Game.KeptUploads;
        return Renderer.Host.Prepare(_looks.Current);
    }

    [JSExport]
    public static int BuildLooks() => Renderer.Host.BuildPrepared();

    private static int _cuts;

    [JSExport]
    public static void Draw(bool is3D, double aspect, double yaw, double blend)
    {
        _session.Game.Output = new(Renderer.OutputWidth, Renderer.OutputHeight);
        float at = _session.Blend((float)Math.Clamp(blend, 0, 1));
        if (_cuts != _session.Game.TimeControl.Cuts)
        {
            // An instant replay started or ended.
            _cuts = _session.Game.TimeControl.Cuts;
            Renderer.ResetHistory();
        }
        Renderer.Trace?.Blended(at);
        Renderer.Trace?.Enter(FramePhase.Scene);
        SetPicture();
        Renderer.Render(_session.Game.DrawFrame(is3D, (float)aspect, (float)yaw, at));
        if (_plays) LookAhead(is3D, (float)aspect);
#if MANTIS_ASSET_FILES
        if (Renderer.Host.LostRefinements) Downloads.Added();
#endif
    }

    // Build and upload what the game shows next while a page of its own covers the picture.
    private static bool _plays;
    private static void LookAhead(bool is3D, float aspect)
    {
        bool more = _session.Game.Ahead(is3D, aspect, out var look);
        if (look != null)
        {
            Renderer.Host.UploadCacheLimit = Math.Max(Renderer.Host.UploadCacheLimit, _session.Game.KeptUploads);
            Renderer.Host.Prepare(look);
        }
        int left = Renderer.Host.PendingPipelines;
        _session.Game.Building = left > 0 && !more ? Renderer.Host.BuildPrepared() : left;
    }

    // The picture as the player set it in the game. Until the game asks, the choice of the page stays.
    private static bool _bright, _smooth;
    private static void SetPicture()
    {
        if (_session.Game is not CommandGame player) return;
        if (player.HdrOutput != _bright) Renderer.Host.HdrOutput = (_bright = !_bright) ? Renderer.Host.HdrOutput ?? new() : null;
        if (player.SmoothEdges != _smooth) Renderer.Host.SmoothEdges = _smooth = !_smooth;
    }
}
