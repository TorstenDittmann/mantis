using Mantis.Core;

namespace Mantis.Game;

/// <summary>
/// Hands the devices of one computer to the players of a <see cref="PartyGame"/> and turns their input into a command
/// for everyone. The desktop and browser hosts share it, so both seat players by the same rules. Controls have the
/// names of <see cref="CommandBindings"/>, plus the sticks PadLeftX, PadLeftY, PadRightX and PadRightY.
/// <para>
/// The first device someone uses belongs to the first player. After that a free controller joins with its Jump or Pause
/// button, and so does a free part of the keyboard. When a controller disconnects, its player is away until they press a
/// button on any free device. Nobody else notices.
/// </para>
/// </summary>
public sealed class PartyControls
{
    /// <summary>The keyboard and mouse. Several players can share it when their bindings use different keys.</summary>
    public const int Keyboard = 0;
    /// <summary>Touch buttons, whose controls are action names such as Forward or Jump.</summary>
    public const int Touch = -1;
    private const int None = int.MinValue;

    // Platform events arrive between ticks. Each physical control stays down on its own, so releasing Ctrl while C is
    // held doesn't release crouch.
    private sealed class Seat(CommandBindings bindings)
    {
        public CommandBindings Bindings = bindings;
        public int Device = None, Last = None;
        public bool Joining, Joined;
        public readonly HashSet<string> Down = [];
        private PlayerButtons _held, _pressed, _released;
        public double MouseX, MouseY, LeftX, LeftY, RightX, RightY;

        public void Merge()
        {
            PlayerButtons next = 0;
            foreach (string control in Down)
                if (Enum.TryParse<PlayerButtons>(Action(control), out var button)) next |= button;
            _pressed |= next & ~_held;
            _released |= _held & ~next;
            _held = next;
        }

        public string? Action(string control) =>
            control == "Escape" ? "Pause" : Device == Touch ? control
                : Bindings.Map.GetValueOrDefault(control) ?? (Confirms(control) ? "Jump" : null);

        public void Release(bool forget)
        {
            Down.Clear();
            MouseX = MouseY = LeftX = LeftY = RightX = RightY = 0;
            Merge();
            _pressed = 0;
            if (forget) _released = 0;
        }

        public void Tilt(string control, double value)
        {
            switch (control)
            {
                case "PadLeftX": LeftX = value; break;
                case "PadLeftY": LeftY = value; break;
                case "PadRightX": RightX = value; break;
                default: RightY = value; break;
            }
        }

        private int Axis(string action)
        {
            foreach (string control in Down)
                if (Action(control) == action) return 1;
            return 0;
        }

        public PlayerCommand Take()
        {
            var command = new PlayerCommand(
                Math.Clamp(Axis("Right") - Axis("Left") + LeftX, -1, 1),
                Math.Clamp(Axis("Forward") - Axis("Backward") - LeftY, -1, 1),
                .002 * MouseX + .05 * RightX, -.002 * MouseY - .05 * RightY,
                Axis("LeanRight") - Axis("LeanLeft"), _held, _pressed, _released);
            // Continuous input survives all catch-up ticks. Motion and edges don't.
            MouseX = MouseY = 0;
            _pressed = _released = 0;
            return command;
        }
    }

    private readonly Seat[] _seats;
    // Where each controller's sticks are. Someone can hold one while they press the button that seats them.
    private readonly Dictionary<(int Device, string Control), double> _sticks = [];
    // Someone sat down before any device was used, so the first one is theirs.
    private bool _open = true;

    /// <summary>Text that players type while the game asks for it. It goes to the first player.</summary>
    public TextInputQueue Text { get; } = new();

    public PartyControls(PartyGame game, IReadOnlyList<CommandBindings>? bindings = null)
    {
        _seats = [.. Enumerable.Range(0, game.MaxPlayers).Select(i => new Seat(bindings?[i] ?? game.BindingsFor(i)))];
    }

    // Enter confirms a menu, as Space does.
    private static bool Confirms(string control) => control is "Enter" or "NumpadEnter";

