using System.Numerics;
using System.Text;

namespace Mantis.Rendering;

/// <summary>Space on each side of a box, in logical units.</summary>
public readonly record struct Thickness(float Left, float Top, float Right, float Bottom)
{
    public Thickness(float all) : this(all, all, all, all) { }
    public Thickness(float horizontal, float vertical) : this(horizontal, vertical, horizontal, vertical) { }
    public float Horizontal => Left + Right;
    public float Vertical => Top + Bottom;
    public Vector2 Size => new(Horizontal, Vertical);
    public static implicit operator Thickness(float all) => new(all);
    internal HudRect Shrink(HudRect r) =>
        new(r.X + Left, r.Y + Top, MathF.Max(0, r.Width - Horizontal), MathF.Max(0, r.Height - Vertical));
}

/// <summary>Where an element sits in the space its parent gives it. Stretch fills that axis.</summary>
public enum UiAlign { Stretch, Start, Center, End }

/// <summary>
/// Place an element by fractions of its parent's content box, like anchors in other engines.
/// (0, 0, 1, 1) fills the parent; (1, 0, 1, 0) pins to the top-right corner at its desired size.
/// Margins inset the anchored box.
/// </summary>
public readonly record struct UiAnchor(float MinX, float MinY, float MaxX, float MaxY)
{
    public static UiAnchor Fill => new(0, 0, 1, 1);
    public static UiAnchor TopLeft => new(0, 0, 0, 0);
    public static UiAnchor TopRight => new(1, 0, 1, 0);
    public static UiAnchor BottomLeft => new(0, 1, 0, 1);
    public static UiAnchor BottomRight => new(1, 1, 1, 1);
    public static UiAnchor Center => new(.5f, .5f, .5f, .5f);
    public static UiAnchor Top => new(0, 0, 1, 0);
    public static UiAnchor Bottom => new(0, 1, 1, 1);
}

/// <summary>
/// One key press for the interface: keyboard arrows and editing keys, or a controller's d-pad and
/// buttons mapped by the game. Accept is Enter or the south face button, Back is Escape or the east one.
/// </summary>
public enum UiKey { Up, Down, Left, Right, Next, Previous, Accept, Back, Backspace, Delete, Home, End }

/// <summary>Which device drives the interface. Keys shows the focus ring; Pointer shows hover.</summary>
public enum UiDevice { Pointer, Keys }

// A key, or text, or the pointer button going down or up at a point.
internal readonly record struct UiEvent(UiKey Key, string? Text = null, Vector2? Button = null, bool Down = false);

/// <summary>
/// One update's interface input in the HUD's logical units. Fill it from the host's devices, or from
/// recorded values in a headless test, then pass it to <see cref="UiScreen.Update"/>.
/// </summary>
public sealed class UiInput
{
    private readonly List<UiKey> _keys = [];
    private readonly StringBuilder _text = new();
    // Keys, text and pointer buttons in the order they arrived, so "ab", Backspace, "c" leaves "ac".
    private readonly List<UiEvent> _events = [];

    /// <summary>The pointer in logical units, or null when there is none, such as with only a controller.</summary>
    public Vector2? Pointer { get; set; }
    /// <summary>
    /// The primary pointer button is held. Setting it only tells how the update ends. Report the button's events with
    /// <see cref="Button"/>, or a click that starts and ends between two updates is lost.
    /// </summary>
    public bool PointerDown { get; set; }
    /// <summary>Wheel movement in lines. Positive scrolls content up, as when the wheel turns away from the user.</summary>
    public float Wheel { get; set; }
    /// <summary>Seconds since the previous update. Advances tweens, tooltips and the caret blink.</summary>
    public float DeltaTime { get; set; }
    public IReadOnlyList<UiKey> Keys => _keys;
    /// <summary>Committed text for the focused field.</summary>
    public string Text => _text.ToString();

    internal IReadOnlyList<UiEvent> Events => _events;

    public UiInput Press(UiKey key)
    {
        _keys.Add(key);
        _events.Add(new(key));
        return this;
    }

    /// <summary>
    /// Add a press or release of the primary pointer button at a point in logical units. It sets <see cref="Pointer"/>
    /// and <see cref="PointerDown"/> too, and applies in order with the keys and text.
    /// </summary>
    public UiInput Button(bool down, Vector2 at)
    {
        (Pointer, PointerDown) = (at, down);
        _events.Add(new(default, null, at, down));
        return this;
    }

    public UiInput Type(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (var rune in text.EnumerateRunes()) Type(rune);
        return this;
    }

