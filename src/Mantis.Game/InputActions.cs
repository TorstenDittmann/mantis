using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>Whether an action is pressed and released, or reads a signed amount.</summary>
public enum ActionKind { Button, Axis }

/// <summary>One action a game defines, such as "fire" or "moveForward". Names are case sensitive.</summary>
public readonly record struct ActionDefinition(string Name, ActionKind Kind = ActionKind.Button);

/// <summary>
/// One physical control assigned to an action. Controls use the names of <see cref="InputControls"/>,
/// such as <c>KeyW</c>, <c>Mouse0</c>, <c>MouseX</c>, <c>PadSouth</c> or <c>PadLeftX</c>.
/// A button binding with a nonzero <paramref name="Payload"/> also reports that value each time the control
/// goes down, for example the weapon slot of a number key. An axis binding adds the control's value
/// times <paramref name="Scale"/>, so W and S can drive one axis with +1 and -1.
/// </summary>
public readonly record struct ActionBinding(string Control, string Action, int Payload = 0, float Scale = 1);

/// <summary>A payload delivered by a button press, in the order the presses happened.</summary>
public readonly record struct ActionTrigger(int Action, int Payload);

/// <summary>
/// The physical controls a game-owned host reports. Key names are the browser's <c>KeyboardEvent.code</c>
/// values, so they stay stable across keyboard layouts and match the browser host. Mouse buttons use
/// the browser's numbering (0 left, 1 middle, 2 right, 3 back, 4 forward). <c>MouseX</c>, <c>MouseY</c>,
/// <c>WheelX</c> and <c>WheelY</c> are relative and add up between samples. Sticks report -1 to 1 with
/// up and left negative, and triggers 0 to 1.
/// </summary>
public static class InputControls
{
    public static IReadOnlyList<string> Relative { get; } = Array.AsReadOnly(["MouseX", "MouseY", "WheelX", "WheelY"]);
    public static IReadOnlyList<string> Sticks { get; } = Array.AsReadOnly(["PadLeftX", "PadLeftY", "PadRightX", "PadRightY"]);

    /// <summary>Stick values below this magnitude read as zero, unless a game sets another <see cref="ActionInput.StickDeadZone"/>.</summary>
    public const float DefaultStickDeadZone = .18f;

    /// <summary>A stick value from -1 to 1 without its dead zone, rescaled to start at zero.</summary>
    public static float WithoutDeadZone(float value, float deadZone = DefaultStickDeadZone) =>
        MathF.CopySign(Math.Clamp((MathF.Abs(value) - deadZone) / (1 - deadZone), 0, 1), value);

    /// <summary>The same with the default dead zone for player commands, which record doubles alike on the desktop and in a browser.</summary>
    public static double WithoutDeadZone(double value) => Math.CopySign(Math.Clamp((Math.Abs(value) - .18) / .82, 0, 1), value);

    public static bool IsPad(string control) => control.StartsWith("Pad", StringComparison.Ordinal);
    public static bool IsRelative(string control) => Relative.Contains(control);

    /// <summary>Whether the name looks like a control a host can report. Unknown keys are allowed for future layouts.</summary>
    public static bool IsValid(string control) =>
        control is { Length: > 0 and <= 32 } && control.All(char.IsAsciiLetterOrDigit) && char.IsAsciiLetterUpper(control[0]);
}

/// <summary>
/// An immutable set of game-defined actions and the controls bound to them. A game keeps any number of
/// actions, with payloads, instead of the fixed buttons of <see cref="PlayerCommand"/>. Change bindings
/// with <see cref="Remap"/>, <see cref="Bind"/> and <see cref="Unbind"/>, save them with
/// <see cref="ToJson"/> and restore them with <see cref="Parse"/>.
/// </summary>
public sealed class ActionMap
{
    public const int MaxActions = 256;
    public const int MaxLength = 32768;

    private readonly Dictionary<string, int> _index;

    public IReadOnlyList<ActionDefinition> Actions { get; }
    public IReadOnlyList<ActionBinding> Bindings { get; }

