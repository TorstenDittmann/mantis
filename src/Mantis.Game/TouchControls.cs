using System.Numerics;
using Mantis.Rendering;

namespace Mantis.Game;

/// <summary>A button on a touch screen, in the phone apps and in the browser. The action is a name of <see cref="PlayerButtons"/>, and the label is what it shows.</summary>
public readonly record struct TouchButton(string Action, string Label)
{
    public TouchButton(PlayerButtons button) : this(button.ToString(), button.ToString()) { }

    /// <summary>What a game shows that does not choose. The first one is the largest, under the thumb.</summary>
    public static IReadOnlyList<TouchButton> Default { get; } =
        [new(PlayerButtons.Jump), new(PlayerButtons.Fire), new(PlayerButtons.Aim), new(PlayerButtons.Interact)];
}

/// <summary>
/// The controls a phone draws over a game, and the fingers on them. A <see cref="CommandGame"/> gets a stick that
/// appears under the left thumb, its <see cref="CommandGame.TouchButtons"/> on the right and the rest of the screen to
/// look around. A simple game gets four arrows and its action. A film turns and zooms with one and two fingers. The
/// host reports fingers and takes the inputs that come of them. Nothing here reaches the simulation by itself.
/// </summary>
public sealed class TouchControls
{
    private enum Use { Stick, Look, Button, Film, None }

    private sealed class Finger
    {
        public Use Use;
        public Vector2 Start, At;
        public string? Button;
    }

    // Center and radius in the system's own units, which have about the same size on every screen: 160 to an inch.
    private readonly record struct Control(string Name, string Label, Vector2 Center, float Radius);

    private const float StickRadius = 52, DeadZone = .12f, SprintAt = 1.7f;
    // Mouse pixels for each unit of a finger's way, so that half the width of a phone turns about a third of a circle.
    private const float LookSpeed = 3;
    private const double DoubleTap = .35;

    private readonly Game _game;
    private readonly Dictionary<long, Finger> _fingers = [];
    private readonly Queue<(string Name, double X, double Y)> _inputs = new();
    private readonly List<Control> _controls = [];
    private readonly Hud _hud = new();
    private Vector2 _size = new(800, 400), _least, _most = new(800, 400);
    private IReadOnlyList<TouchButton>? _buttons;
    private bool _finished;
    private double _lastTap = double.NegativeInfinity;

    public TouchControls(Game game)
    {
        _game = game;
        Place();
    }

    /// <summary>Whether the controls show. A host hides them while someone plays with a controller or keys.</summary>
    public bool Visible { get; set; } = true;

    /// <summary>Whether the game is over, which offers to play again.</summary>
    public bool Finished
    {
        get => _finished;
        set
        {
            if (_finished == value) return;
            _finished = value;
            Place();
        }
    }

    private bool Commands => _game is CommandGame && !_game.Cinematic;

    /// <summary>
    /// Fit the controls to a screen, in units of 1/160 inch such as Android's dp and iOS points. The insets are what a
    /// notch or a system bar covers.
    /// </summary>
    public void Arrange(float width, float height, float left = 0, float top = 0, float right = 0, float bottom = 0)
    {
        if (!(width > 0 && height > 0 && float.IsFinite(width) && float.IsFinite(height)))
            throw new ArgumentOutOfRangeException(nameof(width));
        var (size, least, most) = (new Vector2(width, height), new Vector2(left, top), new Vector2(width - right, height - bottom));
        if (size == _size && least == _least && most == _most)
        {
            // The game can change its buttons at any time. A finger keeps the one it holds.
            if (!ReferenceEquals(_buttons, (_game as CommandGame)?.TouchButtons)) Place();
            return;
        }
        (_size, _least, _most) = (size, least, most);
        // The buttons move away from under the fingers.
        Cancel();
        Place();
    }

