using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Core;

namespace Mantis.Game;

/// <summary>Bit positions are shared by the platform input adapters. Recordings use named buttons.</summary>
[Flags]
public enum PlayerButtons
{
    None = 0, Jump = 1, Sprint = 2, Crouch = 4, Prone = 8, Aim = 16, Fire = 32,
    Interact = 64, Reload = 128, Vault = 256, Use = 512, Pause = 1024, Inventory = 2048
}

/// <summary>
/// Complete input for one tick. X is right, Y is forward, positive lean is right.
/// Look is yaw right and pitch up in radians, usually relative to the previous tick.
/// Pressed and Released can both contain a button tapped between ticks.
/// </summary>
public readonly record struct PlayerCommand(
    double MoveX = 0, double MoveY = 0, double LookX = 0, double LookY = 0, double Lean = 0,
    PlayerButtons Held = 0, PlayerButtons Pressed = 0, PlayerButtons Released = 0, bool AbsoluteLook = false)
{
    /// <summary>One committed Unicode scalar. NUL is idle, BS deletes, LF submits and ESC cancels.</summary>
    public Rune Text { get; init; }

    private static readonly string[] Names =
        ["jump", "sprint", "crouch", "prone", "aim", "fire", "interact", "reload", "vault", "use", "pause", "inventory"];

    public void Validate()
    {
        if (Text.Value != 0 && !TextInputQueue.Allowed(Text))
            throw new InvalidDataException("Unsupported text input character.");
        if (!double.IsFinite(MoveX) || !double.IsFinite(MoveY) || !double.IsFinite(Lean)
            || Math.Abs(MoveX) > 1 || Math.Abs(MoveY) > 1 || Math.Abs(Lean) > 1)
            throw new InvalidDataException("Move and lean axes must be finite values in [-1, 1].");
        if (!double.IsFinite(LookX) || !double.IsFinite(LookY))
            throw new InvalidDataException("Look angles must be finite.");
        if ((uint)(Held | Pressed | Released) >= 1u << Names.Length)
            throw new InvalidDataException("Unknown button bits in command.");
    }

    public JsonObject ToJson()
    {
        Validate();
        var data = new JsonObject();
        if (Text.Value != 0) data["text"] = Text.ToString();
        if (MoveX != 0) data["moveX"] = MoveX;
        if (MoveY != 0) data["moveY"] = MoveY;
        if (LookX != 0) data["lookX"] = LookX;
        if (LookY != 0) data["lookY"] = LookY;
        if (Lean != 0) data["lean"] = Lean;
        if (AbsoluteLook) data["absoluteLook"] = true;
        if (Held != 0) data["held"] = Buttons(Held);
        if (Pressed != 0) data["pressed"] = Buttons(Pressed);
        if (Released != 0) data["released"] = Buttons(Released);
        return data;
    }

    private static JsonArray Buttons(PlayerButtons bits)
    {
        var result = new JsonArray();
        for (int i = 0; i < Names.Length; i++)
            if (((int)bits & 1 << i) != 0) result.Add((JsonNode)Names[i]);
        return result;
    }

    /// <summary>Parse a replay input object. Omitted fields are neutral, never carried forward.</summary>
    public static PlayerCommand Parse(JsonNode? node)
    {
        if (node is not JsonObject input) throw new InvalidDataException("Expected a command object.");
        foreach (var pair in input)
            if (pair.Key is not ("moveX" or "moveY" or "lookX" or "lookY" or "lean" or "held" or
                "pressed" or "released" or "absoluteLook" or "text"))
                throw new InvalidDataException($"Unknown command field '{pair.Key}'.");
        double Axis(string key)
        {
            if (!input.TryGetPropertyValue(key, out var value)) return 0;
            // Parsed JSON numbers and typed JsonValues created directly in C# have different backing types.
            if (value is JsonValue scalar)
            {
                if (scalar.TryGetValue<double>(out var d)) return d;
                if (scalar.TryGetValue<int>(out var n)) return n;
                if (scalar.TryGetValue<float>(out var f)) return f;
                if (scalar.TryGetValue<long>(out var l)) return l;
                if (scalar.TryGetValue<decimal>(out var m)) return (double)m;
            }
            throw new InvalidDataException($"Invalid command axis '{key}'.");
        }
        PlayerButtons Flags(string key)
        {
            if (!input.TryGetPropertyValue(key, out var value)) return 0;
            if (value is not JsonArray list || list.Count > Names.Length)
                throw new InvalidDataException($"Expected a list of buttons for '{key}'.");
            int bits = 0;
            foreach (var item in list)
            {
                string name = TraceData.Required<string>(item, key);
                int i = Array.IndexOf(Names, name);
                if (i < 0 || (bits & 1 << i) != 0)
                    throw new InvalidDataException($"Unknown or duplicate button '{name}' in '{key}'.");
                bits |= 1 << i;
            }
            return (PlayerButtons)bits;
        }
        Rune text = default;
        if (input.TryGetPropertyValue("text", out var character) &&
            (character is not JsonValue letter || !letter.TryGetValue<string>(out string? s) ||
                string.IsNullOrEmpty(s) || !Rune.TryGetRuneAt(s, 0, out text) || text.Value == 0 ||
                s.Length != text.Utf16SequenceLength))
            throw new InvalidDataException("Expected one text input character.");
        var command = new PlayerCommand(Axis("moveX"), Axis("moveY"), Axis("lookX"), Axis("lookY"),
            Axis("lean"), Flags("held"), Flags("pressed"), Flags("released"),
            input.TryGetPropertyValue("absoluteLook", out var mode) && TraceData.Required<bool>(mode, "absoluteLook")) { Text = text };
        command.Validate();
        return command;
    }
}