    public ActionMap(IEnumerable<ActionDefinition> actions, IEnumerable<ActionBinding> bindings)
    {
        var list = actions.ToArray();
        if (list.Length is 0 or > MaxActions) throw new ArgumentException($"Define 1 to {MaxActions} actions.");
        _index = new(StringComparer.Ordinal);
        for (int i = 0; i < list.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(list[i].Name) || list[i].Name.Length > 64)
                throw new ArgumentException("Action names need 1 to 64 characters.");
            if (!Enum.IsDefined(list[i].Kind)) throw new ArgumentException($"Unknown kind for action '{list[i].Name}'.");
            if (!_index.TryAdd(list[i].Name, i)) throw new ArgumentException($"Duplicate action '{list[i].Name}'.");
        }
        var bound = bindings.ToArray();
        var seen = new HashSet<(string, string)>();
        foreach (var binding in bound)
        {
            if (!InputControls.IsValid(binding.Control)) throw new ArgumentException($"Invalid control '{binding.Control}'.");
            int action = _index.TryGetValue(binding.Action ?? "", out int found) ? found
                : throw new ArgumentException($"Binding names unknown action '{binding.Action}'.");
            if (!float.IsFinite(binding.Scale)) throw new ArgumentException("Binding scales must be finite.");
            if (list[action].Kind == ActionKind.Axis && binding.Payload != 0)
                throw new ArgumentException($"Axis action '{binding.Action}' cannot carry a payload.");
            if (!seen.Add((binding.Control, binding.Action!)))
                throw new ArgumentException($"'{binding.Control}' is bound to '{binding.Action}' twice.");
        }
        Actions = Array.AsReadOnly(list);
        Bindings = Array.AsReadOnly(bound);
    }

    /// <summary>The position of an action, which <see cref="ActionFrame"/> and <see cref="ActionTrigger"/> use.</summary>
    public int IndexOf(string action) =>
        _index.TryGetValue(action, out int index) ? index : throw new ArgumentException($"Unknown action '{action}'.");

    /// <summary>The controls bound to an action.</summary>
    public IEnumerable<ActionBinding> For(string action)
    {
        IndexOf(action);
        return Bindings.Where(b => b.Action == action);
    }

    /// <summary>Add a binding.</summary>
    public ActionMap Bind(ActionBinding binding) => new(Actions, [.. Bindings, binding]);

    /// <summary>Remove every binding of a control, or only its bindings to one action.</summary>
    public ActionMap Unbind(string control, string? action = null) =>
        new(Actions, Bindings.Where(b => b.Control != control || action != null && b.Action != action));

    /// <summary>
    /// Move every binding of one control to another control of the same device. A control that is already
    /// bound is refused unless <paramref name="swap"/> exchanges the two sets of bindings.
    /// </summary>
    public ActionMap Remap(string from, string to, bool swap = false)
    {
        if (!Bindings.Any(b => b.Control == from)) throw new ArgumentException($"'{from}' has no binding.");
        if (!InputControls.IsValid(to)) throw new ArgumentException($"Invalid control '{to}'.");
        if (InputControls.IsPad(from) != InputControls.IsPad(to)) throw new ArgumentException("Choose a control on the same device.");
        if (from == to) return this;
        if (Bindings.FirstOrDefault(b => b.Control == to) is { Control: not null } other && !swap)
            throw new ArgumentException($"'{to}' already controls {other.Action}. Swap explicitly to exchange the bindings.");
        return new(Actions, Bindings.Select(b =>
            b.Control == from ? b with { Control = to } : b.Control == to ? b with { Control = from } : b));
    }

    /// <summary>The bindings as JSON. Actions come from the game, so only bindings are saved.</summary>
    public string ToJson()
    {
        var list = new JsonArray();
        foreach (var b in Bindings)
        {
            var entry = new JsonObject { ["control"] = b.Control, ["action"] = b.Action };
            if (b.Payload != 0) entry["payload"] = b.Payload;
            if (b.Scale != 1) entry["scale"] = b.Scale;
            list.Add((JsonNode)entry);
        }
        return new JsonObject { ["bindings"] = list }.ToJsonString();
    }

    /// <summary>
    /// Restore saved bindings for the actions of <paramref name="game"/>. Saved bindings that name an action
    /// the game no longer defines are refused, so a stale file falls back to the defaults as a whole.
    /// </summary>
    public static ActionMap Parse(string json, ActionMap game)
    {
        if (json.Length > MaxLength) throw new InvalidDataException("Bindings too large.");
        JsonNode? root;
        try { root = JsonNode.Parse(json); }
        catch (JsonException e) { throw new InvalidDataException("Bindings are not valid JSON.", e); }
        if (root is not JsonObject { Count: 1 } obj || obj["bindings"] is not JsonArray list)
            throw new InvalidDataException("Expected an object with a bindings list.");
        var bindings = new List<ActionBinding>();
        foreach (var item in list)
        {
            if (item is not JsonObject entry || entry.Any(p => p.Key is not ("control" or "action" or "payload" or "scale")))
                throw new InvalidDataException("Invalid binding entry.");
            string control = TraceData.Required<string>(entry["control"], "control");
            string action = TraceData.Required<string>(entry["action"], "action");
            int payload = entry["payload"] is { } p ? TraceData.Required<int>(p, "payload") : 0;
            float scale = entry["scale"] is { } s ? (float)TraceData.Required<double>(s, "scale") : 1;
            bindings.Add(new(control, action, payload, scale));
        }
        try { return new(game.Actions, bindings); }
        catch (ArgumentException e) { throw new InvalidDataException(e.Message, e); }
    }
}