    /// <summary>Change one player's bindings during play.</summary>
    public void Bind(int player, CommandBindings bindings)
    {
        _seats[player].Release(false);
        _seats[player].Bindings = bindings;
    }

    /// <summary>The device a player uses: <see cref="Keyboard"/>, <see cref="Touch"/>, a controller or null.</summary>
    public int? DeviceOf(int player) => _seats[player].Device is var device && device == None ? null : device;

    private bool Used(int device) => Array.Exists(_seats, seat => seat.Device == device);

    /// <summary>
    /// Whether a control does something for a player or could seat one, so a page keeps the browser from also acting on it.
    /// </summary>
    public bool Knows(string control) =>
        Array.Exists(_seats, seat => seat.Bindings.Map.ContainsKey(control)) || Confirms(control);

    /// <summary>
    /// A control changed: 0 to 1 for a button or key, and -1 to 1 for a stick. Returns whether someone meant it, which
    /// takes over a replay. Releases and stick drift don't.
    /// </summary>
    public bool Set(PartyGame game, int device, string control, double value)
    {
        bool stick = control is "PadLeftX" or "PadLeftY" or "PadRightX" or "PadRightY";
        if (stick) value = InputControls.WithoutDeadZone(value);
        if (stick) _sticks[(device, control)] = value;
        bool down = stick ? value != 0 : value >= .5;
        if (control == "Escape")
        {
            // Whoever is at the keyboard asks for the menu, or else the first player.
            var seat = Owner(Keyboard, control) ?? Array.Find(_seats, seat => seat.Device != None) ?? _seats[0];
            if (down ? !seat.Down.Add(control) : !seat.Down.Remove(control)) return false;
            seat.Merge();
            return down;
        }
        if (down && !Taken(device, control) && Claim(game, device, control, stick) is { } joined) return joined;
        bool meant = false;
        foreach (var seat in _seats)
        {
            if (seat.Device != device) continue;
            if (stick)
            {
                seat.Tilt(control, value);
                meant |= down;
                continue;
            }
            if (!down)
            {
                if (seat.Down.Remove(control)) seat.Merge();
                continue;
            }
            // On a shared keyboard, Enter reaches the first player there unless it is someone's own.
            if (seat.Action(control) == null || seat != Owner(device, control)) continue;
            if (!seat.Down.Add(control)) continue;
            seat.Merge();
            meant = true;
        }
        return meant;
    }

    private Seat? Owner(int device, string control)
    {
        Seat? first = null;
        foreach (var seat in _seats)
        {
            if (seat.Device != device) continue;
            if (device == Touch || seat.Bindings.Map.ContainsKey(control)) return seat;
            first ??= seat;
        }
        return first;
    }

    // Whether a player already uses the control. A controller has one player. Each player at a keyboard has their keys.
    private bool Taken(int device, string control)
    {
        foreach (var seat in _seats)
            if (seat.Device == device && (device != Keyboard || seat.Bindings.Map.ContainsKey(control))) return true;
        return false;
    }

    // Null hands the control on as input. True seated someone with it.
    private bool? Claim(PartyGame game, int device, string control, bool stick)
    {
        bool Bound(Seat seat) => device == Touch || stick || seat.Bindings.Map.ContainsKey(control)
            || device == Keyboard && !Used(Keyboard) && Confirms(control);
        if (_open)
        {
            for (int i = 0; i < _seats.Length; i++)
            {
                if (game.Seats[i] != SeatState.Playing || !Bound(_seats[i])) continue;
                Sit(_seats[i], device);
                _open = false;
                return null;
            }
            return null;
        }
        // Someone comes back: to their own seat with their old device, or to the first one that waits.
        Seat? waiting = null;
        for (int i = 0; i < _seats.Length; i++)
        {
            var seat = _seats[i];
            if (seat.Device != None || game.Seats[i] == SeatState.Empty || !Bound(seat)) continue;
            if (waiting == null || seat.Last == device && waiting.Last != device) waiting = seat;
        }
        if (waiting != null)
        {
            // A stick rests near its center, so only a button or key says that someone is back.
            if (stick) return null;
            Sit(waiting, device);
            return true;
        }
        if (stick || !game.CanJoin) return null;
        for (int i = 0; i < _seats.Length; i++)
        {
            var seat = _seats[i];
            if (seat.Device != None || game.Seats[i] != SeatState.Empty) continue;
            string? action = device == Touch || !Bound(seat) ? control
                : seat.Bindings.Map.GetValueOrDefault(control) ?? "Jump";
            if (action is not ("Jump" or "Pause")) continue;
            Sit(seat, device);
            seat.Joining = true;
            return true;
        }
        return null;
    }