    /// <summary>
    /// Add one scalar from a text queue such as Mantis.Game's TextInputQueue: backspace, newline and
    /// escape become Backspace, Accept and Back; other control characters are dropped.
    /// </summary>
    public UiInput Type(Rune rune)
    {
        switch (rune.Value)
        {
            case '\b': Press(UiKey.Backspace); break;
            case '\n' or '\r': Press(UiKey.Accept); break;
            case 27: Press(UiKey.Back); break;
            default:
                if (Rune.IsControl(rune)) break;
                _text.Append(rune.ToString());
                if (_events.Count > 0 && _events[^1].Text is { } last) _events[^1] = new(default, last + rune.ToString());
                else _events.Add(new(default, rune.ToString()));
                break;
        }
        return this;
    }

    /// <summary>Forget keys, text, button events and wheel movement after an update. The pointer and its button stay.</summary>
    public void Clear()
    {
        _keys.Clear();
        _text.Clear();
        _events.Clear();
        Wheel = 0;
        DeltaTime = 0;
    }
}

/// <summary>A widget's panel and text color in each state.</summary>
public sealed record WidgetLook(PanelStyle Normal, PanelStyle Hover, PanelStyle Pressed, PanelStyle Disabled,
    Vector4 Text, Vector4 DisabledText)
{
    /// <summary>Text color under the pointer. Null keeps <see cref="Text"/>.</summary>
    public Vector4? HoverText { get; init; }
    /// <summary>Text color of the widget that keys or a controller are on. Null keeps <see cref="Text"/>.</summary>
    public Vector4? FocusText { get; init; }
    /// <summary>Text color while pressed. Null keeps the color for hover or focus.</summary>
    public Vector4? PressedText { get; init; }
}

/// <summary>Colors, panels and text shared across screens. Widgets read their screen's theme when they draw and measure.</summary>
public sealed record UiTheme(TextStyle Text)
{
    public TextStyle? Heading { get; init; }
    public float Spacing { get; init; } = 6;
    public Thickness ControlPadding { get; init; } = new(10, 6);
    public WidgetLook Button { get; init; } = DefaultButton;
    /// <summary>Text fields, dropdowns and the boxes of toggles.</summary>
    public WidgetLook Field { get; init; } = DefaultField;
    public PanelStyle Track { get; init; } = new(new(.16f, .18f, .23f, 1), Radius: 3);
    public Vector4 Accent { get; init; } = new(.32f, .62f, 1, 1);
    public PanelStyle Thumb { get; init; } = new(new(.92f, .94f, 1, 1), new(.32f, .62f, 1, 1), 2, 8);
    public PanelStyle Popup { get; init; } = new(new(.1f, .11f, .15f, 1), new(.32f, .36f, .46f, 1), 1, 6);
    public PanelStyle Tooltip { get; init; } = new(new(.04f, .05f, .07f, .95f), new(.5f, .55f, .65f, 1), 1, 4);
    public PanelStyle Dialog { get; init; } = new(new(.1f, .11f, .15f, 1), new(.38f, .42f, .54f, 1), 1, 10);
    /// <summary>The color laid over everything behind a modal dialog.</summary>
    public Vector4 Scrim { get; init; } = new(0, 0, 0, .55f);
    public Vector4 FocusRing { get; init; } = new(1, .82f, .3f, 1);
    public float FocusRingWidth { get; init; } = 2;
    public Vector4 Placeholder { get; init; } = new(.55f, .58f, .65f, 1);
    public Vector4 Selection { get; init; } = new(.32f, .62f, 1, .35f);
    public float ScrollbarWidth { get; init; } = 6;
    /// <summary>Seconds of hover or focus before a tooltip appears.</summary>
    public float TooltipDelay { get; init; } = .5f;

    private static readonly WidgetLook DefaultButton = new(
        new(new(.2f, .23f, .3f, 1), new(.34f, .38f, .48f, 1), 1, 6),
        new(new(.27f, .31f, .4f, 1), new(.48f, .54f, .68f, 1), 1, 6),
        new(new(.14f, .16f, .21f, 1), new(.32f, .62f, 1, 1), 1, 6),
        new(new(.15f, .16f, .19f, 1), new(.22f, .24f, .28f, 1), 1, 6),
        new(.94f, .96f, 1, 1), new(.5f, .52f, .57f, 1));

    private static readonly WidgetLook DefaultField = new(
        new(new(.07f, .08f, .11f, 1), new(.3f, .34f, .43f, 1), 1, 4),
        new(new(.09f, .1f, .14f, 1), new(.45f, .5f, .62f, 1), 1, 4),
        new(new(.07f, .08f, .11f, 1), new(.32f, .62f, 1, 1), 1, 4),
        new(new(.08f, .08f, .1f, 1), new(.2f, .21f, .25f, 1), 1, 4),
        new(.94f, .96f, 1, 1), new(.5f, .52f, .57f, 1));
}

/// <summary>Easing curves for tweens.</summary>
public enum Ease { Linear, InQuad, OutQuad, InOutQuad, OutCubic, InOutCubic, OutBack }