internal struct ActionState
{
    public float Axis;
    public bool Held, Pressed, Released;

    // A context blocking a previous hold needs the edges and payloads after its release.
    // Count only this action's payloads because higher layers may remove other actions.
    public bool PressedAgain, ReleasedAgain;
    public int EarlierTriggers;

    public void Press()
    {
        Pressed = true;
        if (!Held && Released) PressedAgain = true;
    }

    public void Release()
    {
        Released = true;
        ReleasedAgain = PressedAgain;
    }
}

/// <summary>What the actions did over one tick. <see cref="ActionInput.Sample(ActionFrame)"/> fills it.</summary>
public sealed class ActionFrame
{
    internal ActionState[] States { get; }
    private readonly List<ActionTrigger> _triggers = [];

    public ActionFrame(int actions)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(actions);
        States = new ActionState[actions];
    }

    public int Count => States.Length;
    /// <summary>Whether any control of a button action is down at the end of the tick.</summary>
    public bool Held(int action) => States[action].Held;
    /// <summary>Whether a button action went down during the tick, even if it was released again before the sample.</summary>
    public bool Pressed(int action) => States[action].Pressed;
    /// <summary>Whether a button action went up during the tick, even if it went down again before the sample.</summary>
    public bool Released(int action) => States[action].Released;
    /// <summary>
    /// An axis action's value: absolute controls such as sticks and keys give their current value, relative
    /// controls such as the mouse give the movement since the previous sample. Button actions read 1 while held.
    /// </summary>
    public float Axis(int action) => States[action].Axis;
    /// <summary>Payloads of the presses during the tick, in order.</summary>
    public IReadOnlyList<ActionTrigger> Triggers => _triggers;

    internal void ClearTriggers() => _triggers.Clear();
    internal void Add(ActionTrigger trigger) => _triggers.Add(trigger);
}

/// <summary>
/// Turns control changes from a host into per-tick action frames. A game-owned host feeds it every
/// input event and samples it once per simulation tick, then builds its own command from the frame.
/// It never reads a clock, so the same feed gives the same frames headless and on the desktop.
/// </summary>
public sealed class ActionInput
{
    private ActionMap _map;
    private readonly Dictionary<string, float> _values = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<int>> _byControl = new(StringComparer.Ordinal);
    private List<ActionBinding>[] _byAction = [];
    private ActionState[] _states = [];
    private readonly List<ActionTrigger> _triggers = [];

    /// <summary>Stick values below this magnitude read as zero, and the rest are rescaled to start at zero.</summary>
    public float StickDeadZone { get; set; } = InputControls.DefaultStickDeadZone;
    /// <summary>Absolute controls such as triggers count as a pressed button at or above this value.</summary>
    public float ButtonThreshold { get; set; } = .5f;

    public ActionInput(ActionMap map)
    {
        _map = map;
        Rebuild();
    }