/// <summary>Project game with simultaneous, continuous controls and explicit per-tick button edges.</summary>
public abstract class CommandGame(int eventCapacity = 32) : Game(eventCapacity)
{
    /// <summary>Opt into single-line text input while editing. The live hosts suspend gameplay shortcuts.</summary>
    public virtual bool WantsTextInput => false;
    /// <summary>
    /// Give Escape to the game as <see cref="PlayerButtons.Pause"/> instead of closing the desktop window, and pause when
    /// the browser releases the pointer. The game then needs its own way out: the window closes once it is complete.
    /// </summary>
    public virtual bool EscapePauses => false;
    /// <summary>
    /// Whether the player wants the game to fill the screen, for example from a settings menu. The desktop host follows
    /// it between frames. A browser fills the screen only through its own page.
    /// </summary>
    public virtual bool Fullscreen => false;
    /// <summary>
    /// Whether the player wants highlights brighter than white on a screen that shows HDR. The desktop and browser hosts follow each
    /// change between frames, and before the first one what the window or the page was opened with stays. See docs/hdr.md.
    /// </summary>
    public virtual bool HdrOutput => false;
    /// <summary>
    /// Whether the player wants the edges in the finished picture smoothed with one small pass. The same hosts follow each change
    /// as with <see cref="HdrOutput"/>. A scene with temporal anti-aliasing skips it. See docs/edge-smoothing.md.
    /// </summary>
    public virtual bool SmoothEdges => false;
    /// <summary>
    /// Whether <see cref="PlayerButtons.Pause"/> would stop play now. A phone then presses it when the player leaves the
    /// app, so they come back to the menu. Return false while the menu is already open.
    /// </summary>
    public virtual bool CanPause => false;
    /// <summary>
    /// The buttons a touch screen shows, the most used one first. The stick, looking around and pausing are there without them.
    /// Return the list of what works now to change them during play, such as another set in a vehicle.
    /// </summary>
    public virtual IReadOnlyList<TouchButton> TouchButtons => TouchButton.Default;
    /// <summary>
    /// Hit-test a primary press on a free-pointer browser canvas. Coordinates run from zero to one
    /// from the top left. Return a logical action such as "Left" or "Jump", or null for normal
    /// mouse and touch input. The host records the action in the next command. Do not change game state here.
    /// </summary>
    public virtual string? PointerAction(float x, float y) => null;
    /// <summary>Update browser hover feedback only. Never use the pointer position for simulation or command playback.</summary>
    public virtual void PointerHover(float x, float y) { }
    /// <summary>
    /// Whether the player's last input came from a controller, so that hints can show its buttons. The live hosts set it.
    /// It isn't part of a recording, so use it only for what is drawn, never for what happens.
    /// </summary>
    public bool OnController { get; set; }
    /// <summary>Project defaults for live controls. Replay inputs are already logical commands.</summary>
    public virtual CommandBindings Bindings => CommandBindings.Default;
    /// <summary>Stable ID for per-player binding preferences. Override when games share a title.</summary>
    public virtual string BindingId => Title;
    public abstract Replay<PlayerCommand> CommandReplay { get; }
    protected abstract void OnCommand(PlayerCommand command);

    // Keep the six-action game contract intact for existing projects. Reuse its tick and event
    // lifecycle, including idle Step(), without quantizing a command into a single legacy action.
    public sealed override Replay<GameInput> Replay { get; } = new([]);

    public bool StepCommand(PlayerCommand command)
    {
        command.Validate();
        return StepValidated(command);
    }

    // Unoptimized so that OnCommand keeps its line in crash reports, as in Simulation.Step.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    internal bool StepValidated(PlayerCommand command)
    {
        if (!BeginTick()) return false;
        OnCommand(command);
        return true;
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    protected sealed override void OnTick(GameInput input)
    {
        if (input != GameInput.None) throw new InvalidOperationException("Use StepCommand with a command game.");
        OnCommand(default);
    }
}