    private void Place()
    {
        _controls.Clear();
        _buttons = (_game as CommandGame)?.TouchButtons;
        if (_game.Cinematic) return;
        void Add(string name, string label, float x, float y, float radius) => _controls.Add(new(name, label, new(x, y), radius));
        if (_finished && _game is not CommandGame { EscapePauses: true })
        {
            Add(Commands ? "backspace" : "r", "Play again", (_least.X + _most.X) / 2, _most.Y - 60, 40);
            return;
        }
        if (_game is CommandGame game)
        {
            // The first button sits in the corner. Three more stand around it, and five around those.
            var buttons = _buttons!;
            var corner = _most - new Vector2(76, 72);
            for (int i = 0; i < buttons.Count; i++)
            {
                var (offset, radius) = i == 0 ? (Vector2.Zero, 40f) : i < 4 ? (Around(MathF.PI * (1.02f - .26f * (i - 1)), 104), 31f)
                    : (Around(MathF.PI * (1 - .125f * (i - 4)), 178), 29f);
                Add("touch." + buttons[i].Action, buttons[i].Label, corner.X + offset.X, corner.Y + offset.Y, radius);
            }
            if (game.EscapePauses) Add("touch.Pause", "", _most.X - 34, _least.Y + 34, 22);
            return;
        }
        var pad = new Vector2(_least.X + 110, _most.Y - 104);
        Add("up", "^", pad.X, pad.Y - 58, 30);
        Add("left", "<", pad.X - 58, pad.Y, 30);
        Add("down", "v", pad.X, pad.Y + 58, 30);
        Add("right", ">", pad.X + 58, pad.Y, 30);
        Add("space", _game.ActionLabel, _most.X - 84, _most.Y - 84, 42);
        if (_game.SupportsViewSwitch) Add("tab", "View", _most.X - 40, _least.Y + 40, 26);

        // From straight left at pi to straight up at half of it.
        static Vector2 Around(float angle, float distance) => new Vector2(MathF.Cos(angle), -MathF.Sin(angle)) * distance;
    }

    /// <summary>A finger touches the screen, at fractions of it from the top left. Seconds are any steady clock.</summary>
    public void Down(long id, double x, double y, double seconds)
    {
        Lift(id);
        Visible = true;
        var at = new Vector2((float)x, (float)y) * _size;
        var finger = _fingers[id] = new Finger { Start = at, At = at, Use = Use.None };
        if (_game.Cinematic)
        {
            finger.Use = Use.Film;
            if (_fingers.Count == 1 && seconds - _lastTap < DoubleTap)
            {
                _inputs.Enqueue(("doubleclick", 1, 0));
                seconds = double.NegativeInfinity;
            }
            _lastTap = seconds;
            return;
        }
        // The nearest button in reach, with a margin that a thumb needs.
        float best = 1.25f;
        for (int i = 0; i < _controls.Count; i++)
        {
            float distance = Vector2.Distance(at, _controls[i].Center) / _controls[i].Radius;
            if (distance < best) (best, finger.Button, finger.Use) = (distance, _controls[i].Name, Use.Button);
        }
        if (finger.Use == Use.Button)
        {
            if (!_fingers.Values.Any(other => other != finger && other.Button == finger.Button)) _inputs.Enqueue((finger.Button!, 1, 0));
        }
        else if (Commands && at.X < _size.X * .45f && !_fingers.Values.Any(other => other.Use == Use.Stick)) finger.Use = Use.Stick;
        else if (Commands) finger.Use = Use.Look;
    }

    public void Move(long id, double x, double y)
    {
        if (!_fingers.TryGetValue(id, out var finger)) return;
        var before = finger.At;
        finger.At = new Vector2((float)x, (float)y) * _size;
        var way = finger.At - before;
        if (way == Vector2.Zero) return;
        switch (finger.Use)
        {
            case Use.Stick: Tilt(finger); break;
            // A thumb that holds a button, such as Aim, can look around without letting go.
            case Use.Look or Use.Button when Commands: _inputs.Enqueue(("touch.motion", way.X * LookSpeed, way.Y * LookSpeed)); break;
            case Use.Film:
                var others = _fingers.Values.Where(other => other != finger).ToArray();
                if (others.Length == 0) _inputs.Enqueue(("drag", way.X, way.Y));
                else
                {
                    // Two fingers that part come closer, as if they held the picture.
                    float was = Vector2.Distance(before, others[0].At), now = Vector2.Distance(finger.At, others[0].At);
                    if (was > 1 && now > 1) _inputs.Enqueue(("wheel", 8 * Math.Log2(now / was), 0));
                }
                break;
        }
    }