/// <summary>A running property animation. Advance it through <see cref="UiScreen.Tweens"/>.</summary>
public sealed class Tween
{
    private readonly Action<float> _apply;
    private readonly Action? _start;
    private float _time;
    internal readonly object? Target;

    internal Tween(float duration, float delay, Ease ease, Action<float> apply, Action? start, object? target)
    {
        if (!(float.IsFinite(duration) && duration >= 0)) throw new ArgumentOutOfRangeException(nameof(duration));
        if (!(float.IsFinite(delay) && delay >= 0)) throw new ArgumentOutOfRangeException(nameof(delay));
        (Duration, Delay, Easing, _apply, _start, Target) = (duration, delay, ease, apply, start, target);
    }

    public float Duration { get; }
    public float Delay { get; }
    public Ease Easing { get; }
    public bool Done { get; private set; }
    public bool Started { get; private set; }
    /// <summary>Runs once when the tween reaches its end, not when it is cancelled.</summary>
    public event Action? Completed;

    internal void Advance(float seconds)
    {
        if (Done) return;
        _time += seconds;
        if (_time < Delay) return;
        if (!Started)
        {
            Started = true;
            _start?.Invoke();
        }
        float t = Duration <= 0 ? 1 : Math.Clamp((_time - Delay) / Duration, 0, 1);
        _apply(Apply(Easing, t));
        if (t >= 1)
        {
            Done = true;
            Completed?.Invoke();
        }
    }

    internal void Cancel() => Done = true;

    public static float Apply(Ease ease, float t) => ease switch
    {
        Ease.Linear => t,
        Ease.InQuad => t * t,
        Ease.OutQuad => 1 - (1 - t) * (1 - t),
        Ease.InOutQuad => t < .5f ? 2 * t * t : 1 - 2 * (1 - t) * (1 - t),
        Ease.OutCubic => 1 - MathF.Pow(1 - t, 3),
        Ease.InOutCubic => t < .5f ? 4 * t * t * t : 1 - 4 * MathF.Pow(1 - t, 3),
        Ease.OutBack => 1 + 2.70158f * MathF.Pow(t - 1, 3) + 1.70158f * MathF.Pow(t - 1, 2),
        _ => throw new ArgumentOutOfRangeException(nameof(ease))
    };
}

/// <summary>Property tweens for fades, slides and any value a callback can set. Advanced by each update's DeltaTime.</summary>
public sealed class UiTweens
{
    private readonly List<Tween> _running = [];
    public int Count => _running.Count;

    /// <summary>Animate any value. The callback receives the eased progress from 0 to 1.</summary>
    public Tween Run(float duration, Action<float> apply, Ease ease = Ease.OutCubic, float delay = 0)
    {
        ArgumentNullException.ThrowIfNull(apply);
        return Add(new Tween(duration, delay, ease, apply, null, null));
    }

    /// <summary>Fade an element's opacity from its value when the tween starts.</summary>
    public Tween Fade(UiElement element, float to, float duration, Ease ease = Ease.OutCubic, float delay = 0)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!(float.IsFinite(to) && to is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(to));
        float from = 0;
        Cancel(element, "fade");
        return Add(new Tween(duration, delay, ease, t => element.Opacity = from + (to - from) * t,
            () => from = element.Opacity, (element, "fade")));
    }

    /// <summary>Move an element's visual offset from its value when the tween starts. Hit tests follow it.</summary>
    public Tween Slide(UiElement element, Vector2 to, float duration, Ease ease = Ease.OutCubic, float delay = 0)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!float.IsFinite(to.X) || !float.IsFinite(to.Y)) throw new ArgumentOutOfRangeException(nameof(to));
        Vector2 from = default;
        Cancel(element, "slide");
        return Add(new Tween(duration, delay, ease, t => element.Offset = Vector2.Lerp(from, to, t),
            () => from = element.Offset, (element, "slide")));
    }

    private void Cancel(UiElement element, string property)
    {
        foreach (var tween in _running)
            if (tween.Target is (UiElement e, string p) && ReferenceEquals(e, element) && p == property) tween.Cancel();
    }

    /// <summary>Stop every tween of an element where it is.</summary>
    public void Cancel(UiElement element)
    {
        foreach (var tween in _running)
            if (tween.Target is (UiElement e, string) && ReferenceEquals(e, element)) tween.Cancel();
    }

    private Tween Add(Tween tween)
    {
        _running.Add(tween);
        return tween;
    }

    public void Advance(float seconds)
    {
        if (!(float.IsFinite(seconds) && seconds >= 0)) throw new ArgumentOutOfRangeException(nameof(seconds));
        // Completion callbacks may start new tweens, which run from the next update.
        int count = _running.Count;
        for (int i = 0; i < count; i++) _running[i].Advance(seconds);
        _running.RemoveAll(t => t.Done);
    }
}
