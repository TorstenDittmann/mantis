using Mantis.Game;

namespace Mantis.Native;

/// <summary>Turns what <see cref="NativeHost.PollInputs(bool, bool)"/> reports into commands for a session. The desktop and phone hosts share it.</summary>
public interface ILiveControls
{
    void Reset();
    /// <summary>Whether someone meant the input, which takes over a replay.</summary>
    bool Handle(NativeInput input);
    bool Step(GameSession session, bool editing);
}

/// <summary>Several players at one screen. The engine seats them, so a browser follows the same rules.</summary>
public sealed class PartyLive(GameSession session, PartyControls controls) : ILiveControls
{
    // A reload during play replaces the game.
    private PartyGame Game => (PartyGame)session.Game;

    public void Reset() => controls.Restart();

    public uint? PadOf(int player) => controls.DeviceOf(player) is > 0 and var pad ? (uint)pad : null;

    public bool Handle(NativeInput input)
    {
        switch (input.Name)
        {
            case "text": controls.Text.Append(input.Text!); return true;
            case "text.backspace": controls.Text.Backspace(); return true;
            case "text.submit": controls.Text.Submit(); return true;
            case "text.cancel": controls.Text.Cancel(); return true;
            case "blur": controls.Release(); return false;
            case "disconnected": controls.Disconnect((int)input.Pad); return false;
            case "motion": return controls.Move(Game, input.Value, input.Y);
            case "touch.motion": return controls.Move(Game, input.Value, input.Y, PartyControls.Touch);
        }
        if (input.Name.StartsWith("touch.", StringComparison.Ordinal))
            return controls.Set(Game, PartyControls.Touch, input.Name[6..], input.Value);
        return input.Code is { } code &&
            controls.Set(Game, input.Pad == 0 ? PartyControls.Keyboard : (int)input.Pad, code, input.Value);
    }

    public bool Step(GameSession session, bool editing) => session.StepParty(controls.Take(Game, editing));
}

/// <summary>
/// One player. Events can arrive between simulation ticks. Each physical source stays down independently, so releasing
/// Ctrl while C is held doesn't release crouch.
/// </summary>
public sealed class LiveControls : ILiveControls
{
    private readonly HashSet<string> _down = [];
    private readonly TextInputQueue _text = new();
    private PlayerButtons _held, _pressed, _released;
    private double _mouseX, _mouseY, _leftX, _leftY, _rightX, _rightY, _touchX, _touchY;
    private double _leftPressure, _rightPressure;
    private readonly string? _leftAxis, _rightAxis;

    private bool _onController;

    private readonly Dictionary<string, (string Action, PlayerButtons Button)> _controls;
    private readonly HashSet<string> _directions = [];

    public LiveControls(CommandBindings bindings, bool escapePauses = false)
    {
        _controls = bindings.Map.ToDictionary(entry => KeyName(entry.Key), entry =>
            (entry.Value, Enum.TryParse<PlayerButtons>(entry.Value, out var button) ? button : PlayerButtons.None));
        // A trigger assigned to a directional axis can report its travel.
        // Button assignments keep their existing threshold and edge semantics.
        string? Direction(string key) => _controls.TryGetValue(key, out var control) && control.Button == 0 ? control.Action : null;
        _leftAxis = Direction("pad.LeftTrigger");
        _rightAxis = Direction("pad.RightTrigger");
        if (escapePauses) _controls["escape"] = ("Pause", PlayerButtons.Pause);
        // Enter confirms a menu, as Space does.
        _controls.TryAdd("return", ("Jump", PlayerButtons.Jump));
        _controls.TryAdd("kpenter", ("Jump", PlayerButtons.Jump));
        foreach (var button in Enum.GetValues<PlayerButtons>())
            if (button != 0) _controls["touch." + button] = (button.ToString(), button);
    }

    // Platform key names and browser physical key names describe the same positions.
    private static string KeyName(string code) => code switch
    {
        "ShiftLeft" => "lshift", "ShiftRight" => "rshift",
        "ControlLeft" => "lctrl", "ControlRight" => "rctrl",
        "Mouse0" => "mouse.left", "Mouse2" => "mouse.right",
        "Enter" => "return", "Quote" => "apostrophe", "BracketLeft" => "leftbracket", "BracketRight" => "rightbracket",
        "Equal" => "equals", _ when code.StartsWith("Numpad", StringComparison.Ordinal) => "kp" + code[6..].ToLowerInvariant(),
        _ when code.StartsWith("Key", StringComparison.Ordinal) => code[3..].ToLowerInvariant(),
        _ when code.StartsWith("Arrow", StringComparison.Ordinal) => code[5..].ToLowerInvariant(),
        _ when CommandBindings.IsPad(code) => "pad." + code[3..],
        _ => code.ToLowerInvariant()
    };

