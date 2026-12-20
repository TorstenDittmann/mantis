using System.Runtime.InteropServices.JavaScript;
using Mantis.Game;
using System.Text.Json.Nodes;
using MantisProject;

[assembly: System.Runtime.Versioning.SupportedOSPlatform("browser")]

namespace Mantis.Web;

internal static partial class Program
{
    private static readonly WebRenderer Renderer = new();
    private static GameSession _session = null!;

    public static void Main() { }

    [JSImport("read", "profiles")]
    private static partial string? ReadProfile(string key);

    [JSImport("write", "profiles")]
    private static partial void WriteProfile(string key, string value);

    // Exports with asset packs serve core.mpak from assets/. Fetch it before the game loads its assets.
    // Group packs download when the game calls LoadGroup. Embedded exports have no pack and keep their resources.
    [JSExport]
    public static async Task<bool> MountAssetPacks(string folder)
    {
#if MANTIS_ASSET_PACKS
        return await AssetPacks.MountAsync(new Uri(folder));
#else
        // Embedded exports never request a pack, so their sites have no missing files.
        return await Task.FromResult(false);
#endif
    }

    [JSExport]
    public static int ConfigureLive(int seed)
    {
        Mantis.Game.Game game = new ProjectGame();
        if (!game.Cinematic && game is IProfileGame player)
            player.Profile.OpenBrowser(ReadProfile, WriteProfile);
        _session = new GameSession(game, seed);
        return _session.LastTick;
    }

    [JSExport]
    public static void CloseProfile()
    {
        if (_session.Game is IProfileGame player) player.Profile.Close();
    }

    [JSExport]
    public static int Configure(int seed, string trace)
    {
        var game = new ProjectGame();
        _session = trace.Length == 0 ? new GameSession(game, seed) : GameSession.Verify(game, trace);
        return _session.LastTick;
    }

    [JSExport]
    public static int Seed() => _session.Game.Seed;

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
    public static string CommandOptions()
    {
        var game = (CommandGame)_session.Game;
        var buttons = new JsonObject();
        foreach (var button in Enum.GetValues<PlayerButtons>()) buttons[button.ToString()] = (int)button;
        var choices = new JsonArray();
        foreach (string code in CommandBindings.Codes) choices.Add((JsonNode)code);
        return new JsonObject
        {
            ["storage"] = CommandBindings.StorageKey(game.BindingId),
            ["defaults"] = game.Bindings.ToJson(),
            ["buttons"] = buttons,
            ["choices"] = choices
        }.ToJsonString();
    }

    [JSExport]
    public static string ChangeBindings(string current, string from, string to, bool swap)
    {
        var bindings = CommandBindings.Parse(current);
        return (from.Length == 0 ? bindings : bindings.Remap(from, to, swap)).ToJson();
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
        for (int i = 0; i < ticks; i++)
        {
            _session.Step();
            if (_session.Game.IsComplete)
            {
                _session.Seek(0);
                Renderer.ResetHistory();
            }
        }
        return _session.Game.Tick;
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

    private static readonly TextInputQueue Text = new();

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
        for (int i = 0; i < ticks; i++)
        {
            if (!_session.Step(action < 0 ? null : (GameInput)action))
                break;
            PlayEvents();
            if (action > 0)
                action = (int)GameInput.None;
        }
        return _session.Game.Tick;
    }

    [JSExport]
    public static int AdvanceCommands(int ticks, double x, double y, double lean,
        double mouseX, double mouseY, double stickX, double stickY, int held, int pressed, int released)
    {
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
            var command = WantsTextInput() ? new PlayerCommand { Text = Text.Take() } : i == 0 ? first : continuous;
            if (!_session.StepCommand(command)) break;
            if (command.Text.Value != 0 && !WantsTextInput()) Text.Clear();
            PlayEvents();
        }
        return _session.Game.Tick;
    }

    private static readonly AudioPlayer Effects = new(StartVoice, UpdateVoice, StopVoice);
    private static void PlayEvents()
    {
        var game = _session.Game;
        Effects.Advance(game);
        foreach (var item in game.Events)
            if (game.RumbleFor(item) is { } rumble)
                Rumble(rumble.Strong, rumble.Weak, rumble.Milliseconds);
    }

    [JSImport("rumble", "gamepad")]
    private static partial void Rumble(float strong, float weak, int milliseconds);

    private static unsafe bool StartVoice(int slot, float[] data, bool loop, VoiceMix mix, int offset)
    {
        fixed (float* samples = data)
            return Play(slot, (int)samples, data.Length, SoundClip.SampleRate, loop, mix.Left, mix.Right, mix.Pitch, offset);
    }

    private static bool UpdateVoice(int slot, VoiceMix mix) => Update(slot, mix.Left, mix.Right, mix.Pitch);

    [JSImport("play", "audio")]
    private static partial bool Play(int slot, int data, int length, int rate, bool loop, float left, float right,
        float pitch, int offset);

    [JSImport("update", "audio")]
    private static partial bool Update(int slot, float left, float right, float pitch);

    [JSImport("stop", "audio")]
    private static partial void StopVoice(int slot);

    [JSExport]
    public static bool Completed() => _session.Game.IsComplete;

    [JSExport]
    public static bool Succeeded() => _session.Game.Succeeded;

    [JSExport]
    public static bool Interpolates() => _session.Game.Interpolates;

    [JSExport]
    public static void Draw(bool is3D, double aspect, double yaw, double blend)
    {
        _session.Game.Output = new(Renderer.OutputWidth, Renderer.OutputHeight);
        Renderer.Render(_session.Game.Draw(is3D, (float)aspect, (float)yaw, (float)Math.Clamp(blend, 0, 1)));
    }
}