    /// <summary>The bindings in use. Replacing them releases every action, so no press survives a remap.</summary>
    public ActionMap Map
    {
        get => _map;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _map = value;
            Rebuild();
        }
    }

    private void Rebuild()
    {
        _byControl.Clear();
        _pressedControls.Clear();
        int n = _map.Actions.Count;
        _byAction = new List<ActionBinding>[n];
        for (int a = 0; a < n; a++) _byAction[a] = [];
        for (int i = 0; i < _map.Bindings.Count; i++)
        {
            var binding = _map.Bindings[i];
            var control = binding.Control;
            if (!_byControl.TryGetValue(control, out var list)) _byControl[control] = list = [];
            list.Add(i);
            // Preserve declaration order, including the order of floating point additions on an axis.
            _byAction[_map.IndexOf(binding.Action)].Add(binding);
        }
        _states = new ActionState[n];
        _values.Clear();
        _triggers.Clear();
    }

    /// <summary>
    /// Set the current value of an absolute control: 1 or 0 for keys and buttons, -1 to 1 for sticks and
    /// 0 to 1 for triggers. Returns whether the control is bound.
    /// </summary>
    public bool Set(string control, float value)
    {
        if (!float.IsFinite(value)) throw new ArgumentException("Control values must be finite.");
        if (InputControls.IsRelative(control)) throw new ArgumentException($"'{control}' is relative. Use Add.");
        if (InputControls.Sticks.Contains(control)) value = InputControls.WithoutDeadZone(value, StickDeadZone);
        _values[control] = value;
        if (!_byControl.TryGetValue(control, out var bindings)) return false;
        Update(bindings, control);
        return true;
    }

    /// <summary>Add movement to a relative control, such as mouse motion in pixels or wheel steps.</summary>
    public bool Add(string control, float delta)
    {
        if (!float.IsFinite(delta)) throw new ArgumentException("Control values must be finite.");
        if (!InputControls.IsRelative(control)) throw new ArgumentException($"'{control}' is absolute. Use Set.");
        _values[control] = _values.GetValueOrDefault(control) + delta;
        if (!_byControl.TryGetValue(control, out var bindings)) return false;
        // A wheel step bound to a button is a tap: pressed and released within the tick.
        foreach (int i in bindings)
        {
            var binding = _map.Bindings[i];
            int action = _map.IndexOf(binding.Action);
            if (_map.Actions[action].Kind != ActionKind.Button || delta * binding.Scale <= 0) continue;
            _states[action].Press();
            _states[action].Release();
            if (binding.Payload != 0) Trigger(action, binding.Payload);
        }
        return true;
    }

    /// <summary>Release every control, for example when the window loses focus.</summary>
    public void ReleaseAll()
    {
        foreach (var control in _values.Keys.ToArray())
            if (!InputControls.IsRelative(control) && _values[control] != 0) Set(control, 0);
        foreach (var control in InputControls.Relative) _values.Remove(control);
    }

    /// <summary>Release the controls of one device family, for example after a gamepad was unplugged.</summary>
    public void ReleasePads()
    {
        foreach (var control in _values.Keys.Where(InputControls.IsPad).ToArray())
            if (_values[control] != 0) Set(control, 0);
    }

    private bool Down(int action)
    {
        foreach (var binding in _byAction[action])
            if (!InputControls.IsRelative(binding.Control)
                && _values.GetValueOrDefault(binding.Control) * MathF.Sign(binding.Scale) >= ButtonThreshold)
                return true;
        return false;
    }

    private void Update(List<int> bindings, string control)
    {
        foreach (int i in bindings)
        {
            var binding = _map.Bindings[i];
            int action = _map.IndexOf(binding.Action);
            if (_map.Actions[action].Kind != ActionKind.Button) continue;
            bool controlDown = _values.GetValueOrDefault(control) * MathF.Sign(binding.Scale) >= ButtonThreshold;
            ref var state = ref _states[action];
            bool now = Down(action);
            if (now && !state.Held) state.Press();
            if (!now && state.Held) state.Release();
            state.Held = now;
            // Each control that goes down reports its payload, even while another control holds the action.
            if (!controlDown) _pressedControls.Remove((control, action));
            else if (_pressedControls.Add((control, action)) && binding.Payload != 0) Trigger(action, binding.Payload);
        }
    }

    private readonly HashSet<(string, int)> _pressedControls = [];

    private void Trigger(int action, int payload)
    {
        if (!_states[action].PressedAgain) _states[action].EarlierTriggers++;
        _triggers.Add(new(action, payload));
    }

    /// <summary>Fill <paramref name="frame"/> with the tick that just ended and start the next one.</summary>
    public void Sample(ActionFrame frame)
    {
        if (frame.Count != _map.Actions.Count) throw new ArgumentException("The frame was made for another action map.");
        frame.ClearTriggers();
        for (int a = 0; a < _map.Actions.Count; a++)
        {
            var state = _states[a];
            if (_map.Actions[a].Kind == ActionKind.Axis)
            {
                foreach (var binding in _byAction[a])
                    state.Axis += _values.GetValueOrDefault(binding.Control) * binding.Scale;
            }
            else state.Axis = state.Held ? 1 : 0;
            frame.States[a] = state;
            _states[a] = new() { Held = state.Held };
        }
        foreach (var trigger in _triggers) frame.Add(trigger);
        _triggers.Clear();
        for (int i = 0; i < InputControls.Relative.Count; i++) _values.Remove(InputControls.Relative[i]);
    }

    /// <summary>Sample into a new frame.</summary>
    public ActionFrame Sample()
    {
        var frame = new ActionFrame(_map.Actions.Count);
        Sample(frame);
        return frame;
    }
}