    public void Reset()
    {
        _down.Clear();
        _text.Clear();
        _directions.Clear();
        _held = _pressed = _released = 0;
        _mouseX = _mouseY = _leftX = _leftY = _rightX = _rightY = _touchX = _touchY = 0;
        _leftPressure = _rightPressure = 0;
    }

    // Only intentional input takes over a replay. Releases, focus changes,
    // device removal and stick drift inside the dead zone don't interrupt it.
    public bool Handle(NativeInput input)
    {
        string key = input.Name;
        double value = input.Value;
        if (key.StartsWith("pad.", StringComparison.Ordinal))
            _onController |= key is "pad.LeftX" or "pad.LeftY" or "pad.RightX" or "pad.RightY" ? Stick(value) != 0 : value >= .5;
        else if (value != 0 && key is not ("blur" or "disconnected")) _onController = false;
        switch (key)
        {
            case "text": _text.Append(input.Text!); return true;
            case "text.backspace": _text.Backspace(); return true;
            case "text.submit": _text.Submit(); return true;
            case "text.cancel": _text.Cancel(); return true;
            case "blur":
                var released = _released | _held;
                Reset();
                _released = released;
                return false;
            case "disconnected":
                _down.RemoveWhere(k => k.StartsWith("pad.", StringComparison.Ordinal));
                _leftX = _leftY = _rightX = _rightY = 0;
                _leftPressure = _rightPressure = 0;
                ButtonsChanged();
                return false;
            // The thumb on a phone's screen has its own dead zone.
            case "touch.PadLeftX": return (_touchX = value) != 0;
            case "touch.PadLeftY": return (_touchY = value) != 0;
            case "motion" or "touch.motion":
                _mouseX += value;
                _mouseY += input.Y;
                return value != 0 || input.Y != 0;
            case "pad.LeftX": return (_leftX = Stick(value)) != 0;
            case "pad.LeftY": return (_leftY = Stick(value)) != 0;
            case "pad.RightX": return (_rightX = Stick(value)) != 0;
            case "pad.RightY": return (_rightY = Stick(value)) != 0;
            case "pad.LeftTrigger" when _leftAxis != null:
                _leftPressure = Math.Clamp((value - .05) / .95, 0, 1);
                if (_leftPressure > 0) _onController = true;
                return _leftPressure > 0;
            case "pad.RightTrigger" when _rightAxis != null:
                _rightPressure = Math.Clamp((value - .05) / .95, 0, 1);
                if (_rightPressure > 0) _onController = true;
                return _rightPressure > 0;
        }
        if (!_controls.ContainsKey(key)) return false;
        bool down = value >= .5;
        if (down ? !_down.Add(key) : !_down.Remove(key)) return false;
        ButtonsChanged();
        return down;
    }

    private static double Stick(double value) => InputControls.WithoutDeadZone(value);

    private void ButtonsChanged()
    {
        PlayerButtons next = 0;
        _directions.Clear();
        foreach (string key in _down)
        {
            var (action, button) = _controls[key];
            if (button == 0) _directions.Add(action);
            else next |= button;
        }
        _pressed |= next & ~_held;
        _released |= _held & ~next;
        _held = next;
    }

    private double Axis(string action) => _directions.Contains(action) ? 1
        : Math.Max(action == _leftAxis ? _leftPressure : 0, action == _rightAxis ? _rightPressure : 0);

    public bool Step(GameSession session, bool editing)
    {
        if (session.Game is CommandGame game) game.OnController = _onController;
        return session.StepCommand(Consume(editing));
    }

    private PlayerCommand Consume(bool editing)
    {
        if (editing) return new() { Text = _text.Take() };
        var command = new PlayerCommand(
            Math.Clamp(Axis("Right") - Axis("Left") + _leftX + _touchX, -1, 1),
            Math.Clamp(Axis("Forward") - Axis("Backward") - _leftY - _touchY, -1, 1),
            .002 * _mouseX + .05 * _rightX, -.002 * _mouseY - .05 * _rightY,
            Axis("LeanRight") - Axis("LeanLeft"),
            _held, _pressed, _released);
        // Continuous input survives all catch-up ticks. Motion and edges don't.
        _mouseX = _mouseY = 0;
        _pressed = _released = 0;
        return command;
    }
}