    public void Up(long id) => Lift(id);

    /// <summary>Lift every finger, for example when the player leaves the app.</summary>
    public void Cancel()
    {
        foreach (long id in _fingers.Keys.ToArray()) Lift(id);
    }

    private void Lift(long id)
    {
        if (!_fingers.Remove(id, out var finger)) return;
        if (finger.Button is { } name && name.StartsWith("touch.", StringComparison.Ordinal)
            && !_fingers.Values.Any(other => other.Button == name)) _inputs.Enqueue((name, 0, 0));
        if (finger.Use != Use.Stick) return;
        _inputs.Enqueue(("touch.PadLeftX", 0, 0));
        _inputs.Enqueue(("touch.PadLeftY", 0, 0));
        _inputs.Enqueue(("touch.Sprint", 0, 0));
    }

    private void Tilt(Finger finger)
    {
        var tilt = (finger.At - finger.Start) / StickRadius;
        float length = tilt.Length();
        var value = length <= DeadZone ? Vector2.Zero : tilt / length * Math.Min(1, (length - DeadZone) / (1 - DeadZone));
        _inputs.Enqueue(("touch.PadLeftX", value.X, 0));
        _inputs.Enqueue(("touch.PadLeftY", value.Y, 0));
        // Past the ring the thumb wants more than walking.
        _inputs.Enqueue(("touch.Sprint", length > SprintAt ? 1 : 0, 0));
    }

    /// <summary>
    /// The next input, as a name with one or two values. Names are those of keys, such as up and space, or start with
    /// "touch." before a stick, an action or "motion".
    /// </summary>
    public bool TryTake(out (string Name, double X, double Y) input) => _inputs.TryDequeue(out input);

    /// <summary>
    /// Add the controls to a scene as its last overlay and return how many batches that took. Remove them after the
    /// frame, because a game can keep its scene for the next one.
    /// </summary>
    public int AppendTo(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (!Visible || _game.Cinematic) return 0;
        int before = scene.Batches.Count;
        _hud.Begin(_size.X / _size.Y);
        float unit = _hud.Width / _size.X;
        if (Commands && !_finished)
        {
            var stick = _fingers.Values.FirstOrDefault(finger => finger.Use == Use.Stick);
            var center = stick?.Start ?? new Vector2(_least.X + 104, _most.Y - 96);
            var tilt = stick == null ? Vector2.Zero : stick.At - stick.Start;
            if (tilt.Length() is > StickRadius and var length) tilt *= StickRadius / length;
            Disc(center, StickRadius + 8, stick != null ? .10f : .05f, stick != null ? .5f : .25f);
            Disc(center + tilt, 24, stick != null ? .45f : .18f, .5f);
        }
        for (int i = 0; i < _controls.Count; i++)
        {
            var (name, label, center, radius) = _controls[i];
            bool held = _fingers.Values.Any(finger => finger.Button == name);
            Disc(center, radius, held ? .4f : .12f, .5f);
            var ink = new Vector4(1, 1, 1, .85f);
            if (name == "touch.Pause")
            {
                foreach (float x in (ReadOnlySpan<float>)[-7, 2])
                    _hud.Fill(new((center.X + x) * unit, (center.Y - 8) * unit, 5 * unit, 16 * unit), ink);
                continue;
            }
            var text = PixelFont.Measure(label);
            if (text.X <= 0) continue;
            // As large as the button allows, but no larger than 2 units for each dot of the typeface.
            float scale = Math.Min(2, 1.6f * radius / text.X) * unit;
            _hud.Text(center.X * unit, center.Y * unit - text.Y * scale / 2, label, ink, scale, TextAlign.Center);
        }
        _hud.AppendTo(scene);
        return scene.Batches.Count - before;

        void Disc(Vector2 center, float radius, float fill, float edge) => _hud.Panel(
            new((center.X - radius) * unit, (center.Y - radius) * unit, 2 * radius * unit, 2 * radius * unit),
            new(new(1, 1, 1, fill), new(1, 1, 1, edge), 1.5f * unit, radius * unit));
    }
}