    private void Sit(Seat seat, int device)
    {
        seat.Release(true);
        seat.Device = seat.Last = device;
        foreach (var ((from, control), value) in _sticks)
            if (from == device) seat.Tilt(control, value);
    }

    /// <summary>Relative mouse motion in pixels, for the first player at the keyboard, or a finger's for the one at <see cref="Touch"/>.</summary>
    public bool Move(PartyGame game, double x, double y, int device = Keyboard)
    {
        if (x == 0 && y == 0) return false;
        if (_open && !Used(device))
            for (int i = 0; i < _seats.Length && _open; i++)
                if (game.Seats[i] == SeatState.Playing)
                {
                    Sit(_seats[i], device);
                    _open = false;
                }
        if (Array.Find(_seats, seat => seat.Device == device) is not { } seat) return false;
        seat.MouseX += x;
        seat.MouseY += y;
        return true;
    }

    /// <summary>A controller is gone. Its player is away from the next tick on.</summary>
    public void Disconnect(int device)
    {
        foreach (var key in _sticks.Keys.Where(key => key.Device == device).ToArray()) _sticks.Remove(key);
        foreach (var seat in _seats)
            if (seat.Device == device) Free(seat);
    }

    private static void Free(Seat seat)
    {
        seat.Release(true);
        seat.Device = None;
        seat.Joining = false;
    }

    /// <summary>Let go of every control, for example when the window loses focus. Everyone keeps their seat.</summary>
    public void Release()
    {
        foreach (var seat in _seats) seat.Release(false);
    }

    /// <summary>The game starts over or play follows another tick. Players keep their devices and sit down again.</summary>
    public void Restart()
    {
        Text.Clear();
        foreach (var seat in _seats)
        {
            seat.Release(true);
            seat.Joining = seat.Device != None;
        }
    }

    /// <summary>
    /// Everyone's input for the next tick, with the seats as the devices have them. While editing, players type instead.
    /// </summary>
    public PartyCommand Take(PartyGame game, bool editing = false)
    {
        var seats = game.Seats;
        var command = new PartyCommand();
        // While time goes back or shows a replay, the seats on screen are those of another moment. Nobody joins or leaves
        // until play goes on, and then everyone with a device sits down again.
        bool playing = game.TimeControl.Mode == TimeMode.Play;
        for (int i = 0; i < _seats.Length; i++)
        {
            var seat = _seats[i];
            if (!playing)
            {
                if (seat.Joined || game.TimeControl.Mode == TimeMode.Rewind) seat.Joining |= seat.Device != None;
                if (!editing) command = command.With(i, seat.Take());
                continue;
            }
            // The game freed the seat, for example because its player chose to leave.
            if (seat.Device != None && seats[i] == SeatState.Empty && !seat.Joining) Free(seat);
            // A tick that turns time instead of playing seats nobody.
            seat.Joined = seat.Joining;
            seat.Joining = false;
            if (seat.Device != None) seats = seats.With(i, SeatState.Playing);
            else if (seats[i] == SeatState.Playing && !_open) seats = seats.With(i, SeatState.Away);
            if (!editing) command = command.With(i, seat.Take());
        }
        if (editing) command = command with { One = new() { Text = Text.Take() } };
        return playing ? command with { Seats = seats } : command;
    }
}
